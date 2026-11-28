# ADT.DevDailyKit (`DDKit`)

[![NuGet](https://img.shields.io/nuget/v/ADT.DevDailyKit.svg)](https://www.nuget.org/packages/ADT.DevDailyKit/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](https://github.com/AdenDev-Asp/ADT.DevDailyKit/blob/master/LICENSE)

- **Interactive Feature Dashboard:** https://adendev-asp.github.io/ADT.DevDailyKit/
- **Source Code & Issues (GitHub):** https://github.com/AdenDev-Asp/ADT.DevDailyKit
- **NuGet Package:** https://www.nuget.org/packages/ADT.DevDailyKit/

A lightweight, high-productivity ASP.NET Core developer toolkit (`.NET 8+`) paired with a self-contained Roslyn Incremental Source Generator (`netstandard2.0`) under the `DDKit` namespace.

It provides:
- **Explicit, predictable DI registration (`IDDKit`)** via `builder.Services.AddDDKit(...)` paired with MSBuild `.targets` (`build` & `buildTransitive`) for source-generated config discovery
- **Strongly-typed, mutable configuration (`appSettings` & `env`)** with file persistence (`SaveAppSettingsAsync()` / `SaveEnvAsync()`)
- **Reusable helper services** grouped cleanly on `IDDKit`, including data conversion, mapping, session/cookies, HTML, enums, paging, JSON, mail, PDF reports, tokens, media storage, time zones, and QR codes

---

## Long-Term Dependencies & Target Support

| Layer | Target Framework | Dependencies & Maintenance Notes |
| :--- | :--- | :--- |
| **Runtime (`ADT.DevDailyKit`)** | `.NET 8+` (`net8.0`, `net10.0`) | Uses `Microsoft.AspNetCore.App` plus `QRCoder`, `ReportViewerCore.NETCore` (RDLC-to-PDF), and `System.IdentityModel.Tokens.Jwt`; SMTP, cryptography, data handling, and time-zone conversion use .NET APIs. |
| **Source Generator (`ADT.DevDailyKit.Generator`)** | `netstandard2.0` | Uses `Microsoft.CodeAnalysis.CSharp` and `Microsoft.CodeAnalysis.Analyzers` (`PrivateAssets="all"`). **Zero external JSON dependencies**—uses a built-in comment-aware parser (`//` and `/* */`) so consumers avoid JSON/host assembly conflicts. |

---

## What to Expect & Configure in Your Consumer `.csproj` & `Program.cs`

When `ADT.DevDailyKit` is installed, its packed `buildTransitive/ADT.DevDailyKit.targets` automatically feeds the consuming app's root `appsettings.json` and `.env` (when present) to the bundled `DDKitSourceGenerator`. The generated section types and `AddDDKit` extension belong to the consumer app, so the generated config reflects that app's files. Call `builder.Services.AddDDKit(builder.Configuration)` to opt in to registering `IDDKit` and its helpers; configuration files are optional.

### 1. Default Setup (`.csproj` + `Program.cs`)
In a standard consumer web project (`Microsoft.NET.Sdk.Web`), add the package reference in `.csproj` and register `AddDDKit(builder.Configuration)` in `Program.cs`:

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="ADT.DevDailyKit" Version="1.1.0"/>
  </ItemGroup>

</Project>
```

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();
builder.Services.AddDDKit(builder.Configuration);

var app = builder.Build();
app.UseSession();
```

### 2. Custom Configuration File Paths
If your `appsettings.json` or `.env` lives in a custom folder (for example `./config/appsettings.json` or `./config/.env`), set `<DDKitAppSettingsPath>` and/or `<DDKitEnvPath>` in your `.csproj`. The package targets automatically pass those paths to the source generator; pass the matching paths in `AddDDKit(...)` for runtime persistence:

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>

    <!-- Custom paths for DDKit configuration files -->
    <DDKitAppSettingsPath>$(MSBuildProjectDirectory)\config\appsettings.json</DDKitAppSettingsPath>
    <DDKitEnvPath>$(MSBuildProjectDirectory)\config\.env</DDKitEnvPath>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="ADT.DevDailyKit" Version="1.1.0"/>
  </ItemGroup>

</Project>
```

```csharp
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();

builder.Services.AddDDKit(builder.Configuration, opts =>
{
    opts.AppSettingsPath = Path.Combine(builder.Environment.ContentRootPath, "config", "appsettings.json");
    opts.EnvFilePath = Path.Combine(builder.Environment.ContentRootPath, "config", ".env");
});
```

### 3. Environment Variable Overrides
You can also pass custom paths via environment variables before running your host:

```bash
export DDKIT_APPSETTINGS_PATH="/app/config/appsettings.json"
export DDKIT_ENV_PATH="/app/config/.env"
```

---

## Service Categories

- **Configuration:** `appSettings`, `env`
- **Data, mapping and serialization:** `dataTable`, `mapper`, `paging`, `json`
- **Web and localization:** `sessionCookie`, `html`, `enums`
- **Security and tokens:** `encoding` (JWT, expired-token validation, data protection, OTP, refresh tokens)
- **Communication and reporting:** `email`, `pdfReports`
- **Media and general utilities:** `media`, `timeZones`, `qrCodes`

## Use Cases & Code Examples for All Toolkit Services

### 1. `ddKit.appSettings`

Strongly typed, mutable configuration generated from the consuming app's `appsettings.json`. Inject `IDDKit<GeneratedAppSettingsSection, GeneratedEnvSection>` to access app-specific keys with compile-time typing; persist changes with `SaveAppSettingsAsync()`.

#### When to Use
- Reading top-level or nested configuration sections (`Features.EnableNewCheckout`, connection/service keys) with compile-time type safety.
- Updating settings at runtime (admin toggles, maintenance flags) and saving changes back to `appsettings.json`.

#### Example
```csharp
using DDKit.Generated;

app.MapPost("/admin/features/checkout", async (IDDKit<GeneratedAppSettingsSection, GeneratedEnvSection> ddKit, bool enabled) =>
{
    ddKit.appSettings.Features.EnableNewCheckout = enabled;
    await ddKit.SaveAppSettingsAsync();

    return Results.Ok(new
    {
        ddKit.appSettings.AppName,
        ddKit.appSettings.Features.EnableNewCheckout
    });
});
```

*Key Notes:*
- Nested JSON objects generate nested section classes automatically.
- Changes made on `ddKit.appSettings` stay in memory until `await ddKit.SaveAppSettingsAsync()` writes them to disk.

### 2. `ddKit.env`

Strongly typed, mutable environment values generated from the consuming app's `.env`. Inject `IDDKit<GeneratedAppSettingsSection, GeneratedEnvSection>` to access app-specific keys; persist changes with `SaveEnvAsync()`.

#### When to Use
- Accessing environment variables cleanly (`STRIPE_SECRET_KEY`, API keys, endpoint URLs) without raw string lookups everywhere.
- Updating `.env` entries and persisting them back to disk when needed.

#### Example
```csharp
using DDKit.Generated;

app.MapGet("/integrations/status", (IDDKit<GeneratedAppSettingsSection, GeneratedEnvSection> ddKit) =>
{
    var hasStripeKey = !string.IsNullOrWhiteSpace(ddKit.env.STRIPE_SECRET_KEY);
    return Results.Ok(new { stripeConfigured = hasStripeKey });
});

app.MapPost("/integrations/stripe-key", async (IDDKit<GeneratedAppSettingsSection, GeneratedEnvSection> ddKit, string newKey) =>
{
    ddKit.env.STRIPE_SECRET_KEY = newKey;
    await ddKit.SaveEnvAsync();
    return Results.NoContent();
});
```

*Key Notes:*
- Keep real secrets out of source control; use `.env` locally (ignored via `.gitignore`) and commit only `.env.example`.

### 3. `ddKit.dataTable`

Converts `System.Data.DataTable` rows into strongly-typed C# lists (`ToList<T>`) and builds `DataTable` instances from object collections (`ToDataTable`).

#### When to Use
- Working with legacy ADO.NET queries, stored procedures, or reporting tables returned as a `DataTable`.
- Preparing flat tabular data for exports, reports, or legacy components.

#### Example
```csharp
public sealed record InvoiceRow(int Id, string CustomerName, decimal Total);

app.MapGet("/reports/invoices", (IDDKit ddKit, DataTable rawTable) =>
{
    List<InvoiceRow> rows = ddKit.dataTable.ToList<InvoiceRow>(rawTable);
    DataTable exportTable = ddKit.dataTable.ToDataTable(rows, "InvoicesExport");

    return Results.Ok(new
    {
        count = rows.Count,
        columns = exportTable.Columns.Count
    });
});
```

*Key Notes:*
- Matching property and column names keeps conversions predictable and avoids manual loop boilerplate.

### 4. `ddKit.mapper`

Lightweight object and collection mapping helper (`Map<TSource, TDestination>` and `MapList<TSource, TDestination>`) for transferring matching properties between models.

#### When to Use
- Mapping request DTOs to domain/view models or entities in Minimal APIs, services, and MVC actions.
- Converting lists of DTOs into lists of models cleanly.

#### Example
```csharp
public sealed record CreateCustomerDto(string FullName, string Email);
public sealed class CustomerModel
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

app.MapPost("/customers", (IDDKit ddKit, CreateCustomerDto dto) =>
{
    CustomerModel customer = ddKit.mapper.Map<CreateCustomerDto, CustomerModel>(dto);
    return Results.Ok(customer);
});
```

*Key Notes:*
- Best suited for straightforward property-to-property mapping; handle custom business rules explicitly after mapping.

### 5. `ddKit.sessionCookie`

Unified helper for reading and writing typed objects in `ISession` (`GetSession<T>`, `SetSession<T>`) and managing HTTP cookies (`GetCookie`, `SetCookie`, `DeleteCookie`).

#### When to Use
- Storing temporary user/workflow state in session (such as multi-step wizards or draft carts).
- Reading, setting, or deleting browser cookies with `CookieOptions`.

#### Example
```csharp
public sealed record CartDraft(int Items, decimal Subtotal);

app.MapPost("/cart/draft", (IDDKit ddKit, CartDraft draft) =>
{
    ddKit.sessionCookie.SetSession("ActiveCart", draft);
    ddKit.sessionCookie.SetCookie("Theme", "dark", new CookieOptions
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Lax
    });

    var restored = ddKit.sessionCookie.GetSession<CartDraft>("ActiveCart");
    var theme = ddKit.sessionCookie.GetCookie("Theme");

    return Results.Ok(new { restored, theme });
});
```

*Key Notes:*
- Ensure session middleware is configured on the host when using session methods, and note that `Response.Cookies` writes `Set-Cookie` while `Request.Cookies` supplies incoming cookie values.

### 6. `ddKit.html`

Helper for HTML encoding (`Encode`) and HTML decoding (`Decode`) strings safely.

#### When to Use
- Encoding text snippets before returning or formatting HTML-sensitive strings.
- Decoding HTML-escaped entities back into plain text when processing external payloads.

#### Example
```csharp
app.MapPost("/text/html-preview", (IDDKit ddKit, string rawInput) =>
{
    string safeEncoded = ddKit.html.Encode(rawInput);
    string decodedBack = ddKit.html.Decode(safeEncoded);

    return Results.Ok(new { safeEncoded, decodedBack });
});
```

*Key Notes:*
- Encoding helps prevent accidental HTML tag injection in text payloads, while full frontend rendering should still follow framework XSS protections.

### 7. `ddKit.enums`

Utility for inspecting enum display names (`GetName`), integer values (`GetValue`), and selectable option items (`GetOptions<TEnum>`).

#### When to Use
- Building status dropdowns, filter lists, or lookup payloads for APIs and UI forms.
- Reading `[Display(Name = "...")]` or friendly labels without repeating reflection code.

#### Example
```csharp
public enum OrderStatus
{
    Pending = 1,
    Paid = 2,
    Shipped = 3
}

app.MapGet("/orders/statuses", (IDDKit ddKit, IStringLocalizer<SharedResource> localizer) =>
{
    var label = ddKit.enums.GetName(OrderStatus.Paid, localizer);
    var value = ddKit.enums.GetValue(OrderStatus.Paid);
    var localizedOptions = ddKit.enums.GetOptions(localizer);
    var options = ddKit.enums.GetOptions<OrderStatus>();

    return Results.Ok(new { label, value, localizedOptions, options });
});
```

`GetName`, `GetOptions`, and `GetList` accept an optional `IStringLocalizer`. With a localizer, the service looks up `[Display(Name = "...")]` first, then the enum member name; without one, it returns the display name or member name without localization. For example, `ddKit.enums.GetName(OrderStatus.Paid, localizer)` and `ddKit.enums.GetOptions(localizer)` return localized labels when matching resources exist.

*Key Notes:*
- Centralizing enum option generation keeps backend options and UI select controls consistent, with or without localization.

### 8. `ddKit.paging`

Safe pagination normalization (`Normalize`) and list pagination (`Paginate`) to guard against invalid page numbers or oversized page sizes.

#### When to Use
- Sanitizing `page` and `pageSize` query parameters from untrusted client requests.
- Paginating in-memory lists with consistent metadata (page index, page size, total count, items).

#### Example
```csharp
app.MapGet("/items", (IDDKit ddKit, List<string> allItems, int page = 1, int pageSize = 20) =>
{
    var window = ddKit.paging.Normalize(page, pageSize);
    var paged = ddKit.paging.Paginate(allItems, window.PageNumber, window.PageSize);

    return Results.Ok(paged);
});
```

*Key Notes:*
- Clamping `pageSize` protects endpoints from accidental huge payloads or memory spikes.

## Additional Portable Services

These services accept application-specific values from the caller instead of embedding template assumptions such as fixed claims, report locations, database providers, SMTP identities, or time-zone offsets.

### `ddKit.encoding`

Build the complete claim set in the consuming application, then pass it to the JWT utility. The utility does not add application-specific identity, role, or session claims. When `appsettings.json` contains a `JwtConfig` section with `SigningKey`, `Issuer`, `Audience`, and optional `ExpiryMinutes`, the source generator makes that section implement `IJwtConfiguration`:

```csharp
var claims = new[]
{
    new Claim("sub", userId),
    new Claim("tenant", tenantId)
};

// Generated configuration from appsettings.json
string jwt = ddKit.encoding.CreateJwtToken(claims, ddKit.appSettings.JwtConfig);

// Or pass caller-owned configuration when no generated section is used
IJwtConfiguration jwtSettings = new JwtConfiguration
{
    SigningKey = signingKey,
    Issuer = issuer,
    Audience = audience,
    ExpiryMinutes = 30
};
string customJwt = ddKit.encoding.CreateJwtToken(claims, jwtSettings);

// Validate signature, issuer, and audience while intentionally ignoring expiration
ClaimsPrincipal principal = ddKit.encoding.GetPrincipalFromExpiredToken(expiredToken, jwtSettings);
```

The signing key must contain at least 32 UTF-8 bytes. `Protect` and `Unprotect` are aliases for the existing query-protection behavior and use ASP.NET Core Data Protection. The service also provides cryptographically random numeric OTPs and Base64 refresh tokens. Keep signing keys in a secure configuration provider.

### `ddKit.email`

Compose the message, sender identity, recipients, body, and attachments in the app. A generated `SmtpConfig` section (`Host`, `Port`, `EnableSsl`, and optional authentication fields) can be passed directly; otherwise, supply `SmtpEmailOptions` or your own `ISmtpEmailConfiguration` implementation:

```csharp
using var message = new MailMessage(fromAddress, recipient, subject, htmlBody)
{
    IsBodyHtml = true
};
message.Attachments.Add(new Attachment(attachmentPath));

// Use generated appsettings configuration
await ddKit.email.SendAsync(message, ddKit.appSettings.SmtpConfig);

// Or provide caller-defined SMTP settings
await ddKit.email.SendAsync(message, new SmtpEmailOptions
{
    Host = smtpHost,
    Port = smtpPort,
    EnableSsl = true,
    Credentials = new NetworkCredential(smtpUser, smtpPassword)
});
```

The caller owns and disposes the `MailMessage` and its attachments. SMTP and message errors are surfaced to the caller.

### `ddKit.pdfReports`

Supply the RDLC file, its data sources, and the output folder. The toolkit creates a timestamped PDF name by default; an optional name can override it. A `.pdf` extension is added when missing, and existing files are preserved by generating a suffixed name.

```csharp
string pdfPath = await ddKit.pdfReports.GeneratePdfAsync(
    Path.Combine(environment.WebRootPath, "Reports", "Invoice.rdlc"),
    new[] { new ReportDataSource("InvoiceData", invoiceRows) },
    Path.Combine(environment.WebRootPath, "Downloads"),
    outputFileName: "Invoice-2026-0042");
```

### `ddKit.media`

Save uploaded files beneath the current ASP.NET Core web root and optionally remove a previous image. The service returns a web-root-relative URL and rejects paths that escape `wwwroot`:

```csharp
string imageUrl = await ddKit.media.SaveImageAsync("OrgAssets/OrgUser", uploadedImage, oldImageUrl);
bool deleted = await ddKit.media.DeleteImageAsync(imageUrl);
```

Validate the uploaded file's type and size according to your application's requirements before saving it. Media operations require a configured ASP.NET Core web root.

### `ddKit.timeZones` and `ddKit.qrCodes`

Time conversion requires the caller to choose the appropriate `TimeZoneInfo`; QR generation accepts arbitrary text and a sizing choice:

```csharp
DateTimeOffset localTime = ddKit.timeZones.FromUtc(DateTimeOffset.UtcNow, userTimeZone);
string qrDataUri = ddKit.qrCodes.CreatePngDataUri("https://example.com", pixelsPerModule: 12);
```

### 9. `ddKit.json`

Consistent JSON serialization and deserialization helper (`Serialize`, `Deserialize<T>`, `DeserializeList<T>`).

#### When to Use
- Serializing models into JSON strings or deserializing single objects and typed lists across services.
- Keeping JSON formatting and options consistent without repeating `JsonSerializerOptions` boilerplate.

#### Example
```csharp
public sealed record ProductItem(int Id, string Name);

app.MapPost("/json/roundtrip", (IDDKit ddKit, List<ProductItem> items) =>
{
    string json = ddKit.json.Serialize(items);
    List<ProductItem> roundTripped = ddKit.json.DeserializeList<ProductItem>(json);

    return Results.Ok(new { length = json.Length, count = roundTripped.Count });
});
```

*Key Notes:*
- Ideal for lightweight payload conversion, logs, and helper-level serialization alongside typed `appSettings` and `env` persistence.