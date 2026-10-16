# به‌روزرسانی دیتابیس Catalog

## کاربر
در Catalog دستور update database اجرا شود تا دیتابیس ایجاد شود و دستورات add migration، remove migration و update database در فایل Markdown پروژهٔ Catalog قرار بگیرد.

## دستیار
`dotnet ef database update` با پروژهٔ Catalog، startup پروژهٔ API و `CatalogDbContext` اجرا شد. دیتابیس `OnlineShopCatalog` روی LocalDB ایجاد شد و migration `InitialCatalog` با موفقیت اعمال شد. راهنمای کامل دستورات در `Services/Catalog/Catalog/DATABASE-MIGRATIONS.md` اضافه شد.
