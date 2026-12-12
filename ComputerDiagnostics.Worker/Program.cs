using ComputerDiagnostics.Worker;
using ComputerDiagnostics.Worker.Collectors;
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
var logger = LogSetup.CreateLogger(
    settings.Diagnostics.LogDirectory ?? LogSetup.DefaultDirectory,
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
// Hosted services start in this order.
builder.Services.AddHostedService<StartupReport>();
builder.Services.AddHostedService<Worker>();

builder.Build().Run();
return 0;
