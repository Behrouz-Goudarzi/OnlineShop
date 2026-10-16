# Catalog features

Featureها به‌صورت **aggregate-first, CQRS-second** سازمان‌دهی می‌شوند:

```text
Features/
  Products/
    Commands/<CommandName>/
    Queries/<QueryName>/
  Categories/
    Commands/<CommandName>/
    Queries/<QueryName>/
```

هر feature folder یک vertical slice مستقل است و فایل‌های `Request`، `Validator`
(در صورت نیاز)، `Handler`، `Response` و `Endpoint` را کنار هم نگه می‌دارد.
Endpointها در `Catalog/Registration.cs` map می‌شوند؛ routeهای HTTP از ساختار
پوشه‌ها مستقل هستند.

## راهنمای افزودن feature

1. ابتدا aggregate مالک رفتار را مشخص کنید (`Products` یا `Categories`).
2. برای تغییر state، زیر `Commands/<ActionName>` یک slice بسازید.
3. برای read model، زیر `Queries/<QueryName>` یک slice بسازید و فقط
   `IReadDbContext` مصرف کنید.
4. command فقط `IWriteDbContext` می‌گیرد؛ هیچ command نباید از read context برای
   mutate استفاده کند.
5. namespace باید با مسیر feature هم‌راستا باشد.
6. endpoint جدید را در `MapCatalogCommands` یا `MapCatalogQueries` ثبت کنید.

## دسته‌بندی فعلی

- `Products/Commands`: lifecycle، details، price، discounts، media، bundle، tags
  و related products.
- `Products/Queries`: فهرست و جزئیات محصولات.
- `Categories/Commands`: ایجاد و ویرایش دسته‌بندی.
- `Categories/Queries`: فهرست دسته‌بندی‌ها.
