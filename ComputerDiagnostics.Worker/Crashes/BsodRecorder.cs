using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Crashes
{
    /// <summary>
    /// Adds the crashes to the BSOD log at start, and once more later because Windows can record a
    /// stop code after the service has started.
    /// </summary>
    public sealed class BsodRecorder(
        CrashFinder finder,
        CapturedLines captured,
        BsodLog log,
        IOptions<DiagnosticsOptions> diagnostics,
        ILogger<BsodRecorder> logger,
        TimeSpan? secondCheckAfter = null) : BackgroundService
    {
        private readonly BsodLogOptions _options = diagnostics.Value.BsodLog;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_options.Enabled)
            {
                return;
            }

            // Without the lines, an entry would be written without them for good. The next start retries.
            if (captured.FailureMessage is not null)
            {
                logger.LogError(captured.Failure, "{Line}", captured.FailureMessage);
                return;
            }

            Record();
            await Task.Delay(secondCheckAfter ?? TimeSpan.FromMinutes(5), stoppingToken);
            Record();
        }

        private void Record()
        {
            try
            {
                foreach (var crash in log.Add(finder.Find(), captured.ByBoot, _options.Minutes))
                {
                    var lines = captured.ByBoot.GetValueOrDefault(crash.Restart.Boot)?.Count ?? 0;
                    logger.LogInformation("{Line}", $"BSOD log: added stop code {crash.StopCode}, {lines} lines");
                }
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "{Line}", "BSOD log: could not be updated");
            }
        }
    }
}
