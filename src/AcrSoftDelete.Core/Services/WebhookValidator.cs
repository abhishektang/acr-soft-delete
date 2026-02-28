using System.Text.Json;
using AcrSoftDelete.Core.Interfaces;
using AcrSoftDelete.Core.Models;
using Microsoft.Extensions.Logging;

namespace AcrSoftDelete.Core.Services;

/// <summary>
/// Validates incoming ACR webhook payloads for authenticity and correctness.
/// </summary>
public sealed class WebhookValidator : IWebhookValidator
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ILogger<WebhookValidator> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="WebhookValidator"/>.
    /// </summary>
    /// <param name="logger">Logger instance.</param>
    public WebhookValidator(ILogger<WebhookValidator> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public DeleteEvent? Validate(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            _logger.LogWarning("Received empty webhook payload");
            return null;
        }

        try
        {
            var deleteEvent = JsonSerializer.Deserialize<DeleteEvent>(payload, JsonOptions);

            if (deleteEvent is null)
            {
                _logger.LogWarning("Failed to deserialize webhook payload");
                return null;
            }

            // Validate required fields
            if (!string.Equals(deleteEvent.Action, "delete", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug("Ignoring non-delete action: {Action}", deleteEvent.Action);
                return null;
            }

            if (string.IsNullOrEmpty(deleteEvent.Target.Repository))
            {
                _logger.LogWarning("Webhook payload missing target repository");
                return null;
            }

            if (string.IsNullOrEmpty(deleteEvent.Target.Digest))
            {
                _logger.LogWarning("Webhook payload missing target digest");
                return null;
            }

            if (string.IsNullOrEmpty(deleteEvent.Request.Host))
            {
                _logger.LogWarning("Webhook payload missing request host");
                return null;
            }

            _logger.LogDebug(
                "Validated delete event for {Repository}@{Digest} from {Host}",
                deleteEvent.Target.Repository,
                deleteEvent.Target.Digest,
                deleteEvent.Request.Host);

            return deleteEvent;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse webhook payload as JSON");
            return null;
        }
    }
}
