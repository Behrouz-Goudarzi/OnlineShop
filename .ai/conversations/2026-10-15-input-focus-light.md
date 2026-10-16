# Input focus light — 2026-10-15

## User
input ها بوردر slection حذف بشه و هنگامی که فوکوس یا سلکت شد هاله ای نوری از قسمت کلیک شده تا انتهای اون اینپوت بره ولی بردر نَمونه

## Assistant
بردر ورودی‌ها را در حالت فوکوس و انتخاب حذف می‌کنم و افکت نور را از محل کلیک در طول ورودی حرکت می‌دهم؛ با حفظ امکان تشخیص فوکوس هنگام کار با کیبورد.

## Assistant
کادر فعلی فوکوس از چند لایهٔ CSS می‌آید، از جمله سلکت‌ها. افکت را در خود Storefront مشترک می‌کنم تا هم فروشگاه و هم ادمین از آن استفاده کنند؛ نور حدود ۱٫۳ ثانیه حرکت می‌کند و پس از محو شدن، فقط روشنایی ملایم سطح ورودی باقی می‌ماند.

## Changes and validation
Shared field-light.css overrides focus borders/rings with a background surface cue and a soft glow. Registered CSS properties animate a radial light inside native control backgrounds without extra DOM wrappers. Delegated pointer/focus/change handlers in field-light.js cover dynamically rendered controls in both hosts. A pointer sets the actual local start; keyboard focus follows RTL/LTR. Animation fades at the far horizontal edge, replays on subsequent interactions, cancels on blur, and respects reduced-motion. Forced-colors preserves the system keyboard outline. Select triggers/options and host admin search fields are included. Text selection itself is preserved.

Three targeted Node behavior tests verify pointer origin/end, repeat cancellation, keyboard/RTL, custom select buttons, disabled/excluded inputs and reduced-motion. Together with existing UI/theme tests: 16 passed. CSS/JS-only change; no .NET rebuild needed. Real visual browser validation remains unavailable due to the disconnected Chrome bridge from the preceding task.

## Assistant — final
انجام شد. بردر و حلقهٔ فوکوس ورودی‌ها و سلکت‌ها حذف شد؛ هالهٔ نور از محل کلیک طی ۱٫۳ ثانیه تا انتهای ورودی حرکت می‌کند و محو می‌شود. این رفتار در فروشگاه و ادمین مشترک است و تم روشن/تاریک و فوکوس کیبورد را پشتیبانی می‌کند.

۱۶ تست JavaScript موفق بود؛ بررسی بصری مرورگر انجام نشده است.
