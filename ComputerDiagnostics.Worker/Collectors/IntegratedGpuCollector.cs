using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Collectors
{
    public sealed class IntegratedGpuCollector(IOptions<DiagnosticsOptions> options) : IDataCollector
    {
        public string Component => "iGPU";

        public bool IsEnabled => options.Value.Indicators.IntegratedGpu.Temperature;

        // No temperature sensor was found for the integrated GPU.
        public IReadOnlyList<Reading> Collect() => IsEnabled ? [new("temp", null, "C")] : [];
    }
}
