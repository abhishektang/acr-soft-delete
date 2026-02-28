namespace AcrSoftDelete.Core.Models;

/// <summary>
/// Represents a deserialized ACR webhook delete event payload.
/// </summary>
public sealed class DeleteEvent
{
    /// <summary>Unique event identifier from ACR.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Timestamp when the deletion occurred.</summary>
    public DateTimeOffset Timestamp { get; set; }

    /// <summary>The webhook action (should be "delete").</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>Details about the deleted image target.</summary>
    public DeleteEventTarget Target { get; set; } = new();

    /// <summary>Details about the originating request.</summary>
    public DeleteEventRequest Request { get; set; } = new();
}

/// <summary>
/// Target image information in a delete event.
/// </summary>
public sealed class DeleteEventTarget
{
    /// <summary>Media type of the manifest.</summary>
    public string MediaType { get; set; } = string.Empty;

    /// <summary>SHA256 digest of the deleted manifest.</summary>
    public string Digest { get; set; } = string.Empty;

    /// <summary>Repository name (e.g., "myapp/frontend").</summary>
    public string Repository { get; set; } = string.Empty;

    /// <summary>Image tag (may be null for untagged manifests).</summary>
    public string? Tag { get; set; }
}

/// <summary>
/// Request context for the delete event.
/// </summary>
public sealed class DeleteEventRequest
{
    /// <summary>Request identifier.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Registry host that fired the event (e.g., "myprod.azurecr.io").</summary>
    public string Host { get; set; } = string.Empty;

    /// <summary>HTTP method (should be "DELETE").</summary>
    public string Method { get; set; } = string.Empty;
}
