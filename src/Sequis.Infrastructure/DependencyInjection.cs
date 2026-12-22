using System.Text;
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

        var jwtOptions = configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
        if (string.IsNullOrWhiteSpace(jwtOptions.Issuer)
            || string.IsNullOrWhiteSpace(jwtOptions.Audience)
            || Encoding.UTF8.GetByteCount(jwtOptions.SigningKey) < 32
            || jwtOptions.AccessTokenMinutes <= 0
            || jwtOptions.RefreshTokenDays <= 0)
        {
            throw new InvalidOperationException("JWT settings are invalid.");
        }

        services.AddDbContext<SequisDbContext>(options => options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());
        services.AddScoped<IAuthRepository, EfAuthRepository>();
        services.AddScoped<IApplicationRepository, EfApplicationRepository>();
        services.AddScoped<IApplicationImageRepository, EfApplicationImageRepository>();
        services.AddSingleton<IPasswordService, AspNetPasswordService>();
        services.AddSingleton(jwtOptions);
        services.AddSingleton<ITokenService, JwtTokenService>();

        return services;
    }
}
