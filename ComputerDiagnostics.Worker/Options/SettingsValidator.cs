namespace ComputerDiagnostics.Worker.Options
{
    /// <summary>Value rules, applied after binding so that they also cover overrides.</summary>
    public static class SettingsValidator
    {
        public static IReadOnlyList<string> Validate(AppSettings settings)
        {
            var errors = new List<string>();
            var (sampling, diagnostics) = settings;

            if (sampling.IntervalSeconds is < 1 or > 3600)
            {
                errors.Add($"'Sampling:IntervalSeconds' must be from 1 to 3600, but is {sampling.IntervalSeconds}.");
            }

            if (diagnostics.RetainedFileCount is < 1 or > 168)
            {
                errors.Add($"'Diagnostics:RetainedFileCount' must be from 1 to 168, but is {diagnostics.RetainedFileCount}.");
            }

            if (diagnostics.LogDirectory is not null && !Path.IsPathFullyQualified(diagnostics.LogDirectory))
            {
                errors.Add($"'Diagnostics:LogDirectory' must be null or a full path, but is '{diagnostics.LogDirectory}'.");
            }

            if (diagnostics.BsodLog is null)
            {
                errors.Add("'Diagnostics:BsodLog' must not be null.");
            }
            else if (diagnostics.BsodLog.Minutes is < 1 or > 60)
            {
                errors.Add($"'Diagnostics:BsodLog:Minutes' must be from 1 to 60, but is {diagnostics.BsodLog.Minutes}.");
            }

            var indicators = diagnostics.Indicators;

            if (indicators is null)
            {
                errors.Add("'Diagnostics:Indicators' must not be null.");
                return errors;
            }

            (string Name, object? Value)[] groups =
            [
                (nameof(indicators.Cpu), indicators.Cpu),
                (nameof(indicators.Memory), indicators.Memory),
                (nameof(indicators.Ssd), indicators.Ssd),
                (nameof(indicators.DedicatedGpu), indicators.DedicatedGpu),
            ];

            errors.AddRange(groups
                .Where(group => group.Value is null)
                .Select(group => $"'Diagnostics:Indicators:{group.Name}' must not be null."));

            return errors;
        }
    }
}
