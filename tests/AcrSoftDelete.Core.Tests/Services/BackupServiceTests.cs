using AcrSoftDelete.Core.Configuration;
using AcrSoftDelete.Core.Interfaces;
using AcrSoftDelete.Core.Models;
using AcrSoftDelete.Core.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace AcrSoftDelete.Core.Tests.Services;

/// <summary>
/// Unit tests for <see cref="BackupService"/>.
/// </summary>
public class BackupServiceTests
{
    private readonly Mock<IRegistryClient> _registryClientMock = new();
    private readonly Mock<IMetadataService> _metadataServiceMock = new();
    private readonly Mock<IOptions<SoftDeleteOptions>> _optionsMock = new();
    private readonly Mock<ILogger<BackupService>> _loggerMock = new();
    private readonly BackupService _sut;

    public BackupServiceTests()
    {
        _optionsMock.Setup(o => o.Value).Returns(new SoftDeleteOptions
        {
            ArchiveRegistryName = "myarchive.azurecr.io",
            ArchiveRegistryResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.ContainerRegistry/registries/myarchive",
            DefaultRetentionDays = 30
        });

        _sut = new BackupService(
            _registryClientMock.Object,
            _metadataServiceMock.Object,
            _optionsMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task BackupImageAsync_SuccessfulBackup_ShouldReturnSuccessResult()
    {
        // Arrange
        var deleteEvent = new DeleteEvent
        {
            Id = "event-1",
            Timestamp = DateTimeOffset.UtcNow,
            Action = "delete",
            Target = new DeleteEventTarget
            {
                Repository = "myapp/frontend",
                Tag = "v1.2.3",
                Digest = "sha256:abc123"
            },
            Request = new DeleteEventRequest
            {
                Host = "myprod.azurecr.io"
            }
        };

        _metadataServiceMock
            .Setup(m => m.GenerateArchiveTag("v1.2.3", It.IsAny<DateTimeOffset>()))
            .Returns("v1.2.3-deleted-20260115103000");

        _registryClientMock
            .Setup(r => r.ImportImageAsync(
                It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.BackupImageAsync(deleteEvent);

        // Assert
        result.Success.Should().BeTrue();
        result.ArchiveTag.Should().Be("v1.2.3-deleted-20260115103000");
        result.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public async Task BackupImageAsync_ImportFails_ShouldReturnFailureResult()
    {
        // Arrange
        var deleteEvent = new DeleteEvent
        {
            Id = "event-1",
            Timestamp = DateTimeOffset.UtcNow,
            Action = "delete",
            Target = new DeleteEventTarget
            {
                Repository = "myapp/frontend",
                Tag = "v1.0.0",
                Digest = "sha256:def456"
            },
            Request = new DeleteEventRequest
            {
                Host = "myprod.azurecr.io"
            }
        };

        _metadataServiceMock
            .Setup(m => m.GenerateArchiveTag(It.IsAny<string>(), It.IsAny<DateTimeOffset>()))
            .Returns("v1.0.0-deleted-20260115103000");

        _registryClientMock
            .Setup(r => r.ImportImageAsync(
                It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Import failed: image not found"));

        // Act
        var result = await _sut.BackupImageAsync(deleteEvent);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Import failed");
    }

    [Fact]
    public async Task BackupImageAsync_NullEvent_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => _sut.BackupImageAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }
}
