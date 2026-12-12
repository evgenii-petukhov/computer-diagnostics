using System.Globalization;
using ComputerDiagnostics.Worker.Collectors;
using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Startup
{
    /// <summary>
    /// Runs before the sampling loop, because it is registered before it. Logs the version, the
    /// disabled indicators, the sensors found and the previous BSOD.
    /// </summary>
    public sealed class StartupReport(
        IEnumerable<IDataCollector> collectors,
        IOptions<DiagnosticsOptions> diagnostics,
        PreviousBsodLookup previousBsod,
        IDriverStatus driver,
        ILogger<StartupReport> logger) : IHostedService
    {
        public const string StartEntry = "=== SERVICE STARTED ===";

        public Task StartAsync(CancellationToken cancellationToken)
        {
            Write();
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public void Write()
        {
            var version = typeof(StartupReport).Assembly.GetName().Version!.ToString(3);
            var disabled = DisabledIndicators(diagnostics.Value.Indicators).ToList();

            logger.LogInformation(
                "{Line}",
                $"Version {version}. Disabled indicators: {(disabled.Count == 0 ? "none" : string.Join(", ", disabled))}");
            WriteDriverStatus();
            logger.LogInformation("{Line}", $"Sensors found: {FindSensors()}");

            if (diagnostics.Value.Indicators.PreviousBsod)
            {
                WritePreviousBsod();
            }
        }

        private void WriteDriverStatus()
        {
            try
            {
                var installed = driver.InstalledVersion;
                logger.LogInformation("{Line}", $"PawnIO: {installed?.ToString() ?? "not installed"}");
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "PawnIO: the driver state could not be read");
            }
        }

        private string FindSensors()
        {
            var found = new List<string>();

            foreach (var collector in collectors.Where(collector => collector.IsEnabled))
            {
                try
                {
                    var names = collector.Collect()
                        .Where(reading => reading.Value is not null)
                        .Select(reading => reading.Name)
                        .ToList();

                    if (names.Count > 0)
                    {
                        found.Add($"{collector.Component} {string.Join(", ", names)}");
                    }
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "{Component} could not be read", collector.Component);
                }
            }

            return found.Count == 0 ? "none" : string.Join("; ", found);
        }

        private void WritePreviousBsod()
        {
            try
            {
                var bsod = previousBsod.Find();
                var text = bsod is null
                    ? "none found"
                    : string.Create(
                        CultureInfo.InvariantCulture,
                        $"stop code {bsod.StopCode}, recorded {bsod.Recorded:yyyy-MM-dd HH:mm:ss zzz}");

                logger.LogInformation("{Line}", $"Previous BSOD: {text}");
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Previous BSOD: the event log could not be read");
            }
        }

        private static IEnumerable<string> DisabledIndicators(object options, string prefix = "")
        {
            foreach (var property in options.GetType().GetProperties())
            {
                var value = property.GetValue(options)!;

                if (value is false)
                {
                    yield return prefix + property.Name;
                }
                else if (value is not bool)
                {
                    foreach (var name in DisabledIndicators(value, $"{prefix}{property.Name}:"))
                    {
                        yield return name;
                    }
                }
            }
        }
    }
}
