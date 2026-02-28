using System.Text.Json;
using System.Text.Json.Serialization;
using AcrSoftDelete.Core.Interfaces;
using AcrSoftDelete.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using System.CommandLine;

namespace AcrSoftDelete.Cli.Commands;

/// <summary>
/// CLI command to list soft-deleted images in the archive registry.
/// </summary>
public static class ListCommand
{
    private static readonly JsonSerializerOptions JsonPrintOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static Command Create(IServiceProvider serviceProvider)
    {
        var command = new Command("list", "List soft-deleted images in the archive registry");

        var repoOption = new Option<string?>("--repository", "Filter by repository name");
        var fromOption = new Option<DateTimeOffset?>("--from", "Show images deleted after this date");
        var toOption = new Option<DateTimeOffset?>("--to", "Show images deleted before this date");
        var formatOption = new Option<string>("--format", () => "table", "Output format: table, json, csv");

        command.AddOption(repoOption);
        command.AddOption(fromOption);
        command.AddOption(toOption);
        command.AddOption(formatOption);

        command.SetHandler(async (repo, from, to, format) =>
        {
            using var scope = serviceProvider.CreateScope();
            var restoreService = scope.ServiceProvider.GetRequiredService<IRestoreService>();

            var filter = new ListFilter
            {
                Repository = repo,
                From = from,
                To = to
            };

            var images = await restoreService.ListArchivedImagesAsync(filter);

            if (images.Count == 0)
            {
                Console.WriteLine("No soft-deleted images found.");
                return;
            }

            switch (format.ToLowerInvariant())
            {
                case "json":
                    FormatJson(images);
                    break;
                case "csv":
                    FormatCsv(images);
                    break;
                case "table":
                default:
                    FormatTable(images);
                    break;
            }
        }, repoOption, fromOption, toOption, formatOption);

        return command;
    }

    private static void FormatTable(IReadOnlyList<ArchivedImage> images)
    {
        Console.WriteLine($"Found {images.Count} soft-deleted image(s):");
        Console.WriteLine();

        // Calculate column widths
        const int repoWidth = 30;
        const int tagWidth = 20;
        const int archiveTagWidth = 30;
        const int dateWidth = 22;

        // Header
        Console.WriteLine(
            $"  {"REPOSITORY",-repoWidth} {"ORIGINAL TAG",-tagWidth} {"ARCHIVE TAG",-archiveTagWidth} {"DELETED AT",-dateWidth} {"EXPIRES AT",-dateWidth}");
        Console.WriteLine(
            $"  {new string('-', repoWidth)} {new string('-', tagWidth)} {new string('-', archiveTagWidth)} {new string('-', dateWidth)} {new string('-', dateWidth)}");

        foreach (var image in images)
        {
            Console.WriteLine(
                $"  {Truncate(image.Repository, repoWidth),-repoWidth} " +
                $"{Truncate(image.Metadata.OriginalTag ?? "<untagged>", tagWidth),-tagWidth} " +
                $"{Truncate(image.Tag, archiveTagWidth),-archiveTagWidth} " +
                $"{image.Metadata.DeletedAt:u} " +
                $"{image.Metadata.ExpiresAt:u}");
        }

        Console.WriteLine();
    }

    private static void FormatJson(IReadOnlyList<ArchivedImage> images)
    {
        var output = images.Select(img => new
        {
            repository = img.Repository,
            originalTag = img.Metadata.OriginalTag,
            archiveTag = img.Tag,
            deletedAt = img.Metadata.DeletedAt,
            expiresAt = img.Metadata.ExpiresAt,
            sourceRegistry = img.Metadata.SourceRegistry,
            originalDigest = img.Metadata.OriginalDigest
        });

        Console.WriteLine(JsonSerializer.Serialize(output, JsonPrintOptions));
    }

    private static void FormatCsv(IReadOnlyList<ArchivedImage> images)
    {
        Console.WriteLine("Repository,OriginalTag,ArchiveTag,DeletedAt,ExpiresAt");

        foreach (var image in images)
        {
            Console.WriteLine(string.Join(",",
                CsvEscape(image.Repository),
                CsvEscape(image.Metadata.OriginalTag ?? ""),
                CsvEscape(image.Tag),
                image.Metadata.DeletedAt.ToString("u"),
                image.Metadata.ExpiresAt.ToString("u")));
        }
    }

    private static string CsvEscape(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\""; 
        return value;
    }

    private static string Truncate(string value, int maxLength)
    {
        if (value.Length <= maxLength) return value;
        return value[..(maxLength - 3)] + "...";
    }
}
