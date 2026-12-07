namespace ComputerDiagnostics.Worker.Options
{
    public sealed class SettingsException(IReadOnlyList<string> errors)
        : Exception(string.Join(Environment.NewLine, errors))
    {
        public IReadOnlyList<string> Errors { get; } = errors;
    }
}
