namespace ComputerDiagnostics.Worker.Options
{
    public sealed class SamplingOptions
    {
        public const string SectionName = "Sampling";

        public int IntervalSeconds { get; set; } = 15;
    }
}
