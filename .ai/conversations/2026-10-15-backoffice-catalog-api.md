# اتصال BackOffice به Catalog API

## کاربر
API به BackOffice وصل شود و commandهای Catalog در UI BackOffice قرار بگیرند.

## دستیار
`CatalogApiClient` در BackOffice اضافه شد، base URL روی API تنظیم شد و CORS پورت‌های BackOffice ثبت شد. صفحهٔ Products اکنون از Query محصولات API استفاده می‌کند و UI commandهای ایجاد محصول، ویرایش جزئیات، تغییر قیمت، tier تخفیف، انتشار، بایگانی، تصاویر، bundle و discount policy را دارد.
