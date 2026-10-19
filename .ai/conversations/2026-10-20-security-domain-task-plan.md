# برنامهٔ اصلاحات امنیتی و صحت دامنه — ۲۰۲۶-۱۰-۲۰

## پیام کاربر

کاربر مجموعهٔ تسک‌های مرتب‌شدهٔ امنیت، مالکیت سفارش، visibility کاتالوگ، تنظیمات سایت، قیمت‌گذاری، ارسال، موجودی، سفارش، پرداخت، حسابداری، POS، مرجوعی، کارایی و نگهداشت‌پذیری را درخواست کرد و تأکید کرد آن‌ها با دقت و به همان ترتیب انجام شوند.

## پیشرفت

- `TASK-SEC-003`: policyهای `BackOffice`، `AdminOnly` و `CustomerOrBackOffice` اضافه شد؛ commandهای Catalog، تمام endpointهای Inventory/Accounting، کانال‌های Payment و تغییر وضعیت Order محافظت شدند؛ مسیرهای عمومی صریحاً anonymous باقی ماندند.
- `TASK-SEC-004`: مالک پایدار Order با `CustomerId` از `NameIdentifier` claim اضافه شد؛ query سفارش بر اساس مالک فیلتر می‌شود و migration مالکیت ایجاد شد.
- `TASK-CAT-001`: query عمومی Catalog فقط Published و DTO عمومی است؛ query مدیریتی مسیر و DTO جداگانه دارد و تاریخچهٔ قیمت/اطلاعات مدیریتی عمومی نیست.
- `TASK-SITE-001`: API عمومی SiteSettings scriptها را برنمی‌گرداند و WebApp آن‌ها را اجرا نمی‌کند؛ تغییر تنظیمات به `AdminOnly` محدود و actor/time تغییر script ثبت می‌شود؛ migration audit ایجاد شد.
- `TASK-COM-001`: قیمت وزن بر اساس قیمت کوچک‌ترین واحد quantity یکسان شد؛ تقسیم اضافی Cart بر ۱۰۰۰ حذف شد.
- `TASK-COM-002`: tier تخفیف در snapshot Catalog، Cart و Order وارد شد؛ discount server-side محاسبه و در Cart/Order ذخیره می‌شود؛ migrationهای لازم ایجاد شدند.

## وضعیت و تصمیم لازم

برای ادامه در `TASK-COM-003` باید مالک کسب‌وکار ارز رسمی سامانه و سیاست تغییر قیمت هنگام checkout را تعیین کند. تا آن زمان USD و IRR برابر فرض نمی‌شوند و پیاده‌سازی بعدی متوقف است.
