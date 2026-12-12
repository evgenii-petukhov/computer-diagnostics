using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Collectors
{
    /// <summary>
    /// The highest value of each quantity across the processor cores. All but the load need the
    /// sensor driver.
    /// </summary>
    public sealed class CpuCoreCollector : IDataCollector
    {
        private readonly IHardwareReader _hardware;
        private readonly CpuIndicators _indicators;

        public CpuCoreCollector(IHardwareReader hardware, IOptions<DiagnosticsOptions> options)
        {
            _hardware = hardware;
            _indicators = options.Value.Indicators.Cpu;

            // Load is an average since the previous read: prime it so that the first sample has a
            // real value.
            if (_indicators.Utilization)
            {
                Prime();
            }
        }

        public string Component => "CPU+";

        public bool IsEnabled => _indicators.Temperature || _indicators.Voltage
            || _indicators.Frequency || _indicators.Utilization;

        public IReadOnlyList<Reading> Collect()
        {
            if (!IsEnabled)
            {
                return [];
            }

            var sensors = _hardware.Read(HardwareKind.Cpu);
            var readings = new List<Reading>();

            if (_indicators.Temperature)
            {
                readings.Add(new("maxTemp", sensors.Max(SensorKind.Temperature, "Core Max"), "C"));
            }

            if (_indicators.Voltage)
            {
                var volts = sensors.Max(SensorKind.Voltage, name => name.StartsWith("CPU Core", StringComparison.Ordinal));
                readings.Add(new("maxVoltage", volts, "V"));
            }

            if (_indicators.Frequency)
            {
                // The bus clock is not a core clock.
                var clock = sensors.Max(SensorKind.Clock, name => name.StartsWith("CPU Core #", StringComparison.Ordinal));
                readings.Add(new("maxFreq", clock, "MHz"));
            }

            if (_indicators.Utilization)
            {
                readings.Add(new("maxLoad", sensors.Max(SensorKind.Load, "CPU Core Max"), "%"));
            }

            return readings;
        }

        private void Prime()
        {
            try
            {
                _hardware.Read(HardwareKind.Cpu);
            }
            catch (Exception)
            {
                // The same failure happens again in Collect, where it is logged.
            }
        }
    }
}
