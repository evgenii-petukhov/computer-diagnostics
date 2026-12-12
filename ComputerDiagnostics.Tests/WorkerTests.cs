using ComputerDiagnostics.Worker.Collectors;
using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using WorkerService = ComputerDiagnostics.Worker.Worker;

namespace ComputerDiagnostics.Tests
{
    public class WorkerTests
    {
        private readonly List<string> _events = [];
        private Mock<ILogger<WorkerService>> _logger = null!;

        [SetUp]
        public void SetUp()
        {
            _events.Clear();
            _logger = new Mock<ILogger<WorkerService>>();
            _logger
                .Setup(logger => logger.Log(
                    It.IsAny<LogLevel>(),
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()))
                .Callback(new InvocationAction(call =>
                    _events.Add($"{call.Arguments[0]}: {call.Arguments[2]}")));
        }

        [Test]
        public void Sample_LogsEachComponentBeforeReadingTheNext()
        {
            Sample(Collector("CPU"), Collector("MEM"));

            _events.Should().Equal(
                "read CPU", "Information: CPU  temp=n/a",
                "read MEM", "Information: MEM  temp=n/a");
        }

        [Test]
        public void Sample_WhenOneCollectorFails_ContinuesWithTheOthers()
        {
            var failing = new Mock<IDataCollector>();
            failing.SetupGet(collector => collector.Component).Returns("SSD");
            failing.SetupGet(collector => collector.IsEnabled).Returns(true);
            failing.Setup(collector => collector.Collect()).Throws(new IOException("drive gone"));

            Sample(failing.Object, Collector("dGPU"));

            _events.Should().Equal(
                "Error: SSD could not be read",
                "read dGPU", "Information: dGPU temp=n/a");
        }

        [Test]
        public void Sample_PutsEachNewLineAfterTheExistingOneOfItsComponent()
        {
            var hardware = new Mock<IHardwareReader>();
            hardware.Setup(reader => reader.Read(It.IsAny<HardwareKind>())).Returns([]);
            var counters = new Mock<ICounterReader>();
            counters.Setup(reader => reader.GetInstances(It.IsAny<string>())).Returns([]);
            var options = Options.Create(new DiagnosticsOptions());

            // The registration order of Program.cs.
            Sample(
                new CpuCollector(hardware.Object, counters.Object, options),
                new CpuCoreCollector(hardware.Object, options),
                new MemoryCollector(options),
                new MemoryUsageCollector(hardware.Object, options),
                new StorageCollector(hardware.Object, counters.Object, options),
                new DriveTemperatureCollector(Mock.Of<IDriveTemperatureReader>(), counters.Object, options),
                new DedicatedGpuCollector(hardware.Object, options));

            _events.Should().Equal(
                "Information: CPU  tempZone=n/a load=n/a freqAvg=n/a voltage=n/a",
                "Information: CPU+ maxTemp=n/a maxVoltage=n/a maxFreq=n/a maxLoad=n/a",
                "Information: MEM  temp=n/a",
                "Information: MEM+ load=n/a temp=n/a",
                "Information: SSD  activity=n/a responseTime=n/a temp=n/a",
                "Information: SSD+ temp=n/a",
                "Information: dGPU temp=n/a hotSpot=n/a");
        }

        [Test]
        public void Sample_ReadsTheProcessorOnceForBothCpuLines()
        {
            var hardware = new Mock<IHardwareReader>();
            hardware.Setup(reader => reader.Read(It.IsAny<HardwareKind>())).Returns([]);
            var reader = new PerSampleHardwareReader(hardware.Object);
            var counters = new Mock<ICounterReader>();
            counters.Setup(mock => mock.GetInstances(It.IsAny<string>())).Returns([]);
            var options = Options.Create(new DiagnosticsOptions());
            var worker = new WorkerService(
                [new CpuCollector(reader, counters.Object, options), new CpuCoreCollector(reader, options)],
                Options.Create(new SamplingOptions()), reader, _logger.Object);
            hardware.Invocations.Clear();

            worker.Sample();
            worker.Sample();

            hardware.Verify(mock => mock.Read(HardwareKind.Cpu), Times.Exactly(2));
        }

        private void Sample(params IDataCollector[] collectors) =>
            new WorkerService(
                collectors, Options.Create(new SamplingOptions()), Mock.Of<ISampleBoundary>(), _logger.Object).Sample();

        private IDataCollector Collector(string component)
        {
            var collector = new Mock<IDataCollector>();
            collector.SetupGet(mock => mock.Component).Returns(component);
            collector.SetupGet(mock => mock.IsEnabled).Returns(true);
            collector.Setup(mock => mock.Collect())
                .Callback(() => _events.Add($"read {component}"))
                .Returns([new Reading("temp", null, "C")]);

            return collector.Object;
        }
    }
}
