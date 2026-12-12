using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Collectors
{
    public sealed class MemoryCollector(IMemoryReader memory, IOptions<DiagnosticsOptions> options)
        : IDataCollector
    {
        private readonly MemoryIndicators _indicators = options.Value.Indicators.Memory;

        public string Component => "MEM";

        public bool IsEnabled => _indicators.Utilization;

        public IReadOnlyList<Reading> Collect() => IsEnabled ? [new("load", memory.ReadUsagePercent(), "%")] : [];
    }
}
