using AcrSoftDelete.Core.Models;

namespace AcrSoftDelete.Core.Interfaces;

/// <summary>
/// Validates incoming ACR webhook payloads.
/// </summary>
public interface IWebhookValidator
{
    /// <summary>
    /// Validates that the webhook payload is authentic and well-formed.
    /// </summary>
    /// <param name="payload">Raw JSON payload string.</param>
    /// <returns>A validated <see cref="DeleteEvent"/> if valid; null if invalid.</returns>
    DeleteEvent? Validate(string payload);
}
