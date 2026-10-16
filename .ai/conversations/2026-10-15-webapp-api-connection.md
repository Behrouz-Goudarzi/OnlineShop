# اتصال WebApp به API

## کاربر
WebApp به API متصل شود.

## دستیار
WebApp از حالت demo خارج و به API روی `https://localhost:7126/` متصل شد؛ endpoint محصولات به `api/catalog/products` تغییر کرد، CORS برای WebApp اضافه شد و پاسخ Queryهای Catalog با قرارداد Product Storefront هماهنگ شد. API فعلاً query محصول را پوشش می‌دهد؛ endpointهای cart، category، order و account هنوز در API موجود نیستند.
