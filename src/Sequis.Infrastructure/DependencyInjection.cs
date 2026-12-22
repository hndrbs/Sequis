using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sequis.Application.Interfaces;
using Sequis.Infrastructure.Persistence;
using Sequis.Infrastructure.Repositories;
using Sequis.Infrastructure.Services;

namespace Sequis.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured.");
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        var jwtIssuer = configuration["Jwt:Issuer"]
            ?? throw new InvalidOperationException("JWT issuer is not configured.");
        var jwtAudience = configuration["Jwt:Audience"]
            ?? throw new InvalidOperationException("JWT audience is not configured.");
        var jwtSigningKey = configuration["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("JWT signing key is not configured.");
        var accessTokenMinutes = configuration.GetValue(
            "Jwt:AccessTokenMinutes",
            JwtTokenService.DefaultAccessTokenMinutes);
        var refreshTokenDays = configuration.GetValue(
            "Jwt:RefreshTokenDays",
            JwtTokenService.DefaultRefreshTokenDays);

        services.AddDbContext<SequisDbContext>(options => options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());
        services.AddScoped<IAuthRepository, EfAuthRepository>();
        services.AddScoped<IApplicationRepository, EfApplicationRepository>();
        services.AddScoped<IApplicationImageRepository, EfApplicationImageRepository>();
        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddSingleton<ITokenService>(
            new JwtTokenService(
                jwtIssuer,
                jwtAudience,
                jwtSigningKey,
                TimeSpan.FromMinutes(accessTokenMinutes),
                TimeSpan.FromDays(refreshTokenDays)));

        return services;
    }
}
