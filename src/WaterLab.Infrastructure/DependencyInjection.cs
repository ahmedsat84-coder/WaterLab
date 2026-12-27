using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WaterLab.application.Interfaces;
using WaterLab.Infrastructure.Persistence;
using WaterLab.Infrastructure.Repositories;

namespace WaterLab.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<ISampleRepository, SampleRepository>();
        services.AddScoped<ISampleSourceRepository, SampleSourceRepository>();
        services.AddScoped<ITestParameterRepository, TestParameterRepository>();
        services.AddScoped<IAlertRepository, AlertRepository>();

        return services;
    }
}