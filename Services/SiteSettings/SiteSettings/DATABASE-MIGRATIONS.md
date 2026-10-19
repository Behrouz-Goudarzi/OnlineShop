# SiteSettings database

Connection string: `ConnectionStrings:SiteSettings` (`OnlineShopSiteSettings`).

```powershell
dotnet ef database update --project Services/SiteSettings/SiteSettings/SiteSettings.csproj --startup-project Presentations/Api/Api.csproj --context SiteSettingsDbContext
```

The singleton row is seeded by `InitialSiteSettings`. Create future migrations with:

```powershell
dotnet ef migrations add <Name> --project Services/SiteSettings/SiteSettings/SiteSettings.csproj --startup-project Presentations/Api/Api.csproj --context SiteSettingsDbContext --output-dir Persistence/Migrations
```
