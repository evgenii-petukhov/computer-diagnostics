namespace ComputerDiagnostics.Worker.Hardware
{
    public interface ISampleBoundary
    {
        /// <summary>Makes the next read of every kind refresh the hardware again.</summary>
        void BeginSample();
    }

    /// <summary>
    /// Refreshes each kind of hardware once per sample. Load is measured since the previous
    /// refresh, so a second refresh within a sample would report the load of a few milliseconds.
    /// </summary>
    public sealed class PerSampleHardwareReader(IHardwareReader hardware) : IHardwareReader, ISampleBoundary
    {
        private readonly Dictionary<HardwareKind, IReadOnlyList<SensorValue>> _sensors = [];

        public IReadOnlyList<SensorValue> Read(HardwareKind kind)
        {
            // A failed read is not kept, so the next caller tries again.
            if (!_sensors.TryGetValue(kind, out var sensors))
            {
                sensors = hardware.Read(kind);
                _sensors.Add(kind, sensors);
            }

            return sensors;
        }

        public void BeginSample() => _sensors.Clear();
    }
}
