# Payments database migrations

The Payments service uses the isolated `OnlineShopPayments` database.

```bash
dotnet ef migrations add <Name> --project Services/Payments/Payments/Payments.csproj --startup-project Presentations/Api/Api.csproj --context PaymentsDbContext
dotnet ef database update --project Services/Payments/Payments/Payments.csproj --startup-project Presentations/Api/Api.csproj --context PaymentsDbContext
```
