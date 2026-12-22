using Microsoft.EntityFrameworkCore;
using Serilog;
using Sequis.Api.Extensions;
using Sequis.Application;
using Sequis.Infrastructure;
using Sequis.Infrastructure.Persistence;

DotNetEnv.Env.NoClobber().TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services
    .AddApiServices(builder.Configuration)
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (builder.Configuration.GetValue("Database:MigrateOnStartup", false))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<SequisDbContext>();
    await dbContext.Database.MigrateAsync();
}

try
{
    app.UseApiPipeline();
    app.Run();
}
finally
{
    Log.CloseAndFlush();
}
