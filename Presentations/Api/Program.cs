using OnlineShop.Api;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Serilog;
using OnlineShop.Services.Identity;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(options => options.CustomSchemaIds(type => type.FullName?.Replace('+', '.') ?? type.Name));
builder.Host.UseSerilog((_, _, loggerConfiguration) => loggerConfiguration
    .Enrich.FromLogContext()
    .WriteTo.Console());
builder.Services.AddApiServices(builder.Configuration, builder.Environment);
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
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseCors("WebApp");
app.UseAuthentication();
app.UseAuthorization();
app.UseExceptionHandler();
app.MapApiEndpoints();

app.Run();

