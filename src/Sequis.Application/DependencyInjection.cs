using Microsoft.Extensions.DependencyInjection;
using Sequis.Application.Interfaces;
using Sequis.Application.Services;

namespace Sequis.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IApplicationService, ApplicationService>();
        services.AddScoped<IApplicationImageService, ApplicationImageService>();

        return services;
    }
}
