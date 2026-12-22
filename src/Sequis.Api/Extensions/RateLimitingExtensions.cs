using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Sequis.Api.Extensions;

public static class RateLimitingExtensions
{
    public static IServiceCollection AddApiRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var authPermitLimit = configuration.GetValue("RateLimiting:Auth:PermitLimit", 10);
        var authWindowSeconds = configuration.GetValue("RateLimiting:Auth:WindowSeconds", 60);
        var userPermitLimit = configuration.GetValue("RateLimiting:User:PermitLimit", 60);
        var userWindowSeconds = configuration.GetValue("RateLimiting:User:WindowSeconds", 60);

        if (authPermitLimit <= 0
            || authWindowSeconds <= 0
            || userPermitLimit <= 0
            || userWindowSeconds <= 0)
        {
            throw new InvalidOperationException("Rate limiting settings are invalid.");
        }

        services.AddRateLimiter(options =>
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
                        PermitLimit = userPermitLimit,
                        Window = TimeSpan.FromSeconds(userWindowSeconds),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    });
            });
            options.AddPolicy("auth", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = authPermitLimit,
                        Window = TimeSpan.FromSeconds(authWindowSeconds),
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
                    contentType: "application/problem+json",
                    cancellationToken: cancellationToken);
            };
        });

        return services;
    }
}
