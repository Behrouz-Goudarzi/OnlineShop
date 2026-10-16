# Accounting database migrations

The Accounting service uses its own `OnlineShopAccounting` database.

```bash
dotnet ef migrations add <Name> \
  --project Services/Accounting/Accounting/Accounting.csproj \
  --startup-project Presentations/Api/Api.csproj \
  --context AccountingDbContext

dotnet ef database update \
  --project Services/Accounting/Accounting/Accounting.csproj \
  --startup-project Presentations/Api/Api.csproj \
  --context AccountingDbContext
```

Initial endpoints:

- `GET/POST /api/accounting/accounts`
- `POST /api/accounting/journal-entries` (`post: true` validates and posts a balanced entry)
- `GET /api/accounting/trial-balance`
