using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;


namespace DDKit;

/// <summary>Default implementation of <see cref="ISessionCookieService"/>.</summary>
public sealed class SessionCookieService : ISessionCookieService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IJsonService _jsonService;

    /// <summary>Initializes a new instance of the <see cref="SessionCookieService"/> class.</summary>
    /// <param name="httpContextAccessor">Accessor for the current HTTP context.</param>
    /// <param name="jsonService">Service used to serialize session values.</param>
    public SessionCookieService(IHttpContextAccessor httpContextAccessor, IJsonService jsonService)
    {
        _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        _jsonService = jsonService ?? throw new ArgumentNullException(nameof(jsonService));
    }

    private HttpContext RequiredContext =>
        _httpContextAccessor.HttpContext ?? throw new InvalidOperationException("No active HttpContext is available.");

    /// <inheritdoc />
    public void SetSession<T>(string key, T value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        var session = _httpContextAccessor.HttpContext?.Session
        ?? throw new InvalidOperationException("Session is not available for the current HTTP context.");

        if (value is null)
        {
            session.Remove(key);
            return;
        }


        string json = _jsonService.Serialize(value);
        RequiredContext.Session.Set(key, Encoding.UTF8.GetBytes(json));
    }

    /// <inheritdoc />
    public T? GetSession<T>(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (!RequiredContext.Session.TryGetValue(key, out byte[]? bytes) || bytes is null || bytes.Length == 0)
            return default;

        string json = Encoding.UTF8.GetString(bytes);
        return _jsonService.Deserialize<T>(json);
    }

    /// <inheritdoc />
    public void RemoveSession(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        RequiredContext.Session.Remove(key);
    }

    /// <inheritdoc />
    public void SetCookie(string name, string value, CookieOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        RequiredContext.Response.Cookies.Append(name, value, options ?? new CookieOptions());
    }

    /// <inheritdoc />
    public string? GetCookie(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return RequiredContext.Request.Cookies.TryGetValue(name, out string? val) ? val : null;
    }

    /// <inheritdoc />
    public void DeleteCookie(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        RequiredContext.Response.Cookies.Delete(name);
    }
}

/// <summary>
/// Default implementation of <see cref="IHtmlCodecService"/> backed by
/// <see cref="WebUtility"/> and <see cref="IDataProtector"/>.
/// </summary>
public sealed class HtmlCodecService : IHtmlCodecService
{
    private const string ProtectorPurpose = "HtmlCodecService.QueryString.v1";
    private readonly IDataProtector _protector;

    /// <summary>
    /// Initializes a new instance of the <see cref="HtmlCodecService"/> class.
    /// </summary>
    /// <param name="dataProtectionProvider">
    /// The Data Protection provider registered in the consuming application's DI container.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="dataProtectionProvider"/> is <see langword="null"/>.
    /// </exception>
    public HtmlCodecService(IDataProtectionProvider dataProtectionProvider)
    {
        ArgumentNullException.ThrowIfNull(dataProtectionProvider);
        _protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
    }

    /// <inheritdoc />
    public string FormatHTML(string? input)
        => string.IsNullOrEmpty(input) ? string.Empty : WebUtility.HtmlEncode(input);

    /// <inheritdoc />
    public string ParseHTML(string? input)
        => string.IsNullOrEmpty(input) ? string.Empty : WebUtility.HtmlDecode(input);

    /// <inheritdoc />
    public string FormatURL(string? input)
        => string.IsNullOrEmpty(input) ? string.Empty : WebUtility.UrlEncode(input);

    /// <inheritdoc />
    public string ParseURL(string? input)
        => string.IsNullOrEmpty(input) ? string.Empty : WebUtility.UrlDecode(input);

    /// <inheritdoc />
    public string ProtectQuery(string? input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        byte[] plainBytes = Encoding.UTF8.GetBytes(input);
        byte[] protectedBytes = _protector.Protect(plainBytes);
        return WebEncoders.Base64UrlEncode(protectedBytes);
    }

    /// <inheritdoc />
    public string UnprotectQuery(string? input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        byte[] protectedBytes = WebEncoders.Base64UrlDecode(input);
        byte[] plainBytes = _protector.Unprotect(protectedBytes);
        return Encoding.UTF8.GetString(plainBytes);
    }
}
/// <summary>Default implementation of <see cref="IEnumService"/>.</summary>
public sealed class EnumService : IEnumService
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
    /// otherwise the <see cref="DisplayAttribute.Name"/> value or the enum member name.
    /// </returns>
    public string GetName<TEnum>(TEnum value, IStringLocalizer? localizer = null)
        where TEnum : struct, Enum
    {
        string memberName = value.ToString();
        var displayAttr = typeof(TEnum)
            .GetMember(memberName)
            .FirstOrDefault()
            ?.GetCustomAttribute<DisplayAttribute>();

        // Read Name directly so ResourceType lookup issues don't throw unexpectedly
        string keyOrDisplay = displayAttr?.Name ?? memberName;

        if (localizer is null)
            return keyOrDisplay;

        // 1. Check by key from [Display(Name = "...")] or member name
        var localized = localizer[keyOrDisplay];
        if (!localized.ResourceNotFound && !string.IsNullOrEmpty(localized.Value))
            return localized.Value;

        // 2. Fallback to member name if [Display(Name)] differed and wasn't found
        if (!string.Equals(keyOrDisplay, memberName, StringComparison.Ordinal))
        {
            var byMember = localizer[memberName];
            if (!byMember.ResourceNotFound && !string.IsNullOrEmpty(byMember.Value))
                return byMember.Value;
        }

        return keyOrDisplay;
    }

    /// <summary>
    /// Gets the underlying integer value of the specified enum member.
    /// </summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="value">The enum value to convert.</param>
    /// <returns>The <see cref="int"/> representation of <paramref name="value"/>.</returns>
    public int GetValue<TEnum>(TEnum value) where TEnum : struct, Enum
        => Convert.ToInt32(value);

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
    public IReadOnlyList<EnumOption> GetOptions<TEnum>(
        IStringLocalizer? localizer = null,
        params TEnum[] exclude) where TEnum : struct, Enum
    {
        var excludeSet = exclude is { Length: > 0 }
            ? new HashSet<TEnum>(exclude)
            : null;

        var values = Enum.GetValues<TEnum>();
        var options = new List<EnumOption>(values.Length);

        foreach (var item in values)
        {
            if (excludeSet is not null && excludeSet.Contains(item))
                continue;

            options.Add(new EnumOption(
                Value: GetValue(item),
                Name: item.ToString(),
                DisplayName: GetName(item, localizer)));
        }

        return options;
    }

    /// <summary>
    /// Builds a list of <see cref="SelectListItem"/> items for <typeparamref name="TEnum"/>,
    /// with optional localization and exclusion of specific enum values as SelectListItem.
    /// </summary>
    public IEnumerable<SelectListItem> GetList<TEnum>(
        IStringLocalizer? localizer = null,
        params TEnum[] exclude) where TEnum : struct, Enum
    {
        var excludeSet = exclude is { Length: > 0 }
            ? new HashSet<TEnum>(exclude)
            : null;

        var values = Enum.GetValues<TEnum>();
        var options = new List<SelectListItem>(values.Length);

        foreach (var item in values)
        {
            if (excludeSet is not null && excludeSet.Contains(item))
                continue;

            options.Add(new SelectListItem(
                value: GetValue(item).ToString(),
                text: GetName(item, localizer)));
        }

        return options;
    }
}

/// <summary>Default implementation of <see cref="IPagingService"/>.</summary>
public sealed class PagingService : IPagingService
{
    private readonly int _defaultPageSize;
    private readonly int _maxPageSize;

    /// <summary>Initializes a new instance of the <see cref="PagingService"/> class.</summary>
    /// <param name="defaultPageSize">The page size used when a request specifies a nonpositive size.</param>
    /// <param name="maxPageSize">The maximum page size accepted by the service.</param>
    public PagingService(int defaultPageSize = 10, int maxPageSize = 100)
    {
        _defaultPageSize = Math.Max(1, defaultPageSize);
        _maxPageSize = Math.Max(_defaultPageSize, maxPageSize);
    }

    /// <inheritdoc />
    public PageWindow Normalize(int pageNumber, int pageSize, int? maxPageSize = null)
    {
        int cap = Math.Max(1, maxPageSize ?? _maxPageSize);
        int normalizedPage = pageNumber < 1 ? 1 : pageNumber;
        int normalizedSize = pageSize < 1 ? _defaultPageSize : Math.Min(pageSize, cap);
        int skip = (normalizedPage - 1) * normalizedSize;

        return new PageWindow(normalizedPage, normalizedSize, skip, normalizedSize);
    }

    /// <inheritdoc />
    public PagedResult<T> Paginate<T>(IEnumerable<T> source, int pageNumber = 1, int pageSize = 10)
    {
        ArgumentNullException.ThrowIfNull(source);

        var window = Normalize(pageNumber, pageSize);
        var material = source as ICollection<T> ?? source.ToList();
        int totalCount = material.Count;
        int totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)window.Take);

        var items = material
            .Skip(window.Skip)
            .Take(window.Take)
            .ToList();

        return new PagedResult<T>(items, window.PageNumber, window.Take, totalCount, totalPages);
    }
}

/// <summary>Default implementation of <see cref="IJsonService"/>.</summary>
public sealed class JsonService : IJsonService
{
    private static readonly JsonSerializerOptions DefaultOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <inheritdoc />
    public string Serialize<T>(T value, JsonSerializerOptions? options = null)
        => JsonSerializer.Serialize(value, options ?? DefaultOptions);

    /// <inheritdoc />
    public T? Deserialize<T>(string json, JsonSerializerOptions? options = null)
    {
        if (string.IsNullOrWhiteSpace(json))
            return default;

        return JsonSerializer.Deserialize<T>(json, options ?? DefaultOptions);
    }

    /// <inheritdoc />
    public List<T> DeserializeList<T>(string json, JsonSerializerOptions? options = null)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new List<T>();

        return JsonSerializer.Deserialize<List<T>>(json, options ?? DefaultOptions) ?? new List<T>();
    }
}