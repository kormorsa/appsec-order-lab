using FormCMS;
using FormCMS.Auth.Models;
using FormCMS.Cms.Workers;
using FormCMS.Core.Auth;
using FormCMS.Infrastructure.Fts;
using FormCMS.Search.Workers;
using FormCMS.Subscriptions;
using FormCMS.Utils.ResultExt;
using FormCMS.Video.Workers;
using GraphQL.Utilities.Visitors;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        policy =>
        {
            policy.WithOrigins("http://localhost:5173") // Default Vite port
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        });
});

builder.Services.AddOutputCache();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=cms.db";
builder.Services.AddSqliteCms(connectionString, x =>
{
     x.RouteOptions.PageBaseUrl = "/page";
    x.MapCmsHomePage = false;
});

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddCmsAuth<CmsUser, IdentityRole, AppDbContext>(new AuthConfig(KeyAuthConfig: new KeyAuthConfig("apikey")));
builder.Services.AddAuditLog();

var app = builder.Build();

//ensure identity tables are created
using var scope = app.Services.CreateScope();
var ctx = scope.ServiceProvider.GetRequiredService<AppDbContext>();
await ctx.Database.EnsureCreatedAsync();

//add two default admin users
await app.EnsureCmsUser("sadmin@cms.com", "Admin1!", [Roles.Sa]).Ok();
await app.EnsureCmsUser("admin@cms.com", "Admin1!", [Roles.Admin]).Ok();

//use cms' CRUD
await app.UseCmsAsync();
app.UseCors("AllowFrontend");

// ---------------------------------------------------------------------------
// fix/02 — order access tokens.
// POST /api/orders issues an unguessable per-order token; the middleware
// below rejects collection-endpoint reads that lack a valid token, so
// sequential-ID scans (…/order/41/items, /42/items, …) die with 401.
// ---------------------------------------------------------------------------
app.MapPost("/api/orders", async (HttpRequest req) =>
{
    var order = await req.ReadFromJsonAsync<System.Text.Json.JsonElement>();
    if (!order.TryGetProperty("name", out var nameEl) || string.IsNullOrWhiteSpace(nameEl.GetString()) ||
        !order.TryGetProperty("phone", out var phoneEl) || string.IsNullOrWhiteSpace(phoneEl.GetString()) ||
        !order.TryGetProperty("items", out var itemsEl) || itemsEl.GetArrayLength() == 0)
        return Results.BadRequest("name, phone and items are required");

    var svcUser = builder.Configuration["CMS_SERVICE_USER"]
        ?? throw new InvalidOperationException("CMS_SERVICE_USER is not configured");
    var svcPass = builder.Configuration["CMS_SERVICE_PASSWORD"]
        ?? throw new InvalidOperationException("CMS_SERVICE_PASSWORD is not configured");

    using var http = new HttpClient { BaseAddress = new Uri("http://localhost:8080") };
    var login = await http.PostAsJsonAsync("/api/login", new { usernameOrEmail = svcUser, password = svcPass });
    login.EnsureSuccessStatusCode();

    var res = await http.PostAsJsonAsync("/api/entities/order/insert", order);
    if (!res.IsSuccessStatusCode) return Results.StatusCode(502);

    var payload = System.Text.Json.JsonDocument.Parse(await res.Content.ReadAsStringAsync());
    var id = payload.RootElement.GetProperty("id").GetInt32();
    var token = OrderTokens.Issue(id);
    return Results.Ok(new { id, token });
});

app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api/entities/collection/order") &&
        !OrderTokens.IsValid(context.Request.Query["t"].ToString()))
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }
    await next();
});

app.MapWhen(context =>
        !context.Request.Path.StartsWithSegments("/_content") &&
        !context.Request.Path.StartsWithSegments("/api"),
    subApp =>
    {
        subApp.UseRouting();
        subApp.UseEndpoints(endpoints =>
        {
            endpoints.MapFallbackToFile("/", $"index.html");
            endpoints.MapFallbackToFile("/{*path:nonfile}", $"index.html");
        });
    });

app.Run();

/// <summary>In-memory store for order-bound access tokens (lab scale).</summary>
static class OrderTokens
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> ByToken = new();

    public static string Issue(int orderId)
    {
        var token = Guid.NewGuid().ToString("N");
        ByToken[token] = orderId;
        return token;
    }

    public static bool IsValid(string token) => !string.IsNullOrEmpty(token) && ByToken.ContainsKey(token);
}
