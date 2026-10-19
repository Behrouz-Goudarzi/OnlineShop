# Product comparison

## User

فیچر مقایسه دو محصول رو پیاد ه و در ui هم اضافه کن

## Assistant

ساختار Storefront، مدل Product، کارت محصول، هدر و stateهای موجود بررسی شد. تصمیم پیاده‌سازی این بود که مقایسه بدون backend و در state scoped همان session انجام شود و حداکثر دو محصول پذیرفته شود.

## Assistant

`CompareStateService`، `CompareButton`، صفحه‌ی `/compare` و کنترل دسترسی در هدر اضافه شدند. صفحه محصولات را کنار هم با تصویر، قیمت، واحد، وضعیت موجودی، توضیح و لینک جزئیات نمایش می‌دهد و حذف هر انتخاب را ممکن می‌کند. استایل responsive با الگوی Glass/Neumorphism پروژه اضافه شد.

## Assistant

Build پروژه WebApp با صفر خطا و warning موفق شد. تست کامل Storefront به ۵ شکست موجود در تست‌های قبلی/محیط تست برخورد کرد؛ یک تست مستقیم برای سقف دو محصول و toggle مقایسه نیز به `StateTests` اضافه شد.
