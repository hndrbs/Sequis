using Microsoft.EntityFrameworkCore;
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
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<SequisDbContext>(options => options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());
        services.AddScoped<IAuthRepository, EfAuthRepository>();
        services.AddScoped<IApplicationRepository, EfApplicationRepository>();
        services.AddScoped<IApplicationImageRepository, EfApplicationImageRepository>();
        services.AddSingleton<IPasswordService, AspNetPasswordService>();

        return services;
    }
}
