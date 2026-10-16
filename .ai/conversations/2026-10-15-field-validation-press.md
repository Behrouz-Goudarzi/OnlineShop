# Full-field focus, validation light and press feedback — 2026-10-15

## User
Input های تکست هم مثل سلکت کل محدوده روشن یا تیره بشه هنگام ورود اطلاعات و هنگام خطا ولدیشن خود اون اینپوت هاله قرمز پاین به بالا رد بشه و دکمه ها یا هرچیزی که کلیکی هستند در هنگام لمس کردن یا کلیک کردن فروبره و تا موقعی که ول نشده عملی رو انجام نده و این فرو رفتن رو کاربر حس کنه

## Assistant
سطح کامل ورودی متنی را هنگام فوکوس روشن‌تر یا تیره‌تر می‌کنم و برای خطای اعتبارسنجی، هالهٔ قرمز از پایین به بالا اضافه می‌کنم. کنترل‌های کلیکی هم هنگام نگه‌داشتن فرو می‌روند و عملشان پس از رها کردن اجرا می‌شود.

## Assistant
عمل دکمه‌ها با ماوس و لمس، همین حالا روی رویداد کلیکِ پس از رها کردن انجام می‌شود؛ حس فرورفتن را با سایهٔ داخلی و حرکت محسوس‌تر تقویت می‌کنم. خطای فرم هم به وضعیت اعتبارسنجی همان ورودی متصل می‌شود تا هالهٔ قرمز فقط روی فیلد نامعتبر دیده شود.

## Assistant
افکت‌ها در لایهٔ مشترک اضافه شدند؛ سطح کامل فیلد در فوکوس تغییر می‌کند و خطای اعتبارسنجی یک موج قرمز از پایین به بالا دارد. برای بررسی ظاهر از مهارت Chrome استفاده می‌کنم؛ هم‌زمان، رها کردن، لغو لمس و فعال‌سازی با کیبورد را هم تست می‌کنم.

## Assistant
تست‌های رفتار فشردن موفق بودند: نگه‌داشتن دکمه عمل را اجرا نمی‌کند، لغو لمس فشار را برمی‌گرداند و Enter/Space پس از رها شدن فقط یک بار فعال می‌شوند. اتصال Chrome هنوز برقرار نیست؛ اکنون اتصال هالهٔ خطا به اعتبارسنجی واقعی فرم را بررسی می‌کنم.

## Assistant
اعتبارسنجی واقعی فرم هم تأیید شد: هاله به فیلد نامعتبر وصل است و با اصلاح مقدار، وضعیت خطا پاک می‌شود. بیلد هر دو میزبان و ۵۸ تست .NET موفق بود؛ مستندات رفتار جدید را ثبت می‌کنم.

## Implementation / verification
Shared field-light.css now tints the whole focused surface and adds independent registered CSS properties for a bottom-to-top red validation sweep (1500ms), triggered by invalid class/ARIA/user-invalid. Invalid state clears with actual form corrections. Fixed precedence against host search background styles. SfSelect forwards InputBase CssClass to its trigger.

Added shared press-feedback.css/js, imported through storefront.css/js. Clickable buttons, links, summaries, role buttons/tabs/options and choice/rating labels receive held inset shadows, 3px translation and .955 scale. Pointer handlers only mark feedback; native click remains responsible for activation after release. Keyboard button Enter/Space activation is deferred to keyup, with repeat prevention and blur/disconnection/disabled cancellation. Native text input submit and checkbox/radio keys are preserved. Select and popover outside dismissal uses click rather than pointerdown. Reduced-motion disables travel and the validation sweep while keeping static feedback.

Five press behavior tests plus existing field-light/UI/theme tests passed (21 JavaScript). Release dotnet test passed 58 tests and compiled both WebApp and BackOffice. New FieldValidationTests submits an actual Blazor form, verifies invalid text/select states independently and checks correction clearing. Final label-only selector changes were followed by another focused JavaScript run. No external writes, commits or browser repairs performed. Chrome skill was read and connection retried; the browser bridge remained disconnected, so visual/device QA was not performed.

## Assistant — final
انجام شد؛ در فروشگاه و ادمین:
- هنگام ورود اطلاعات، کل سطح اینپوت متناسب با تم روشن یا تیره می‌شود.
- خطای اعتبارسنجی، هالهٔ قرمز از پایین به بالا دارد؛ بدون بردر.
- کنترل‌های کلیکی هنگام نگه‌داشتن با سایهٔ داخلی فرو می‌روند و پس از رها کردن فعال می‌شوند.

۵۸ تست .NET و ۲۱ تست JavaScript موفق بود. بررسی بصری Chrome به‌دلیل قطع اتصال انجام نشد.
