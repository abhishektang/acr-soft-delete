using System.Net;
using AcrSoftDelete.Core.Interfaces;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace AcrSoftDelete.Functions.Handlers;

/// <summary>
/// HTTP-triggered function that receives ACR webhook delete events
/// and initiates image backup to the archive registry.
/// </summary>
public sealed class WebhookHandler
{
    private readonly IWebhookValidator _validator;
    private readonly IBackupService _backupService;
    private readonly ILogger<WebhookHandler> _logger;

    public WebhookHandler(
        IWebhookValidator validator,
        IBackupService backupService,
        ILogger<WebhookHandler> logger)
    {
        _validator = validator;
        _backupService = backupService;
        _logger = logger;
    }

    [Function("WebhookHandler")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "webhook")]
        HttpRequestData req,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Received webhook request");

        // Read the request body
        var body = await new StreamReader(req.Body).ReadToEndAsync(cancellationToken);

        // Validate the webhook payload
        var deleteEvent = _validator.Validate(body);
        if (deleteEvent is null)
        {
            _logger.LogWarning("Invalid or non-delete webhook payload received");
            var badResponse = req.CreateResponse(HttpStatusCode.BadRequest);
            await badResponse.WriteStringAsync("Invalid webhook payload", cancellationToken);
            return badResponse;
        }

        // Perform the backup
        var result = await _backupService.BackupImageAsync(deleteEvent, cancellationToken);

        if (result.Success)
        {
            _logger.LogInformation("Backup completed successfully: {ArchiveTag}", result.ArchiveTag);
            var okResponse = req.CreateResponse(HttpStatusCode.OK);
            await okResponse.WriteStringAsync($"Backed up as {result.ArchiveTag}", cancellationToken);
            return okResponse;
        }
        else
        {
            _logger.LogError("Backup failed: {Error}", result.ErrorMessage);
            var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
            await errorResponse.WriteStringAsync($"Backup failed: {result.ErrorMessage}", cancellationToken);
            return errorResponse;
        }
    }
}
