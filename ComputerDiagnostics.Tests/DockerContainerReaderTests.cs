using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using ComputerDiagnostics.Worker.Hardware;
using FluentAssertions;

namespace ComputerDiagnostics.Tests
{
    public class DockerContainerReaderTests
    {
        private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);

        private string _pipeName = null!;

        [SetUp]
        public void SetUp() => _pipeName = $"diagnostics-test-{Guid.NewGuid():N}";

        [Test]
        public async Task ReadsTheNamesAndImages()
        {
            const string body = """
                [
                  {"Names":["/api/db","/web"],"Image":"nginx:latest","State":"running"},
                  {"Names":["/db"],"Image":"postgres:17","State":"running"}
                ]
                """;
            using var server = Server();
            var served = Answer(server, "200 OK", body);

            var containers = Reader(Limit).ReadRunning();

            containers.Should().Equal(new ContainerInfo("web", "nginx:latest"), new ContainerInfo("db", "postgres:17"));
            (await served).Should().StartWith("GET /containers/json HTTP/1.1");
        }

        [Test]
        public async Task DoesNotLetTheServerActAsTheCaller()
        {
            using var server = Server();
            var served = Answer(server, "200 OK", "[]");

            Reader(Limit).ReadRunning().Should().BeEmpty();
            await served;

            // The server, acting as the client, cannot even open a file the client can.
            var file = Environment.ProcessPath!;
            var opened = true;
            server.RunAsClient(() => opened = File.Exists(file));

            File.Exists(file).Should().BeTrue();
            opened.Should().BeFalse();
        }

        [TestCase("500 Internal Server Error", "{}")]
        [TestCase("200 OK", "not json")]
        [TestCase("200 OK", "{}")]
        public async Task GivesNothingForAnUnusableAnswer(string status, string body)
        {
            using var server = Server();
            var served = Answer(server, status, body);

            Reader(Limit).ReadRunning().Should().BeNull();
            await served;
        }

        [Test]
        public void GivesNothingWhenDockerIsNotRunning()
        {
            var watch = Stopwatch.StartNew();

            Reader(Limit).ReadRunning().Should().BeNull();

            watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(2));
        }

        [Test]
        public void GivesUpWhenDockerDoesNotAnswer()
        {
            using var server = Server();
            _ = server.WaitForConnectionAsync();
            var watch = Stopwatch.StartNew();

            Reader(TimeSpan.FromMilliseconds(500)).ReadRunning().Should().BeNull();

            watch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(3));
        }

        private DockerContainerReader Reader(TimeSpan timeout) => new(_pipeName, timeout);

        private NamedPipeServerStream Server() =>
            new(_pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);

        /// <summary>Answers one request and returns it.</summary>
        private static async Task<string> Answer(NamedPipeServerStream server, string status, string body)
        {
            await server.WaitForConnectionAsync();

            var request = new StringBuilder();
            var buffer = new byte[1024];

            while (!request.ToString().Contains("\r\n\r\n"))
            {
                var read = await server.ReadAsync(buffer);
                request.Append(Encoding.ASCII.GetString(buffer, 0, read));
            }

            var content = Encoding.UTF8.GetBytes(body);
            var head = $"HTTP/1.1 {status}\r\nContent-Type: application/json\r\n"
                + $"Content-Length: {content.Length}\r\nConnection: close\r\n\r\n";
            await server.WriteAsync(Encoding.ASCII.GetBytes(head));
            await server.WriteAsync(content);
            await server.FlushAsync();

            return request.ToString();
        }
    }
}
