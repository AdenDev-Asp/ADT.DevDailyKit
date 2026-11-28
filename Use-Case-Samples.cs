Use Case : 
Category : EnumService [Tested]
{
// Without localizer -> returns [Display(Name)] or enum member name
string rawName = enumService.GetName(UserType.SysAdmin); // "SysAdmin"
int rawId = enumService.GetValue(UserType.SysAdmin);     // 0

// With localizer -> localizes automatically
string localizedName = enumService.GetName(UserType.SysAdmin, EnumSharedLocalizer);

// Options list with a specific localizer and excluded roles
IReadOnlyList<EnumOption> options = enumService.GetOptions(
    EnumSharedLocalizer,
    UserType.Support,
    UserType.SysAdmin);

// Options list without localization, still excluding roles
IReadOnlyList<EnumOption> rawOptions = enumService.GetOptions(
    localizer: null,
    UserType.Support,
    UserType.SysAdmin);
	
// SelectListItem list with a specific localizer and excluded roles
IEnumerable<SelectListItem> Items = enumService.GetList(
    EnumSharedLocalizer,
    UserType.Support,
    UserType.SysAdmin);

// Options list without localization, still excluding roles
IEnumerable<SelectListItem> rawOptions = enumService.GetList(
    localizer: null,
    UserType.Support,
    UserType.SysAdmin);
}

Category: HtmlCodecService [Tested]
{
// Assuming injected: IHtmlCodecService htmlCodecService (e.g., via _ddkit.html)

// 1. HTML formatting / unescaping (tag-safe transfer, not cryptographic protection)
string safeHtml = htmlCodecService.FormatHTML("<script>alert('xss')</script>");
// Result: "&lt;script&gt;alert(&#39;xss&#39;)&lt;/script&gt;"

string plainText = htmlCodecService.ParseHTML("Tom &amp; Jerry &lt;3");
// Result: "Tom & Jerry <3"

// 2. URL encoding / decoding
string encodedParam = htmlCodecService.FormatURL("role=admin&city=İstanbul & Cairo");
// Result: "role%3dadmin%26city%3d%c4%b0stanbul+%26+Cairo"

string decodedParam = htmlCodecService.ParseURL(encodedParam);
// Result: "role=admin&city=İstanbul & Cairo"

// 3. Query protection / unprotection (IDataProtector + URL-safe Base64)
string protectedToken = htmlCodecService.ProtectQuery("id=42&mode=edit");
// Result: URL-safe token (e.g., "CfDJ8K9mP2xQ7...") -> use as ?q=...

string rawQuery = htmlCodecService.UnprotectQuery(protectedToken);
// Result: "id=42&mode=edit"
}

Category : SessionCookieServices [Tested] 
{
// Assuming injected: ISessionCookieService sessionCookieService

// Session: Set, Get, Remove
sessionCookieService.SetSession("cart", new CartDto(ItemCount: 3, Total: 49.90m));
CartDto? cart = sessionCookieService.GetSession<CartDto>("cart");
sessionCookieService.RemoveSession("cart");

// Cookies: Set, Get, Delete
sessionCookieService.SetCookie("theme", "dark", new CookieOptions
{
    HttpOnly = true,
    Secure = true,
    SameSite = SameSiteMode.Lax,
    Expires = DateTimeOffset.UtcNow.AddDays(30)
});
string? theme = sessionCookieService.GetCookie("theme");
sessionCookieService.DeleteCookie("theme");
}

Category: PortableServices
{
// Build the claims in the app; the toolkit signs exactly this caller-supplied set.
var claims = new[]
{
    new Claim("sub", userId),
    new Claim("tenant", tenantId)
};

// Use generated appsettings JwtConfig, or supply an application-owned configuration object.
string jwt = ddKit.encoding.CreateJwtToken(claims, ddKit.appSettings.JwtConfig);
IJwtConfiguration jwtSettings = new JwtConfiguration
{
    SigningKey = signingKey,
    Issuer = issuer,
    Audience = audience,
    ExpiryMinutes = 30
};
string customJwt = ddKit.encoding.CreateJwtToken(claims, jwtSettings);
ClaimsPrincipal principal = ddKit.encoding.GetPrincipalFromExpiredToken(expiredToken, jwtSettings);

// Protect/Unprotect use the existing ASP.NET Core Data Protection query purpose.
string protectedValue = ddKit.encoding.Protect("id=42&mode=edit");
string originalValue = ddKit.encoding.Unprotect(protectedValue);

// Compose email and attachments in the app; use generated or caller-defined SMTP settings.
using var message = new MailMessage(fromAddress, recipient, subject, htmlBody) { IsBodyHtml = true };
await ddKit.email.SendAsync(message, ddKit.appSettings.SmtpConfig);
await ddKit.email.SendAsync(message, new SmtpEmailOptions
{
    Host = smtpHost,
    Port = smtpPort,
    EnableSsl = true,
    Credentials = new NetworkCredential(smtpUser, smtpPassword)
});

// The caller chooses its report file, data, destination folder, and optional output name.
string pdfPath = await ddKit.pdfReports.GeneratePdfAsync(
    rdlcPath,
    new[] { new ReportDataSource("ReportData", reportRows) },
    outputFolder,
    outputFileName: "Report-2026-001");

// Media paths are relative to wwwroot; validate file type and size in the application.
string imageUrl = await ddKit.media.SaveImageAsync("OrgAssets/OrgUser", uploadedImage, oldImageUrl);
bool deleted = await ddKit.media.DeleteImageAsync(imageUrl);

DateTimeOffset localTime = ddKit.timeZones.FromUtc(DateTimeOffset.UtcNow, userTimeZone);
string qrDataUri = ddKit.qrCodes.CreatePngDataUri("https://example.com");
}

Category: JsonService [Tested] 
{
// Assuming injected: IJsonService jsonService

var user = new UserDto(Id: 10, Name: "Ada");

string json = jsonService.Serialize(user);
// Result: "{\"Id\":10,\"Name\":\"Ada\"}"

UserDto? deserialized = jsonService.Deserialize<UserDto>(json);
// Result: UserDto(Id: 10, Name: "Ada")

List<UserDto> users = jsonService.DeserializeList<UserDto>("[{\"id\":1,\"name\":\"Grace\"}]");
// Result: List<UserDto> with 1 item (returns empty List<UserDto> if json is null/whitespace)
}


Category: PagingService
{
// Assuming injected: IPagingService pagingService (default pageSize = 10, maxPageSize = 100)

// Normalize page input (e.g., page -2 -> 1, pageSize 500 -> capped at 100)
PageWindow window = pagingService.Normalize(pageNumber: -2, pageSize: 500);
// window.PageNumber == 1, window.Take == 100, window.Skip == 0

// Paginate an in-memory sequence
IEnumerable<string> products = Enumerable.Range(1, 25).Select(i => $"Product {i}");
PagedResult<string> page2 = pagingService.Paginate(products, pageNumber: 2, pageSize: 10);
// page2.Items has "Product 11".."Product 20", TotalCount == 25, TotalPages == 3
}