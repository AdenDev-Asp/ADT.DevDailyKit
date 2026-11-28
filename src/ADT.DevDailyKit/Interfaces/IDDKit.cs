using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.Data;
using System.Net;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DDKit;

/// <summary>
/// Provides access to configuration and the helper services registered by DevDailyKit.
/// </summary>
public interface IDDKit
{
    /// <summary>Gets the generated <c>appsettings.json</c> configuration section.</summary>
    IDDKitAppSettingsSection appSettings { get; }

    /// <summary>Gets the generated environment configuration section.</summary>
    IDDKitEnvSection env { get; }

    // Data, mapping, and serialization
    /// <summary>Gets the service for converting between <see cref="DataTable"/> and object lists.</summary>
    IDataTableService dataTable { get; }

    /// <summary>Gets the service for mapping object properties.</summary>
    IMappingService mapper { get; }

    /// <summary>Gets the service for normalizing and applying pagination.</summary>
    IPagingService paging { get; }

    /// <summary>Gets the service for JSON serialization and deserialization.</summary>
    IJsonService json { get; }

    // Web and localization
    /// <summary>Gets the service for accessing the current request's session and cookies.</summary>
    ISessionCookieService sessionCookie { get; }

    /// <summary>Gets the service for HTML encoding and decoding.</summary>
    IHtmlCodecService html { get; }

    /// <summary>Gets the service for reading enum names, values, and options.</summary>
    IEnumService enums { get; }

    // Security and encoding
    /// <summary>Gets the service for creating JWTs, protecting values, and generating secure random tokens.</summary>
    IEncodingUtilityService encoding { get; }

    // Communication and reporting
    /// <summary>Gets the service for sending caller-composed SMTP messages.</summary>
    IEmailService email { get; }

    /// <summary>Gets the service for generating PDFs from RDLC reports.</summary>
    IPdfReportService pdfReports { get; }

    // Media and general utilities
    /// <summary>Gets the service for storing and deleting files in the application's web root.</summary>
    IMediaService media { get; }

    /// <summary>Gets the service for caller-selected time-zone conversions.</summary>
    ITimeZoneService timeZones { get; }

    /// <summary>Gets the service for generating QR codes.</summary>
    IQrCodeService qrCodes { get; }

    /// <summary>Persists the current appsettings values.</summary>
    /// <param name="cancellationToken">A token used to cancel the persistence operation.</param>
    /// <returns>A task that represents the asynchronous save operation.</returns>
    Task SaveAppSettingsAsync(CancellationToken cancellationToken = default);

    /// <summary>Persists the current environment values.</summary>
    /// <param name="cancellationToken">A token used to cancel the persistence operation.</param>
    /// <returns>A task that represents the asynchronous save operation.</returns>
    Task SaveEnvAsync(CancellationToken cancellationToken = default);

    /// <summary>Reloads configuration values from the configuration provider, <c>appsettings.json</c>, and <c>.env</c>.</summary>
    /// <param name="cancellationToken">A token used to cancel the reload operation.</param>
    /// <returns>A task that represents the asynchronous reload operation.</returns>
    Task ReloadAsync(CancellationToken cancellationToken = default);
}

/// <summary>Provides the strongly typed generated configuration sections with the standard toolkit services.</summary>
/// <typeparam name="TAppSettings">The consumer application's generated appsettings section type.</typeparam>
/// <typeparam name="TEnv">The consumer application's generated environment section type.</typeparam>
public interface IDDKit<TAppSettings, TEnv> : IDDKit
    where TAppSettings : IDDKitAppSettingsSection
    where TEnv : IDDKitEnvSection
{
    /// <summary>Gets the strongly typed generated appsettings section.</summary>
    new TAppSettings appSettings { get; }

    /// <summary>Gets the strongly typed generated environment section.</summary>
    new TEnv env { get; }
}

/// <summary>Default implementation of <see cref="IDDKit"/>.</summary>
public class DDKitRoot : IDDKit
{
    private readonly Func<IDDKitAppSettingsSection, CancellationToken, Task> _persistAppSettingsAsync;
    private readonly Func<IDDKitEnvSection, CancellationToken, Task> _persistEnvAsync;
    private readonly Func<CancellationToken, Task> _reloadAsync;

    /// <summary>Initializes a new instance of the <see cref="DDKitRoot"/> class.</summary>
    /// <param name="appSettings">The generated appsettings configuration.</param>
    /// <param name="env">The generated environment configuration.</param>
    /// <param name="dataTable">The data table conversion service.</param>
    /// <param name="mapper">The object mapping service.</param>
    /// <param name="sessionCookie">The session and cookie service.</param>
    /// <param name="html">The HTML encoding service.</param>
    /// <param name="enums">The enum helper service.</param>
    /// <param name="paging">The pagination service.</param>
    /// <param name="json">The JSON serialization service.</param>
    /// <param name="email">The SMTP email service.</param>
    /// <param name="pdfReports">The RDLC PDF rendering service.</param>
    /// <param name="encoding">The token and encoding utility service.</param>
    /// <param name="timeZones">The time-zone conversion service.</param>
    /// <param name="qrCodes">The QR code generation service.</param>
    /// <param name="media">The web-root media service.</param>
    /// <param name="persistAppSettingsAsync">Optional callback used to persist appsettings.</param>
    /// <param name="persistEnvAsync">Optional callback used to persist environment values.</param>
    /// <param name="reloadAsync">Optional callback used to reload configuration values.</param>
    public DDKitRoot(
        IDDKitAppSettingsSection appSettings,
        IDDKitEnvSection env,
        IDataTableService dataTable,
        IMappingService mapper,
        ISessionCookieService sessionCookie,
        IHtmlCodecService html,
        IEnumService enums,
        IPagingService paging,
        IJsonService json,
        IEmailService email,
        IPdfReportService pdfReports,
        IEncodingUtilityService encoding,
        ITimeZoneService timeZones,
        IQrCodeService qrCodes,
        IMediaService media,
        Func<IDDKitAppSettingsSection, CancellationToken, Task>? persistAppSettingsAsync = null,
        Func<IDDKitEnvSection, CancellationToken, Task>? persistEnvAsync = null,
        Func<CancellationToken, Task>? reloadAsync = null)
    {
        this.appSettings = appSettings ?? throw new ArgumentNullException(nameof(appSettings));
        this.env = env ?? throw new ArgumentNullException(nameof(env));
        this.dataTable = dataTable ?? throw new ArgumentNullException(nameof(dataTable));
        this.mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        this.sessionCookie = sessionCookie ?? throw new ArgumentNullException(nameof(sessionCookie));
        this.html = html ?? throw new ArgumentNullException(nameof(html));
        this.enums = enums ?? throw new ArgumentNullException(nameof(enums));
        this.paging = paging ?? throw new ArgumentNullException(nameof(paging));
        this.json = json ?? throw new ArgumentNullException(nameof(json));
        this.email = email ?? throw new ArgumentNullException(nameof(email));
        this.pdfReports = pdfReports ?? throw new ArgumentNullException(nameof(pdfReports));
        this.encoding = encoding ?? throw new ArgumentNullException(nameof(encoding));
        this.timeZones = timeZones ?? throw new ArgumentNullException(nameof(timeZones));
        this.qrCodes = qrCodes ?? throw new ArgumentNullException(nameof(qrCodes));
        this.media = media ?? throw new ArgumentNullException(nameof(media));

        _persistAppSettingsAsync = persistAppSettingsAsync ?? ((_, _) => Task.CompletedTask);
        _persistEnvAsync = persistEnvAsync ?? ((_, _) => Task.CompletedTask);
        _reloadAsync = reloadAsync ?? (_ => Task.CompletedTask);
    }

    /// <inheritdoc />
    public IDDKitAppSettingsSection appSettings { get; }

    /// <inheritdoc />
    public IDDKitEnvSection env { get; }

    /// <inheritdoc />
    public IDataTableService dataTable { get; }

    /// <inheritdoc />
    public IMappingService mapper { get; }

    /// <inheritdoc />
    public ISessionCookieService sessionCookie { get; }

    /// <inheritdoc />
    public IHtmlCodecService html { get; }

    /// <inheritdoc />
    public IEnumService enums { get; }

    /// <inheritdoc />
    public IPagingService paging { get; }

    /// <inheritdoc />
    public IJsonService json { get; }

    /// <inheritdoc />
    public IEmailService email { get; }

    /// <inheritdoc />
    public IPdfReportService pdfReports { get; }

    /// <inheritdoc />
    public IEncodingUtilityService encoding { get; }

    /// <inheritdoc />
    public ITimeZoneService timeZones { get; }

    /// <inheritdoc />
    public IQrCodeService qrCodes { get; }

    /// <inheritdoc />
    public IMediaService media { get; }

    /// <inheritdoc />
    public Task SaveAppSettingsAsync(CancellationToken cancellationToken = default)
        => _persistAppSettingsAsync(appSettings, cancellationToken);

    /// <inheritdoc />
    public Task SaveEnvAsync(CancellationToken cancellationToken = default)
        => _persistEnvAsync(env, cancellationToken);

    /// <inheritdoc />
    public Task ReloadAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return _reloadAsync(cancellationToken);
    }
}

/// <summary>Default implementation exposing the consumer's generated section types.</summary>
/// <typeparam name="TAppSettings">The consumer application's generated appsettings section type.</typeparam>
/// <typeparam name="TEnv">The consumer application's generated environment section type.</typeparam>
public sealed class DDKitRoot<TAppSettings, TEnv> : DDKitRoot, IDDKit<TAppSettings, TEnv>
    where TAppSettings : IDDKitAppSettingsSection
    where TEnv : IDDKitEnvSection
{
    /// <summary>Initializes a new instance of the typed <see cref="DDKitRoot{TAppSettings, TEnv}"/> class.</summary>
    /// <param name="appSettings">The consumer application's generated appsettings section.</param>
    /// <param name="env">The consumer application's generated environment section.</param>
    /// <param name="dataTable">The data table conversion service.</param>
    /// <param name="mapper">The object mapping service.</param>
    /// <param name="sessionCookie">The session and cookie service.</param>
    /// <param name="html">The HTML encoding service.</param>
    /// <param name="enums">The enum helper service.</param>
    /// <param name="paging">The pagination service.</param>
    /// <param name="json">The JSON serialization service.</param>
    /// <param name="email">The SMTP email service.</param>
    /// <param name="pdfReports">The RDLC PDF rendering service.</param>
    /// <param name="encoding">The token and encoding utility service.</param>
    /// <param name="timeZones">The time-zone conversion service.</param>
    /// <param name="qrCodes">The QR code generation service.</param>
    /// <param name="media">The web-root media service.</param>
    /// <param name="persistAppSettingsAsync">Callback used to persist appsettings.</param>
    /// <param name="persistEnvAsync">Callback used to persist environment values.</param>
    /// <param name="reloadAsync">Callback used to reload configuration values.</param>
    public DDKitRoot(
        TAppSettings appSettings,
        TEnv env,
        IDataTableService dataTable,
        IMappingService mapper,
        ISessionCookieService sessionCookie,
        IHtmlCodecService html,
        IEnumService enums,
        IPagingService paging,
        IJsonService json,
        IEmailService email,
        IPdfReportService pdfReports,
        IEncodingUtilityService encoding,
        ITimeZoneService timeZones,
        IQrCodeService qrCodes,
        IMediaService media,
        Func<IDDKitAppSettingsSection, CancellationToken, Task> persistAppSettingsAsync,
        Func<IDDKitEnvSection, CancellationToken, Task> persistEnvAsync,
        Func<CancellationToken, Task> reloadAsync)
        : base(appSettings, env, dataTable, mapper, sessionCookie, html, enums, paging, json,
            email, pdfReports, encoding, timeZones, qrCodes, media,
            persistAppSettingsAsync, persistEnvAsync, reloadAsync)
    {
        TypedAppSettings = appSettings;
        TypedEnv = env;
    }

    private TAppSettings TypedAppSettings { get; }
    private TEnv TypedEnv { get; }

    /// <inheritdoc />
    public new TAppSettings appSettings => TypedAppSettings;

    /// <inheritdoc />
    public new TEnv env => TypedEnv;
}

/// <summary>Converts between <see cref="DataTable"/> instances and object lists.</summary>
public interface IDataTableService
{
    /// <summary>Creates objects from the rows in a table by matching column and property names.</summary>
    /// <typeparam name="T">The object type to create.</typeparam>
    /// <param name="table">The table whose rows will be converted.</param>
    /// <returns>A list containing one object for each table row.</returns>
    List<T> ToList<T>(DataTable table) where T : new();

    /// <summary>Creates a table from the readable properties of the supplied objects.</summary>
    /// <typeparam name="T">The object type represented by the table.</typeparam>
    /// <param name="items">The objects to convert.</param>
    /// <param name="tableName">The name to assign to the resulting table.</param>
    /// <returns>A table containing the objects' readable properties and values.</returns>
    DataTable ToDataTable<T>(IEnumerable<T> items, string tableName = "Data");
}

/// <summary>Maps matching public properties between object types.</summary>
public interface IMappingService
{
    /// <summary>Creates and populates a destination object from a source object.</summary>
    /// <typeparam name="TSource">The source object type.</typeparam>
    /// <typeparam name="TDestination">The destination object type.</typeparam>
    /// <param name="source">The object to map.</param>
    /// <returns>A new destination object populated from matching source properties.</returns>
    TDestination Map<TSource, TDestination>(TSource source) where TDestination : new();

    /// <summary>Populates a destination object from a source object's matching public properties.</summary>
    /// <typeparam name="TSource">The source object type.</typeparam>
    /// <typeparam name="TDestination">The destination object type.</typeparam>
    /// <param name="source">The object whose values are mapped; a null source leaves the destination unchanged.</param>
    /// <param name="destination">The object to populate.</param>
    /// <returns>The populated destination object.</returns>
    TDestination Map<TSource, TDestination>(TSource source, TDestination destination);

    /// <summary>Maps each source item to a new destination object.</summary>
    /// <typeparam name="TSource">The source object type.</typeparam>
    /// <typeparam name="TDestination">The destination object type.</typeparam>
    /// <param name="source">The objects to map.</param>
    /// <returns>A list containing the mapped destination objects.</returns>
    List<TDestination> MapList<TSource, TDestination>(IEnumerable<TSource> source) where TDestination : new();
}

/// <summary>Reads and writes session values and response cookies for the current HTTP request.</summary>
public interface ISessionCookieService
{
    /// <summary>Serializes and stores a value in the current session.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="key">The session key.</param>
    /// <param name="value">The value to store.</param>
    void SetSession<T>(string key, T value);

    /// <summary>Reads and deserializes a value from the current session.</summary>
    /// <typeparam name="T">The expected value type.</typeparam>
    /// <param name="key">The session key.</param>
    /// <returns>The stored value, or the default value if the key is not present.</returns>
    T? GetSession<T>(string key);

    /// <summary>Removes a value from the current session.</summary>
    /// <param name="key">The session key to remove.</param>
    void RemoveSession(string key);

    /// <summary>Appends a cookie to the current response.</summary>
    /// <param name="name">The cookie name.</param>
    /// <param name="value">The cookie value.</param>
    /// <param name="options">Optional cookie settings.</param>
    void SetCookie(string name, string value, CookieOptions? options = null);

    /// <summary>Gets a cookie value from the current request.</summary>
    /// <param name="name">The cookie name.</param>
    /// <returns>The cookie value, or <see langword="null"/> if it is not present.</returns>
    string? GetCookie(string name);

    /// <summary>Deletes a cookie by appending an expired cookie to the current response.</summary>
    /// <param name="name">The cookie name to delete.</param>
    void DeleteCookie(string name);
}

/// <summary>
/// Provides formatting/escaping helpers for HTML and URLs alongside authenticated
/// protection helpers for sensitive query-string payloads.
/// </summary>
public interface IHtmlCodecService
{
    /// <summary>
    /// Encodes raw text into HTML entities (such as <c>&amp;</c>, <c>&lt;</c>, <c>&gt;</c>,
    /// and <c>&quot;</c>) so content can be embedded in HTML markup or attributes without
    /// breaking tags. This method does not encrypt or prevent tampering.
    /// </summary>
    /// <param name="input">The raw string to encode.</param>
    /// <returns>
    /// The HTML-encoded string, or <see cref="string.Empty"/> when <paramref name="input"/>
    /// is <see langword="null"/> or empty.
    /// </returns>
    string FormatHTML(string? input);

    /// <summary>
    /// Decodes HTML-encoded entities back into plain text.
    /// </summary>
    /// <param name="input">The HTML-encoded string to decode.</param>
    /// <returns>
    /// The decoded plain text, or <see cref="string.Empty"/> when <paramref name="input"/>
    /// is <see langword="null"/> or empty.
    /// </returns>
    string ParseHTML(string? input);

    /// <summary>
    /// URL-encodes a string for safe inclusion in URLs using <see cref="WebUtility.UrlEncode(string?)"/>.
    /// </summary>
    /// <param name="input">The raw string to URL-encode.</param>
    /// <returns>
    /// The URL-encoded string, or <see cref="string.Empty"/> when <paramref name="input"/>
    /// is <see langword="null"/> or empty.
    /// </returns>
    string FormatURL(string? input);

    /// <summary>
    /// Decodes a URL-encoded string back into its original text using
    /// <see cref="WebUtility.UrlDecode(string?)"/>.
    /// </summary>
    /// <param name="input">The URL-encoded string to decode.</param>
    /// <returns>
    /// The decoded string, or <see cref="string.Empty"/> when <paramref name="input"/>
    /// is <see langword="null"/> or empty.
    /// </returns>
    string ParseURL(string? input);

    /// <summary>
    /// Encrypts and signs a plain query payload using ASP.NET Core Data Protection,
    /// then formats the result as a URL-safe Base64 token.
    /// </summary>
    /// <param name="input">The plain query string or parameter payload to protect.</param>
    /// <returns>
    /// A URL-safe protected token, or <see cref="string.Empty"/> when <paramref name="input"/>
    /// is <see langword="null"/> or empty.
    /// </returns>
    string ProtectQuery(string? input);

    /// <summary>
    /// Decodes a URL-safe protected token and verifies/decrypts it using ASP.NET Core
    /// Data Protection.
    /// </summary>
    /// <param name="input">The URL-safe protected query token.</param>
    /// <returns>
    /// The original unprotected string, or <see langword="null"/> or empty when
    /// <paramref name="input"/> is <see langword="null"/> or empty.
    /// </returns>
    /// <exception cref="System.Security.Cryptography.CryptographicException">
    /// Thrown when the token has been tampered with, expired, or generated with a different key/purpose.
    /// </exception>
    /// <exception cref="FormatException">
    /// Thrown when <paramref name="input"/> is not valid Base64Url data.
    /// </exception>
    string UnprotectQuery(string? input);
}

/// <summary>
/// Provides helper methods for inspecting enum values, names, and selectable option lists
/// with optional resource localization and value exclusions.
/// </summary>
public interface IEnumService
{
    /// <summary>
    /// Gets the display name for an enum value, optionally localizing it using the supplied <paramref name="localizer"/>.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="value">The enum value to resolve.</param>
    /// <param name="localizer">
    /// Optional localizer used to translate the enum's display key or member name.
    /// When <see langword="null"/>, localization is skipped.
    /// </param>
    /// <returns>
    /// The localized string when <paramref name="localizer"/> is provided and a matching entry exists;
    /// otherwise the <see cref="System.ComponentModel.DataAnnotations.DisplayAttribute.Name"/> value or the enum member name.
    /// </returns>
    string GetName<TEnum>(TEnum value, IStringLocalizer? localizer = null)
        where TEnum : struct, Enum;

    /// <summary>
    /// Gets the underlying integer value of the specified enum member.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="value">The enum value to convert.</param>
    /// <returns>The <see cref="int"/> representation of <paramref name="value"/>.</returns>
    int GetValue<TEnum>(TEnum value) where TEnum : struct, Enum;

    /// <summary>
    /// Builds a list of <see cref="EnumOption"/> items for <typeparamref name="TEnum"/>,
    /// with optional localization and exclusion of specific enum values.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="localizer">
    /// Optional localizer used to localize each option's display name.
    /// When <see langword="null"/>, localization is skipped.
    /// </param>
    /// <param name="exclude">Enum values to omit from the returned options.</param>
    /// <returns>A read-only list of <see cref="EnumOption"/> entries for the remaining enum values.</returns>
    IReadOnlyList<EnumOption> GetOptions<TEnum>(
        IStringLocalizer? localizer = null,
        params TEnum[] exclude) where TEnum : struct, Enum;
    /// <summary>
    /// Builds a list of <see cref="EnumOption"/> items for <typeparamref name="TEnum"/>,
    /// with optional localization and exclusion of specific enum values.
    /// </summary>
    /// 
    IEnumerable<SelectListItem> GetList<TEnum>(
        IStringLocalizer? localizer = null,
        params TEnum[] exclude) where TEnum : struct, Enum;
}

/// <summary>Represents an enum value and its display labels.</summary>
/// <param name="Value">The integer representation of the enum value.</param>
/// <param name="Name">The enum member name.</param>
/// <param name="DisplayName">The display name, potentially localized.</param>
public sealed record EnumOption(int Value, string Name, string DisplayName);

/// <summary>Normalizes page requests and returns pages of items.</summary>
public interface IPagingService
{
    /// <summary>Normalizes page number and size values and calculates the item window.</summary>
    /// <param name="pageNumber">The requested one-based page number.</param>
    /// <param name="pageSize">The requested number of items per page.</param>
    /// <param name="maxPageSize">An optional upper bound overriding the configured maximum.</param>
    /// <returns>The normalized page number, size, offset, and item count.</returns>
    PageWindow Normalize(int pageNumber, int pageSize, int? maxPageSize = null);

    /// <summary>Returns a page of items from a sequence.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="source">The sequence to page.</param>
    /// <param name="pageNumber">The requested one-based page number.</param>
    /// <param name="pageSize">The requested number of items per page.</param>
    /// <returns>The selected items and pagination metadata.</returns>
    PagedResult<T> Paginate<T>(IEnumerable<T> source, int pageNumber = 1, int pageSize = 10);
}

/// <summary>Describes a normalized page request and its item range.</summary>
/// <param name="PageNumber">The normalized one-based page number.</param>
/// <param name="PageSize">The normalized number of items per page.</param>
/// <param name="Skip">The number of items preceding this page.</param>
/// <param name="Take">The number of items in the page window.</param>
public sealed record PageWindow(int PageNumber, int PageSize, int Skip, int Take);

/// <summary>Contains a page of items and its pagination metadata.</summary>
/// <typeparam name="T">The item type.</typeparam>
/// <param name="Items">The items in the page.</param>
/// <param name="PageNumber">The one-based page number.</param>
/// <param name="PageSize">The number of items per page.</param>
/// <param name="TotalCount">The total number of items in the source.</param>
/// <param name="TotalPages">The total number of pages, or zero when the source is empty.</param>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int TotalCount, int TotalPages);

/// <summary>Serializes values to JSON and deserializes JSON into objects.</summary>
public interface IJsonService
{
    /// <summary>Serializes a value to JSON.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to serialize.</param>
    /// <param name="options">Optional JSON serializer settings.</param>
    /// <returns>The serialized JSON string.</returns>
    string Serialize<T>(T value, JsonSerializerOptions? options = null);

    /// <summary>Deserializes JSON into a value.</summary>
    /// <typeparam name="T">The expected value type.</typeparam>
    /// <param name="json">The JSON text to deserialize.</param>
    /// <param name="options">Optional JSON serializer settings.</param>
    /// <returns>The deserialized value, or the default value when the JSON text is null, empty, or whitespace.</returns>
    T? Deserialize<T>(string json, JsonSerializerOptions? options = null);

    /// <summary>Deserializes a JSON array into a list.</summary>
    /// <typeparam name="T">The expected item type.</typeparam>
    /// <param name="json">The JSON text to deserialize.</param>
    /// <param name="options">Optional JSON serializer settings.</param>
    /// <returns>The deserialized items, or an empty list when the JSON text is null, empty, whitespace, or represents JSON null.</returns>
    List<T> DeserializeList<T>(string json, JsonSerializerOptions? options = null);
}