namespace AcrSoftDelete.Core.Interfaces;

/// <summary>
/// Abstraction over Azure Container Registry SDK operations.
/// Provides a testable wrapper around ARM and data-plane API calls.
/// </summary>
public interface IRegistryClient
{
    /// <summary>
    /// Imports an image from a source registry to a target registry using the ARM ImportImage API.
    /// </summary>
    /// <param name="sourceRegistryUri">Source registry login server (e.g., "myprod.azurecr.io").</param>
    /// <param name="sourceImage">Source image reference (e.g., "myapp/frontend:v1.2.3" or "myapp/frontend@sha256:...").</param>
    /// <param name="targetRegistryResourceId">Azure Resource ID of the target registry.</param>
    /// <param name="targetTag">Tag to assign in the target registry.</param>
    /// <param name="sourceRegistryResourceId">Optional Azure Resource ID of the source registry for cross-registry auth.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ImportImageAsync(
        string sourceRegistryUri,
        string sourceImage,
        string targetRegistryResourceId,
        string targetTag,
        string? sourceRegistryResourceId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists all repository names in the specified registry.
    /// </summary>
    /// <param name="registryUri">Registry login server URI.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of repository names.</returns>
    Task<IReadOnlyList<string>> ListRepositoriesAsync(string registryUri, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists all manifest tags for a repository in the specified registry.
    /// </summary>
    /// <param name="registryUri">Registry login server URI.</param>
    /// <param name="repositoryName">Repository name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of tag names.</returns>
    Task<IReadOnlyList<string>> ListTagsAsync(string registryUri, string repositoryName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a manifest by digest from the specified repository.
    /// </summary>
    /// <param name="registryUri">Registry login server URI.</param>
    /// <param name="repositoryName">Repository name.</param>
    /// <param name="digest">SHA256 manifest digest.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task DeleteManifestAsync(string registryUri, string repositoryName, string digest, CancellationToken cancellationToken = default);
}
