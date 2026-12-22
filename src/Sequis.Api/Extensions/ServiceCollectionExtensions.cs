using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;
using Sequis.Api.Filters;
using Sequis.Api.Security;
using Sequis.Application.Validators;

namespace Sequis.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<FluentValidationFilter>();
        services.AddScoped<ApiExceptionFilter>();
        services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
        services.AddControllers(options =>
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
                    result.ContentTypes.Add("application/problem+json");
                    return result;
                };
            })
            .AddJsonOptions(options =>
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddApiCors(configuration);
        services.AddApiAuthentication(configuration);
        services.AddApiRateLimiting(configuration);
        services.AddSwagger();

        return services;
    }

    private static IServiceCollection AddSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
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

        return services;
    }
}
