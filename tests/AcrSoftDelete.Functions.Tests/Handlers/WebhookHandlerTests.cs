using System.Net;
using System.Text;
using AcrSoftDelete.Core.Interfaces;
using AcrSoftDelete.Core.Models;
using AcrSoftDelete.Functions.Handlers;
using FluentAssertions;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace AcrSoftDelete.Functions.Tests.Handlers;

/// <summary>
/// Unit tests for <see cref="WebhookHandler"/>.
/// </summary>
public class WebhookHandlerTests
{
    private readonly Mock<IWebhookValidator> _validatorMock = new();
    private readonly Mock<IBackupService> _backupServiceMock = new();
    private readonly Mock<ILogger<WebhookHandler>> _loggerMock = new();
    private readonly WebhookHandler _sut;

    public WebhookHandlerTests()
    {
        _sut = new WebhookHandler(
            _validatorMock.Object,
            _backupServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Run_ValidDeleteEvent_ShouldReturnOkWithArchiveTag()
    {
        // Arrange
        var deleteEvent = new DeleteEvent
        {
            Id = "event-1",
            Action = "delete",
            Timestamp = DateTimeOffset.UtcNow,
            Target = new DeleteEventTarget
            {
                Repository = "myapp/api",
                Tag = "v2.0.0",
                Digest = "sha256:abc123"
            },
            Request = new DeleteEventRequest
            {
                Host = "myprod.azurecr.io"
            }
        };

        _validatorMock
            .Setup(v => v.Validate(It.IsAny<string>()))
            .Returns(deleteEvent);

        _backupServiceMock
            .Setup(b => b.BackupImageAsync(deleteEvent, It.IsAny<CancellationToken>()))
            .ReturnsAsync(BackupResult.Succeeded("v2.0.0-deleted-20260228120000", TimeSpan.FromSeconds(3)));

        var request = CreateMockRequest("{\"action\":\"delete\"}");

        // Act
        var response = await _sut.Run(request, CancellationToken.None);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        _backupServiceMock.Verify(b => b.BackupImageAsync(deleteEvent, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Run_InvalidPayload_ShouldReturnBadRequest()
    {
        // Arrange
        _validatorMock
            .Setup(v => v.Validate(It.IsAny<string>()))
            .Returns((DeleteEvent?)null);

        var request = CreateMockRequest("invalid payload");

        // Act
        var response = await _sut.Run(request, CancellationToken.None);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        _backupServiceMock.Verify(
            b => b.BackupImageAsync(It.IsAny<DeleteEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Run_BackupFails_ShouldReturnInternalServerError()
    {
        // Arrange
        var deleteEvent = new DeleteEvent
        {
            Id = "event-2",
            Action = "delete",
            Timestamp = DateTimeOffset.UtcNow,
            Target = new DeleteEventTarget
            {
                Repository = "myapp/web",
                Tag = "latest",
                Digest = "sha256:def456"
            },
            Request = new DeleteEventRequest
            {
                Host = "myprod.azurecr.io"
            }
        };

        _validatorMock
            .Setup(v => v.Validate(It.IsAny<string>()))
            .Returns(deleteEvent);

        _backupServiceMock
            .Setup(b => b.BackupImageAsync(deleteEvent, It.IsAny<CancellationToken>()))
            .ReturnsAsync(BackupResult.Failed("Import quota exceeded", TimeSpan.FromSeconds(1)));

        var request = CreateMockRequest("{\"action\":\"delete\"}");

        // Act
        var response = await _sut.Run(request, CancellationToken.None);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task Run_EmptyBody_ShouldReturnBadRequest()
    {
        // Arrange
        _validatorMock
            .Setup(v => v.Validate(string.Empty))
            .Returns((DeleteEvent?)null);

        var request = CreateMockRequest(string.Empty);

        // Act
        var response = await _sut.Run(request, CancellationToken.None);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Run_ValidEvent_ShouldPassPayloadToValidator()
    {
        // Arrange
        const string payload = "{\"action\":\"delete\",\"target\":{\"repository\":\"test\"}}";

        _validatorMock
            .Setup(v => v.Validate(payload))
            .Returns((DeleteEvent?)null);

        var request = CreateMockRequest(payload);

        // Act
        await _sut.Run(request, CancellationToken.None);

        // Assert
        _validatorMock.Verify(v => v.Validate(payload), Times.Once);
    }

    /// <summary>
    /// Creates a mock <see cref="HttpRequestData"/> with the given body content.
    /// </summary>
    private static HttpRequestData CreateMockRequest(string body)
    {
        var context = new Mock<FunctionContext>();
        var serviceProviderMock = new Mock<IServiceProvider>();
        context.SetupProperty(c => c.InstanceServices, serviceProviderMock.Object);

        var request = new Mock<HttpRequestData>(context.Object);
        var bodyStream = new MemoryStream(Encoding.UTF8.GetBytes(body));
        request.Setup(r => r.Body).Returns(bodyStream);

        // Setup CreateResponse to return a mock response
        request.Setup(r => r.CreateResponse()).Returns(() =>
        {
            var response = new Mock<HttpResponseData>(context.Object);
            response.SetupProperty(r => r.StatusCode);
            response.SetupProperty(r => r.Headers, new HttpHeadersCollection());
            var bodyStream2 = new MemoryStream();
            response.SetupProperty(r => r.Body, bodyStream2);
            return response.Object;
        });

        return request.Object;
    }
}
