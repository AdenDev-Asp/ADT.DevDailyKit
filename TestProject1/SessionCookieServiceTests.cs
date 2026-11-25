using DDKit;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace DDKit.Tests;

public sealed class SessionCookieServiceTests
{
    [Fact]
    public void SessionMethods_SetGetRemoveAndRemoveNullValues()
    {
        var context = new DefaultHttpContext { Session = new TestSession() };
        var service = new SessionCookieService(new HttpContextAccessor { HttpContext = context }, new JsonService());

        service.SetSession("cart", new Cart { Count = 2, Name = "books" });
        Cart? loaded = service.GetSession<Cart>("cart");
        Assert.NotNull(loaded);
        Assert.Equal(2, loaded.Count);
        Assert.Equal("books", loaded.Name);

        service.SetSession<Cart?>("cart", null);
        Assert.Null(service.GetSession<Cart>("cart"));

        service.SetSession("temporary", "value");
        service.RemoveSession("temporary");
        Assert.Null(service.GetSession<string>("temporary"));
    }

    [Fact]
    public void CookieMethods_ReadRequestAndAppendOrDeleteResponseCookies()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = "theme=dark";
        var service = new SessionCookieService(new HttpContextAccessor { HttpContext = context }, new JsonService());

        Assert.Equal("dark", service.GetCookie("theme"));
        Assert.Null(service.GetCookie("missing"));

        service.SetCookie("preference", "compact", new CookieOptions { HttpOnly = true });
        Assert.Contains("preference=compact", context.Response.Headers.SetCookie.ToString());

        service.DeleteCookie("preference");
        Assert.Contains("preference=", context.Response.Headers.SetCookie.ToString());
    }

    [Fact]
    public void Methods_ValidateKeysAndRequireAnHttpContextOrSession()
    {
        var noContext = new SessionCookieService(new HttpContextAccessor(), new JsonService());
        Assert.Throws<ArgumentException>(() => noContext.GetCookie(" "));
        Assert.Throws<InvalidOperationException>(() => noContext.GetCookie("theme"));

        var noSession = new DefaultHttpContext();
        var service = new SessionCookieService(new HttpContextAccessor { HttpContext = noSession }, new JsonService());
        Assert.Throws<ArgumentException>(() => service.SetSession(" ", "value"));
        Assert.Throws<InvalidOperationException>(() => service.SetSession("key", "value"));
    }

    private sealed class Cart
    {
        public int Count { get; set; }
        public string? Name { get; set; }
    }

    private sealed class TestSession : ISession
    {
        private readonly Dictionary<string, byte[]> _values = new(StringComparer.Ordinal);

        public bool IsAvailable => true;
        public string Id => "test-session";
        public IEnumerable<string> Keys => _values.Keys;
        public void Clear() => _values.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(string key) => _values.Remove(key);
        public void Set(string key, byte[] value) => _values[key] = value.ToArray();
        public bool TryGetValue(string key, out byte[]? value)
        {
            bool found = _values.TryGetValue(key, out byte[]? stored);
            value = found ? stored!.ToArray() : null;
            return found;
        }
    }
}
