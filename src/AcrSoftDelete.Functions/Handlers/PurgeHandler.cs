using AcrSoftDelete.Core.Interfaces;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace AcrSoftDelete.Functions.Handlers;

/// <summary>
/// Timer-triggered function that purges expired archived images
/// on a configurable schedule.
/// </summary>
public sealed class PurgeHandler
{
    private readonly IPurgeService _purgeService;
    private readonly ILogger<PurgeHandler> _logger;

    public PurgeHandler(IPurgeService purgeService, ILogger<PurgeHandler> logger)
    {
        _purgeService = purgeService;
        _logger = logger;
    }

    [Function("PurgeHandler")]
    public async Task Run(
        [TimerTrigger("%SoftDelete:PurgeCronSchedule%")]
        TimerInfo timer,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Purge timer triggered at {Now}. Past due: {IsPastDue}",
            DateTimeOffset.UtcNow, timer.IsPastDue);

        var result = await _purgeService.PurgeExpiredImagesAsync(cancellationToken);

        _logger.LogInformation(
            "Purge completed: {Purged} purged, {Retained} retained, {Failed} failed ({Duration}ms)",
            result.TotalPurged,
            result.TotalRetained,
            result.TotalFailed,
            result.Duration.TotalMilliseconds);

        if (result.Errors.Count > 0)
        {
            _logger.LogWarning("Purge encountered {ErrorCount} errors: {Errors}",
                result.Errors.Count, string.Join("; ", result.Errors));
        }
    }
}
