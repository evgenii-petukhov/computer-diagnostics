using ComputerDiagnostics.Worker.Hardware;

namespace ComputerDiagnostics.Worker.Collectors
{
    internal static class SensorValues
    {
        /// <summary>The highest value among sensors of this kind and name, or null if there is none.</summary>
        public static float? Max(this IEnumerable<SensorValue> sensors, SensorKind kind, string name) =>
            sensors.Where(sensor => sensor.Kind == kind && sensor.Name == name).Max(sensor => sensor.Value);
    }
}
