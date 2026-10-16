# Cart database migrations

The Cart service uses the isolated `OnlineShopCart` database.

```bash
dotnet ef migrations add <Name> --project Services/Cart/Cart/Cart.csproj --startup-project Presentations/Api/Api.csproj --context CartDbContext
dotnet ef database update --project Services/Cart/Cart/Cart.csproj --startup-project Presentations/Api/Api.csproj --context CartDbContext
```

The cart API requires an `X-Cart-Id` header. The WebApp creates a session-scoped identifier and does not persist it in browser storage.
