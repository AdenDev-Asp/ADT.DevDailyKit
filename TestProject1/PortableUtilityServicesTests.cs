using System;
using System.IO;
using System.Linq;
using System.Net.Mail;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using DDKit;
using Moq;
using Xunit;

namespace DDKit.Tests;

public sealed class WindowsOnlyFactAttribute : FactAttribute
{
    public WindowsOnlyFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip = "ReportViewerCore.NETCore relies on System.Drawing.Common (GDI+), which is only supported on Windows.";
        }
    }
}

public sealed class PortableUtilityServicesTests
{



    [WindowsOnlyFact]
    public void CreateJwtToken_UsesOnlyCallerSuppliedClaims()
    {
        var service = CreateEncodingService();
        var suppliedClaims = new[]
        {
            new Claim("customer_id", "42"),
            new Claim("tenant", "north")
        };
        string key = new string('k', 32);
        DateTime expiresUtc = DateTime.UtcNow.AddMinutes(5);
        expiresUtc = DateTime.SpecifyKind(
            expiresUtc.AddTicks(-(expiresUtc.Ticks % TimeSpan.TicksPerSecond)),
            DateTimeKind.Utc);

        string token = service.CreateJwtToken(suppliedClaims, key, "issuer", "audience", expiresUtc);
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal("issuer", parsed.Issuer);
        Assert.Equal("audience", Assert.Single(parsed.Audiences));
        Assert.Equal("42", Assert.Single(parsed.Claims.Where(claim => claim.Type == "customer_id")).Value);
        Assert.Equal("north", Assert.Single(parsed.Claims.Where(claim => claim.Type == "tenant")).Value);
        Assert.Equal(2, parsed.Claims.Count(claim => claim.Type is "customer_id" or "tenant"));
        Assert.Equal(expiresUtc, parsed.ValidTo);
    }

    [WindowsOnlyFact]
    public void TokenGenerators_ReturnRequestedCryptographicTokenLengths()
    {
        var service = CreateEncodingService();

        string otp = service.GenerateOtp(8);
        byte[] refreshBytes = Convert.FromBase64String(service.GenerateRefreshToken(48));

        Assert.Equal(8, otp.Length);
        Assert.All(otp, digit => Assert.InRange(digit, '0', '9'));
        Assert.Equal(48, refreshBytes.Length);
    }

    [WindowsOnlyFact]
    public void CreateJwtToken_UsesCallerConfiguration_AndExpiredPrincipalCanBeValidated()
    {
        var service = CreateEncodingService();
        var configuration = new JwtConfiguration
        {
            SigningKey = new string('j', 32),
            Issuer = "configured-issuer",
            Audience = "configured-audience",
            ExpiryMinutes = 5
        };
        var claims = new[] { new Claim("sub", "user-17"), new Claim("tenant", "west") };
        DateTime expiredAt = DateTime.UtcNow.AddMinutes(-10);
        expiredAt = DateTime.SpecifyKind(expiredAt.AddTicks(-(expiredAt.Ticks % TimeSpan.TicksPerSecond)), DateTimeKind.Utc);
        string expiredToken = service.CreateJwtToken(claims, configuration.SigningKey, configuration.Issuer, configuration.Audience, expiredAt);

        ClaimsPrincipal principal = service.GetPrincipalFromExpiredToken(expiredToken, configuration);
        string newToken = service.CreateJwtToken(claims, configuration);
        var newJwt = new JwtSecurityTokenHandler().ReadJwtToken(newToken);

        Assert.Contains(principal.Claims, claim => claim.Value == "user-17");
        Assert.Equal(configuration.Issuer, newJwt.Issuer);
        Assert.Equal(configuration.Audience, Assert.Single(newJwt.Audiences));
        Assert.True(newJwt.ValidTo > DateTime.UtcNow);
    }

    [WindowsOnlyFact]
    public void GetPrincipalFromExpiredToken_RejectsWrongSigningConfiguration()
    {
        var service = CreateEncodingService();
        var tokenConfiguration = new JwtConfiguration
        {
            SigningKey = new string('a', 32),
            Issuer = "issuer",
            Audience = "audience"
        };
        string token = service.CreateJwtToken(new[] { new Claim("sub", "user") }, tokenConfiguration);
        var wrongConfiguration = new JwtConfiguration
        {
            SigningKey = new string('b', 32),
            Issuer = "issuer",
            Audience = "audience"
        };

        Assert.ThrowsAny<SecurityTokenException>(() => service.GetPrincipalFromExpiredToken(token, wrongConfiguration));
    }

    [WindowsOnlyFact]
    public void EncodingProtect_UsesTheExistingQueryProtectionPurpose()
    {
        var codec = new Mock<IHtmlCodecService>();
        codec.Setup(service => service.ProtectQuery("payload")).Returns("protected-payload");
        codec.Setup(service => service.UnprotectQuery("protected-payload")).Returns("payload");
        var service = new EncodingUtilityService(codec.Object);

        Assert.Equal("protected-payload", service.Protect("payload"));
        Assert.Equal("payload", service.Unprotect("protected-payload"));
        codec.Verify(service => service.ProtectQuery("payload"), Times.Once);
        codec.Verify(service => service.UnprotectQuery("protected-payload"), Times.Once);
    }

    [WindowsOnlyFact]
    public void TimeZoneService_ConvertsUsingTheSuppliedTimeZone()
    {
        var service = new TimeZoneService();
        var plusThree = TimeZoneInfo.CreateCustomTimeZone("TestPlusThree", TimeSpan.FromHours(3), "Test +03", "Test +03");
        var utc = new DateTimeOffset(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

        DateTimeOffset local = service.FromUtc(utc, plusThree);
        DateTimeOffset convertedBack = service.ToUtc(local.DateTime, plusThree);

        Assert.Equal(TimeSpan.FromHours(3), local.Offset);
        Assert.Equal(utc, convertedBack);
    }

    [WindowsOnlyFact]
    public void QrCodeService_ReturnsPngDataUri()
    {
        var service = new QrCodeService();

        string dataUri = service.CreatePngDataUri("https://example.test/", pixelsPerModule: 8);
        byte[] png = Convert.FromBase64String(dataUri["data:image/png;base64,".Length..]);

        Assert.StartsWith("data:image/png;base64,", dataUri);
        Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, png[..8]);
    }

    [WindowsOnlyFact]
    public async Task EmailService_ReportsInvalidSmtpConfiguration()
    {
        var service = new EmailService();
        using var message = new MailMessage("from@example.test", "to@example.test", "subject", "body");

        await Assert.ThrowsAsync<ArgumentException>(() => service.SendAsync(message, new SmtpEmailOptions()));
    }

    [WindowsOnlyFact]
    public async Task PdfReportService_ReportsMissingReportFile()
    {
        var service = new PdfReportService();
        string missingPath = Path.Combine(Path.GetTempPath(), $"missing_{Guid.NewGuid():N}.rdlc");

        await Assert.ThrowsAsync<FileNotFoundException>(() => service.GeneratePdfAsync(
            missingPath,
            Array.Empty<Microsoft.Reporting.NETCore.ReportDataSource>(),
            Path.GetTempPath()));
    }

    [WindowsOnlyFact]
    public async Task PdfReportService_UsesSuppliedReportFolderAndOutputName()
    {
        string root = Path.Combine(Path.GetTempPath(), $"ddkit_pdf_{Guid.NewGuid():N}");
        string reportPath = Path.Combine(root, "sample.rdlc");
        string outputFolder = Path.Combine(root, "reports");
        Directory.CreateDirectory(root);
        await File.WriteAllTextAsync(reportPath, MinimalReportDefinition);

        try
        {
            var service = new PdfReportService();
            var dataSources = Array.Empty<Microsoft.Reporting.NETCore.ReportDataSource>();
            string outputPath = await service.GeneratePdfAsync(reportPath, dataSources, outputFolder, "custom-report");
            string collisionPath = await service.GeneratePdfAsync(reportPath, dataSources, outputFolder, "custom-report.pdf");
            string defaultNamePath = await service.GeneratePdfAsync(reportPath, dataSources, outputFolder);
            byte[] pdf = await File.ReadAllBytesAsync(outputPath);

            Assert.Equal(Path.Combine(outputFolder, "custom-report.pdf"), outputPath);
            Assert.Equal(Path.Combine(outputFolder, "custom-report.1.pdf"), collisionPath);
            Assert.Matches("^Report_\\d{8}_\\d{6}\\.pdf$", Path.GetFileName(defaultNamePath));
            Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static EncodingUtilityService CreateEncodingService()
        => new(Mock.Of<IHtmlCodecService>());

    private const string MinimalReportDefinition = """
        <?xml version="1.0" encoding="utf-8"?>
        <Report xmlns="http://schemas.microsoft.com/sqlserver/reporting/2016/01/reportdefinition" xmlns:rd="http://schemas.microsoft.com/SQLServer/reporting/reportdesigner">
          <AutoRefresh>0</AutoRefresh>
          <ReportSections>
            <ReportSection>
              <Body>
                <ReportItems>
                  <Textbox Name="ReportText">
                    <CanGrow>true</CanGrow>
                    <KeepTogether>true</KeepTogether>
                    <Paragraphs><Paragraph><TextRuns><TextRun><Value>Test report</Value><Style /></TextRun></TextRuns><Style /></Paragraph></Paragraphs>
                    <rd:DefaultName>ReportText</rd:DefaultName>
                    <Top>0in</Top><Left>0in</Left><Height>0.25in</Height><Width>2in</Width>
                    <Style />
                  </Textbox>
                </ReportItems>
                <Height>1in</Height><Style />
              </Body>
              <Width>6in</Width>
              <Page>
                <PageHeight>11in</PageHeight><PageWidth>8.5in</PageWidth>
                <LeftMargin>1in</LeftMargin><RightMargin>1in</RightMargin><TopMargin>1in</TopMargin><BottomMargin>1in</BottomMargin>
                <Style />
              </Page>
            </ReportSection>
          </ReportSections>
          <rd:ReportUnitType>Inch</rd:ReportUnitType>
          <rd:ReportID>71b4ddcb-42d2-48b4-9c70-5296e30473bb</rd:ReportID>
        </Report>
        """;
}
