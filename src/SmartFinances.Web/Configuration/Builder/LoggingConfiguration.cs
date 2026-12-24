using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Sinks.Grafana.Loki;
using SmartFinances.Web.Configuration.Builder.Logging;

namespace SmartFinances.Web.Configuration.Builder;

public static class LoggingConfiguration
{
    /// <summary>
    /// Configures Serilog logging for non-development environments.
    /// In development, the default ASP.NET logging pipeline is used to preserve
    /// console formatting and avoid shipping local logs to Loki.
    /// In production, logs are shipped to Grafana Loki via the host Docker gateway,
    /// labeled by app name and environment.
    /// </summary>
    /// <param name="builder">The <see cref="WebApplicationBuilder"/> to configure.</param>
    /// <returns>The same <see cref="WebApplicationBuilder"/> for chaining.</returns>
    public static WebApplicationBuilder ConfigureLogging(
        this WebApplicationBuilder builder)
    {
        /*
        if (builder.Environment.IsDevelopment())
            return builder;
         */

        var lokiUrl = builder.Environment.IsDevelopment()
            ? "http://100.111.130.40:3100"
            : "http://host.docker.internal:3100";

        builder.Host.UseSerilog((context, services, configuration) => 
        {
            // services is already an IServiceProvider - pass it directly to the enricher
            var enricher = new OperationContextEnricher(services, null);
            
            configuration
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .Enrich.With(enricher)
                .ConfigureDevLoggingCallback(builder.Configuration)
                .WriteTo.GrafanaLoki(lokiUrl, new[]
                {
                    new LokiLabel { Key = "app", Value = "noctua" },
                    new LokiLabel { Key = "env", Value = builder.Environment.EnvironmentName }
                });
        });

        return builder;
    }

    private static LoggerConfiguration ConfigureDevLoggingCallback(
        this LoggerConfiguration configuration,
        IConfiguration config)
    {
        var gutterTemplate = "[{Timestamp:HH:mm:ss} {Level:u3}] [{CircuitId}] ";
        var gutterSpaces = new string(' ', 15);

        var logLevels = config
            .GetSection("Logging:LogLevel")
            .Get<Dictionary<string, string>>() ?? [];

        configuration.MinimumLevel.Debug();

        foreach (var (source, level) in logLevels)
        {
            if (source == "Default") continue;
            if (Enum.TryParse<LogEventLevel>(level, out var serilogLevel))
                configuration.MinimumLevel.Override(source, serilogLevel);
        }

        configuration
            .Enrich.With<SourceContextEnricher>()
            .WriteTo.Console(
                outputTemplate: gutterTemplate + "[{OperationStack}]{NewLine}" + gutterSpaces + "{SourceContext}{NewLine}" + gutterSpaces + "{Message:lj}{NewLine}{Exception}",
                theme: Serilog.Sinks.SystemConsole.Themes.AnsiConsoleTheme.Code,
                applyThemeToRedirectedOutput: true
            );

        return configuration;
    }
}

public class SourceContextEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory factory)
    {
        if (!logEvent.Properties.TryGetValue("SourceContext", out var val))
            return;

        var full = val.ToString().Trim('"');

        // Comment out this block to use full namespace
        /*
        var shortened = full.Contains('.') ? full[(full.LastIndexOf('.') + 1)..] : full;
        full = shortened;
         */

        if (logEvent.Properties.TryGetValue("EventId", out var eventIdVal)
            && eventIdVal is StructureValue sv)
        {
            var id = sv.Properties.FirstOrDefault(p => p.Name == "Id")?.Value?.ToString();
            if (id is not null and not "0")
                full = $"{full}[{id}]";
        }

        logEvent.AddOrUpdateProperty(factory.CreateProperty("SourceContext", full));
    }
}