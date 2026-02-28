using AcrSoftDelete.Core.Models;
using AcrSoftDelete.Integration.Tests.Fixtures;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace AcrSoftDelete.Integration.Tests.Scenarios;

/// <summary>
/// Integration tests for the ACR Soft-Delete backup/restore workflow.
/// Requires real Azure resources — set ACR_SOFTDELETE_* environment variables.
/// The shared <see cref="AzureServicesFixture"/> performs a one-time backup
/// during initialization so listing/purge tests have data to work with.
/// </summary>
[Trait("Category", "Integration")]
public class BackupRestoreScenarioTests : IClassFixture<AzureServicesFixture>
{
    private readonly AzureServicesFixture _fixture;
    private readonly ITestOutputHelper _output;

    public BackupRestoreScenarioTests(AzureServicesFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
    }

    private void SkipIfNotConfigured()
    {
        if (!_fixture.IsConfigured)
        {
            Assert.Fail(
                "Azure resources not configured. Set environment variables: " +
                "ACR_SOFTDELETE_ARCHIVE_REGISTRY, ACR_SOFTDELETE_ARCHIVE_RESOURCE_ID, " +
                "ACR_SOFTDELETE_SOURCE_REGISTRY, ACR_SOFTDELETE_SOURCE_RESOURCE_ID");
        }
    }

    // ── Registry Client: Data-plane connectivity ────────────────────────

    [Fact]
    public async Task ListRepositories_SourceRegistry_ShouldContainHelloWorld()
    {
        SkipIfNotConfigured();

        var source = _fixture.Options.SourceRegistries[0].RegistryName;
        var repos = await _fixture.RegistryClient.ListRepositoriesAsync(source);

        _output.WriteLine($"Source repos: {string.Join(", ", repos)}");
        repos.Should().NotBeEmpty();
        repos.Should().Contain("hello-world");
    }

    [Fact]
    public async Task ListTags_SourceRegistry_ShouldContainV1AndV2()
    {
        SkipIfNotConfigured();

        var source = _fixture.Options.SourceRegistries[0].RegistryName;
        var tags = await _fixture.RegistryClient.ListTagsAsync(source, "hello-world");

        _output.WriteLine($"Tags: {string.Join(", ", tags)}");
        tags.Should().Contain("v1");
        tags.Should().Contain("v2");
    }

    // ── Backup workflow ─────────────────────────────────────────────────

    [Fact]
    public void FixtureBackup_ShouldHaveSucceeded()
    {
        SkipIfNotConfigured();

        _fixture.InitialBackupResult.Should().NotBeNull("fixture should have attempted a backup");
        _fixture.InitialBackupResult!.Success.Should().BeTrue(
            $"fixture backup failed: {_fixture.InitialBackupResult.ErrorMessage}");
        _fixture.InitialBackupResult.ArchiveTag.Should().StartWith("v1-deleted-");

        _output.WriteLine($"Archive tag: {_fixture.InitialBackupResult.ArchiveTag}");
    }

    [Fact]
    public async Task BackupImage_V2_ShouldSucceed()
    {
        SkipIfNotConfigured();

        var source = _fixture.Options.SourceRegistries[0].RegistryName;
        var deleteEvent = new DeleteEvent
        {
            Id = $"test-v2-{Guid.NewGuid():N}",
            Timestamp = DateTimeOffset.UtcNow,
            Action = "delete",
            Target = new DeleteEventTarget
            {
                Repository = "hello-world",
                Tag = "v2",
                Digest = "sha256:v2-test-digest"
            },
            Request = new DeleteEventRequest { Host = source }
        };

        var result = await _fixture.BackupService.BackupImageAsync(deleteEvent);

        _output.WriteLine($"Backup v2: Success={result.Success}, Tag={result.ArchiveTag}, " +
                          $"Duration={result.Duration.TotalMilliseconds:F0}ms");

        result.Success.Should().BeTrue($"backup failed: {result.ErrorMessage}");
        result.ArchiveTag.Should().StartWith("v2-deleted-");
    }

    // ── Archive listing ─────────────────────────────────────────────────

    [Fact]
    public async Task ListArchivedImages_ShouldFindBackedUpImages()
    {
        SkipIfNotConfigured();

        // The fixture already backed up hello-world:v1
        var archived = await _fixture.RestoreService.ListArchivedImagesAsync();

        _output.WriteLine($"Archived images ({archived.Count}):");
        foreach (var img in archived)
            _output.WriteLine($"  {img.Repository}:{img.Tag}  (deleted {img.Metadata.DeletedAt:u})");

        archived.Should().NotBeEmpty("fixture backed up hello-world:v1");
        archived.Should().Contain(i => i.Tag.StartsWith("v1-deleted-"));
    }

    [Fact]
    public async Task ListArchivedImages_WithFilter_ShouldFilterByRepository()
    {
        SkipIfNotConfigured();

        var filtered = await _fixture.RestoreService.ListArchivedImagesAsync(new ListFilter
        {
            Repository = "hello-world"
        });

        filtered.Should().NotBeEmpty("hello-world was backed up by fixture");

        var noMatch = await _fixture.RestoreService.ListArchivedImagesAsync(new ListFilter
        {
            Repository = $"nonexistent-{Guid.NewGuid():N}"
        });

        noMatch.Should().BeEmpty();
    }

    [Fact]
    public async Task ListRepositories_ArchiveRegistry_ShouldContainBackedUpRepo()
    {
        SkipIfNotConfigured();

        var repos = await _fixture.RegistryClient.ListRepositoriesAsync(
            _fixture.Options.ArchiveRegistryName);

        _output.WriteLine($"Archive repos: {string.Join(", ", repos)}");
        repos.Should().Contain("hello-world",
            "archive should contain the repository backed up by the fixture");
    }

    // ── Purge workflow ──────────────────────────────────────────────────

    [Fact]
    public async Task PurgeExpiredImages_ShouldNotPurgeRecentImages()
    {
        SkipIfNotConfigured();

        var result = await _fixture.PurgeService.PurgeExpiredImagesAsync();

        _output.WriteLine($"Purge: TotalPurged={result.TotalPurged}, Errors={result.Errors.Count}");

        // Images were just backed up with 30-day retention — nothing should expire
        result.TotalPurged.Should().Be(0, "recently archived images should not be expired");
        result.Errors.Should().BeEmpty();
    }
}
