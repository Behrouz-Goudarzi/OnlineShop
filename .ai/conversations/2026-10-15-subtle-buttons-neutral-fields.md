# Subtle button press and neutral text focus — 2026-10-15

## User
فرو رفتن خیلی فرو میره کم باشه اونم فقط چیزایی که حالت دکمه دارند نه دیگه چکباکس و ... و هال قرمز هنگام ولیدیشن رو هم بردار و روشن شدن تکست با رو هم بیخیال شو فقط فوکوس کن رنگ عوض نشه که آیکون و تکست باکس رو جدا کنه

## Assistant
فرورفتن را کم و فقط به کنترل‌های دکمه‌ای محدود می‌کنم. هالهٔ قرمز اعتبارسنجی و تغییر رنگ سطح تکست‌باکس را هم برمی‌دارم؛ فوکوس با یک نشانهٔ ملایم و بدون بردر باقی می‌ماند.

## Assistant
فرورفتن به ۱ پیکسل و کوچک‌شدن به ۱٪ کاهش یافت؛ چک‌باکس، رادیو، لینک معمولی و ورودی‌ها از آن خارج شدند. رنگ سطح تکست‌باکس هنگام فوکوس ثابت می‌ماند و هالهٔ قرمز هم حذف شد. ۲۳ تست JavaScript موفق بود.

## Changes / verification
- Scoped CSS and delegated press targets to button-like controls, excluding plain links, choice/rating labels, input-like select triggers/options and text controls. Reduced travel to 1px, scale to .99 and inset shadows to shallow 1px/3–4px. Overrode legacy active transform to prevent the former scale/translation from stacking.
- Removed text-field background/tint changes and pointer light. Kept select-specific light and neutral borderless field focus. Search icon/input groups now receive focus on the wrapper, including the host quick search.
- Removed red validation properties, animation and shadow; retained validation messages, invalid class and ARIA state. No form-validation code was removed.
- Updated current component docs/context while preserving previous task logs.
- Node press/field-light/UI/theme run: 23 passed. CSS/JS-only change; no new .NET build required. Existing .NET tests from the preceding task remain 58 passed. Real browser visual QA not performed because the prior Chrome bridge connection was unavailable.

## Assistant — final
اصلاح شد:
- فرورفتن بسیار کم و فقط برای دکمه‌هاست؛ چک‌باکس و موارد مشابه افکت ندارند.
- هالهٔ قرمز اعتبارسنجی حذف شد.
- رنگ تکست‌باکس در فوکوس تغییر نمی‌کند و آیکون و ورودی یکپارچه می‌مانند.

۲۳ تست JavaScript موفق بود.
