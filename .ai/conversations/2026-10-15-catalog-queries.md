# Queryهای Catalog

## کاربر
در `Services/Catalog/Catalog/Features` یک پوشهٔ `Queries` اضافه شود و queryهای مورد نیاز با `IReadDbContext`/IDBRead و مشابه ساختار commandها ایجاد شوند.

## دستیار
Queryهای `GetProducts` (جست‌وجو، فیلتر، صفحه‌بندی) و `GetProduct` (جزئیات، قیمت، تخفیف‌های مقداری، تصاویر، bundle، تاریخچهٔ قیمت و policyهای تخفیف) با `IReadDbContext` اضافه شدند و endpointهای read در registration جدا از commandها map شدند.
