using ComputerDiagnostics.Worker.Hardware;

namespace ComputerDiagnostics.Worker.Collectors
{
    internal static class SensorValues
    {
        /// <summary>The highest value among sensors of this kind and name, or null if there is none.</summary>
        public static float? Max(this IEnumerable<SensorValue> sensors, SensorKind kind, string name) =>
            sensors.Max(kind, sensorName => sensorName == name);

        /// <summary>The highest value among sensors of this kind whose name matches, or null if there is none.</summary>
        public static float? Max(this IEnumerable<SensorValue> sensors, SensorKind kind, Func<string, bool> matches) =>
            sensors.Where(sensor => sensor.Kind == kind && matches(sensor.Name)).Max(sensor => sensor.Value);
    }
}
