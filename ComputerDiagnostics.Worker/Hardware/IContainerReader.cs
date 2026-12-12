namespace ComputerDiagnostics.Worker.Hardware
{
    public sealed record ContainerInfo(string Name, string Image);

    public interface IContainerReader
    {
        /// <summary>The running containers, or null if Docker cannot be asked.</summary>
        IReadOnlyList<ContainerInfo>? ReadRunning();
    }
}
