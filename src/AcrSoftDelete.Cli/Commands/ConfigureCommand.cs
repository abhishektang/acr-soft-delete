using System.Text.Json;
using AcrSoftDelete.Core.Configuration;
using AcrSoftDelete.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using System.CommandLine;

namespace AcrSoftDelete.Cli.Commands;

/// <summary>
/// CLI command to configure webhook integration and retention policies.
/// </summary>
public static class ConfigureCommand
{
    public static Command Create(IServiceProvider serviceProvider)
    {
        var command = new Command("configure", "Configure webhook integration and retention policies");

        var sourceOption = new Option<string>("--source", "Source registry FQDN") { IsRequired = true };
        var archiveOption = new Option<string>("--archive", "Archive registry FQDN") { IsRequired = true };
        var retentionOption = new Option<int>("--retention-days", () => 30, "Retention period in days");
        var functionUrlOption = new Option<string?>("--function-url", "Function App webhook URL (auto-detect if omitted)");

        command.AddOption(sourceOption);
        command.AddOption(archiveOption);
        command.AddOption(retentionOption);
        command.AddOption(functionUrlOption);

        command.SetHandler(async (source, archive, retention, functionUrl) =>
        {
            using var scope = serviceProvider.CreateScope();
            var registryClient = scope.ServiceProvider.GetRequiredService<IRegistryClient>();

            Console.WriteLine("Configuring soft-delete protection...");
            Console.WriteLine($"  Source:     {source}");
            Console.WriteLine($"  Archive:    {archive}");
            Console.WriteLine($"  Retention:  {retention} days");
            Console.WriteLine($"  Webhook:    {functionUrl ?? "(auto-detect)"}");
            Console.WriteLine();

            // Step 1: Validate connectivity to source registry
            Console.Write("Validating source registry connectivity... ");
            try
            {
                var repos = await registryClient.ListRepositoriesAsync(source);
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"OK ({repos.Count} repositories found)");
                Console.ResetColor();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"FAILED");
                Console.ResetColor();
                Console.WriteLine($"  Error: {ex.Message}");
                Console.WriteLine("  Ensure the CLI has AcrPull permissions on the source registry.");
                return;
            }

            // Step 2: Validate connectivity to archive registry
            Console.Write("Validating archive registry connectivity... ");
            try
            {
                var repos = await registryClient.ListRepositoriesAsync(archive);
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"OK ({repos.Count} repositories found)");
                Console.ResetColor();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"FAILED");
                Console.ResetColor();
                Console.WriteLine($"  Error: {ex.Message}");
                Console.WriteLine("  Ensure the CLI has AcrPush permissions on the archive registry.");
                return;
            }

            // Step 3: Generate configuration file
            Console.WriteLine();
            Console.WriteLine("Generating configuration...");

            var config = new
            {
                SoftDelete = new
                {
                    ArchiveRegistryName = archive,
                    ArchiveRegistryResourceId = $"<set-resource-id-for-{archive}>",
                    DefaultRetentionDays = retention,
                    PurgeCronSchedule = "0 0 2 * * *",
                    MaxRetryCount = 5,
                    SourceRegistries = new[]
                    {
                        new
                        {
                            RegistryName = source,
                            ResourceId = $"<set-resource-id-for-{source}>",
                            RetentionDays = (int?)null
                        }
                    }
                }
            };

            var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
            var configJson = JsonSerializer.Serialize(config, jsonOptions);

            var configPath = Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json");
            await File.WriteAllTextAsync(configPath, configJson);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"Configuration written to {configPath}");
            Console.ResetColor();
            Console.WriteLine();

            // Step 4: Webhook URL reminder
            if (functionUrl is not null)
            {
                Console.WriteLine($"Webhook URL: {functionUrl}");
            }
            else
            {
                Console.WriteLine("Next steps:");
                Console.WriteLine("  1. Update the Resource IDs in appsettings.json");
                Console.WriteLine("  2. Deploy the Function App (scripts/deploy.sh)");
                Console.WriteLine("  3. Register a webhook on the source registry pointing to:");
                Console.WriteLine("     https://<function-app-name>.azurewebsites.net/api/webhook");
                Console.WriteLine("  4. Set the webhook to fire on 'delete' events");
            }

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("Configuration complete.");
            Console.ResetColor();
        }, sourceOption, archiveOption, retentionOption, functionUrlOption);

        return command;
    }
}
