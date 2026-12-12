namespace ComputerDiagnostics.Worker.Options
{
    public sealed class DiagnosticsOptions
    {
        public const string SectionName = "Diagnostics";

        public int RetainedFileCount { get; set; } = 2;

        /// <summary>Null means %ProgramData%\ComputerDiagnostics\logs.</summary>
        public string? LogDirectory { get; set; }

        public IndicatorOptions Indicators { get; set; } = new();

        public BsodLogOptions BsodLog { get; set; } = new();
    }
}
