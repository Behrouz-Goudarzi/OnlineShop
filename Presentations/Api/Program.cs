using OnlineShop.Api;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;
using OnlineShop.Services.Identity;
using OnlineShop.Shared.Seedwork.Web;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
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
    // Plesk/IIS هدر X-Forwarded-* را خودش ست می‌کند؛ لیست پیش‌فرض شبکه‌ها باید پاک شود تا اعمال شود.
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

// همه‌ی DbContextهای ثبت‌شده (۱۲ دیتابیس) را پیدا می‌کنیم تا هنگام استارت مایگریت شوند.
var dbContextTypes = builder.Services
    .Where(descriptor => descriptor.ServiceType.IsClass && typeof(DbContext).IsAssignableFrom(descriptor.ServiceType))
    .Select(descriptor => descriptor.ServiceType)
    .Distinct()
    .ToArray();

if (app.Configuration.GetValue("Database:MigrateOnStartup", false))
{
    using var migrationScope = app.Services.CreateScope();
    foreach (var dbContextType in dbContextTypes)
    {
        var context = (DbContext)migrationScope.ServiceProvider.GetRequiredService(dbContextType);
        await context.Database.MigrateAsync();
    }
}

// سید نقش‌ها و (در صورت تنظیم) کاربر ادمین در همه‌ی محیط‌ها اجرا می‌شود؛ کاربران دمو فقط با Seed:CreateDemoUsers.
using (var identityScope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(identityScope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "OnlineShop API v1"));
}

app.UseForwardedHeaders();
// Development already serves HTTPS through the launch profile; redirecting there only adds a
// dev-certificate dependency and breaks the plain http profile the storefront clients cannot use.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
// CORS must run before static files so uploaded media is readable from the storefront origin;
// the story viewer draws those images on a canvas to export a shareable frame.
app.UseCors("WebApp");
app.UseStaticFiles();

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
app.UseAuthorization();
app.UseExceptionHandler();
app.MapApiEndpoints();

app.Run();

