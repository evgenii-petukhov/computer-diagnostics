using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using Microsoft.Extensions.Options;

namespace ComputerDiagnostics.Worker.Collectors
{
    public sealed class ProcessCollector(IProcessReader processes, IOptions<DiagnosticsOptions> options)
        : IDataCollector
    {
        public string Component => "PROC";

        public bool IsEnabled => options.Value.Indicators.Processes;

        public IReadOnlyList<Reading> Collect()
        {
            if (!IsEnabled)
            {
                return [];
            }

            var names = processes.ReadFileNames();

            return
            [
                new("count", names?.Count, ""),
                new("names", null, "", names is null ? null : Join(names)),
            ];
        }

        /// <summary>
        /// Each name once, with the number of processes that share it, sorted so that two samples of
        /// the same processes give the same text. Neither '|' nor '*' can occur in a file name.
        /// </summary>
        private static string Join(IEnumerable<string> names) => string.Join(
            '|',
            names
                .GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
                .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
                .Select(group =>
                {
                    var name = group.Min(StringComparer.Ordinal);
                    var count = group.Count();

                    return count == 1 ? name : $"{name}*{count}";
                }));
    }
}
