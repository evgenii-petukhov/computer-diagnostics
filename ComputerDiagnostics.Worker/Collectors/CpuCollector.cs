using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Collectors
{
    public sealed class CpuCollector : IDataCollector
    {
        private const string Processor = "Processor Information";
        private const string ThermalZone = "Thermal Zone Information";
        private const float KelvinOffset = 273.15f;

        private readonly IHardwareReader _hardware;
        private readonly ICounterReader _counters;
        private readonly CpuIndicators _indicators;

        public CpuCollector(IHardwareReader hardware, ICounterReader counters, IOptions<DiagnosticsOptions> options)
        {
            _hardware = hardware;
            _counters = counters;
            _indicators = options.Value.Indicators.Cpu;

            // Load and frequency are averages since the previous read: prime both so that the
            // first sample has real values.
            if (_indicators.Utilization)
            {
                PrimeLoad();
            }

            if (_indicators.Frequency)
            {
                ReadPerformancePercent();
            }
        }

        public string Component => "CPU";

        public bool IsEnabled =>
            _indicators.Utilization || _indicators.Frequency || _indicators.Voltage || _indicators.Temperature;

        public IReadOnlyList<Reading> Collect()
        {
            var readings = new List<Reading>();

            if (_indicators.Temperature)
            {
                // The ACPI thermal zone, not a per-core temperature.
                readings.Add(new("tempZone", ReadZoneTemperature(), "C"));
            }

            if (_indicators.Utilization)
            {
                readings.Add(new("load", ReadLoad(), "%"));
            }

            if (_indicators.Frequency)
            {
                readings.Add(new("freqAvg", ReadFrequency(), "MHz"));
            }

            if (_indicators.Voltage)
            {
                // Needs a sensor driver, which is not used.
                readings.Add(new("voltage", null, "V"));
            }

            return readings;
        }

        private void PrimeLoad()
        {
            try
            {
                ReadLoad();
            }
            catch (Exception)
            {
                // The same failure happens again in Collect, where it is logged.
            }
        }

        private float? ReadLoad() => _hardware.Read(HardwareKind.Cpu).Max(SensorKind.Load, "CPU Total");

        private float? ReadPerformancePercent() => _counters.Read(Processor, "% Processor Performance", "_Total");

        private float? ReadFrequency()
        {
            var percent = ReadPerformancePercent();
            var baseClock = _counters.Read(Processor, "Processor Frequency", "_Total");

            return percent > 0 && baseClock > 0 ? baseClock * percent / 100 : null;
        }

        private float? ReadZoneTemperature()
        {
            var kelvin = _counters.GetInstances(ThermalZone)
                .Max(zone => _counters.Read(ThermalZone, "Temperature", zone));

            return kelvin > 0 ? kelvin - KelvinOffset : null;
        }
    }
}
