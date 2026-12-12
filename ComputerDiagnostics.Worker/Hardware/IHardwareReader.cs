namespace ComputerDiagnostics.Worker.Hardware
{
    public enum HardwareKind
    {
        Cpu,
        Storage,
        DedicatedGpu,
        Memory,
    }

    public enum SensorKind
    {
        Load,
        Temperature,
        Voltage,
        Clock,
    }

    public sealed record SensorValue(string Name, SensorKind Kind, float? Value);

    public interface IHardwareReader
    {
        /// <summary>Refreshes the devices of one kind and returns their sensors.</summary>
        IReadOnlyList<SensorValue> Read(HardwareKind kind);
    }
}
