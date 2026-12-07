using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Collectors
{
    public sealed class DedicatedGpuCollector(IHardwareReader hardware, IOptions<DiagnosticsOptions> options)
        : IDataCollector
    {
        private readonly DedicatedGpuIndicators _indicators = options.Value.Indicators.DedicatedGpu;

        public string Component => "dGPU";

        public bool IsEnabled => _indicators.Temperature || _indicators.HotSpotTemperature;

        public IReadOnlyList<Reading> Collect()
        {
            if (!IsEnabled)
            {
                return [];
            }

            var sensors = hardware.Read(HardwareKind.DedicatedGpu);
            var readings = new List<Reading>();

            if (_indicators.Temperature)
            {
                readings.Add(new("temp", sensors.Max(SensorKind.Temperature, "GPU Core"), "C"));
            }

            if (_indicators.HotSpotTemperature)
            {
                readings.Add(new("hotSpot", sensors.Max(SensorKind.Temperature, "GPU Hot Spot"), "C"));
            }

            return readings;
        }
    }
}
