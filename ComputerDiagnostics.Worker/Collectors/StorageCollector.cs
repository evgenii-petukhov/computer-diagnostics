using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Collectors
{
    /// <summary>The drive that holds Windows. Using it keeps other drives out.</summary>
    public sealed class StorageCollector : IDataCollector
    {
        private const string Disk = "PhysicalDisk";
        private const string IdleTime = "% Idle Time";
        private const string TransferTime = "Avg. Disk sec/Transfer";

        private readonly IDriveTemperatureReader _drives;
        private readonly ICounterReader _counters;
        private readonly SsdIndicators _indicators;
        private readonly string? _systemDisk;
        private readonly int? _driveNumber;

        public StorageCollector(
            IDriveTemperatureReader drives, ICounterReader counters, IOptions<DiagnosticsOptions> options)
        {
            _drives = drives;
            _counters = counters;
            _indicators = options.Value.Indicators.Ssd;

            if (!IsEnabled)
            {
                return;
            }

            _systemDisk = FindSystemDisk(counters);

            // The counter instance starts with the drive number.
            if (int.TryParse(_systemDisk?.Split(' ')[0], out var number))
            {
                _driveNumber = number;
            }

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

        public bool IsEnabled => _indicators.Temperature || _indicators.Activity || _indicators.ResponseTime;

        public IReadOnlyList<Reading> Collect()
        {
            var readings = new List<Reading>();

            if (_indicators.Temperature)
            {
                readings.Add(new("temp", _driveNumber is { } number ? _drives.Read(number) : null, "C"));
            }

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

            return readings;
        }

        /// <summary>The counter instance of the system disk, named like "0 C:", or null.</summary>
        private static string? FindSystemDisk(ICounterReader counters)
        {
            var systemDrive = Path.GetPathRoot(Environment.SystemDirectory)!.TrimEnd('\\');

            return counters.GetInstances(Disk)
                .FirstOrDefault(instance => instance.Split(' ').Contains(systemDrive, StringComparer.OrdinalIgnoreCase));
        }

        private float? ReadDisk(string counter) =>
            _systemDisk is null ? null : _counters.Read(Disk, counter, _systemDisk);
    }
}
