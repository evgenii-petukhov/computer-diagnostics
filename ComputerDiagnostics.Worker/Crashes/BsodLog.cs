using System.Globalization;
using System.Text;

namespace ComputerDiagnostics.Worker.Crashes
{
    /// <summary>The permanent file with one entry per crash.</summary>
    public sealed class BsodLog(string directory)
    {
        public const string FileName = "bsod.log";

        private readonly string _path = Path.Combine(directory, FileName);

        /// <summary>Adds the crashes that are not in the file yet and returns them.</summary>
        public IReadOnlyList<Crash> Add(
            IReadOnlyList<Crash> crashes,
            IReadOnlyDictionary<DateTimeOffset, IReadOnlyList<string>> lines,
            int minutes)
        {
            var content = File.Exists(_path) ? File.ReadAllText(_path) : string.Empty;
            var headers = content.Split('\n')
                .Select(line => line.TrimEnd('\r'))
                .Where(line => line.StartsWith("=== BSOD ", StringComparison.Ordinal))
                .ToList();
            var added = crashes
                .Where(crash => !headers.Exists(header => header.EndsWith(Identifier(crash), StringComparison.Ordinal)))
                .ToList();

            if (added.Count == 0)
            {
                return added;
            }

            var text = new StringBuilder(content);

            foreach (var crash in added)
            {
                Append(text, crash, lines.GetValueOrDefault(crash.Restart.Boot) ?? [], minutes);
            }

            Replace(text.ToString());

            return added;
        }

        private static void Append(StringBuilder text, Crash crash, IReadOnlyList<string> lines, int minutes)
        {
            if (text.Length > 0)
            {
                text.AppendLine();
            }

            text.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"=== BSOD {crash.StopCode} | recorded {crash.Recorded.ToLocalTime():yyyy-MM-dd HH:mm:ss zzz} | restarted {crash.Restart.Boot.ToLocalTime():yyyy-MM-dd HH:mm:ss zzz} {Identifier(crash)}"));
            text.AppendLine(lines.Count == 0
                ? "=== No log lines from before this crash ==="
                : $"=== Last {minutes} minutes logged before the crash ===");

            foreach (var line in lines)
            {
                text.AppendLine(line);
            }

            text.AppendLine("=== END ===");
        }

        // The end of a header. It depends neither on the time zone nor on which event gave the code.
        private static string Identifier(Crash crash) => string.Create(
            CultureInfo.InvariantCulture,
            $"| id {crash.Restart.Boot.UtcDateTime:yyyy-MM-dd'T'HH:mm:ss'Z'} ===");

        // Written beside the file and then moved over it, so that a crash cannot leave half an entry.
        private void Replace(string content)
        {
            Directory.CreateDirectory(directory);
            var temporary = _path + ".tmp";

            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write))
            {
                stream.Write(Encoding.UTF8.GetBytes(content));
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, _path, overwrite: true);
        }
    }
}
