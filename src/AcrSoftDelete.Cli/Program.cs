using AcrSoftDelete.Core.Configuration;
using AcrSoftDelete.Core.Extensions;
using AcrSoftDelete.Core.Interfaces;
using AcrSoftDelete.Core.Services;
using AcrSoftDelete.Cli.Commands;
using Azure.ResourceManager;
using Azure.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.CommandLine;

// Build configuration
var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables("ACRSOFTDELETE_")
    .Build();

// Set up DI
var services = new ServiceCollection();
services.AddLogging(builder => builder.AddConsole());
services.Configure<SoftDeleteOptions>(configuration.GetSection(SoftDeleteOptions.SectionName));
services.AddAcrSoftDeleteCore();
services.AddSingleton(new ArmClient(new DefaultAzureCredential()));
services.AddScoped<IRegistryClient, AcrRegistryClient>();

var serviceProvider = services.BuildServiceProvider();

// Build CLI command tree
var rootCommand = new RootCommand("ACR Soft-Delete Tool — manage soft-deleted images for geo-replicated registries");

rootCommand.AddCommand(ListCommand.Create(serviceProvider));
rootCommand.AddCommand(RestoreCommand.Create(serviceProvider));
rootCommand.AddCommand(ConfigureCommand.Create(serviceProvider));
rootCommand.AddCommand(PurgeCommand.Create(serviceProvider));

return await rootCommand.InvokeAsync(args);
