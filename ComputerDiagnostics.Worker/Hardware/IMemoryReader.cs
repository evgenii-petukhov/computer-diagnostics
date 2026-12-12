namespace ComputerDiagnostics.Worker.Hardware
{
    public interface IMemoryReader
    {
        /// <summary>The share of physical memory in use, in percent, or null if it cannot be read.</summary>
        float? ReadUsagePercent();
    }
}
