using ComputerDiagnostics.Worker.Crashes;
using ComputerDiagnostics.Worker.Logging;
using ComputerDiagnostics.Worker.Options;
using ComputerDiagnostics.Worker.Startup;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace ComputerDiagnostics.Tests
{
    public class BsodLogTests
    {
        private static readonly DateTimeOffset FirstBoot = Local(8, 0);
        private static readonly DateTimeOffset SecondBoot = Local(10, 0);
        private static readonly DateTimeOffset ThirdBoot = Local(12, 0);

        private readonly List<string> _log = [];
        private TemporaryDirectory _directory = null!;
        private Mock<IEventLogReader> _events = null!;
        private Mock<ILogger<BsodRecorder>> _logger = null!;
        private BsodLogOptions _options = null!;

        [SetUp]
        public void SetUp()
        {
            _log.Clear();
            _directory = new TemporaryDirectory();
            _options = new BsodLogOptions();
            _events = new Mock<IEventLogReader>();
            _events.Setup(reader => reader.ReadNewestFirst(It.IsAny<string>(), It.IsAny<int>())).Returns([]);
            Boots(FirstBoot, SecondBoot);
            _logger = new Mock<ILogger<BsodRecorder>>();
            _logger
                .Setup(logger => logger.Log(
                    It.IsAny<LogLevel>(),
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()))
                .Callback(new InvocationAction(call => _log.Add($"{call.Arguments[2]}")));
        }

        [TearDown]
        public void TearDown() => _directory.Dispose();

        [Test]
        public void Restarts_PairsEachBootWithTheOneBefore()
        {
            Finder().Restarts().Should().Equal(new Restart(null, FirstBoot), new Restart(FirstBoot, SecondBoot));
        }

        [Test]
        public void Restarts_ReadsTheBootEventsOfThisMachine()
        {
            var restarts = new CrashFinder(new WindowsEventLogReader()).Restarts();

            restarts.Should().NotBeEmpty();
            restarts[^1].Boot.Should().BeBefore(DateTimeOffset.Now);
        }

        [Test]
        public void Find_ReportsBothSourcesAsOneCrash_PreferringKernelPower()
        {
            KernelPower(Entry(SecondBoot.AddSeconds(5), "BugcheckCode", "209"));
            ErrorReports(Entry(SecondBoot.AddSeconds(40), "param1", "0x000000d1 (0x8)"));

            Finder().Find().Should().Equal(
                new Crash(new Restart(FirstBoot, SecondBoot), "0x000000D1", SecondBoot.AddSeconds(5)));
        }

        [Test]
        public void Find_WhenKernelPowerHasNoCode_UsesTheErrorReport()
        {
            KernelPower(Entry(SecondBoot.AddSeconds(5), "BugcheckCode", "0"));
            ErrorReports(Entry(SecondBoot.AddSeconds(40), "param1", "0x00000116"));

            Finder().Find().Should().ContainSingle().Which.StopCode.Should().Be("0x00000116");
        }

        [Test]
        public void Find_IgnoresRestartsWithoutStopCode()
        {
            KernelPower(Entry(SecondBoot.AddSeconds(5), "BugcheckCode", "0"));

            Finder().Find().Should().BeEmpty();
        }

        [Test]
        public async Task Run_AddsTheStopCodeAndTheLastMinutesOfTheCrashedSession()
        {
            Hourly("diagnostics-2026120108.log", Line(FirstBoot.AddMinutes(1), "before the window"));
            Hourly(
                "diagnostics-2026120109.log",
                Line(Local(9, 58), "oldest kept"),
                Line(Local(9, 59), "failed"),
                "System.IO.IOException: part of the same entry",
                Line(Local(10, 0).AddSeconds(-1), "last before the crash"),
                "\0\0\0");
            Hourly("diagnostics-2026120110.log", Line(SecondBoot.AddMinutes(1), "after the restart"));
            Crashed(SecondBoot);

            await Run();

            ReadBsodLog().Should().Equal(
                $"=== BSOD 0x000000D1 | recorded {Text(SecondBoot.AddSeconds(5))} | restarted {Text(SecondBoot)} | id {SecondBoot.UtcDateTime:yyyy-MM-ddTHH:mm:ssZ} ===",
                "=== Last 2 minutes logged before the crash ===",
                Line(Local(9, 58), "oldest kept"),
                Line(Local(9, 59), "failed"),
                "System.IO.IOException: part of the same entry",
                Line(Local(10, 0).AddSeconds(-1), "last before the crash"),
                "=== END ===");
            _log.Should().Equal("BSOD log: added stop code 0x000000D1, 4 lines");
        }

        [Test]
        public async Task Run_ReadsAcrossHourlyFiles()
        {
            Hourly("diagnostics-2026120108.log", Line(Local(8, 59).AddSeconds(30), "older file"));
            Hourly("diagnostics-2026120109.log", Line(Local(9, 0).AddSeconds(15), "newer file"));
            Crashed(SecondBoot);

            await Run();

            ReadBsodLog().Should().ContainInOrder(
                Line(Local(8, 59).AddSeconds(30), "older file"), Line(Local(9, 0).AddSeconds(15), "newer file"));
        }

        [Test]
        public async Task Run_WhenTheCrashedSessionLoggedNothing_TakesNoLinesOfAnEarlierOne()
        {
            Boots(FirstBoot, SecondBoot, ThirdBoot);
            Hourly("diagnostics-2026120109.log", Line(Local(9, 0), "first session"));
            Crashed(ThirdBoot);

            await Run();

            ReadBsodLog().Should().Contain("=== No log lines from before this crash ===")
                .And.NotContain(line => line.Contains("first session"));
        }

        [Test]
        public async Task Run_AfterSeveralStarts_KeepsOneEntryPerCrash()
        {
            Hourly("diagnostics-2026120109.log", Line(Local(9, 0), "reading"));
            Crashed(SecondBoot);
            await Run();
            var first = ReadBsodLog();

            await Run();
            await Run();

            ReadBsodLog().Should().Equal(first);
            _log.Should().ContainSingle();
        }

        [Test]
        public async Task Run_AfterAnotherCrash_AppendsIt()
        {
            Crashed(SecondBoot);
            await Run();
            Boots(FirstBoot, SecondBoot, ThirdBoot);
            KernelPower(
                Entry(ThirdBoot.AddSeconds(5), "BugcheckCode", "278"),
                Entry(SecondBoot.AddSeconds(5), "BugcheckCode", "209"));

            await Run();

            ReadBsodLog().Where(line => line.StartsWith("=== BSOD ")).Select(line => line.Split(' ')[2])
                .Should().Equal("0x000000D1", "0x00000116");
        }

        [Test]
        public async Task Run_ChecksAgainForAStopCodeThatWindowsRecordsLate()
        {
            _events
                .SetupSequence(reader => reader.ReadNewestFirst(PreviousBsodLookup.ErrorReportingProvider, 1001))
                .Returns([])
                .Returns([Entry(SecondBoot.AddMinutes(1), "param1", "0x000000d1")]);

            await Run();

            ReadBsodLog().Should().Contain(line => line.StartsWith("=== BSOD 0x000000D1 "));
        }

        [Test]
        public async Task Run_WithoutCrashes_CreatesNoFile()
        {
            await Run();

            File.Exists(_directory.File(BsodLog.FileName)).Should().BeFalse();
        }

        [Test]
        public async Task Run_WhenSwitchedOff_ReadsNothing()
        {
            _options.Enabled = false;
            Crashed(SecondBoot);

            await Run();

            _events.Invocations.Should().BeEmpty();
            File.Exists(_directory.File(BsodLog.FileName)).Should().BeFalse();
        }

        [Test]
        public async Task Run_WhenAnHourlyFileCannotBeRead_WritesNoEntry()
        {
            Hourly("diagnostics-2026120109.log", Line(Local(9, 0), "reading"));
            Crashed(SecondBoot);
            using var locked = new FileStream(
                _directory.File("diagnostics-2026120109.log"), FileMode.Open, FileAccess.Read, FileShare.None);

            await Run();

            File.Exists(_directory.File(BsodLog.FileName)).Should().BeFalse();
            _log.Should().Equal("BSOD log: the hourly logs could not be read");
        }

        [Test]
        public async Task Run_WhenTheEventLogCannotBeRead_LogsIt()
        {
            _events.Setup(reader => reader.ReadNewestFirst(It.IsAny<string>(), It.IsAny<int>()))
                .Throws(new UnauthorizedAccessException());

            await Run();

            _log.Should().Equal("BSOD log: could not be updated");
        }

        [Test]
        public async Task Run_KeepsTheLinesOfAFileThatTheLoggerDeletes()
        {
            Hourly("diagnostics-2026120109.log", Line(Local(9, 0), "reading"));
            Crashed(SecondBoot);
            var captured = Capture();

            using (var logger = LogSetup.CreateLogger(_directory.Path, retainedFileCount: 1))
            {
                logger.Information("started");
            }

            File.Exists(_directory.File("diagnostics-2026120109.log")).Should().BeFalse();
            await Run(captured);

            ReadBsodLog().Should().Contain(Line(Local(9, 0), "reading"));
        }

        private CrashFinder Finder() => new(_events.Object);

        private CapturedLines Capture() => CapturedLines.Take(Finder(), _directory.Path, _options);

        /// <summary>One start of the service, with a second check that follows at once.</summary>
        private async Task Run(CapturedLines? captured = null)
        {
            using var recorder = new BsodRecorder(
                Finder(),
                captured ?? Capture(),
                new BsodLog(_directory.Path),
                Options.Create(new DiagnosticsOptions { BsodLog = _options }),
                _logger.Object,
                TimeSpan.Zero);

            await recorder.StartAsync(CancellationToken.None);
            await recorder.ExecuteTask!;
        }

        private void Crashed(DateTimeOffset boot) => KernelPower(Entry(boot.AddSeconds(5), "BugcheckCode", "209"));

        private void Boots(params DateTimeOffset[] boots) => _events
            .Setup(reader => reader.ReadNewestFirst("Microsoft-Windows-Kernel-General", 12))
            .Returns([.. boots.Reverse().Select(boot => Entry(boot, "StartTime", boot.UtcDateTime.ToString("o")))]);

        private void KernelPower(params EventEntry[] entries) => _events
            .Setup(reader => reader.ReadNewestFirst("Microsoft-Windows-Kernel-Power", 41))
            .Returns(entries);

        private void ErrorReports(params EventEntry[] entries) => _events
            .Setup(reader => reader.ReadNewestFirst("Microsoft-Windows-WER-SystemErrorReporting", 1001))
            .Returns(entries);

        private void Hourly(string name, params string[] lines) => File.WriteAllLines(_directory.File(name), lines);

        private string[] ReadBsodLog() => File.ReadAllLines(_directory.File(BsodLog.FileName));

        private static EventEntry Entry(DateTimeOffset time, string name, string value) =>
            new(time, new Dictionary<string, string> { [name] = value });

        private static string Line(DateTimeOffset time, string message) => $"{Text(time, ".fff")} [INF] {message}";

        private static string Text(DateTimeOffset time, string fraction = "") =>
            time.ToString($"yyyy-MM-dd HH:mm:ss{fraction} zzz", System.Globalization.CultureInfo.InvariantCulture);

        private static DateTimeOffset Local(int hour, int minute) =>
            new(new DateTime(2026, 12, 1, hour, minute, 0, DateTimeKind.Local));
    }
}
