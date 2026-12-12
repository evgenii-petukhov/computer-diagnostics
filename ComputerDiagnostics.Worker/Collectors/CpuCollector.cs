using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Collectors
{
    /// <summary>
    /// With the sensor driver, the highest value of each quantity across the processor cores.
    /// Without it, what can be read then: the ACPI thermal zone, the total load and the average
    /// frequency.
    /// </summary>
    public sealed class CpuCollector : IDataCollector
    {
        private const string Processor = "Processor Information";
        private const string ThermalZone = "Thermal Zone Information";
        private const float KelvinOffset = 273.15f;

        private readonly IHardwareReader _hardware;
        private readonly ICounterReader _counters;
        private readonly CpuIndicators _indicators;
        private readonly bool _hasDriver;

        public CpuCollector(
            IHardwareReader hardware, ICounterReader counters, IDriverStatus driver,
            IOptions<DiagnosticsOptions> options)
        {
            _hardware = hardware;
            _counters = counters;
            _indicators = options.Value.Indicators.Cpu;

            if (!IsEnabled)
            {
                return;
            }

            _hasDriver = IsInstalled(driver);

            // Load and frequency are averages since the previous read: prime them so that the
            // first sample has real values.
            if (_indicators.Utilization)
            {
                PrimeLoad();
            }

            if (_indicators.Frequency && !_hasDriver)
            {
                ReadPerformancePercent();
            }
        }

        public string Component => "CPU";

        public bool IsEnabled => _indicators.Temperature || _indicators.Voltage
            || _indicators.Frequency || _indicators.Utilization;

        public IReadOnlyList<Reading> Collect()
        {
            if (!IsEnabled)
            {
                return [];
            }

            return _hasDriver ? CollectCoreMaximums() : CollectWithoutDriver();
        }

        private List<Reading> CollectCoreMaximums()
        {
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

        private List<Reading> CollectWithoutDriver()
        {
            var readings = new List<Reading>();

            if (_indicators.Temperature)
            {
                // The ACPI thermal zone, not a per-core temperature.
                readings.Add(new("tempZone", ReadZoneTemperature(), "C"));
            }

            if (_indicators.Utilization)
            {
                var load = _hardware.Read(HardwareKind.Cpu).Max(SensorKind.Load, "CPU Total");
                readings.Add(new("load", load, "%"));
            }

            if (_indicators.Frequency)
            {
                readings.Add(new("freqAvg", ReadFrequency(), "MHz"));
            }

            if (_indicators.Voltage)
            {
                // Needs the sensor driver.
                readings.Add(new("voltage", null, "V"));
            }

            return readings;
        }

        private static bool IsInstalled(IDriverStatus driver)
        {
            try
            {
                return driver.InstalledVersion is not null;
            }
            catch (Exception)
            {
                // The startup report logs this failure.
                return false;
            }
        }

        private void PrimeLoad()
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
