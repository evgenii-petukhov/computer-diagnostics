namespace ComputerDiagnostics.Worker.Hardware
{
    public interface IDriveTemperatureReader
    {
        /// <summary>The temperature of a physical drive in Celsius, or null if it does not report one.</summary>
        float? Read(int driveNumber);
    }
}
