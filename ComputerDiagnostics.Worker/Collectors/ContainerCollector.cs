using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Collectors
{
    public sealed class ContainerCollector(IContainerReader containers, IOptions<DiagnosticsOptions> options)
        : IDataCollector
    {
        public string Component => "DOCK";

        public bool IsEnabled => options.Value.Indicators.DockerContainers;

        public IReadOnlyList<Reading> Collect()
        {
            if (!IsEnabled)
            {
                return [];
            }

            var running = containers.ReadRunning();

            return
            [
                new("count", running?.Count, ""),
                new("names", null, "", running is null ? null : Join(running)),
            ];
        }

        /// <summary>
        /// Sorted so that two samples of the same containers give the same text. A container name or
        /// image cannot contain '|' or a parenthesis.
        /// </summary>
        private static string Join(IEnumerable<ContainerInfo> running) => string.Join(
            '|',
            running
                .OrderBy(container => container.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(container => container.Name, StringComparer.Ordinal)
                .Select(container => $"{container.Name}({container.Image})"));
    }
}
