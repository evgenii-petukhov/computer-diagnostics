using ComputerDiagnostics.Worker;
using ComputerDiagnostics.Worker.Collectors;
using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Logging;
using ComputerDiagnostics.Worker.Options;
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
builder.Services.AddSerilog(
    LogSetup.CreateLogger(
        settings.Diagnostics.LogDirectory ?? LogSetup.DefaultDirectory,
        settings.Diagnostics.RetainedFileCount),
    dispose: true);
builder.Services.AddSingleton<IHardwareReader, LibreHardwareReader>();
builder.Services.AddSingleton<ICounterReader, PerformanceCounterReader>();
// The registration order is the order of the lines in each sample.
builder.Services.AddSingleton<IDataCollector, CpuCollector>();
builder.Services.AddSingleton<IDataCollector, MemoryCollector>();
builder.Services.AddSingleton<IDataCollector, StorageCollector>();
builder.Services.AddSingleton<IDataCollector, IntegratedGpuCollector>();
builder.Services.AddSingleton<IDataCollector, DedicatedGpuCollector>();
builder.Services.AddHostedService<Worker>();

builder.Build().Run();
return 0;
