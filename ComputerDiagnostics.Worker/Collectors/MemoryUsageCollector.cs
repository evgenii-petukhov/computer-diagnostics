using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Collectors
{
    public sealed class MemoryUsageCollector(IHardwareReader hardware, IOptions<DiagnosticsOptions> options)
        : IDataCollector
    {
        private readonly MemoryIndicators _indicators = options.Value.Indicators.Memory;

        public string Component => "MEM+";

        public bool IsEnabled => _indicators.Utilization || _indicators.Temperature;

        public IReadOnlyList<Reading> Collect()
        {
            if (!IsEnabled)
            {
                return [];
            }

            var sensors = hardware.Read(HardwareKind.Memory);
            var readings = new List<Reading>();

            if (_indicators.Utilization)
            {
                readings.Add(new("load", sensors.Max(SensorKind.Load, "Memory"), "%"));
            }

            if (_indicators.Temperature)
            {
                // A module also reports its temperature limits, under other names.
                var celsius = sensors.Max(SensorKind.Temperature, name => name.StartsWith("DIMM #", StringComparison.Ordinal));
                readings.Add(new("temp", celsius, "C"));
            }

            return readings;
        }
    }
}
