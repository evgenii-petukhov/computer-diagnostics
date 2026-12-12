using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Collectors
{
    /// <summary>The temperature of the system drive, as Windows reports it.</summary>
    public sealed class DriveTemperatureCollector : IDataCollector
    {
        private readonly IDriveTemperatureReader _drives;
        private readonly SsdIndicators _indicators;
        private readonly int? _driveNumber;

        public DriveTemperatureCollector(
            IDriveTemperatureReader drives, ICounterReader counters, IOptions<DiagnosticsOptions> options)
        {
            _drives = drives;
            _indicators = options.Value.Indicators.Ssd;

            // The counter instance starts with the drive number.
            if (_indicators.Temperature
                && int.TryParse(SystemDisk.Find(counters)?.Split(' ')[0], out var number))
            {
                _driveNumber = number;
            }
        }

        public string Component => "SSD+";

        public bool IsEnabled => _indicators.Temperature;

        public IReadOnlyList<Reading> Collect() => IsEnabled
            ? [new("temp", _driveNumber is { } number ? _drives.Read(number) : null, "C")]
            : [];
    }
}
