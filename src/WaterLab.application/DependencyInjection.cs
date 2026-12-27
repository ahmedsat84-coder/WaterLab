using Microsoft.Extensions.DependencyInjection;
using WaterLab.application.Interfaces;
using WaterLab.application.Services;

namespace WaterLab.application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ISampleService, SampleService>();
        services.AddScoped<ITestResultService, TestResultService>();

        return services;
    }
}