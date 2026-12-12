using ComputerDiagnostics.Worker;
using ComputerDiagnostics.Worker.Collectors;
using ComputerDiagnostics.Worker.Crashes;
using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Logging;
using ComputerDiagnostics.Worker.Options;
using ComputerDiagnostics.Worker.Startup;
using Serilog;
using Options = Microsoft.Extensions.Options.Options;

var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? Environments.Production;

HostApplicationBuilder builder;
AppSettings settings;

try
{
    (builder, settings) = SettingsLoader.Load(args, AppContext.BaseDirectory, environment);
}
catch (SettingsException exception)
{
    StartupFailureLog.Write(LogSetup.DefaultDirectory, exception.Errors);
    Console.Error.WriteLine(exception.Message);
    return 1;
}

builder.Services.AddWindowsService(options => options.ServiceName = "ComputerDiagnostics");
builder.Services.AddSingleton(Options.Create(settings.Sampling));
builder.Services.AddSingleton(Options.Create(settings.Diagnostics));
var logDirectory = settings.Diagnostics.LogDirectory ?? LogSetup.DefaultDirectory;
// Before the logger, which deletes old files when it opens one.
var captured = CapturedLines.Take(
    new CrashFinder(new WindowsEventLogReader()), logDirectory, settings.Diagnostics.BsodLog);
var logger = LogSetup.CreateLogger(
    logDirectory,
    settings.Diagnostics.RetainedFileCount);
// Written here, before any hardware is touched, so that every start leaves a trace.
logger.Information(StartupReport.StartEntry);
builder.Services.AddSerilog(logger, dispose: true);
builder.Services.AddSingleton<IHardwareReader, LibreHardwareReader>();
builder.Services.AddSingleton<ICounterReader, PerformanceCounterReader>();
builder.Services.AddSingleton<IDriveTemperatureReader, WindowsDriveTemperatureReader>();
builder.Services.AddSingleton<IDriverStatus, PawnIoStatus>();
builder.Services.AddSingleton<IMemoryReader, WindowsMemoryReader>();
builder.Services.AddSingleton<IProcessReader, WindowsProcessReader>();
builder.Services.AddSingleton<IContainerReader, DockerContainerReader>();
// The registration order is the order of the lines in each sample.
builder.Services.AddSingleton<IDataCollector, CpuCollector>();
builder.Services.AddSingleton<IDataCollector, MemoryCollector>();
builder.Services.AddSingleton<IDataCollector, StorageCollector>();
builder.Services.AddSingleton<IDataCollector, DedicatedGpuCollector>();
builder.Services.AddSingleton<IDataCollector, ProcessCollector>();
builder.Services.AddSingleton<IDataCollector, ContainerCollector>();
builder.Services.AddSingleton<IEventLogReader, WindowsEventLogReader>();
builder.Services.AddSingleton<PreviousBsodLookup>();
builder.Services.AddSingleton<CrashFinder>();
builder.Services.AddSingleton(captured);
builder.Services.AddSingleton(new BsodLog(logDirectory));
// Hosted services start in this order.
builder.Services.AddHostedService<StartupReport>();
builder.Services.AddHostedService<BsodRecorder>();
builder.Services.AddHostedService<Worker>();

builder.Build().Run();
return 0;
