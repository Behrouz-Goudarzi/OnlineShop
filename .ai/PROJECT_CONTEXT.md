# Project context

این فایل حافظهٔ خلاصه و قابل‌انتقال پروژه است؛ قبل از شروع کار آن را به‌روز بخوانید.

## هدف و معماری مخزن

- پروژه: OnlineShop، فروشگاه آنلاین با ساختار .NET solution.
- Catalog یک سرویس کتابخانه‌ای با دامنه محصولات وزنی، تعدادی، بسته‌ای و Bundle است.
- Aggregate محصول در `Services/Catalog/Catalog/Domain/Products` قرار دارد؛ Persistence و EF Core در `Catalog/Persistence` هستند.
- Primitiveهای مشترک دامنه و Database در `Shared/Seedwork`، انواع عمومی در `Shared/Kernel` و سرویس‌های عمومی در `Shared/Shared` نگهداری می‌شوند.
- Features بر اساس قابلیت در `Catalog/Features/Commands/[Feature]` جدا می‌شوند؛ هر feature فایل‌های Request، Response، Validator، Handler و Endpoint خودش را دارد.

## تصمیم‌ها و قراردادهای مهم

- راهنمای ماندگاری زمینه در `AGENTS.md` است؛ هر Agent باید این فایل را بخواند و زمینهٔ پایدار را به‌روزرسانی کند.
- Commandها از Minimal API و static handlerهای مستقیم استفاده می‌کنند؛ بدون MediatR و بدون endpoint registry مرکزی. Validation با `ValidationEndpointFilter<TRequest>` و خطاها با Seedwork exception handler مشترک انجام می‌شوند.
- Endpoint mapping متعلق به پوشه همان Feature است؛ `Registration.MapCatalogCommands` فقط endpointهای featureها را ثبت می‌کند.
- خلاصهٔ قابل‌انتقال در همین فایل و رونوشت پیام‌های قابل‌مشاهده در `.ai/conversations/` نگهداری می‌شوند.
- تاریخچهٔ داخلی OpenCode همچنان در دیتابیس محلی هر سیستم است؛ این فایل‌ها آن را جابه‌جا یا به‌طور خودکار وارد نمی‌کنند.
- برای صرفه‌جویی در زمان و توکن، Agent باید جست‌وجو و خواندن هدفمند انجام دهد، فایل‌های آرشیو را کامل وارد کانتکست نکند، تغییرات را محدود نگه دارد و فقط بررسی‌های مرتبط را اجرا کند؛ جزئیات در بخش `Efficient execution` فایل `AGENTS.md` است.

## کارهای فعال و قدم بعدی

- Catalog Commands و endpointهای feature-local ایجاد شده‌اند؛ در تغییرات بعدی wiring provider دیتابیس را با اضافه‌شدن provider واقعی بررسی کنید.
- برای ادامه در سیستم دیگر، مخزن به‌همراه فایل‌های `.ai/` دریافت شود و از آخرین زمینه و گفت‌وگوی مرتبط استفاده شود.

## تاریخچهٔ جزئیات

- گفت‌وگوهای هر کار در `.ai/conversations/` نگهداری می‌شوند. فایل README همان پوشه نحوهٔ استفاده و محدودیت بازیابی را توضیح می‌دهد.
- راه‌اندازی حافظهٔ قابل‌انتقال Agent: `.ai/conversations/2026-10-13-ai-continuity.md`
- بهینه‌سازی سرعت و مصرف توکن Agent: `.ai/conversations/2026-10-13-agent-efficiency.md`
- Endpointهای مستقل Featureهای Catalog: `.ai/conversations/2026-10-13-catalog-feature-endpoints.md`
