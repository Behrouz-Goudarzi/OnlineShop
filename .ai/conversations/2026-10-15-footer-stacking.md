# Storefront footer stacking — 2026-10-15

## User
قسمت site-footer در بعضی از صفحات کار نمی کنه چون میره زیر المان های دیگه مثل مرتب سازی

## Assistant
لایه‌بندی فوتر و کنترل‌هایی مثل مرتب‌سازی را بررسی می‌کنم تا فوتر و منوهایش زیر اجزای صفحه قرار نگیرند.

## Assistant
کنترل‌های مرتب‌سازی و سلکت‌ها `z-index` بالایی دارند، اما محتوای صفحه لایهٔ مستقلی ندارد. لایهٔ محتوا را از فوتر جدا می‌کنم تا منوهای آن نتوانند روی فوتر بیایند؛ هدر و نوار پایین موبایل هم بالاتر می‌مانند.

## Change and validation
In shared ui.css, scoped #main-content to an isolated positioned stacking context at z-index 0. Footer now sits at layer 10 with visible overflow; its menus still open upward. High page-local filter/select layers stay below the footer. Header (20) and mobile navigation (30) remain above the footer. An open page SfOverlay raises the main context to 80, so global overlays still cover the footer; native modal dialogs use the top layer.
Reviewed StorefrontShell's sibling main/footer markup and all relevant sorting/select/header/mobile layer rules, including search/offers/category pages. This is a CSS-only correction; no .NET build or redundant behavior tests were run. Visual reproduction was not verified: the existing browser binding was unavailable in this turn; no browser repair or user tab change performed.

## Assistant — final
لایه‌بندی فوتر اصلاح شد. مرتب‌سازی و منوهای داخل صفحه دیگر از لایهٔ محتوا روی فوتر نمی‌آیند؛ منوی زبان فوتر هم بالای محتوا باز می‌شود. هدر، نوار موبایل و overlayها جایگاه بالاتر خود را حفظ می‌کنند.

بررسی بصری مرورگر انجام نشده است.
