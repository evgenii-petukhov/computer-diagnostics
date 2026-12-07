using System.ComponentModel;
using System.Diagnostics;

namespace ComputerDiagnostics.Worker.Hardware
{
    /// <summary>The only code that touches performance counters.</summary>
    public sealed class PerformanceCounterReader : ICounterReader, IDisposable
    {
        private readonly Dictionary<(string, string, string), PerformanceCounter> _counters = [];

        public IReadOnlyList<string> GetInstances(string category)
        {
            try
            {
                return new PerformanceCounterCategory(category).GetInstanceNames();
            }
            catch (Exception exception) when (IsUnavailable(exception))
            {
                return [];
            }
        }

        public float? Read(string category, string counter, string instance)
        {
            var key = (category, counter, instance);

            try
            {
                if (_counters.TryGetValue(key, out var existing))
                {
                    return existing.NextValue();
                }

                var created = new PerformanceCounter(category, counter, instance, readOnly: true);
                var isInstantaneous = created.CounterType is PerformanceCounterType.NumberOfItems32
                    or PerformanceCounterType.NumberOfItems64;
                var first = created.NextValue();
                _counters.Add(key, created);

                // The first value of an averaging counter is always 0, which is not a reading.
                return isInstantaneous ? first : null;
            }
            catch (Exception exception) when (IsUnavailable(exception))
            {
                return null;
            }
        }

        public void Dispose()
        {
            foreach (var counter in _counters.Values)
            {
                counter.Dispose();
            }

            _counters.Clear();
        }

        private static bool IsUnavailable(Exception exception) =>
            exception is InvalidOperationException or Win32Exception or UnauthorizedAccessException;
    }
}
