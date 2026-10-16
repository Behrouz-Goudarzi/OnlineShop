# Inventory database migrations

دستورات را از ریشهٔ repository اجرا کنید. API پروژهٔ startup است تا connection
string `ConnectionStrings:Inventory` از `Presentations/Api/appsettings.json` خوانده شود.

## وضعیت

```powershell
dotnet ef migrations list `
  --project Services/Inventory/Inventory/Inventory.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context InventoryDbContext

dotnet ef migrations has-pending-model-changes `
  --project Services/Inventory/Inventory/Inventory.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context InventoryDbContext
```

## ساخت migration

```powershell
dotnet ef migrations add MigrationName `
  --project Services/Inventory/Inventory/Inventory.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context InventoryDbContext `
  --output-dir Persistence/Migrations
```

## حذف آخرین migration

```powershell
dotnet ef migrations remove `
  --project Services/Inventory/Inventory/Inventory.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context InventoryDbContext
```

اگر migration قبلاً اعمال شده، ابتدا دیتابیس را به migration قبلی برگردانید:

```powershell
dotnet ef database update PreviousMigrationName `
  --project Services/Inventory/Inventory/Inventory.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context InventoryDbContext
```

## به‌روزرسانی دیتابیس

```powershell
dotnet ef database update `
  --project Services/Inventory/Inventory/Inventory.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context InventoryDbContext
```

دیتابیس `OnlineShopInventory` روی `(localdb)\MSSQLLocalDB` قرار دارد و migration
`InitialInventory` روی آن اعمال شده است.

## rollback کامل

```powershell
dotnet ef database update 0 `
  --project Services/Inventory/Inventory/Inventory.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context InventoryDbContext
```

این دستور destructive است و جدول‌های Inventory را حذف می‌کند.

## SQL استقرار

```powershell
dotnet ef migrations script `
  --project Services/Inventory/Inventory/Inventory.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context InventoryDbContext `
  --idempotent `
  --output Services/Inventory/Inventory/Persistence/Migrations/inventory.sql
```
