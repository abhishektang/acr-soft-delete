using AcrSoftDelete.Core.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace AcrSoftDelete.Core.Tests.Services;

/// <summary>
/// Unit tests for <see cref="WebhookValidator"/>.
/// </summary>
public class WebhookValidatorTests
{
    private readonly WebhookValidator _sut;
    private readonly Mock<ILogger<WebhookValidator>> _loggerMock = new();

    public WebhookValidatorTests()
    {
        _sut = new WebhookValidator(_loggerMock.Object);
    }

    [Fact]
    public void Validate_ValidDeletePayload_ShouldReturnDeleteEvent()
    {
        // Arrange
        var payload = """
        {
            "id": "event-123",
            "timestamp": "2026-01-15T10:30:00Z",
            "action": "delete",
            "target": {
                "mediaType": "application/vnd.docker.distribution.manifest.v2+json",
                "digest": "sha256:abc123",
                "repository": "myapp/frontend",
                "tag": "v1.2.3"
            },
            "request": {
                "id": "req-456",
                "host": "myprod.azurecr.io",
                "method": "DELETE"
            }
        }
        """;

        // Act
        var result = _sut.Validate(payload);

        // Assert
        result.Should().NotBeNull();
        result!.Action.Should().Be("delete");
        result.Target.Repository.Should().Be("myapp/frontend");
        result.Target.Tag.Should().Be("v1.2.3");
        result.Target.Digest.Should().Be("sha256:abc123");
        result.Request.Host.Should().Be("myprod.azurecr.io");
    }

    [Fact]
    public void Validate_NonDeleteAction_ShouldReturnNull()
    {
        // Arrange
        var payload = """
        {
            "id": "event-123",
            "action": "push",
            "target": { "digest": "sha256:abc", "repository": "myapp" },
            "request": { "host": "myprod.azurecr.io" }
        }
        """;

        // Act
        var result = _sut.Validate(payload);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Validate_EmptyPayload_ShouldReturnNull()
    {
        var result = _sut.Validate("");
        result.Should().BeNull();
    }

    [Fact]
    public void Validate_InvalidJson_ShouldReturnNull()
    {
        var result = _sut.Validate("not valid json {{{");
        result.Should().BeNull();
    }

    [Fact]
    public void Validate_MissingRepository_ShouldReturnNull()
    {
        var payload = """
        {
            "action": "delete",
            "target": { "digest": "sha256:abc", "repository": "" },
            "request": { "host": "myprod.azurecr.io" }
        }
        """;

        var result = _sut.Validate(payload);
        result.Should().BeNull();
    }
}
