namespace ComputerDiagnostics.Worker.Options
{
    /// <summary>All sections a settings file may contain.</summary>
    public sealed record AppSettings(SamplingOptions Sampling, DiagnosticsOptions Diagnostics);
}
