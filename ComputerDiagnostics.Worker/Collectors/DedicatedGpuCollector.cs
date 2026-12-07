using ComputerDiagnostics.Worker.Hardware;

namespace ComputerDiagnostics.Worker.Collectors
{
    public sealed class DedicatedGpuCollector(IHardwareReader hardware) : IDataCollector
    {
        public string Component => "dGPU";

        public IReadOnlyList<Reading> Collect()
        {
            var sensors = hardware.Read(HardwareKind.DedicatedGpu);

            return
            [
                new("temp", sensors.Max(SensorKind.Temperature, "GPU Core"), "C"),
                new("hotSpot", sensors.Max(SensorKind.Temperature, "GPU Hot Spot"), "C"),
            ];
        }
    }
}
