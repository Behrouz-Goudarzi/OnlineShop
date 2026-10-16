# Content database

The Content bounded context uses the `OnlineShopContent` database.

```powershell
dotnet ef database update --project Services/Content/Content/Content.csproj --context ContentDbContext
```

The first migration is `InitialContent`. The design-time factory is intended for local development; production deployments should provide the connection string through configuration/secret management and run migrations as a deployment step.
