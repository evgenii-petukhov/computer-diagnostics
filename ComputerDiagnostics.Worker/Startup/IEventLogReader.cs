namespace ComputerDiagnostics.Worker.Startup
{
    public sealed record EventEntry(DateTimeOffset Time, IReadOnlyDictionary<string, string> Data);

    public interface IEventLogReader
    {
        /// <summary>Events of the System log, newest first.</summary>
        IEnumerable<EventEntry> ReadNewestFirst(string provider, int eventId);
    }
}
