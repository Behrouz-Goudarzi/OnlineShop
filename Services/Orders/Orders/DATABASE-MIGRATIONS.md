# Orders database migrations

The Orders service uses the isolated `OnlineShopOrders` database.

```bash
dotnet ef migrations add <Name> --project Services/Orders/Orders/Orders.csproj --startup-project Presentations/Api/Api.csproj --context OrdersDbContext
dotnet ef database update --project Services/Orders/Orders/Orders.csproj --startup-project Presentations/Api/Api.csproj --context OrdersDbContext
```

Orders store the selected payment-channel identifier without a database foreign key; the channel belongs to the Payments bounded context.
