using System.Diagnostics.Eventing.Reader;
using System.Xml.Linq;

namespace ComputerDiagnostics.Worker.Startup
{
    /// <summary>The only code that touches the Windows event log.</summary>
    public sealed class WindowsEventLogReader : IEventLogReader
    {
        public IEnumerable<EventEntry> ReadNewestFirst(string provider, int eventId)
        {
            var query = new EventLogQuery(
                "System", PathType.LogName, $"*[System[Provider[@Name='{provider}'] and (EventID={eventId})]]")
            {
                ReverseDirection = true,
            };

            using var reader = new EventLogReader(query);

            while (reader.ReadEvent() is { } record)
            {
                using (record)
                {
                    yield return new EventEntry(new DateTimeOffset(record.TimeCreated!.Value), ReadData(record));
                }
            }
        }

        private static Dictionary<string, string> ReadData(EventRecord record) =>
            XElement.Parse(record.ToXml())
                .Descendants()
                .Where(element => element.Name.LocalName == "Data")
                .Select((element, index) => (
                    Name: element.Attribute("Name")?.Value ?? $"param{index + 1}",
                    element.Value))
                .DistinctBy(data => data.Name)
                .ToDictionary(data => data.Name, data => data.Value);
    }
}
