# جداسازی Endpointهای Featureهای Catalog — 2026-10-13

## گفت‌وگوی این کار

**کاربر:** `ProductCommandEndpoints` این رو حذف کن و endpoint هر کدوم رو در خود فیچر مثل بقیه کلاس ها قرار بده

**دستیار:** endpointهای مرکزی را حذف می‌کنم و برای هر Command یک فایل `Endpoint` در پوشه‌ی همان Feature می‌گذارم، هم‌سبک `CreateProduct`. طبق راهنمای پروژه ابتدا context و آخرین لاگ مرتبط را می‌خوانم، بعد تغییرات و مستندات تداوم را هم‌زمان ثبت می‌کنم.

**دستیار:** Build دو خطای باقی‌مانده را مشخص کرد؛ یکی ارجاع اشتباه به endpoint و دیگری فایل Handler مربوط به Bundle که هنگام تفکیک ایجاد نشده. هر دو را اصلاح می‌کنم و دوباره build می‌گیرم.

**دستیار:** Endpointهای مربوط به UpdateProductDetails، ChangeProductPrice، تصاویر، تخفیف‌ها، انتشار/بایگانی، Bundle و تخفیف پلکانی به پوشه Feature خودشان منتقل شدند. `ProductCommandEndpoints.cs` حذف شد و `MapCatalogCommands` هر Feature Endpoint را مستقیماً فراخوانی می‌کند.

**دستیار:** Build ابتدا به دلیل import extension مربوط به `AddEndpointFilter` خطا داد؛ `Microsoft.AspNetCore.Http` به endpointهای مربوط اضافه شد.

**دستیار — نتیجه:** Build پروژه Catalog موفق شد (`0` warning و `0` error). جست‌وجوی کد نیز هیچ ارجاعی به `ProductCommandEndpoints` یا `MapProductCommandEndpoints` پیدا نکرد.
