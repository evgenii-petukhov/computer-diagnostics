using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Collectors
{
    /// <summary>
    /// With the sensor driver, the highest value of each quantity across the processor cores.
    /// Without it, or if it gives no core reading, what can be read then: the ACPI thermal zone,
    /// the total load and the average frequency.
    /// </summary>
    public sealed class CpuCollector : IDataCollector
    {
        private const string Processor = "Processor Information";
        private const string ThermalZone = "Thermal Zone Information";
        private const float KelvinOffset = 273.15f;

        private readonly IHardwareReader _hardware;
        private readonly ICounterReader _counters;
        private readonly CpuIndicators _indicators;
        private readonly bool _useCores;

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

            var installed = IsInstalled(driver);

            // Load and frequency are averages since the previous read: prime them so that the
            // first sample has real values. With the driver, this read also shows whether it gives
            // anything: in a virtual machine it can be installed and read nothing.
            var first = installed || _indicators.Utilization ? ReadAtStart() : [];
            _useCores = installed && HasCoreReading(first);

            if (_indicators.Frequency && !_useCores)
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

            return _useCores ? CollectCoreMaximums() : CollectFallback();
        }

        private List<Reading> CollectCoreMaximums()
        {
            var sensors = _hardware.Read(HardwareKind.Cpu);
            var readings = new List<Reading>();

            if (_indicators.Temperature)
            {
                readings.Add(new("maxTemp", MaxTemperature(sensors), "C"));
            }

            if (_indicators.Voltage)
            {
                readings.Add(new("maxVoltage", MaxVoltage(sensors), "V"));
            }

            if (_indicators.Frequency)
            {
                readings.Add(new("maxFreq", MaxClock(sensors), "MHz"));
            }

            if (_indicators.Utilization)
            {
                readings.Add(new("maxLoad", sensors.Max(SensorKind.Load, "CPU Core Max"), "%"));
            }

            return readings;
        }

        private List<Reading> CollectFallback()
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

        private static bool HasCoreReading(IReadOnlyList<SensorValue> sensors) =>
            MaxTemperature(sensors) is not null || MaxVoltage(sensors) is not null || MaxClock(sensors) is not null;

        private static float? MaxTemperature(IReadOnlyList<SensorValue> sensors) =>
            Measured(sensors.Max(SensorKind.Temperature, "Core Max"));

        private static float? MaxVoltage(IReadOnlyList<SensorValue> sensors) =>
            Measured(sensors.Max(SensorKind.Voltage, name => name.StartsWith("CPU Core", StringComparison.Ordinal)));

        // The bus clock is not a core clock.
        private static float? MaxClock(IReadOnlyList<SensorValue> sensors) =>
            Measured(sensors.Max(SensorKind.Clock, name => name.StartsWith("CPU Core #", StringComparison.Ordinal)));

        // A core cannot be at 0 degrees, volts or hertz while it runs this: nothing was measured.
        private static float? Measured(float? value) => value > 0 ? value : null;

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

        private IReadOnlyList<SensorValue> ReadAtStart()
        {
            try
            {
                return _hardware.Read(HardwareKind.Cpu);
            }
            catch (Exception)
            {
                // The same failure happens again in Collect, where it is logged.
                return [];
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
