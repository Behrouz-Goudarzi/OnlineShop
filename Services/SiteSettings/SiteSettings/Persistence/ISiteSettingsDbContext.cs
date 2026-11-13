using OnlineShop.Shared.Seedwork.Database;

namespace OnlineShop.Services.SiteSettings.Persistence;

internal interface ISiteSettingsDbContext : IReadDbContext, IWriteDbContext;
