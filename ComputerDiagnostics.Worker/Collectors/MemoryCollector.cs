using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Collectors
{
    public sealed class MemoryCollector(IOptions<DiagnosticsOptions> options) : IDataCollector
    {
        public string Component => "MEM";

        public bool IsEnabled => options.Value.Indicators.Memory.Temperature;

        // Module temperature needs a sensor driver, which is not used.
        public IReadOnlyList<Reading> Collect() => IsEnabled ? [new("temp", null, "C")] : [];
    }
}
