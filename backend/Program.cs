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
// fix/01 — anonymous order endpoint.
// The browser posts a bare order; the CMS write credentials live only in
// server-side configuration, so nothing sensitive ships in the JS bundle.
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

    // The default handler keeps cookies, so the login session flows into the insert.
    using var http = new HttpClient { BaseAddress = new Uri("http://localhost:8080") };
    var login = await http.PostAsJsonAsync("/api/login", new { usernameOrEmail = svcUser, password = svcPass });
    login.EnsureSuccessStatusCode();

    var res = await http.PostAsJsonAsync("/api/entities/order/insert", order);
    if (!res.IsSuccessStatusCode) return Results.StatusCode(502);
    return Results.Content(await res.Content.ReadAsStringAsync(), "application/json");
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
