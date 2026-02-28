using AcrSoftDelete.Core.Configuration;
using AcrSoftDelete.Core.Extensions;
using AcrSoftDelete.Core.Interfaces;
using AcrSoftDelete.Core.Services;
using Azure.ResourceManager;
using Azure.Identity;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices((context, services) =>
    {
        // Bind configuration
        services.Configure<SoftDeleteOptions>(
            context.Configuration.GetSection(SoftDeleteOptions.SectionName));

        // Register Core services
        services.AddAcrSoftDeleteCore();

        // Register IRegistryClient with Azure SDK
        services.AddSingleton(new ArmClient(new DefaultAzureCredential()));
        services.AddScoped<IRegistryClient, AcrRegistryClient>();

        // Application Insights
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();
    })
    .Build();

host.Run();
