using ComputerDiagnostics.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(options => options.ServiceName = "ComputerDiagnostics");
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
