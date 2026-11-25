using System.ComponentModel.DataAnnotations;
using System.Data;
using DDKit;
using DDKit.Generated;
using Microsoft.AspNetCore.Mvc;


var builder = WebApplication.CreateBuilder(args);

// Required when using sessionCookie.SetSession / GetSession
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();

builder.Services.AddDDKit(builder.Configuration);

var app = builder.Build();

app.UseSession();

using var scope = app.Services.CreateScope();
var resolvedDdKit = scope.ServiceProvider.GetService<IDDKit<GeneratedAppSettingsSection, GeneratedEnvSection>>();
Console.WriteLine($"IDDKit auto-registered: {resolvedDdKit is not null}");

//// 1. Typed appSettings + env (source-generated from appsettings.json and .env)
app.MapGet("/ddkit/config", (IDDKit<GeneratedAppSettingsSection, GeneratedEnvSection> ddKit) =>
{
    return Results.Ok(new
    {
        appName = ddKit.appSettings.AppName,
        enableNewCheckout = ddKit.appSettings.Features.EnableNewCheckout,
        hasStripeKey = !string.IsNullOrWhiteSpace(ddKit.env.STRIPE_SECRET_KEY)
    });
});

//// 2. Persist updated appSettings & .env values back to disk
app.MapPost("/ddkit/config/persist", async (IDDKit<GeneratedAppSettingsSection, GeneratedEnvSection> ddKit, [FromBody] ConfigUpdateRequest req) =>
{
    if (!string.IsNullOrWhiteSpace(req.AppName))
    {
        ddKit.appSettings.AppName = req.AppName;
    }

    if (req.EnableNewCheckout.HasValue)
    {
        ddKit.appSettings.Features.EnableNewCheckout = req.EnableNewCheckout.Value;
    }

    if (!string.IsNullOrWhiteSpace(req.StripeSecretKey))
    {
        ddKit.env.STRIPE_SECRET_KEY = req.StripeSecretKey;
    }

    await ddKit.SaveAppSettingsAsync();
    await ddKit.SaveEnvAsync();

    return Results.Ok(new { saved = true, appName = ddKit.appSettings.AppName });
});

// 3. dataTable, mapper, html, enums, paging, and json helpers
app.MapGet("/ddkit/helpers", (IDDKit ddKit) =>
{
    // dataTable: typed rows -> DataTable -> typed list
    var sourceOrders = new List<OrderItem>
    {
        new(101, "Port Container A", 450.00m, OrderStatus.Paid,"test field"),
        new(102, "Port Container B", 820.50m, OrderStatus.Pending,"..."),
        new(103, "Port Container C", 190.25m, OrderStatus.Shipped,"66")
    };


    DataTable table = ddKit.dataTable.ToDataTable(sourceOrders, "Orders");
    List<OrderItem> hydratedOrders = ddKit.dataTable.ToList<OrderItem>(table);

    // mapper: DTO -> model & collection mapping
    var dto = new OrderDto(104, "Port Container D", 310.00m, OrderStatus.Paid,"TestStatus");
    OrderItem mappedSingle = ddKit.mapper.Map<OrderDto, OrderItem>(dto);
    List<OrderItem> mappedList = ddKit.mapper.MapList<OrderDto, OrderItem>([dto]);

    // html: encode & decode
    string encoded = ddKit.html.Encode("<b>5 > 3 & \"ok\"</b>");
    string decoded = ddKit.html.Decode(encoded);

    // enums: display name, value, and options
    string statusName = ddKit.enums.GetName(OrderStatus.Shipped);
    int statusValue = ddKit.enums.GetValue(OrderStatus.Shipped);
    var statusOptions = ddKit.enums.GetOptions<OrderStatus>();

    // paging: normalize invalid inputs & paginate collection
    var normalizedWindow = ddKit.paging.Normalize(pageNumber: 0, pageSize: 250);
    var pagedOrders = ddKit.paging.Paginate(hydratedOrders, pageNumber: 1, pageSize: 2);

    // json: serialize & deserialize single item and list
    string jsonPayload = ddKit.json.Serialize(mappedSingle);
    OrderItem? deserializedSingle = ddKit.json.Deserialize<OrderItem>(jsonPayload);
    List<OrderItem> deserializedList = ddKit.json.DeserializeList<OrderItem>(ddKit.json.Serialize(mappedList));

    return Results.Ok(new
    {
        //dataTableCount = hydratedOrders.Count,
        //mappedId = mappedSingle.Id,
        //mappedListCount = deserializedList.Count,
        getmappedlist= deserializedList,
        //html = new { encoded, decoded },
        //enums = new { statusName, statusValue, statusOptions },
        //paging = new { normalizedWindow, pagedOrders },
        //json = new { jsonPayload, deserializedId = deserializedSingle?.Id }
    });
});

// 4. sessionCookie: session state + HTTP cookies
app.MapPost("/ddkit/session-cookie", (IDDKit ddKit) =>
{
    var draft = new SessionDraft("user-42", "dark");
    ddKit.sessionCookie.SetSession("CurrentDraft", draft);
    var loadedDraft = ddKit.sessionCookie.GetSession<SessionDraft>("CurrentDraft");

    ddKit.sessionCookie.SetCookie("DDKit_Theme", "dark", new CookieOptions
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        Path = "/"
    });

    string? requestCookie = ddKit.sessionCookie.GetCookie("DDKit_Theme");

    return Results.Ok(new
    {
        loadedDraft,
        requestCookie,
        note = "On a real browser or TestServer, subsequent requests send DDKit_Theme back in Request.Cookies."
    });
});

app.Run();

public enum OrderStatus
{
    Pending = 1,
    Paid = 2,
    [Display(Name = "Out for Delivery")]
    Shipped = 3
}

public sealed record OrderDto(int Id, string Title, decimal Amount, OrderStatus Status, string? statusName = null);

public sealed class OrderItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public OrderStatus Status { get; set; }
    public string? TestField { get; set; }
    public OrderItem() { }
    public OrderItem(int id, string title, decimal amount, OrderStatus status, string? testField    )
    {
        Id = id;
        Title = title;
        Amount = amount;
        Status = status;
        TestField = testField;
    }
}

public sealed record SessionDraft(string UserId, string Theme);

public sealed record ConfigUpdateRequest(string? AppName, bool? EnableNewCheckout, string? StripeSecretKey);