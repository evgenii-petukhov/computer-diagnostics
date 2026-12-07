namespace ComputerDiagnostics.Worker.Collectors
{
    public sealed class MemoryCollector : IDataCollector
    {
        public string Component => "MEM";

        // Module temperature needs a sensor driver, which is not used.
        public IReadOnlyList<Reading> Collect() => [new("temp", null, "C")];
    }
}
