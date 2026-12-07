namespace ComputerDiagnostics.Worker.Collectors
{
    public sealed class IntegratedGpuCollector : IDataCollector
    {
        public string Component => "iGPU";

        // No temperature sensor was found for the integrated GPU.
        public IReadOnlyList<Reading> Collect() => [new("temp", null, "C")];
    }
}
