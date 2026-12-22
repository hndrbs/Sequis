using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using FluentValidation;
using Sequis.Api.Extensions;
using Sequis.Api.Filters;
using Sequis.Api.Security;
using Sequis.Application.Dto;
using Sequis.Application.Interfaces;
using Sequis.Application.Services;
using Sequis.Application.Validators;
using Sequis.Infrastructure;
using Sequis.Infrastructure.Persistence;
using Sequis.Infrastructure.Services;

DotNetEnv.Env.NoClobber().TraversePath().Load();

const string ProblemJsonContentType = "application/problem+json";
const string CorsPolicyName = "Default";

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddScoped<FluentValidationFilter>();
builder.Services.AddScoped<ApiExceptionFilter>();
builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
builder.Services.AddControllers(options =>
    {
        options.Filters.AddService<FluentValidationFilter>();
        options.Filters.AddService<ApiExceptionFilter>();
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value is { Errors.Count: > 0 })
                .ToDictionary(
                    entry => string.IsNullOrWhiteSpace(entry.Key)
                        ? "request"
                        : char.ToLowerInvariant(entry.Key[0]) + entry.Key[1..],
                    entry => entry.Value!.Errors
                        .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                            ? "Invalid value."
                            : error.ErrorMessage)
                        .ToArray());

            var problem = new ValidationProblemDetails(errors)
            {
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                Title = "One or more validation errors occurred.",
                Status = StatusCodes.Status400BadRequest,
                Detail = "The request contains invalid or missing fields.",
                Instance = context.HttpContext.Request.Path
            };
            var result = new ObjectResult(problem)
            {
                StatusCode = StatusCodes.Status400BadRequest
            };
            result.ContentTypes.Add(ProblemJsonContentType);
            return result;
        };
    })
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT issuer is not configured.");
var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT audience is not configured.");
var jwtSigningKey = builder.Configuration["Jwt:SigningKey"]
    ?? throw new InvalidOperationException("JWT signing key is not configured.");
var accessTokenMinutes = builder.Configuration.GetValue(
    "Jwt:AccessTokenMinutes",
    JwtTokenService.DefaultAccessTokenMinutes);
var refreshTokenDays = builder.Configuration.GetValue(
    "Jwt:RefreshTokenDays",
    JwtTokenService.DefaultRefreshTokenDays);
var maxImageSizeBytes = builder.Configuration.GetValue(
    "Uploads:ImageMaxFileSizeBytes",
    ApplicationImageService.DefaultMaxImageSizeBytes);
var paginationOptions = new PaginationOptions
{
    DefaultPageSize = builder.Configuration.GetValue(
        "Pagination:DefaultPageSize",
        PaginationOptions.DefaultSize),
    MaxPageSize = builder.Configuration.GetValue(
        "Pagination:MaxPageSize",
        PaginationOptions.MaxSize)
};
var authRateLimitPermitLimit = builder.Configuration.GetValue(
    "RateLimiting:Auth:PermitLimit",
    10);
var authRateLimitWindowSeconds = builder.Configuration.GetValue(
    "RateLimiting:Auth:WindowSeconds",
    60);
var userRateLimitPermitLimit = builder.Configuration.GetValue(
    "RateLimiting:User:PermitLimit",
    60);
var userRateLimitWindowSeconds = builder.Configuration.GetValue(
    "RateLimiting:User:WindowSeconds",
    60);
var corsAllowedOrigins = GetCorsAllowedOrigins(builder.Configuration);

if (maxImageSizeBytes <= 0)
{
    throw new InvalidOperationException("Image upload settings are invalid.");
}

if (paginationOptions.DefaultPageSize <= 0
    || paginationOptions.MaxPageSize <= 0
    || paginationOptions.DefaultPageSize > paginationOptions.MaxPageSize)
{
    throw new InvalidOperationException("Pagination settings are invalid.");
}

if (authRateLimitPermitLimit <= 0
    || authRateLimitWindowSeconds <= 0
    || userRateLimitPermitLimit <= 0
    || userRateLimitWindowSeconds <= 0)
{
    throw new InvalidOperationException("Rate limiting settings are invalid.");
}

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddSingleton<ITokenService>(
    new JwtTokenService(
        jwtIssuer,
        jwtAudience,
        jwtSigningKey,
        TimeSpan.FromMinutes(accessTokenMinutes),
        TimeSpan.FromDays(refreshTokenDays)));
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton(paginationOptions);
builder.Services.AddScoped<IApplicationService, ApplicationService>();
builder.Services.AddScoped<IApplicationImageService>(provider =>
    new ApplicationImageService(
        provider.GetRequiredService<IApplicationRepository>(),
        provider.GetRequiredService<IApplicationImageRepository>(),
        provider.GetRequiredService<TimeProvider>(),
        maxImageSizeBytes));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy =>
    {
        if (corsAllowedOrigins.Contains("*", StringComparer.Ordinal))
        {
            policy.AllowAnyOrigin();
        }
        else
        {
            policy.WithOrigins(corsAllowedOrigins);
        }

        policy.AllowAnyHeader().AllowAnyMethod();
    });
});
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireAssertion(context => context.User.TryGetUserId(out _))
        .Build();
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        if (!httpContext.User.TryGetUserId(out var userId))
        {
            return RateLimitPartition.GetNoLimiter("anonymous");
        }

        return RateLimitPartition.GetFixedWindowLimiter(
            $"user:{userId}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = userRateLimitPermitLimit,
                Window = TimeSpan.FromSeconds(userRateLimitWindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = authRateLimitPermitLimit,
                Window = TimeSpan.FromSeconds(authRateLimitWindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.OnRejected = async (context, cancellationToken) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                ((int)retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        var problem = new ValidationProblemDetails(
            new Dictionary<string, string[]>
            {
                ["rateLimit"] = ["Too many requests. Please try again later."]
            })
        {
            Type = "https://www.rfc-editor.org/rfc/rfc6585#section-4",
            Title = "Too Many Requests",
            Status = StatusCodes.Status429TooManyRequests,
            Detail = "Too many requests. Please try again later.",
            Instance = context.HttpContext.Request.Path
        };
        await context.HttpContext.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: ProblemJsonContentType,
            cancellationToken: cancellationToken);
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter the JWT access token."
    });
    options.OperationFilter<BearerSecurityRequirementFilter>();
});

var app = builder.Build();

if (builder.Configuration.GetValue("Database:MigrateOnStartup", false))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<SequisDbContext>();
    await dbContext.Database.MigrateAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(CorsPolicyName);

app.UseStatusCodePages(async context =>
{
    var httpContext = context.HttpContext;
    var problem = new ProblemDetails
    {
        Type = "about:blank",
        Title = ReasonPhrases.GetReasonPhrase(httpContext.Response.StatusCode),
        Status = httpContext.Response.StatusCode,
        Instance = httpContext.Request.Path
    };
    await httpContext.Response.WriteAsJsonAsync(
        problem,
        options: null,
        contentType: ProblemJsonContentType,
        cancellationToken: httpContext.RequestAborted);
});
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

app.Run();

static string[] GetCorsAllowedOrigins(IConfiguration configuration)
{
    var section = configuration.GetSection("Cors:AllowedOrigins");
    var origins = section.GetChildren().Any()
        ? section.Get<string[]>()
        : section.Value?.Split(
            [',', ';'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    origins = origins?
        .Where(origin => !string.IsNullOrWhiteSpace(origin))
        .Select(origin => origin.Trim())
        .ToArray();

    return origins is { Length: > 0 } ? origins : ["*"];
}
