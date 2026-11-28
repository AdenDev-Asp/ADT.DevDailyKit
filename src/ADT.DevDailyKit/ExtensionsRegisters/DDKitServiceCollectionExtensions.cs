using DDKit;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Configuration options for registering and persisting <see cref="IDDKit"/> services.
/// </summary>
public sealed class DDKitOptions
{
    /// <summary>
    /// Path to the target <c>appsettings.json</c> file used for saving settings.
    /// </summary>
    public string AppSettingsPath { get; set; } = "appsettings.json";

    /// <summary>
    /// Path to the target <c>.env</c> file used for loading and saving environment entries.
    /// </summary>
    public string EnvFilePath { get; set; } = ".env";

    /// <summary>
    /// Default page size used when normalizing pagination requests.
    /// </summary>
    public int DefaultPageSize { get; set; } = 10;

    /// <summary>
    /// Upper bound allowed for page size normalization.
    /// </summary>
    public int MaxPageSize { get; set; } = 100;
}

/// <summary>
/// Dependency injection registration helpers for <see cref="IDDKit"/>.
/// The consumer-specific generator supplies the <c>AddDDKit</c> extension method.
/// </summary>
public static class DDKitServiceCollectionExtensions
{
    /// <summary>
    /// Returns <see langword="true"/> if <see cref="IDDKit"/> has already been registered on <paramref name="services"/>.
    /// </summary>
    /// <param name="services">The service collection to inspect.</param>
    /// <returns><see langword="true"/> if DevDailyKit services are registered; otherwise, <see langword="false"/>.</returns>
    public static bool IsDDKitRegistered(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.Any(sd => sd.ServiceType == typeof(DDKitRegisteredMarker));
    }

    /// <summary>
    /// Registers runtime services for the source-generated configuration types in the consuming application.
    /// Safe to call more than once; duplicate calls are ignored after the first registration.
    /// </summary>
    /// <typeparam name="TAppSettings">The consumer application's generated appsettings type.</typeparam>
    /// <typeparam name="TEnv">The consumer application's generated environment type.</typeparam>
    /// <param name="services">The service collection to add DevDailyKit services to.</param>
    /// <param name="configuration">The configuration source used to populate generated appsettings values.</param>
    /// <param name="appSettingsFactory">Creates the generated appsettings section.</param>
    /// <param name="envFactory">Creates the generated environment section.</param>
    /// <param name="configure">An optional callback for configuring persistence paths and paging defaults.</param>
    /// <returns>The service collection, allowing additional registrations to be chained.</returns>
    public static IServiceCollection AddDDKitCore<TAppSettings, TEnv>(
        this IServiceCollection services,
        IConfiguration configuration,
        Func<TAppSettings> appSettingsFactory,
        Func<TEnv> envFactory,
        Action<DDKitOptions>? configure = null)
        where TAppSettings : class, IDDKitAppSettingsSection
        where TEnv : class, IDDKitEnvSection
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(appSettingsFactory);
        ArgumentNullException.ThrowIfNull(envFactory);

        if (services.IsDDKitRegistered())
            return services;

        var options = new DDKitOptions();
        configure?.Invoke(options);

        services.AddSingleton<DDKitRegisteredMarker>();
        services.AddSingleton(options);
        services.AddHttpContextAccessor();

        services.AddSingleton<TAppSettings>(_ =>
        {
            var section = appSettingsFactory();
            section.ApplyValues(key => configuration[key]);
            return section;
        });
        services.AddSingleton<IDDKitAppSettingsSection>(sp => sp.GetRequiredService<TAppSettings>());

        services.AddSingleton<TEnv>(_ =>
        {
            var section = envFactory();
            section.ApplyValues(LoadEnvValues(options.EnvFilePath, section));
            return section;
        });
        services.AddSingleton<IDDKitEnvSection>(sp => sp.GetRequiredService<TEnv>());

        services.AddSingleton<IDataTableService, DataTableService>();
        services.AddSingleton<IMappingService, MappingService>();
        services.AddSingleton<IHtmlCodecService, HtmlCodecService>();
        services.AddSingleton<IEnumService, EnumService>();
        services.AddSingleton<IPagingService>(_ => new PagingService(options.DefaultPageSize, options.MaxPageSize));
        services.AddSingleton<IJsonService, JsonService>();
        services.AddSingleton<IEmailService, EmailService>();
        services.AddSingleton<IPdfReportService, PdfReportService>();
        services.AddSingleton<IEncodingUtilityService, EncodingUtilityService>();
        services.AddSingleton<ITimeZoneService, TimeZoneService>();
        services.AddSingleton<IQrCodeService, QrCodeService>();
        services.AddSingleton<IMediaService, MediaService>();

        services.AddScoped<IDDKit<TAppSettings, TEnv>>(sp =>
        {
            var appSettingsSection = sp.GetRequiredService<TAppSettings>();
            var envSection = sp.GetRequiredService<TEnv>();
            var httpContextAccessor = sp.GetRequiredService<IHttpContextAccessor>();
            var jsonService = sp.GetRequiredService<IJsonService>();
            var sessionCookie = new SessionCookieService(httpContextAccessor, jsonService);

            return new DDKitRoot<TAppSettings, TEnv>(
                appSettings: appSettingsSection,
                env: envSection,
                dataTable: sp.GetRequiredService<IDataTableService>(),
                mapper: sp.GetRequiredService<IMappingService>(),
                sessionCookie: sessionCookie,
                html: sp.GetRequiredService<IHtmlCodecService>(),
                enums: sp.GetRequiredService<IEnumService>(),
                paging: sp.GetRequiredService<IPagingService>(),
                json: jsonService,
                email: sp.GetRequiredService<IEmailService>(),
                pdfReports: sp.GetRequiredService<IPdfReportService>(),
                encoding: sp.GetRequiredService<IEncodingUtilityService>(),
                timeZones: sp.GetRequiredService<ITimeZoneService>(),
                qrCodes: sp.GetRequiredService<IQrCodeService>(),
                media: sp.GetRequiredService<IMediaService>(),
                persistAppSettingsAsync: (app, ct) => PersistAppSettingsAsync(app, options.AppSettingsPath, ct),
                persistEnvAsync: (envSec, ct) => PersistEnvAsync(envSec, options.EnvFilePath, ct),
                reloadAsync: ct => ReloadConfigAsync(configuration, options, appSettingsSection, envSection, ct));
        });
        services.AddScoped<IDDKit>(sp => sp.GetRequiredService<IDDKit<TAppSettings, TEnv>>());

        return services;
    }

    private static IReadOnlyDictionary<string, string?> LoadEnvValues(string envFilePath, IDDKitEnvSection envSection)
    {
        var map = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(envFilePath) && File.Exists(envFilePath))
        {
            foreach (var rawLine in File.ReadAllLines(envFilePath, Encoding.UTF8))
            {
                var line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#"))
                    continue;

                if (line.StartsWith("export ", StringComparison.OrdinalIgnoreCase))
                    line = line[7..].TrimStart();

                int idx = line.IndexOf('=');
                if (idx <= 0)
                    continue;

                string key = line[..idx].Trim();
                string val = line[(idx + 1)..].Trim();

                if (val.Length >= 2 &&
                    ((val.StartsWith('"') && val.EndsWith('"')) ||
                     (val.StartsWith('\'') && val.EndsWith('\''))))
                {
                    val = val[1..^1];
                }

                map[key] = val;
            }
        }

        // Process environment variables override .env file defaults when set
        foreach (var kvp in envSection.GetKeyMap())
        {
            var envVal = Environment.GetEnvironmentVariable(kvp.Value);
            if (!string.IsNullOrEmpty(envVal))
            {
                map[kvp.Value] = envVal;
            }
        }

        return map;
    }

    private static Task PersistAppSettingsAsync(
        IDDKitAppSettingsSection appSettings,
        string appSettingsPath,
        CancellationToken ct)
        => ConfigPersistence.PersistAppSettingsAsync(appSettings, appSettingsPath, ct);

    private static Task PersistEnvAsync(
        IDDKitEnvSection envSection,
        string envFilePath,
        CancellationToken ct)
        => ConfigPersistence.PersistEnvAsync(envSection, envFilePath, ct);

    private static Task ReloadConfigAsync(
        IConfiguration configuration,
        DDKitOptions options,
        IDDKitAppSettingsSection appSettings,
        IDDKitEnvSection envSection,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (configuration is IConfigurationRoot configRoot)
        {
            configRoot.Reload();
        }

        appSettings.ApplyValues(key => configuration[key]);

        var envValues = LoadEnvValues(options.EnvFilePath, envSection);
        envSection.ApplyValues(envValues);

        return Task.CompletedTask;
    }

    private sealed class DDKitRegisteredMarker
    {
    }
}