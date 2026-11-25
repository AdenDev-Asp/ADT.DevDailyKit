using FluentAssertions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Timers;
using Xunit;

namespace DDKit.Tests;

public sealed class HtmlCodecServiceTests
{
    private static ServiceProvider BuildProvider(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddSingleton<IHtmlCodecService, HtmlCodecService>();
        configure?.Invoke(services);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void FormatHTML_And_ParseHTML_RoundTrip_Escapes_And_Restores_Tags()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var codec = scope.ServiceProvider.GetRequiredService<IHtmlCodecService>();

        const string raw = """<div class="card">Hello & "Welcome"</div>""";

        string encoded = codec.FormatHTML(raw);
        string decoded = codec.ParseHTML(encoded);

        encoded.Should().NotContain("<div");
        encoded.Should().Contain("&lt;div");
        decoded.Should().Be(raw);
    }

    [Fact]
    public void FormatURL_And_ParseURL_RoundTrip_Preserves_Query_Values()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var codec = scope.ServiceProvider.GetRequiredService<IHtmlCodecService>();

        const string raw = "filter=active&search=c# / dotnet";

        string encoded = codec.FormatURL(raw);
        string decoded = codec.ParseURL(encoded);

        encoded.Should().NotContain(" ");
        decoded.Should().Be(raw);
    }

    [Fact]
    public void ProtectQuery_And_UnprotectQuery_RoundTrip_Produces_UrlSafe_Token()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var codec = scope.ServiceProvider.GetRequiredService<IHtmlCodecService>();

        const string query = "userId=42&mode=edit&returnUrl=/Users/Index";

        string token = codec.ProtectQuery(query);
        string unprotected = codec.UnprotectQuery(token);

        token.Should().NotBeNullOrWhiteSpace();
        token.Should().NotContain("+");
        token.Should().NotContain("/");
        token.Should().NotContain("=");
        unprotected.Should().Be(query);
    }

    [Fact]
    public void UnprotectQuery_Throws_When_Token_Is_Tampered()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var codec = scope.ServiceProvider.GetRequiredService<IHtmlCodecService>();

        string token = codec.ProtectQuery("id=100");

        // Decode to raw protected bytes, tamper with the last byte, and re-encode as Base64Url
        byte[] bytes = Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlDecode(token);
        bytes[^1] ^= 0xFF;
        string tampered = Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(bytes);

        var act = () => codec.UnprotectQuery(tampered);

        act.Should().Throw<CryptographicException>();
    }

    [Fact]
    public void Constructor_Uses_Moq_To_Request_Expected_DataProtection_Purpose()
    {
        var protectorMock = new Mock<IDataProtector>();
        protectorMock
            .Setup(p => p.Protect(It.IsAny<byte[]>()))
            .Returns((byte[] input) => input);
        protectorMock
            .Setup(p => p.Unprotect(It.IsAny<byte[]>()))
            .Returns((byte[] input) => input);

        var providerMock = new Mock<IDataProtectionProvider>();
        providerMock
            .Setup(p => p.CreateProtector("HtmlCodecService.QueryString.v1"))
            .Returns(protectorMock.Object);

        using var provider = BuildProvider(services =>
        {
            services.AddSingleton(providerMock.Object);
        });
        using var scope = provider.CreateScope();
        var codec = scope.ServiceProvider.GetRequiredService<IHtmlCodecService>();

        string token = codec.ProtectQuery("id=7");
        string roundTrip = codec.UnprotectQuery(token);

        roundTrip.Should().Be("id=7");
        providerMock.Verify(p => p.CreateProtector("HtmlCodecService.QueryString.v1"), Times.Once);
        protectorMock.Verify(p => p.Protect(It.Is<byte[]>(b => Encoding.UTF8.GetString(b) == "id=7")), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void All_Methods_Return_Empty_String_For_Null_Or_Empty_Input(string? value)
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var codec = scope.ServiceProvider.GetRequiredService<IHtmlCodecService>();

        codec.FormatHTML(value).Should().BeEmpty();
        codec.ParseHTML(value).Should().BeEmpty();
        codec.FormatURL(value).Should().BeEmpty();
        codec.ParseURL(value).Should().BeEmpty();
        codec.ProtectQuery(value).Should().BeEmpty();
        codec.UnprotectQuery(value).Should().BeEmpty();
    }
}