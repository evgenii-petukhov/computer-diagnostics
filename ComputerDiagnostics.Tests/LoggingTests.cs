using System.Text.RegularExpressions;
using ComputerDiagnostics.Worker.Logging;
using FluentAssertions;

namespace ComputerDiagnostics.Tests
{
    public class LoggingTests
    {
        private TemporaryDirectory _directory = null!;

        [SetUp]
        public void SetUp() => _directory = new TemporaryDirectory();

        [TearDown]
        public void TearDown() => _directory.Dispose();

        [Test]
        public void Logger_WritesTheLineWhileStillOpen()
        {
            using var logger = LogSetup.CreateLogger(_directory.Path, retainedFileCount: 2);

            logger.Information("CPU  load={Load}%", 12.4);

            var file = LogFiles().Should().ContainSingle().Subject;
            Path.GetFileName(file).Should().MatchRegex(@"^diagnostics-\d{10}\.log$");
            ReadShared(file).Should().MatchRegex(
                @"^\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\.\d{3} [+-]\d\d:\d\d \[INF\] CPU  load=12\.4%\r?\n$");
        }

        [Test]
        public void Logger_KeepsOnlyTheNewestFiles()
        {
            var older = SeedHourlyFiles();

            using (var logger = LogSetup.CreateLogger(_directory.Path, retainedFileCount: 2))
            {
                logger.Information("new hour");
            }

            LogFiles().Should().HaveCount(2).And.Contain(older[^1]);
        }

        [Test]
        public void StartupFailureLog_RecordsEveryErrorAndDeletesNothing()
        {
            var older = SeedHourlyFiles();

            StartupFailureLog.Write(_directory.Path, ["first problem", "second problem"]);

            var files = LogFiles();
            files.Should().HaveCount(older.Count + 1).And.Contain(older);
            ReadShared(files[^1]).Should()
                .Contain("[FTL] Service not started, invalid settings: first problem")
                .And.Contain("second problem");
        }

        [Test]
        public void FlushToDiskStream_FlushesToTheDisk()
        {
            using var file = new RecordingFileStream(_directory.File("flush.log"));
            using var stream = new FlushToDiskStream(file);

            stream.Flush();

            file.FlushedToDisk.Should().BeTrue();
        }

        private List<string> SeedHourlyFiles()
        {
            List<string> files = [.. new[] { "00", "01", "02" }.Select(hour => _directory.File($"diagnostics-20200101{hour}.log"))];
            files.ForEach(file => File.WriteAllText(file, "old"));

            return files;
        }

        private List<string> LogFiles() => [.. Directory.GetFiles(_directory.Path, "*.log").Order()];

        private static string ReadShared(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);

            return reader.ReadToEnd();
        }

        private sealed class RecordingFileStream(string path) : FileStream(path, FileMode.Create)
        {
            public bool FlushedToDisk { get; private set; }

            public override void Flush(bool flushToDisk)
            {
                FlushedToDisk |= flushToDisk;
                base.Flush(flushToDisk);
            }
        }
    }
}
