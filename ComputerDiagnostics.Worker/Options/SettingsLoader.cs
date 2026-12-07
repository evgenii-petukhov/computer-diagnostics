namespace ComputerDiagnostics.Worker.Options
{
    /// <summary>Creates the host builder and returns its settings only if all of them are valid.</summary>
    public static class SettingsLoader
    {
        public static (HostApplicationBuilder Builder, AppSettings Settings) Load(
            string[] args, string contentRoot, string environment)
        {
            // Before creating the builder, which throws on broken JSON without saying much.
            string[] files = ["appsettings.json", $"appsettings.{environment}.json"];
            ThrowIfAny([.. files.SelectMany(file => SettingsFileValidator.Validate(Path.Combine(contentRoot, file)))]);

            HostApplicationBuilder builder;
            var settings = new AppSettings(new SamplingOptions(), new DiagnosticsOptions());

            try
            {
                // Settings take effect after a restart, so the files are not watched.
                var hostConfiguration = new ConfigurationManager();
                hostConfiguration["hostBuilder:reloadConfigOnChange"] = "false";

                builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
                {
                    Args = args,
                    ContentRootPath = contentRoot,
                    EnvironmentName = environment,
                    Configuration = hostConfiguration,
                });

                Bind(builder.Configuration, SamplingOptions.SectionName, settings.Sampling);
                Bind(builder.Configuration, DiagnosticsOptions.SectionName, settings.Diagnostics);
            }
            catch (Exception exception) when (exception is InvalidOperationException or InvalidDataException or FormatException)
            {
                throw new SettingsException([exception.GetBaseException().Message]);
            }

            ThrowIfAny(SettingsValidator.Validate(settings));

            return (builder, settings);
        }

        private static void Bind(IConfiguration configuration, string section, object options) =>
            configuration.GetSection(section).Bind(options, binder => binder.ErrorOnUnknownConfiguration = true);

        private static void ThrowIfAny(IReadOnlyList<string> errors)
        {
            if (errors.Count > 0)
            {
                throw new SettingsException(errors);
            }
        }
    }
}
