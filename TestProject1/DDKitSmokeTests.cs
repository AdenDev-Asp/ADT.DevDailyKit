using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using DDKit.Generated;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DDKit.Tests;

public sealed class DDKitReloadTests
{
    [Fact]
    public async Task ReloadAsync_Picks_Up_Modified_AppSettings_And_Env_Files_From_Disk()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"ddkit_reload_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        string appSettingsPath = Path.Combine(tempDir, "appsettings.json");
        string envPath = Path.Combine(tempDir, ".env");

        await File.WriteAllTextAsync(appSettingsPath, """
            {
              "AppName": "InitialApp",
              "Target": "Test",
              "Features": {
                "EnableNewCheckout": false
              }
            }
            """, Encoding.UTF8);

        await File.WriteAllTextAsync(envPath, """
            STRIPE_SECRET_KEY=sk_test_initial
            """, Encoding.UTF8);

        try
        {
            var configuration = new ConfigurationBuilder()
                .AddJsonFile(appSettingsPath, optional: false, reloadOnChange: true)
                .Build();

        
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDataProtection();
            services.AddDDKit(configuration, opts =>
            {
                opts.AppSettingsPath = appSettingsPath;
                opts.EnvFilePath = envPath;
            });
            services.AddDDKit(configuration, opts =>
            {
                opts.AppSettingsPath = appSettingsPath;
                opts.EnvFilePath = envPath;
            });

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            var ddKit = scope.ServiceProvider.GetRequiredService<IDDKit<GeneratedAppSettingsSection, GeneratedEnvSection>>();

            // Verify initial values
            Assert.Equal("InitialApp", ddKit.appSettings.AppName);
            Assert.False(ddKit.appSettings.Features.EnableNewCheckout);
            Assert.Equal("sk_test_initial", ddKit.env.STRIPE_SECRET_KEY);

            // Modify both files on disk after initial hydration
            await File.WriteAllTextAsync(appSettingsPath, """
                {
                  "AppName": "ReloadedApp",
                  "Features": {
                    "EnableNewCheckout": true
                  }
                }
                """, Encoding.UTF8);

            await File.WriteAllTextAsync(envPath, """
            STRIPE_SECRET_KEY=sk_live_reloaded
            """, Encoding.UTF8);

            // Trigger reload and assert updated values
            await ddKit.ReloadAsync();

            Assert.Equal("ReloadedApp", ddKit.appSettings.AppName);
            Assert.True(ddKit.appSettings.Features.EnableNewCheckout);
            Assert.Equal("sk_live_reloaded", ddKit.env.STRIPE_SECRET_KEY);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}