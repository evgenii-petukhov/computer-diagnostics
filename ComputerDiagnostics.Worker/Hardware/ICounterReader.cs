namespace ComputerDiagnostics.Worker.Hardware
{
    public interface ICounterReader
    {
        IReadOnlyList<string> GetInstances(string category);

        /// <summary>
        /// Returns null if the counter is unavailable. A counter that averages over time also
        /// returns null on its first read, and afterwards covers the time since the previous one.
        /// </summary>
        float? Read(string category, string counter, string instance);
    }
}
