using Azure.Containers.ContainerRegistry;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.ContainerRegistry;
using Azure.ResourceManager.ContainerRegistry.Models;
using AcrSoftDelete.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AcrSoftDelete.Core.Services;

/// <summary>
/// Azure SDK wrapper implementing <see cref="IRegistryClient"/>.
/// Uses Azure.ResourceManager for ARM operations (ImportImage) and
/// Azure.Containers.ContainerRegistry for data-plane operations (list, delete).
/// </summary>
public sealed class AcrRegistryClient : IRegistryClient
{
    private readonly ArmClient _armClient;
    private readonly ILogger<AcrRegistryClient> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="AcrRegistryClient"/> with the specified ARM client.
    /// </summary>
    /// <param name="armClient">The Azure ARM client.</param>
    /// <param name="logger">Logger instance.</param>
    public AcrRegistryClient(ArmClient armClient, ILogger<AcrRegistryClient> logger)
    {
        _armClient = armClient ?? throw new ArgumentNullException(nameof(armClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Convenience constructor that creates an <see cref="ArmClient"/> with <see cref="DefaultAzureCredential"/>.
    /// </summary>
    public AcrRegistryClient(ILogger<AcrRegistryClient> logger)
        : this(new ArmClient(new DefaultAzureCredential()), logger)
    {
    }

    /// <inheritdoc />
    public async Task ImportImageAsync(
        string sourceRegistryUri,
        string sourceImage,
        string targetRegistryResourceId,
        string targetTag,
        string? sourceRegistryResourceId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(sourceRegistryUri);
        ArgumentException.ThrowIfNullOrEmpty(sourceImage);
        ArgumentException.ThrowIfNullOrEmpty(targetRegistryResourceId);
        ArgumentException.ThrowIfNullOrEmpty(targetTag);

        _logger.LogDebug(
            "Importing image {SourceImage} from {SourceRegistry} to {TargetRegistry} as {TargetTag}",
            sourceImage, sourceRegistryUri, targetRegistryResourceId, targetTag);

        var registryResource = _armClient.GetContainerRegistryResource(
            new Azure.Core.ResourceIdentifier(targetRegistryResourceId));

        var importSource = new ContainerRegistryImportSource(sourceImage);

        // When a source ARM resource ID is provided, use it for Azure-internal
        // cross-registry authentication; otherwise fall back to the login server URI.
        if (!string.IsNullOrEmpty(sourceRegistryResourceId))
        {
            importSource.ResourceId = new Azure.Core.ResourceIdentifier(sourceRegistryResourceId);
        }
        else
        {
            importSource.RegistryAddress = sourceRegistryUri;
        }

        var importContent = new ContainerRegistryImportImageContent(importSource)
        {
            Mode = ContainerRegistryImportMode.Force
        };

        importContent.TargetTags.Add(targetTag);

        await registryResource.ImportImageAsync(
            Azure.WaitUntil.Completed,
            importContent,
            cancellationToken);

        _logger.LogDebug("Import completed successfully for {TargetTag}", targetTag);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> ListRepositoriesAsync(
        string registryUri,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(registryUri);

        _logger.LogDebug("Listing repositories in {RegistryUri}", registryUri);

        var endpoint = NormalizeEndpoint(registryUri);
        var client = new ContainerRegistryClient(endpoint, new DefaultAzureCredential());

        var repositories = new List<string>();
        await foreach (var name in client.GetRepositoryNamesAsync(cancellationToken))
        {
            repositories.Add(name);
        }

        _logger.LogDebug("Found {Count} repositories in {RegistryUri}", repositories.Count, registryUri);
        return repositories.AsReadOnly();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> ListTagsAsync(
        string registryUri,
        string repositoryName,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(registryUri);
        ArgumentException.ThrowIfNullOrEmpty(repositoryName);

        _logger.LogDebug("Listing tags for {Repository} in {RegistryUri}", repositoryName, registryUri);

        var endpoint = NormalizeEndpoint(registryUri);
        var client = new ContainerRegistryClient(endpoint, new DefaultAzureCredential());
        var repository = client.GetRepository(repositoryName);

        var tags = new List<string>();
        await foreach (var props in repository.GetAllManifestPropertiesAsync(cancellationToken: cancellationToken))
        {
            foreach (var tag in props.Tags)
            {
                tags.Add(tag);
            }
        }

        _logger.LogDebug("Found {Count} tags for {Repository}", tags.Count, repositoryName);
        return tags.AsReadOnly();
    }

    /// <inheritdoc />
    public async Task DeleteManifestAsync(
        string registryUri,
        string repositoryName,
        string digest,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(registryUri);
        ArgumentException.ThrowIfNullOrEmpty(repositoryName);
        ArgumentException.ThrowIfNullOrEmpty(digest);

        _logger.LogDebug("Deleting manifest {Digest} from {Repository} in {RegistryUri}",
            digest, repositoryName, registryUri);

        var endpoint = NormalizeEndpoint(registryUri);
        var client = new ContainerRegistryClient(endpoint, new DefaultAzureCredential());
        var repository = client.GetRepository(repositoryName);

        // If the digest is actually a tag, resolve it to a digest first
        if (!digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
        {
            var artifact = repository.GetArtifact(digest);
            var manifestProps = await artifact.GetManifestPropertiesAsync(cancellationToken);
            digest = manifestProps.Value.Digest;
        }

        var artifactToDelete = repository.GetArtifact(digest);
        await artifactToDelete.DeleteAsync(cancellationToken);

        _logger.LogDebug("Deleted manifest {Digest} from {Repository}", digest, repositoryName);
    }

    /// <summary>
    /// Normalizes a registry URI to an https:// endpoint.
    /// </summary>
    private static Uri NormalizeEndpoint(string registryUri)
    {
        if (registryUri.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            registryUri.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            return new Uri(registryUri);
        }

        return new Uri($"https://{registryUri}");
    }
}
