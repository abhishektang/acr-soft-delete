using AcrSoftDelete.Core.Services;
using FluentAssertions;
using Xunit;

namespace AcrSoftDelete.Core.Tests.Services;

/// <summary>
/// Unit tests for <see cref="MetadataService"/>.
/// </summary>
public class MetadataServiceTests
{
    private readonly MetadataService _sut = new();

    [Fact]
    public void GenerateArchiveTag_WithTag_ShouldIncludeOriginalTagAndTimestamp()
    {
        // Arrange
        var tag = "v1.2.3";
        var deletedAt = new DateTimeOffset(2026, 1, 15, 10, 30, 0, TimeSpan.Zero);

        // Act
        var result = _sut.GenerateArchiveTag(tag, deletedAt);

        // Assert
        result.Should().Be("v1.2.3-deleted-20260115103000");
    }

    [Fact]
    public void GenerateArchiveTag_WithNullTag_ShouldUseUntaggedPrefix()
    {
        // Arrange
        var deletedAt = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        // Act
        var result = _sut.GenerateArchiveTag(null, deletedAt);

        // Assert
        result.Should().Be("untagged-deleted-20260601000000");
    }

    [Fact]
    public void ParseArchiveTag_ValidTag_ShouldReturnMetadata()
    {
        // Arrange
        var tag = "v1.2.3-deleted-20260115103000";

        // Act
        var result = _sut.ParseArchiveTag(tag);

        // Assert
        result.Should().NotBeNull();
        result!.OriginalTag.Should().Be("v1.2.3");
        result.DeletedAt.Should().Be(new DateTimeOffset(2026, 1, 15, 10, 30, 0, TimeSpan.Zero));
    }

    [Fact]
    public void ParseArchiveTag_UntaggedFormat_ShouldReturnNullOriginalTag()
    {
        // Arrange
        var tag = "untagged-deleted-20260115103000";

        // Act
        var result = _sut.ParseArchiveTag(tag);

        // Assert
        result.Should().NotBeNull();
        result!.OriginalTag.Should().BeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("v1.2.3")]
    [InlineData("not-a-valid-tag")]
    [InlineData(null)]
    public void ParseArchiveTag_InvalidTag_ShouldReturnNull(string? tag)
    {
        // Act
        var result = _sut.ParseArchiveTag(tag!);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void IsExpired_WhenPastRetention_ShouldReturnTrue()
    {
        // Arrange
        var metadata = new Models.SoftDeleteMetadata
        {
            DeletedAt = DateTimeOffset.UtcNow.AddDays(-31),
            TtlDays = 30
        };

        // Act
        var result = _sut.IsExpired(metadata);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsExpired_WhenWithinRetention_ShouldReturnFalse()
    {
        // Arrange
        var metadata = new Models.SoftDeleteMetadata
        {
            DeletedAt = DateTimeOffset.UtcNow.AddDays(-15),
            TtlDays = 30
        };

        // Act
        var result = _sut.IsExpired(metadata);

        // Assert
        result.Should().BeFalse();
    }
}
