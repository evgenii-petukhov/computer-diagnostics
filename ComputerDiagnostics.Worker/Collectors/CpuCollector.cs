using ComputerDiagnostics.Worker.Hardware;

namespace ComputerDiagnostics.Worker.Collectors
{
    public sealed class CpuCollector : IDataCollector
    {
        private const string Processor = "Processor Information";
        private const string ThermalZone = "Thermal Zone Information";
        private const float KelvinOffset = 273.15f;

        private readonly IHardwareReader _hardware;
        private readonly ICounterReader _counters;

        public CpuCollector(IHardwareReader hardware, ICounterReader counters)
        {
            _hardware = hardware;
            _counters = counters;

            // Load and frequency are averages since the previous read: prime both so that the
            // first sample has real values.
            Prime();
            ReadPerformancePercent();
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

        public string Component => "CPU";

        public IReadOnlyList<Reading> Collect() =>
        [
            new("load", _hardware.Read(HardwareKind.Cpu).Max(SensorKind.Load, "CPU Total"), "%"),
            new("freqAvg", ReadFrequency(), "MHz"),
            // Needs a sensor driver, which is not used.
            new("voltage", null, "V"),
            // The ACPI thermal zone, not a per-core temperature.
            new("tempZone", ReadZoneTemperature(), "C"),
        ];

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
