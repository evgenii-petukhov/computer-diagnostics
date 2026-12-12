using ComputerDiagnostics.Worker.Collectors;
using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker
{
    public class Worker(
        IEnumerable<IDataCollector> collectors,
        IOptions<SamplingOptions> sampling,
        ISampleBoundary boundary,
        ILogger<Worker> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(sampling.Value.IntervalSeconds));

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                Sample();
            }
        }

        /// <summary>
        /// Logs one line per component. Each is written before the next component is read, so a
        /// crash during a read does not lose the earlier ones.
        /// </summary>
        public void Sample()
        {
            boundary.BeginSample();

            foreach (var collector in collectors.Where(collector => collector.IsEnabled))
            {
                try
                {
                    var line = ReadingFormatter.Format(collector.Component, collector.Collect());
                    logger.LogInformation("{Line}", line);
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "{Component} could not be read", collector.Component);
                }
            }
        }
    }
}
