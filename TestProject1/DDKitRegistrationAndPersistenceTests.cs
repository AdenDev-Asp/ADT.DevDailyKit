using System.Text.Json.Nodes;
using DDKit.Generated;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DDKit.Tests;

public sealed class DDKitRegistrationAndPersistenceTests
{
    [Fact]
    public void AddDDKit_RegistersTypedAndUntypedServicesOnceAndSharesSingletonServices()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppName"] = "Registration test",
                ["Features:EnableNewCheckout"] = "true"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();

        IServiceCollection returned = services.AddDDKit(configuration);
        services.AddDDKit(configuration);

        Assert.Same(services, returned);
        Assert.True(services.IsDDKitRegistered());
        Assert.Single(services.Where(descriptor => descriptor.ServiceType == typeof(DDKitOptions)));

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var typed = scope.ServiceProvider.GetRequiredService<IDDKit<GeneratedAppSettingsSection, GeneratedEnvSection>>();
        var untyped = scope.ServiceProvider.GetRequiredService<IDDKit>();

        Assert.Same(typed, untyped);
        Assert.Equal("Registration test", typed.appSettings.AppName);
        Assert.True(typed.appSettings.Features.EnableNewCheckout);
        Assert.Same(typed.dataTable, scope.ServiceProvider.GetRequiredService<IDataTableService>());
        Assert.Same(typed.email, scope.ServiceProvider.GetRequiredService<IEmailService>());
        Assert.Same(typed.pdfReports, scope.ServiceProvider.GetRequiredService<IPdfReportService>());
        Assert.Same(typed.encoding, scope.ServiceProvider.GetRequiredService<IEncodingUtilityService>());
        Assert.Same(typed.timeZones, scope.ServiceProvider.GetRequiredService<ITimeZoneService>());
        Assert.Same(typed.qrCodes, scope.ServiceProvider.GetRequiredService<IQrCodeService>());
        Assert.Same(typed.media, scope.ServiceProvider.GetRequiredService<IMediaService>());
        Assert.IsAssignableFrom<IJwtConfiguration>(typed.appSettings.JwtConfig);
        Assert.IsAssignableFrom<ISmtpEmailConfiguration>(typed.appSettings.SmtpConfig);
        Assert.Equal("DDKit.Tests", typed.appSettings.JwtConfig.Issuer);
        Assert.Equal("smtp.example.test", typed.appSettings.SmtpConfig.Host);

        string jwt = typed.encoding.CreateJwtToken(new[] { new System.Security.Claims.Claim("sub", "typed-user") }, typed.appSettings.JwtConfig);
        Assert.Contains(typed.encoding.GetPrincipalFromExpiredToken(jwt, typed.appSettings.JwtConfig).Claims,
            claim => claim.Value == "typed-user");
    }

    [Fact]
    public async Task SaveMethods_PersistNestedAppSettingsAndUpdateEnvWhilePreservingExistingEntries()
    {
        string directory = Path.Combine(Path.GetTempPath(), $"ddkit_save_{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        string appSettingsPath = Path.Combine(directory, "appsettings.json");
        string envPath = Path.Combine(directory, ".env");
        await File.WriteAllTextAsync(appSettingsPath, "{\"Unrelated\":\"keep\",\"AppName\":\"before\"}");
        await File.WriteAllTextAsync(envPath, "# keep this comment\nSTRIPE_SECRET_KEY=before\nEXTRA=value\n");

        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AppName"] = "before",
                    ["Features:EnableNewCheckout"] = "false"
                })
                .Build();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDataProtection();
            services.AddDDKit(configuration, options =>
            {
                options.AppSettingsPath = appSettingsPath;
                options.EnvFilePath = envPath;
            });

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            var kit = scope.ServiceProvider.GetRequiredService<IDDKit<GeneratedAppSettingsSection, GeneratedEnvSection>>();
            kit.appSettings.AppName = "after";
            kit.appSettings.Features.EnableNewCheckout = true;
            kit.env.STRIPE_SECRET_KEY = "after-key";

            await kit.SaveAppSettingsAsync();
            await kit.SaveEnvAsync();

            JsonObject savedSettings = JsonNode.Parse(await File.ReadAllTextAsync(appSettingsPath))!.AsObject();
            Assert.Equal("keep", savedSettings["Unrelated"]!.GetValue<string>());
            Assert.Equal("after", savedSettings["AppName"]!.GetValue<string>());
            Assert.True(savedSettings["Features"]!["EnableNewCheckout"]!.GetValue<bool>());

            string savedEnv = await File.ReadAllTextAsync(envPath);
            Assert.Contains("# keep this comment", savedEnv);
            Assert.Contains("STRIPE_SECRET_KEY=after-key", savedEnv);
            Assert.Contains("EXTRA=value", savedEnv);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task SaveMethods_ThrowWhenCancelled()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddDDKit(configuration, options =>
        {
            options.AppSettingsPath = Path.Combine(Path.GetTempPath(), $"ddkit_cancel_{Guid.NewGuid():N}.json");
            options.EnvFilePath = Path.Combine(Path.GetTempPath(), $"ddkit_cancel_{Guid.NewGuid():N}.env");
        });

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var kit = scope.ServiceProvider.GetRequiredService<IDDKit>();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => kit.SaveAppSettingsAsync(cancellation.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => kit.SaveEnvAsync(cancellation.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => kit.ReloadAsync(cancellation.Token));
    }
}
