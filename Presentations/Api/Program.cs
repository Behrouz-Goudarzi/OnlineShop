using OnlineShop.Api;
using OnlineShop.Api.Infrastructure;
using OnlineShop.Api.Infrastructure.Seeding;
using OnlineShop.Api.Infrastructure.Security;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;
using OnlineShop.Services.Identity;
using OnlineShop.Services.Catalog.Seeding;
using OnlineShop.Shared.Seedwork.Web;
using System.Net;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddSwaggerGen(options => options.CustomSchemaIds(type => type.FullName?.Replace('+', '.') ?? type.Name));
builder.Host.UseSerilog((_, _, loggerConfiguration) => loggerConfiguration
    // Serilog owns the console sink here, so Logging:LogLevel in appsettings.json is not consulted.
    // These overrides mirror that configuration; without them every EF command is printed, which
    // floods the Visual Studio output window and makes start/stop feel unresponsive.
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console());
builder.Services.AddApiServices(builder.Configuration, builder.Environment);
builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(builder.Configuration.GetValue("Hsts:MaxAgeDays", 365));
    options.IncludeSubDomains = builder.Configuration.GetValue("Hsts:IncludeSubDomains", true);
    options.Preload = builder.Configuration.GetValue("Hsts:Preload", false);
});

// A remote database makes the default 30s graceful-shutdown window look like a hang when the
// debugger stops the app. Development gets a short, predictable stop; other environments keep
// the framework default so in-flight requests can drain.
if (builder.Environment.IsDevelopment())
{
    builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = TimeSpan.FromSeconds(5));
}

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Only proxies listed in configuration may supply X-Forwarded-*; otherwise a client could
    // spoof its IP and bypass per-IP rate limits. The framework defaults to loopback.
    if (!builder.Configuration.GetValue("ForwardedHeaders:TrustAll", false))
    {
        foreach (var proxy in builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
            if (IPAddress.TryParse(proxy, out var address))
                options.KnownProxies.Add(address);

        foreach (var network in builder.Configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() ?? [])
            if (System.Net.IPNetwork.TryParse(network, out var parsed))
                options.KnownIPNetworks.Add(parsed);

        return;
    }

    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

// همه‌ی DbContextهای ثبت‌شده (۱۲ دیتابیس) را پیدا می‌کنیم تا هنگام استارت مایگریت شوند.
await StartupMigrationPolicy.RunIfAllowedAsync(app.Configuration, app.Environment, async () =>
{
    var dbContextTypes = builder.Services
        .Where(descriptor => descriptor.ServiceType.IsClass && typeof(DbContext).IsAssignableFrom(descriptor.ServiceType))
        .Select(descriptor => descriptor.ServiceType)
        .Distinct()
        .ToArray();

    using var migrationScope = app.Services.CreateScope();
    foreach (var dbContextType in dbContextTypes)
    {
        var context = (DbContext)migrationScope.ServiceProvider.GetRequiredService(dbContextType);
        await context.Database.MigrateAsync();
    }
});

// سید نقش‌ها و (در صورت تنظیم) کاربر ادمین در همه‌ی محیط‌ها اجرا می‌شود؛ کاربران دمو فقط با Seed:CreateDemoUsers.
using (var identityScope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(identityScope.ServiceProvider);
}

// کاتالوگ و محتوای واقعی فروشگاه فقط با Seed:StorefrontContent و یک‌بار (نسخه‌دار) جایگزین می‌شود.
using (var seedScope = app.Services.CreateScope())
{
    await StorefrontDataSeeder.RunAsync(seedScope.ServiceProvider, app.Configuration, app.Logger);
}

// §10: محصولاتی که پیش از افزودن ستون slug ساخته شده‌اند، نشانی خوانا می‌گیرند (idempotent).
await ProductSlugBackfill.RunAsync(app.Services, app.Logger);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "OnlineShop API v1"));
}

app.UseSecurityHeaders(app.Environment.IsDevelopment());
app.UseExceptionHandler();
app.UseForwardedHeaders();
// Development already serves HTTPS through the launch profile; redirecting there only adds a
// dev-certificate dependency and breaks the plain http profile the storefront clients cannot use.
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
// CORS must run before static files so uploaded media is readable from the storefront origin;
// the story viewer draws those images on a canvas to export a shareable frame.
app.UseCors("WebApp");
app.UseRateLimiter();
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/api/auth"),
    branch => branch.Use(async (context, next) =>
    {
        context.Response.Headers.CacheControl = "no-store";
        await next();
    }));
app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = SecurityHeaders.ApplyStaticFileHeaders });

// Uploaded media under /Uploads is public read by design: the storefront, the back office and the
// story-frame export all load it from a different origin. UseStaticFiles already serves the files
// anonymously, but a request for a file that is not there falls through to the fallback
// authorization policy and is answered 401 — which reads as "this folder is protected" and sends
// everyone hunting for folder permissions when the real answer is a plain 404. Terminating here
// keeps the fallback policy intact for everything that is not media.
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/Uploads"),
    branch => branch.Run(context =>
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return Task.CompletedTask;
    }));

// A story clip may reach 50 MB while Kestrel's default body limit is 30 MB. Only the admin upload
// routes get the larger ceiling, so the rest of the API keeps the stricter default.
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/api/admin/uploads"),
    branch => branch.Use(async (context, next) =>
    {
        if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
            limit.MaxRequestBodySize = MediaUploadPolicy.MaxBytes + (1024 * 1024);
        await next();
    }));

app.UseAuthentication();
// A read-only impersonation token may read but never write (§12). This runs after authentication
// so the marker claim is on the principal, and before authorization so the refusal is immediate.
app.UseMiddleware<OnlineShop.Api.Infrastructure.Security.ImpersonationGuard>();
app.UseAuthorization();
app.MapHealthChecks("/health/live").AllowAnonymous();
// Records successful back-office mutations (D-19). It runs after authorization so the actor
// is known, and before endpoint mapping so the response status is available afterwards.
app.UseMiddleware<OnlineShop.Api.Infrastructure.Audit.AuditTrailMiddleware>();
app.MapApiEndpoints();

app.Run();

// §13: the integration tests host the real API. A partial Program makes the minimal-host entry
// point visible to WebApplicationFactory<Program> without changing how the app runs.
public partial class Program;

