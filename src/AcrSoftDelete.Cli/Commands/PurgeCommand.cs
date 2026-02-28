using AcrSoftDelete.Core.Interfaces;
using AcrSoftDelete.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using System.CommandLine;

namespace AcrSoftDelete.Cli.Commands;

/// <summary>
/// CLI command to manually trigger a purge of expired archived images.
/// </summary>
public static class PurgeCommand
{
    public static Command Create(IServiceProvider serviceProvider)
    {
        var command = new Command("purge", "Manually purge expired archived images");

        var dryRunOption = new Option<bool>("--dry-run", "Show what would be purged without deleting");
        var forceOption = new Option<bool>("--force", "Skip confirmation prompt");

        command.AddOption(dryRunOption);
        command.AddOption(forceOption);

        command.SetHandler(async (dryRun, force) =>
        {
            using var scope = serviceProvider.CreateScope();
            var purgeService = scope.ServiceProvider.GetRequiredService<IPurgeService>();

            if (dryRun)
            {
                Console.WriteLine("Dry-run mode — no images will be deleted.");
                Console.WriteLine();

                var restoreService = scope.ServiceProvider.GetRequiredService<IRestoreService>();
                var metadataService = scope.ServiceProvider.GetRequiredService<IMetadataService>();

                var allImages = await restoreService.ListArchivedImagesAsync();
                var expiredImages = allImages.Where(img => metadataService.IsExpired(img.Metadata)).ToList();
                var retainedImages = allImages.Where(img => !metadataService.IsExpired(img.Metadata)).ToList();

                if (expiredImages.Count == 0)
                {
                    Console.WriteLine("No expired images found. Nothing would be purged.");
                    return;
                }

                Console.WriteLine($"Would purge {expiredImages.Count} expired image(s):");
                Console.WriteLine();
                foreach (var img in expiredImages)
                {
                    Console.WriteLine($"  [PURGE]  {img.Metadata.SourceRepository}:{img.Metadata.OriginalTag ?? "<untagged>"}");
                    Console.WriteLine($"           Deleted: {img.Metadata.DeletedAt:u}  Expired: {img.Metadata.ExpiresAt:u}");
                }

                if (retainedImages.Count > 0)
                {
                    Console.WriteLine();
                    Console.WriteLine($"Would retain {retainedImages.Count} image(s) still within retention:");
                    foreach (var img in retainedImages)
                    {
                        Console.WriteLine($"  [KEEP]   {img.Metadata.SourceRepository}:{img.Metadata.OriginalTag ?? "<untagged>"}");
                        Console.WriteLine($"           Deleted: {img.Metadata.DeletedAt:u}  Expires: {img.Metadata.ExpiresAt:u}");
                    }
                }

                Console.WriteLine();
                Console.WriteLine($"Summary: {expiredImages.Count} to purge, {retainedImages.Count} to retain (out of {allImages.Count} total)");
                return;
            }

            if (!force)
            {
                Console.Write("Purge all expired archived images? [y/N] ");
                var confirm = Console.ReadLine();
                if (!string.Equals(confirm, "y", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Purge cancelled.");
                    return;
                }
            }

            Console.WriteLine("Purging expired images...");
            var result = await purgeService.PurgeExpiredImagesAsync();

            Console.WriteLine();
            Console.WriteLine($"Purge complete ({result.Duration.TotalSeconds:F1}s):");
            Console.WriteLine($"  Evaluated: {result.TotalEvaluated}");
            Console.WriteLine($"  Purged:    {result.TotalPurged}");
            Console.WriteLine($"  Retained:  {result.TotalRetained}");
            Console.WriteLine($"  Failed:    {result.TotalFailed}");

            if (result.Errors.Count > 0)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine();
                Console.WriteLine("Errors:");
                foreach (var error in result.Errors)
                {
                    Console.WriteLine($"  • {error}");
                }
                Console.ResetColor();
            }
        }, dryRunOption, forceOption);

        return command;
    }
}
