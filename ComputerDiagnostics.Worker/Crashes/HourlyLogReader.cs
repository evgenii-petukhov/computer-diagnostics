using System.Globalization;

namespace ComputerDiagnostics.Worker.Crashes
{
    public static class HourlyLogReader
    {
        private const string TimestampFormat = "yyyy-MM-dd HH:mm:ss.fff zzz";
        private const int TimestampLength = 30;

        /// <summary>
        /// For each restart, the lines of the session before it that are at most
        /// <paramref name="window"/> older than the newest of them. Restarts without lines are left out.
        /// </summary>
        public static IReadOnlyDictionary<DateTimeOffset, IReadOnlyList<string>> Read(
            string directory, IReadOnlyList<Restart> restarts, TimeSpan window)
        {
            var tails = new Dictionary<DateTimeOffset, Queue<(DateTimeOffset Time, string Line)>>();

            if (Directory.Exists(directory))
            {
                foreach (var file in Directory.GetFiles(directory, "diagnostics-*.log").Order(StringComparer.OrdinalIgnoreCase))
                {
                    ReadFile(file, restarts, window, tails);
                }
            }

            return tails.ToDictionary(
                tail => tail.Key,
                tail => (IReadOnlyList<string>)[.. tail.Value.Select(entry => entry.Line)]);
        }

        private static void ReadFile(
            string path,
            IReadOnlyList<Restart> restarts,
            TimeSpan window,
            Dictionary<DateTimeOffset, Queue<(DateTimeOffset Time, string Line)>> tails)
        {
            using var stream = new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            DateTimeOffset? time = null;

            while (reader.ReadLine() is { } raw)
            {
                // A crash can leave zero bytes at the end of a file.
                var line = raw.Trim('\0');

                if (line.Length == 0)
                {
                    continue;
                }

                // A line without a timestamp, such as part of a stack trace, belongs to the one before.
                time = ReadTimestamp(line) ?? time;

                if (time is not { } stamp
                    || restarts.FirstOrDefault(restart => stamp >= restart.PreviousBoot && stamp < restart.Boot) is not { } session)
                {
                    continue;
                }

                if (!tails.TryGetValue(session.Boot, out var tail))
                {
                    tails[session.Boot] = tail = new();
                }

                tail.Enqueue((stamp, line));

                while (stamp - tail.Peek().Time > window)
                {
                    tail.Dequeue();
                }
            }
        }

        private static DateTimeOffset? ReadTimestamp(string line) =>
            line.Length >= TimestampLength
            && DateTimeOffset.TryParseExact(
                line.AsSpan(0, TimestampLength), TimestampFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
                ? time
                : null;
    }
}
