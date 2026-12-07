namespace ComputerDiagnostics.Worker.Collectors
{
    /// <summary>A null value means the reading is not available.</summary>
    public sealed record Reading(string Name, float? Value, string Unit);

    public interface IDataCollector
    {
        string Component { get; }

        IReadOnlyList<Reading> Collect();
    }
}
