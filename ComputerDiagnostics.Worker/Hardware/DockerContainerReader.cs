using System.IO.Pipes;
using System.Net.Http;
using System.Security.Principal;
using System.Text.Json;

namespace ComputerDiagnostics.Worker.Hardware
{
    /// <summary>
    /// Asks the Docker engine over its named pipe. This starts no process and does not start Docker.
    /// </summary>
    public sealed class DockerContainerReader(string pipeName, TimeSpan timeout) : IContainerReader
    {
        /// <summary>Enough for the engine to be found when it is running; spent in full when it is not.</summary>
        private const int ConnectMilliseconds = 100;

        private const int MaxResponseBytes = 4 * 1024 * 1024;

        public DockerContainerReader()
            : this("docker_engine", TimeSpan.FromSeconds(5))
        {
        }

        public IReadOnlyList<ContainerInfo>? ReadRunning()
        {
            try
            {
                return ReadAsync().GetAwaiter().GetResult();
            }
            catch (Exception exception) when (exception is HttpRequestException or IOException
                or TimeoutException or OperationCanceledException or UnauthorizedAccessException
                or JsonException or KeyNotFoundException or InvalidOperationException)
            {
                return null;
            }
        }

        private async Task<IReadOnlyList<ContainerInfo>> ReadAsync()
        {
            // A new connection each time, so that a restarted engine is not asked over a dead one.
            using var handler = new SocketsHttpHandler
            {
                UseProxy = false,
                ConnectCallback = async (_, cancellationToken) => await ConnectAsync(cancellationToken),
            };
            using var client = new HttpClient(handler)
            {
                Timeout = timeout,
                MaxResponseContentBufferSize = MaxResponseBytes,
            };

            // Returns the running containers only.
            using var response = await client.GetAsync("http://localhost/containers/json");
            response.EnsureSuccessStatusCode();

            using var document = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync());

            return document.RootElement.EnumerateArray()
                .Select(container => new ContainerInfo(
                    Name(container), container.GetProperty("Image").GetString()!))
                .ToList();
        }

        private async Task<Stream> ConnectAsync(CancellationToken cancellationToken)
        {
            // Any program can create this pipe while Docker is stopped. Identification level stops
            // its server from acting as the service's account.
            var pipe = new NamedPipeClientStream(
                ".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous,
                TokenImpersonationLevel.Identification);

            try
            {
                await pipe.ConnectAsync(ConnectMilliseconds, cancellationToken);
                return pipe;
            }
            catch
            {
                await pipe.DisposeAsync();
                throw;
            }
        }

        /// <summary>Docker writes a name as "/web"; a linked container also has "/other/web" forms.</summary>
        private static string Name(JsonElement container) => container.GetProperty("Names")
            .EnumerateArray()
            .Select(name => name.GetString()!.TrimStart('/'))
            .OrderBy(name => name.Count(character => character == '/'))
            .First();
    }
}
