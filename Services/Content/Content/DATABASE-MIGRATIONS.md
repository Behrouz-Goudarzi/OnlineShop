# Content database

The Content bounded context uses the `OnlineShopContent` database.

```powershell
dotnet ef database update --project Services/Content/Content/Content.csproj --context ContentDbContext
```

Migrations currently include `InitialContent` and `AddPagePlacements`. The latter adds
home/product/general placement support, optional `ProductId`, featured flag and sort
order. The design-time factory is intended for local development; production
deployments should provide the connection string through configuration/secret
management and run migrations as a deployment step.

To verify the model is current:

```powershell
dotnet ef migrations has-pending-model-changes --project Services/Content/Content/Content.csproj --context ContentDbContext
```
