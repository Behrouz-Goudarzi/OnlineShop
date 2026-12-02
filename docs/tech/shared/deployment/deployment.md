# راه‌اندازی CI/CD روی هاست اشتراکی Plesk (ویندوز + SQL Server + FTP)

این مخزن CI خودکار و سه workflow دیپلوی دستی دارد. برای هر پروژه، workflow جداگانهٔ **Deploy API**، **Deploy Storefront** یا **Deploy BackOffice** را از تب Actions اجرا کنید:

- **Api** → ساب‌دامنه `api.example.com` (برنامه‌ی ASP.NET Core با یک دیتابیس مشترک SQL Server)
- **Storefront** → ریشهٔ سایت یا ساب‌دامنهٔ فروشگاه، مثلاً `httpdocs` روی `example.com` (فایل‌های استاتیک React که با `npm run build` در `Presentations/WebApp.React/dist` ساخته می‌شوند). این workflow جایگزین **Deploy WebApp** قدیمی است و همان پوشه‌ای را پر می‌کند که قبلاً اپلیکیشن Blazor WebApp در آن بود.
- **BackOffice** → ساب‌دامنه `admin.example.com` (فایل‌های استاتیک React که با `npm run build` در `Presentations/backoffice.react/dist` ساخته می‌شوند؛ جایگزین پنل Blazor قبلی)

در push و pull request به `master` فقط build و تست API و typecheck/تست هر دو فرانت‌اند اجرا می‌شود؛ دیپلوی فقط با اجرای دستی workflow همان پروژه انجام می‌شود. دیتابیس‌ها در اولین استارت Api به‌صورت خودکار مایگریت می‌شوند.

---

## ۱) تنظیمات یک‌بارمصرف در هاست (پنل Plesk)

### الف) ساخت ساب‌دامنه‌ها
در **Domains → Add Subdomain** سه ساب‌دامنه بسازید:
- `api` (مثلاً `api.myshop.ir`)
- `shop`
- `admin`

### ب) فعال‌سازی ASP.NET Core روی ساب‌دامنه‌ی api
1. روی ساب‌دامنه‌ی `api` بروید → **Additional .NET** (یا "Microsoft .NET").
2. نسخه‌ی ASP.NET Core را روی **.NET (Core) 10** بگذارید (اگر در لیست نبود، گزینه‌ی نزدیک‌ترین نسخه را انتخاب و به پشتیبانی هاست پیام دهید).
3. **Application path** را روی پوشه‌ای که فایل‌های Api آپلود می‌شود تنظیم کنید (پیشنهاد: `httpdocs/api`).
4. مطمئن شوید پوشه‌ی سایت فروشگاه و ساب‌دامنهٔ `admin` خالی است (فایل‌ها توسط CI آپلود می‌شوند). اگر روی همان دامنه‌ای هستید که قبلاً Blazor WebApp را سرو می‌کرد، لازم نیست چیزی را دستی پاک کنید؛ اولین اجرای **Deploy Storefront** با `mirror --delete` فایل‌های قدیمی (`_framework/`، `_content/`) را حذف می‌کند. پوشهٔ مقصد را هم خود workflow تشخیص می‌دهد.

### ج) ساخت دیتابیس مشترک SQL Server
روی هاست Plesk به **Databases → Add Database** بروید و یک دیتابیس و یک کاربر SQL بسازید. هر ۱۲ ماژول از همین دیتابیس و login استفاده می‌کنند؛ جداول ماژول‌ها در schemaهای جدا نگهداری می‌شوند.

| # | نام دیتابیس | نام کاربر پیشنهادی |
|---|------------|-------------------|
| 1 | مقدار secret `DB_NAME` | مقدار secret `DB_USER` |

> **نکته:** می‌توانید برای همه یک رمز مشترک بگذارید. اگر هاست به شما `host:port` مخصوص SQL Server داد (مثلاً `sql.example.com,1433`) همان را یادداشت کنید.

**نکتهٔ مهم دربارهٔ نسخهٔ نام‌دار SQL Server:** روی این سرور، SQL Server به صورت نسخهٔ نام‌دار `.\MSSQLSERVER2025` اجرا می‌شود. برای اتصال به آن:
- workflow برای Production از `Server=.\MSSQLSERVER2025` استفاده می‌کند؛ API باید روی همان host دیتابیس اجرا شود.
- مطمئن شوید سرویس **SQL Server Browser** روی پورت UDP 1434 فعال است (برای resolve کردن نام نسخه به پورت).
- اگر Browser service غیرفعال است، پورت TCP ثابت SQL Server را تنظیم کنید و مقدار `Server` در `.github/workflows/deploy.yml` را متناسب با آن تغییر دهید.

**جایگزین خودکار:** اگر Plesk شما REST API را فعال دارد، می‌توانید متغیر `ENABLE_PLESK_DB_API` را روی `true` بگذارید تا CI خودش دیتابیس‌ها را بسازد (بخش ۳).

### د) اطلاعات FTP
از **FTP Access** اطلاعات زیر را بردارید:
- آدرس سرور FTP (مثلاً `ftp://ftp.myshop.ir` یا آدرس IP)
- نام کاربر و رمز عبور
- پورت (معمولاً 21)

---

## ۲) تنظیمات در GitHub (مهم‌ترین بخش)

به مسیر **Settings → Secrets and variables → Actions** بروید.

### تب Secrets (مقادیر محرمانه — مخفی می‌مانند)

| نام Secret | مثال / توضیح |
|-----------|-------------|
| `FTP_SERVER` | `ftp://ftp.myshop.ir` یا `ftp://185.x.x.x` |
| `FTP_USERNAME` | نام کاربر FTP |
| `FTP_PASSWORD` | رمز عبور FTP |
| `DB_NAME` | نام دیتابیس مشترکی که در Plesk ساخته‌اید |
| `DB_USER` | login SQL دارای دسترسی به دیتابیس مشترک |
| `DB_PASSWORD` | رمز login مشترک |
| `AUTH_SIGNING_KEY` | یک رشته تصادفی **حداقل ۳۲ کاراکتری** (مثلاً خروجی `openssl rand -base64 48`) |
| `ADMIN_EMAIL` | ایمیل ادمین پروداکشن، مثلاً `admin@myshop.ir` |
| `ADMIN_PASSWORD` | رمز ادمین پروداکشن (حداقل ۸ کاراکتر، شامل حروف بزرگ، عدد و نویسه‌ی خاص) |
| `PLESK_API_TOKEN` | فقط برای ساخت خودکار دیتابیس — اختیاری |

### تب Variables (مقادیر عمومی)

| نام Variable | مثال |
|-------------|------|
| `API_BASE_URL` | Optional override; defaults to `https://api.hobootein.ir/` |
| `WEBAPP_URL` | `https://hobootein.ir` (پیش‌فرض workflow؛ ریشهٔ سایت فروشگاه) |
| `BACKOFFICE_URL` | `https://admin.myshop.ir` |
| `FTP_DIR_API` | `./Api.hobootein.ir/` |
| `FTP_DIR_WEBAPP` | `auto` (تشخیص خودکار ریشهٔ سایت؛ برای تعیین دستی مثلاً `./httpdocs/`) |
| `FTP_DIR_BACKOFFICE` | `./Admin.hobootein.ir/` |
| `FTP_PORT` | `21` (اختیاری) |

> مسیرهای `FTP_DIR_*` بسته به تنظیمات هاست متفاوت است. بعد از اولین اجرا، اگر فایل‌ها در جای درست نبود، مسیر را از پنل هاست پیدا و اصلاح کنید. هر ساب‌دامنه در Plesk معمولاً `httpdocs` خودش را دارد.

---

## ۳) ساخت خودکار دیتابیس‌ها با Plesk REST API (اختیاری)

اگر می‌خواهید CI خودش دیتابیس مشترک را بسازد:

1. در پنل Plesk به **Tools & Settings → API → Enable API** بروید و یک **API Access Key** بسازید.
2. در GitHub این متغیرها/سکرت را تنظیم کنید:
   - Variable: `ENABLE_PLESK_DB_API` = `true`
   - Variable: `PLESK_URL` = `https://myshop.ir:8443`
   - Variable: `PLESK_DOMAIN` = `myshop.ir` (دامنه‌ی اصلی که ساب‌دامنه‌ها زیرمجموعه‌ی آن‌اند)
   - Secret: `PLESK_API_TOKEN` = کلید API

اگر این قابلیت در هاست شما غیرفعال است، همان بخش جدول دستی (بخش ۱-ج) کافی است.

---

## ۴) اجرای اولین دیپلوی

1. تغییرات را commit و push کنید تا CI اجرا شود.
2. در تب **Actions**، workflow پروژهٔ موردنظر را انتخاب کنید: **Deploy API**، **Deploy Storefront** یا **Deploy BackOffice**.
3. روی **Run workflow** بزنید. همان پروژه به‌ترتیب Build، Publish و Deploy می‌شود.
4. بعد از آپلود Api، در پنل Plesk روی ساب‌دامنه‌ی `api` گزینه‌ی **Restart Application** (یا Recycle App Pool) را بزنید تا مایگریشن‌ها اجرا شوند.

### بررسی سلامت
- `https://api.myshop.ir/swagger` فقط در Development نمایش داده می‌شود؛ برای بررسی سلامت می‌توانید یک endpoint ساده مثل `https://api.myshop.ir/` را باز کنید.
- ورود به پنل مدیریت (React): `https://admin.myshop.ir` با `ADMIN_EMAIL` و `ADMIN_PASSWORD`.

### دیپلوی فروشگاه React (جایگزین WebApp بلیزور)

فروشگاه مشتری دیگر Blazor نیست؛ پروژهٔ `Presentations/WebApp.React` است و با workflow **Deploy Storefront** منتشر می‌شود. این workflow:

1. با `npm ci` و `npm run build` سایت استاتیک را در `Presentations/WebApp.React/dist` می‌سازد (شامل `index.html`، `web.config`، `sw.js`، `sitemap.xml` و HTML پیش‌ساختهٔ هر مسیر محصول، دسته و استوری).
2. خروجی را بررسی می‌کند؛ اگر `dist/index.html`، `dist/web.config`، `dist/sw.js` یا `dist/sitemap.xml` نباشد، یا prerender هیچ مسیری نساخته باشد، کار متوقف می‌شود و چیزی روی سایت زنده آپلود نمی‌شود.
3. پوشهٔ مقصد را از خود سرور تشخیص می‌دهد. حساب FTP این پروژه روی Home directory باز می‌شود و ریشهٔ سایت فروشگاه `httpdocs/` است. ترتیب انتخاب: پوشه‌ای که نامش با دامنهٔ `WEBAPP_URL` یکی است، بعد `www.<host>`، بعد پوشه‌های `<host>-...`، بعد `httpdocs`/`public_html`/`www`/`wwwroot`/`htdocs`، بعد ریشهٔ خود FTP، و در آخر اگر فقط یک پوشه سایت داشت. پوشهٔ `Admin.<host>` هرگز انتخاب نمی‌شود. اگر مقدار `FTP_DIR_WEBAPP` به پوشهٔ `dist` اشاره کند (خروجی build، نه ریشهٔ سایت)، نادیده گرفته می‌شود و تشخیص خودکار اجرا می‌شود.
4. با `lftp mirror --delete` محتوای `dist` را روی همان پوشه می‌نویسد. چون `--delete` فعال است، فایل‌های باقی‌ماندهٔ Blazor WebApp در همان اجرا حذف می‌شوند. پوشهٔ `api/` از حذف مستثناست.
5. بعد از آپلود، محتوای پوشهٔ مقصد را دوباره می‌خواند و اگر `index.html` نباشد یا `_framework` باقی مانده باشد، اجرا را ناموفق اعلام می‌کند.

`web.config` همراه خروجی، هدرهای امنیتی، CSP و قانون SPA fallback را روی IIS تنظیم می‌کند؛ بنابراین مسیرهایی مثل `/products/{id}` پس از refresh هم به `index.html` می‌رسند.

جایگاه نشان اعتماد فروشگاه از تنظیمات عمومی می‌آید، اما اسکریپت فقط وقتی بارگذاری می‌شود که HTTPS باشد و مبدأ دقیق آن در `TrustBadgeSlot.tsx` و `script-src` همین `web.config` allow-list شده باشد. هنگام تعویض ارائه‌دهنده، این دو allow-list را هم‌زمان و با مبدأ تأییدشده تغییر دهید؛ قرار دادن `https:` یا wildcard در `script-src` برای پشتیبانی از URL دلخواه مجاز نیست.

> **هشدار:** چون `--delete` فعال است، پوشهٔ مقصد باید فقط ریشهٔ سایت فروشگاه باشد. هیچ پوشهٔ دیگری (مثل فایل‌های BackOffice) را داخل آن قرار ندهید؛ در غیر این صورت در دیپلوی بعدی حذف می‌شود. فقط `api/` و `Api/` استثنا شده‌اند.

### اگر فروشگاه جدید نمایش داده نشد

ترتیب بررسی:

1. در تب **Actions**، لاگ مرحلهٔ **Resolve remote directory** را ببینید؛ آنجا محتوای ریشهٔ FTP و پوشهٔ انتخابی چاپ می‌شود. برای این پروژه باید بنویسد `Storefront root: ./httpdocs/` و اگر فایل‌های بلیزور هنوز آنجا باشند، پیام `The old Blazor build (_framework) is still there` را هم نشان می‌دهد.
2. اگر Variable `FTP_DIR_WEBAPP` روی مسیر اشتباهی مثل `./httpdocs/dist/` مانده باشد، workflow هشدار می‌دهد و خودش `./httpdocs/` را انتخاب می‌کند. برای اینکه لاگ تمیز بماند، آن را حذف کنید یا روی `auto` بگذارید.
3. مرحلهٔ **Deploy over FTP** محتوای پوشهٔ مقصد را قبل و بعد از آپلود چاپ می‌کند. اگر در فهرست بعد از آپلود `_framework` نبود، فایل‌های بلیزور پاک شده‌اند. اگر مرحلهٔ **Verify the remote root** خطا داد، پیام آن مسیر و فایل گمشده را نشان می‌دهد.
4. اگر فایل‌ها درست آپلود شده‌اند ولی سایت قدیمی دیده می‌شود، کش مرورگر و کش سرویس‌ورکر را بررسی کنید: یک بار Hard Reload بزنید یا در DevTools بخش Application → Service Workers را Unregister کنید.
5. اگر `index.html` جدید سرو می‌شود ولی صفحه سفید است، کنسول مرورگر را ببینید؛ معمولاً `VITE_API_BASE_URL` یا CORS در سمت Api مشکل دارد.

### خطای 500 روی IIS

اگر همهٔ آدرس‌ها — حتی `robots.txt` و فایل‌های CSS — کد 500 بدهند ولی هدرهای امنیتی `web.config` در پاسخ دیده شوند، یعنی فایل config خوانده شده و خطا در بخش دیگری از آن است. شایع‌ترین علت، تکراری بودن کلید در `requestFiltering/fileExtensions` است: IIS از قبل `.config`، `.cs` و `.csproj` را در همین مجموعه دارد و `<add>` دوبارهٔ آن‌ها کل بخش را نامعتبر می‌کند. در `web.config` پروژه، پیش از هر `<add>` یک `<remove fileExtension="..." />` گذاشته شده تا این اتفاق نیفتد.

برای تشخیص سریع، در File Manager هاست فایل `web.config` را موقتاً به `web.config.off` تغییر نام دهید و صفحه را دوباره باز کنید. اگر سایت بالا آمد، مشکل از config است؛ اگر باز هم 500 بود، مشکل در تنظیمات هاست است (نوع hosting دامنه در Plesk باید static باشد، نه .NET Application).

#### 500 روی ساب‌دامنهٔ Api

همین قاعده برای `Presentations/Api/web.config` هم برقرار است و در نسخهٔ اول آن رعایت نشده بود: سه کلید `.config`، `.cs` و `.csproj` بدون `<remove>` اضافه شده بودند و IIS برای **هر** درخواست — حتی `/api/site-settings` — صفحهٔ `500.19` برمی‌گرداند. اکنون هر `<add>` یک `<remove>` دارد.

سه علامت برای تشخیص سریع:

| نشانه | معنا |
| --- | --- |
| پاسخ HTML با متن «Cannot add duplicate collection entry … fileExtension» | همان تکراری بودن کلید؛ نسخهٔ اصلاح‌شدهٔ `web.config` را آپلود کنید |
| پاسخ HTML با متن «This configuration section cannot be used at this path» | بخشی در `web.config` روی هاست قفل است؛ نام همان بخش در پیام آمده |
| پاسخ HTML با متن `500.30` یا `500.31` و خالی بودن `logs\stdout*.log` | اپ اصلاً بالا نیامده؛ `appsettings.Production.json` (رشته‌های اتصال و `Authentication:SigningKey`) را بررسی کنید |
| پاسخ JSON با `"title":"خطا در پردازش درخواست"` | IIS سالم است و خطا از خود اپلیکیشن می‌آید؛ `code` و `traceId` را ببینید |

دو نکته که در `web.config` عمداً رعایت شده و نباید برگردند:

- `hiddenSegments` تنظیم نشده است، چون IIS آن را در سطح سرور قفل می‌کند و وجودش کل سایت را 500 می‌کند. همان کار با `fileExtensions` انجام می‌شود و `UseStaticFiles` هم فقط `wwwroot` را سرو می‌کند.
- پسوند `.xml` مسدود نشده است، چون `GET /api/seo/sitemap.xml` یک endpoint واقعی است و request filtering پیش از handler اجرا می‌شود؛ مسدود کردن آن جواب `404.7` می‌داد.

---

## ۵) نکات فنی مهم

### مایگریشن دیتابیس
در `appsettings.Production.json` که CI می‌سازد، `Database:MigrateOnStartup=true` است. در اولین استارت Api، هر ۱۲ DbContext به‌صورت خودکار مایگریت می‌شوند؛ یعنی جداول و `__EFMigrationsHistory` ساخته می‌شوند. برای اینکار اپ باید یک‌بار بالا بیاید (نیازی به دستور جداگانه نیست).

### سید داده‌ها
- **کاربران دمو** (`admin@onlineshop.local` و ...) در پروداکشن ساخته **نمی‌شوند** (`Seed:CreateDemoUsers=false`).
- کاربر ادمین پروداکشن از `Seed:Admin:Email` و `Seed:Admin:Password` ساخته می‌شود.
- نقش‌ها (`Admin`, `BackOffice`, `Customer`) همیشه ساخته می‌شوند.

### Production frontend origins and ModSecurity

Set the GitHub Actions Variables `WEBAPP_URL=https://hobootein.ir` and `BACKOFFICE_URL=https://admin.hobootein.ir`. The API deployment writes both origins to `Cors:Origins`. After changing either value, run the manual **Deploy API** workflow so CORS is enabled for the React storefront and the BackOffice.

The React storefront is a static site: `npm run build` writes `dist/` with the prerendered HTML of every product, category and story route, the sitemap and the service worker. Keep ModSecurity enabled; the storefront only needs plain `.html`, `.js`, `.css`, `.png`, `.svg` and `.webmanifest` responses.

Keep rule `930130` enabled: it correctly blocks direct requests for `web.config`. Neither front end requests `web.config` from the browser; IIS reads it on the server.

### CORS
origins مجاز از `Cors:Origins` خوانده می‌شوند که CI آن را با `WEBAPP_URL` و `BACKOFFICE_URL` پر می‌کند.

### تصاویر و فایل‌های آپلودی (`/Uploads`)

تصاویر محصول، دسته‌بندی و استوری در `wwwroot/Uploads` روی ساب‌دامنهٔ **Api** ذخیره می‌شوند و از همان‌جا به‌صورت **فایل استاتیک و فقط‌خواندنی** سرو می‌شوند؛ فروشگاه و پنل مدیریت آن‌ها را از مبدأ Api می‌خوانند (`mediaUrl()` در `site.ts`).

چند نکته که باید بدانید:

- **هیچ endpoint دانلودی برای تصاویر وجود ندارد و نباید اضافه شود.** سرو استاتیک خودش ETag، `Last-Modified`، `304`، `Range` و کش مرورگر/CDN را می‌دهد؛ یک endpoint واسط فقط حافظه و دیتابیس را درگیر می‌کند و این امکانات را از دست می‌دهد. نوشتن (آپلود) فقط از مسیر ادمین و با احراز هویت انجام می‌شود (`POST /api/admin/uploads/*`).
- **دسترسی مستقیم به پوشه در IIS لازم نیست و نباید داده شود.** `UseStaticFiles` فقط `wwwroot` را سرو می‌کند و بقیهٔ فایل‌های اپ (DLL، `appsettings`، `web.config`) از وب قابل خواندن نیستند.
- **`/Uploads` عمداً از Policy پیش‌فرض احراز هویت مستثنی است.** Api یک `FallbackPolicy` دارد که هر درخواست بدون endpoint را ملزم به ورود می‌کند؛ فایل استاتیک endpoint نیست. اگر فایل موجود باشد `UseStaticFiles` آن را قبل از احراز هویت سرو می‌کند، و اگر موجود نباشد `Program.cs` صریحاً `404` برمی‌گرداند. بدون این شاخه، پاسخ `401` بود و شبیه «این پوشه محافظت‌شده است» دیده می‌شد.
- **`401` روی `/Uploads/seed/*.svg` یعنی فایل روی هاست نیست، نه مشکل دسترسی پوشه.** یا دیپلوی Api اجرا نشده، یا پوشهٔ `wwwroot/Uploads/seed` در آپلود جا افتاده است. بعد از هر تغییر در تصاویر seed، ورک‌فلو **Deploy API** را دوباره اجرا کنید؛ خود ورک‌فلو وجود یکی از فایل‌های seed را بعد از آپلود بررسی می‌کند و در صورت نبود، با خطا متوقف می‌شود.
- **دیپلوی با `mirror --delete` نباید تصاویر آپلودی را پاک کند.** آپلودهای ادمین در build وجود ندارند، پس `wwwroot/Uploads` از mirror اصلی مستثنی شده و فقط مجموعهٔ seed به‌صورت افزایشی آپلود می‌شود. اگر این استثنا را بردارید، هر دیپلوی همهٔ تصاویر کاربران را حذف می‌کند.

### وب‌سرور (IIS/Plesk)
پنل مدیریت React یک `web.config` در `Presentations/backoffice.react/public/web.config` دارد که در بیلد به `dist` کپی می‌شود: هدرهای امنیتی، CSP با مبدأ API و قانون SPA fallback تا مسیرهایی مثل `/orders` یا `/catalog/{id}` بعد از رفرش به `index.html` برگردند.

فروشگاه React برای هر مسیر عمومی یک `index.html` از پیش ساخته‌شده دارد (`/products/{id}/index.html`، `/categories/{id}/index.html`، `/stories/{slug}/index.html`)، پس رفرش صفحه‌ی داخلی روی IIS بدون rewrite هم کار می‌کند. برای مسیرهای ناشناخته یک قانون SPA fallback به `index.html` ریشه اضافه کنید تا ۴۰۴ واقعی به صفحه‌ی «پیدا نشد» برسد.

> **پیش‌نیاز:** ماژول **URL Rewrite** باید روی IIS هاست نصب باشد (معمولاً روی هاست‌های Plesk ویندوز نصب است).

### HTTPS
حتماً برای هر سه ساب‌دامنه در Plesk گواهی SSL بگیرید (رایگان: **Let's Encrypt** از بخش SSL/TLS Certificates).

### اجرای تست‌های یکپارچه

`Tests/Integration.Tests` خود Api را در حافظه بالا می‌آورد و به یک **SQL Server واقعی** وصل می‌شود؛ بدون دیتابیس، هاست تست بالا نمی‌آید و همهٔ تست‌ها با پیام «The test host did not start» شکست می‌خورند.

- **روی ویندوز (لوکال):** بدون تنظیم اضافه اجرا می‌شود؛ از `(localdb)\MSSQLLocalDB` استفاده می‌کند.
- **روی لینوکس / CI:** LocalDB وجود ندارد. متغیر `ONLINESHOP_TEST_SQL` را به یک connection string پایه (سرور و کاربری، **بدون** `Database`) بدهید:

  ```bash
  export ONLINESHOP_TEST_SQL='Server=localhost,1433;User Id=sa;Password=...;TrustServerCertificate=True;Encrypt=False'
  dotnet test Tests/Integration.Tests/Integration.Tests.csproj -c Release
  ```

  هر اجرا دیتابیس مخصوص خودش را با نام یکتا می‌سازد (`ONLINESHOP_TEST_DB` برای نام ثابت). ورک‌فلو `CI` این کار را با یک کانتینر `mcr.microsoft.com/mssql/server:2022-latest` انجام می‌دهد؛ همان موتور SQL Serverی که پروداکشن استفاده می‌کند.

---

## ۷) دیپلوی دستی (بدون CI)

اگر می‌خواهید خودتان به‌صورت دستی (self-deployment) پابلیش کنید، یک اسکریپت آماده هست:

```powershell
.\publish-self-contained.ps1
```

این اسکریپت Api را به صورت **self-contained** (با runtime داخلی) منتشر می‌کند، یعنی روی هاست نیازی به نصب .NET 10 نیست. خروجی در `.\publish\api` قرار می‌گیرد؛ فقط کافی است آن را با FTP آپلود کنید. فروشگاه React با `npm run build` در `Presentations/WebApp.React/dist` و پنل مدیریت React در `Presentations/backoffice.react/dist` ساخته می‌شوند و همان پوشه‌ها روی داکیومنت‌روت سایت‌ها آپلود می‌شوند.

> **نکتهٔ مهم:** حتی در حالت self-contained، روی IIS/Plesk ماژول **ASP.NET Core Hosting Bundle** (ANCM) باید روی سرور نصب باشد (این ماژول بخشی از .NET Hosting Bundle است و معمولاً روی هاست‌های Plesk ویندوز نصب است). اگر هاست این ماژول را هم نداشت، تنها راه استفاده از VPS یا هاستی با پشتیبانی ASP.NET Core است.


| مشکل | راه‌حل |
|------|--------|
| خطای `Authentication:SigningKey باید ... تأمین شود` | Secret `AUTH_SIGNING_KEY` تنظیم نشده یا کوتاه‌تر از ۳۲ کاراکتر است. |
| خطای اتصال دیتابیس | `DB_SERVER`، نام دیتابیس‌ها و رمز را با پنل هاست تطبیق دهید. همچنین مطمئن شوید سرویس **SQL Server Browser** روی پورت UDP 1434 فعال است (برای نسخهٔ نام‌دار `.\MSSQLSERVER2025` ضروری است). |
| اپلود FTP ناموفق (SSL/TLS) | اگر هاست فقط FTPS را پشتیبانی می‌کند، در workflow خط `set ftp:ssl-allow no` را به `set ftp:ssl-allow yes` و `set ftp:ssl-force true` تغییر دهید. |
| صفحه‌ی اصلی فروشگاه بالا نمی‌آید | بررسی کنید `dist/index.html` و پوشه‌ی `assets` آپلود شده باشند و `VITE_API_BASE_URL` هنگام build روی نشانی درست API تنظیم شده باشد. |
| بعد از دیپلوی، نسخه‌ی قدیمی دیده می‌شود | کش سرویس‌ورکر؛ در Plesk یا با Ctrl+F5 رفرش کنید. همچنین `service-worker.js` با `updateViaCache: 'none'` ثبت شده تا خودش را به‌روز کند. |
| تست `Storefront.Tests` قبلاً fail می‌شد | دو تست قدیمی (متن انگلیسی loading و سازنده‌ی `CommerceApiClient`) اصلاح شدند. |

## Project selection and static configuration

Deploy manually from **Actions** by selecting **Deploy API**, **Deploy Storefront**, or **Deploy BackOffice**, then clicking **Run workflow**. Each workflow runs the build, publish and deploy steps for that project only. Pushes and pull requests to `master` run CI without deploying. The local publishing script publishes the API only: `./publish-self-contained.ps1 -Projects "api"`. Both React front ends are built with `npm run build`.

FTP deployment uses `lftp mirror --delete` with its default file comparison, which considers file size and modification time. Files that differ by size or timestamp are uploaded; files removed from the publish output are removed from the destination. FTP mirror does not compare file contents directly.

Both React front ends take their public configuration from build-time environment variables. The storefront uses `VITE_API_BASE_URL` (default `https://api.hobootein.ir`) and `VITE_SITE_URL` (public origin for canonical links, Open Graph and the sitemap). The admin panel uses `VITE_API_BASE_URL` and `VITE_APP_NAME`, and Deploy BackOffice builds it with the `API_BASE_URL` repository variable. All of these values are public by design. Put database credentials, signing keys, and other secrets in server-side API configuration; never put them in a frontend file.

The API's checked-in `appsettings.json` files contain defaults only. For local development, store database connection strings and `Authentication:SigningKey` with .NET User Secrets (the API project has a `UserSecretsId`) or environment variables. Production continues to receive API-only settings from GitHub Actions secrets. Because sensitive values were previously present in tracked API settings, rotate the affected database password(s) and signing key; removing them from the current files does not erase prior Git history.
