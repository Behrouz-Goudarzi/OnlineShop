# رفع خواندن Enumeration در Catalog

## کاربر
بعد از افزودن دو محصول، BackOffice هنگام نمایش محصولات خطای `2 is not a valid ProductStatus value` می‌دهد.

## دستیار
علت این بود که `Enumeration.GetAll` فقط fieldهای static را می‌خواند، در حالی که `ProductStatus` و دیگر enumerationهای پروژه propertyهای static هستند. resolver برای پشتیبانی از هر دو الگو اصلاح شد؛ مقدار ۲ اکنون به `ProductStatus.Published` تبدیل می‌شود.
