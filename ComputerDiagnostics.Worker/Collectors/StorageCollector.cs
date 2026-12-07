using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Collectors
{
    public sealed class StorageCollector : IDataCollector
    {
        private const string Disk = "PhysicalDisk";
        private const string IdleTime = "% Idle Time";
        private const string TransferTime = "Avg. Disk sec/Transfer";

        private readonly IHardwareReader _hardware;
        private readonly ICounterReader _counters;
        private readonly SsdIndicators _indicators;
        private readonly string? _systemDisk;

        public StorageCollector(IHardwareReader hardware, ICounterReader counters, IOptions<DiagnosticsOptions> options)
        {
            _hardware = hardware;
            _counters = counters;
            _indicators = options.Value.Indicators.Ssd;

            if (!_indicators.Activity && !_indicators.ResponseTime)
            {
                return;
            }

            // Instances are named like "0 C:". Using the system disk keeps other drives out.
            var systemDrive = Path.GetPathRoot(Environment.SystemDirectory)!.TrimEnd('\\');
            _systemDisk = counters.GetInstances(Disk)
                .FirstOrDefault(instance => instance.Split(' ').Contains(systemDrive, StringComparer.OrdinalIgnoreCase));

            // Prime the averaging counters so the first sample has values.
            if (_indicators.Activity)
            {
                ReadDisk(IdleTime);
            }

            if (_indicators.ResponseTime)
            {
                ReadDisk(TransferTime);
            }
        }

        public string Component => "SSD";

        public bool IsEnabled => _indicators.Activity || _indicators.ResponseTime || _indicators.Temperature;

        public IReadOnlyList<Reading> Collect()
        {
            var readings = new List<Reading>();

            if (_indicators.Activity)
            {
                var idle = ReadDisk(IdleTime);

                // The idle counter can slightly exceed 100.
                readings.Add(new("activity", idle is null ? null : Math.Clamp(100 - idle.Value, 0, 100), "%"));
            }

            if (_indicators.ResponseTime)
            {
                readings.Add(new("responseTime", ReadDisk(TransferTime) * 1000, "ms"));
            }

            if (_indicators.Temperature)
            {
                readings.Add(new("temp", ReadTemperature(), "C"));
            }

            return readings;
        }

        private float? ReadDisk(string counter) =>
            _systemDisk is null ? null : _counters.Read(Disk, counter, _systemDisk);

        private float? ReadTemperature()
        {
            var sensors = _hardware.Read(HardwareKind.Storage);

            // Drives name their main sensor differently. Others, such as limits, are ignored.
            return sensors.Max(SensorKind.Temperature, "Composite Temperature")
                ?? sensors.Max(SensorKind.Temperature, "Temperature")
                ?? sensors.Max(SensorKind.Temperature, "Temperature #1");
        }
    }
}
