namespace ComputerDiagnostics.Worker.Collectors
{
    /// <summary>A reading with neither a value nor a text is not available.</summary>
    public sealed record Reading(string Name, float? Value, string Unit, string? Text = null);

    public interface IDataCollector
    {
        string Component { get; }

        /// <summary>False when all indicators of the component are switched off.</summary>
        bool IsEnabled { get; }

        /// <summary>Reads the switched-on indicators only.</summary>
        IReadOnlyList<Reading> Collect();
    }
}
