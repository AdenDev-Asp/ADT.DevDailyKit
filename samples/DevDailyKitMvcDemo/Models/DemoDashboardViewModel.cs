using System.Data;
using DDKit;

namespace DevDailyKitMvcDemo.Models;

public sealed class DemoDashboardViewModel
{
    public string AppName { get; init; } = string.Empty;
    public string EnvironmentLabel { get; init; } = string.Empty;
    public string JwtIssuer { get; init; } = string.Empty;
    public string JwtAudience { get; init; } = string.Empty;
    public int JwtExpiryMinutes { get; init; }
    public string SmtpHost { get; init; } = string.Empty;
    public int SmtpPort { get; init; }
    public string SessionValue { get; init; } = string.Empty;
    public string? ThemeCookie { get; init; }
    public string HtmlInput { get; init; } = string.Empty;
    public string HtmlEncoded { get; init; } = string.Empty;
    public string HtmlDecoded { get; init; } = string.Empty;
    public IReadOnlyList<EnumOption> LocalizedOrderStatuses { get; init; } = Array.Empty<EnumOption>();
    public PageWindow PageWindow { get; init; } = new(1, 1, 0, 1);
    public PagedResult<string> PagedProducts { get; init; } = new(Array.Empty<string>(), 1, 1, 0, 0);
    public string JsonOutput { get; init; } = string.Empty;
    public IReadOnlyList<DemoPersonInput> MappedPeople { get; init; } = Array.Empty<DemoPersonInput>();
    public DataTable PeopleTable { get; init; } = new();
    public string JwtPreview { get; init; } = string.Empty;
    public string ExpiredTokenPrincipal { get; init; } = string.Empty;
    public string ProtectedPreview { get; init; } = string.Empty;
    public string UnprotectedPreview { get; init; } = string.Empty;
    public string? MediaImagePath { get; init; }
    public string MediaStatus { get; init; } = string.Empty;
    public string Otp { get; init; } = string.Empty;
    public string RefreshTokenPreview { get; init; } = string.Empty;
    public DateTimeOffset CurrentUtc { get; init; }
    public DateTimeOffset LocalTime { get; init; }
    public string TimeZoneDisplayName { get; init; } = string.Empty;
    public string QrCodeDataUri { get; init; } = string.Empty;
    public string EmailStatus { get; init; } = string.Empty;
    public string PdfStatus { get; init; } = string.Empty;
    public IReadOnlyList<DemoServiceComparison> Comparisons { get; init; } = Array.Empty<DemoServiceComparison>();
}

public sealed record DemoServiceComparison(
    string Service,
    string Input,
    string NativeCode,
    string KitCode,
    string Result,
    string Accent);

public sealed class DemoPerson
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public sealed class DemoPersonInput
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public enum DemoOrderStatus
{
    [System.ComponentModel.DataAnnotations.Display(Name = "OrderStatus_Pending")]
    Pending = 1,
    [System.ComponentModel.DataAnnotations.Display(Name = "OrderStatus_Paid")]
    Paid = 2,
    [System.ComponentModel.DataAnnotations.Display(Name = "OrderStatus_Shipped")]
    Shipped = 3
}
