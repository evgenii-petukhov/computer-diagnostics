using ComputerDiagnostics.Worker.Hardware;

namespace ComputerDiagnostics.Worker.Collectors
{
    public sealed class StorageCollector : IDataCollector
    {
        private const string Disk = "PhysicalDisk";

        private readonly IHardwareReader _hardware;
        private readonly ICounterReader _counters;
        private readonly string? _systemDisk;

        public StorageCollector(IHardwareReader hardware, ICounterReader counters)
        {
            _hardware = hardware;
            _counters = counters;

            // Instances are named like "0 C:". Using the system disk keeps other drives out.
            var systemDrive = Path.GetPathRoot(Environment.SystemDirectory)!.TrimEnd('\\');
            _systemDisk = counters.GetInstances(Disk)
                .FirstOrDefault(instance => instance.Split(' ').Contains(systemDrive, StringComparer.OrdinalIgnoreCase));

            // Prime the averaging counters so the first sample has values.
            ReadDisk("% Idle Time");
            ReadDisk("Avg. Disk sec/Transfer");
        }

        public string Component => "SSD";

        public IReadOnlyList<Reading> Collect()
        {
            var idle = ReadDisk("% Idle Time");
            var secondsPerTransfer = ReadDisk("Avg. Disk sec/Transfer");

            return
            [
                // The idle counter can slightly exceed 100.
                new("activity", idle is null ? null : Math.Clamp(100 - idle.Value, 0, 100), "%"),
                new("responseTime", secondsPerTransfer * 1000, "ms"),
                new("temp", ReadTemperature(), "C"),
            ];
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
