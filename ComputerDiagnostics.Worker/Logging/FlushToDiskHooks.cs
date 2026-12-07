using System.Text;
using Serilog.Sinks.File;

namespace ComputerDiagnostics.Worker.Logging
{
    public sealed class FlushToDiskHooks : FileLifecycleHooks
    {
        public override Stream OnFileOpened(string path, Stream underlyingStream, Encoding encoding) =>
            underlyingStream is FileStream fileStream
                ? new FlushToDiskStream(fileStream)
                : throw new InvalidOperationException($"Expected a file stream for '{path}'.");
    }
}
