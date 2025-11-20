using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EchoSense.Api.Services;

public class TempAudioCleanupService : BackgroundService
{
    private readonly ILogger<TempAudioCleanupService> _logger;
    private readonly ITempAudioService _tempAudioService;
    private readonly IConfiguration _config;
    private TimeSpan _interval;

    public TempAudioCleanupService(ILogger<TempAudioCleanupService> logger, ITempAudioService tempAudioService, IConfiguration config)
    {
        _logger = logger;
        _tempAudioService = tempAudioService;
        _config = config;
        var minutes = _config.GetValue<int>("Staging:CleanupIntervalMinutes", 30);
        _interval = TimeSpan.FromMinutes(minutes <= 1 ? 30 : minutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("TempAudioCleanupService started. Interval={Interval}", _interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var purged = await _tempAudioService.PurgeExpiredAsync();
                if (purged > 0)
                {
                    _logger.LogInformation("Purged {Count} expired staged audio file(s).", purged);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during staged audio cleanup.");
            }

            try
            {
                await Task.Delay(_interval, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                // shutting down
            }
        }

        _logger.LogInformation("TempAudioCleanupService stopping.");
    }
}
