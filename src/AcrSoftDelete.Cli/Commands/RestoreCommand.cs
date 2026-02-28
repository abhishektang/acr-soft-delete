using AcrSoftDelete.Core.Interfaces;
using AcrSoftDelete.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using System.CommandLine;

namespace AcrSoftDelete.Cli.Commands;

/// <summary>
/// CLI command to restore a soft-deleted image from the archive.
/// </summary>
public static class RestoreCommand
{
    public static Command Create(IServiceProvider serviceProvider)
    {
        var command = new Command("restore", "Restore a soft-deleted image from the archive");

        var digestOption = new Option<string?>("--digest", "Original digest of the image to restore");
        var archiveRefOption = new Option<string?>("--archive-ref", "Archive reference (repository:archiveTag) to restore");
        var targetOption = new Option<string?>("--target-registry", "Override target registry");
        var tagOption = new Option<string?>("--tag", "Override restored tag name");
        var forceOption = new Option<bool>("--force", "Skip confirmation prompt");

        command.AddOption(digestOption);
        command.AddOption(archiveRefOption);
        command.AddOption(targetOption);
        command.AddOption(tagOption);
        command.AddOption(forceOption);

        command.SetHandler(async (digest, archiveRef, targetRegistry, tag, force) =>
        {
            if (string.IsNullOrEmpty(digest) && string.IsNullOrEmpty(archiveRef))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Error: Provide either --digest or --archive-ref.");
                Console.ResetColor();
                return;
            }

            using var scope = serviceProvider.CreateScope();
            var restoreService = scope.ServiceProvider.GetRequiredService<IRestoreService>();

            var label = !string.IsNullOrEmpty(archiveRef) ? archiveRef : $"digest {digest}";
            if (!force)
            {
                Console.Write($"Restore image {label}? [y/N] ");
                var confirm = Console.ReadLine();
                if (!string.Equals(confirm, "y", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Restore cancelled.");
                    return;
                }
            }

            var request = new RestoreRequest
            {
                OriginalDigest = digest ?? string.Empty,
                ArchiveReference = archiveRef,
                TargetRegistry = targetRegistry,
                TargetTag = tag
            };

            Console.WriteLine("Restoring image...");
            var result = await restoreService.RestoreImageAsync(request);

            if (result.Success)
            {
                Console.WriteLine($"Restored to {result.TargetRegistry} as {result.RestoredTag} ({result.Duration.TotalSeconds:F1}s)");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Restore failed: {result.ErrorMessage}");
                Console.ResetColor();
            }
        }, digestOption, archiveRefOption, targetOption, tagOption, forceOption);

        return command;
    }
}
