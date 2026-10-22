# راه‌اندازی CI/CD روی هاست اشتراکی Plesk (ویندوز + SQL Server + FTP)

این پروژه با یک workflow خودکار (`.github/workflows/deploy.yml`) روی هاست اشتراکی دیپلوی می‌شود:

- **Api** → ساب‌دامنه `api.example.com` (برنامه‌ی ASP.NET Core با ۱۲ دیتابیس SQL Server)
- **WebApp** → ساب‌دامنه `shop.example.com` (فایل‌های استاتیک Blazor WASM)
- **BackOffice** → ساب‌دامنه `admin.example.com` (فایل‌های استاتیک Blazor WASM)

در هر push به `master`، ابتدا بیلد و تست اجرا می‌شود و در صورت موفقیت، خروجی publish شده با FTP روی هاست آپلود می‌شود. دیتابیس‌ها در اولین استارت Api به‌صورت خودکار مایگریت می‌شوند.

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
4. مطمئن شوید پوشه‌ی `httpdocs` ساب‌دامنه‌های `shop` و `admin` خالی است (فایل‌ها توسط CI آپلود می‌شوند).

### ج) ساخت ۱۲ دیتابیس SQL Server
روی هاست Plesk به **Databases → Add Database** بروید و این ۱۲ دیتابیس را بسازید (نام‌ها باید دقیقاً با همین الگو باشند):

| # | نام دیتابیس | نام کاربر پیشنهادی |
|---|------------|-------------------|
| 1 | `onlineshop_catalog` | `onlineshop_catalog` |
| 2 | `onlineshop_inventory` | `onlineshop_inventory` |
| 3 | `onlineshop_accounting` | `onlineshop_accounting` |
| 4 | `onlineshop_orders` | `onlineshop_orders` |
| 5 | `onlineshop_payments` | `onlineshop_payments` |
| 6 | `onlineshop_cart` | `onlineshop_cart` |
| 7 | `onlineshop_identity` | `onlineshop_identity` |
| 8 | `onlineshop_engagement` | `onlineshop_engagement` |
| 9 | `onlineshop_content` | `onlineshop_content` |
| 10 | `onlineshop_advertising` | `onlineshop_advertising` |
| 11 | `onlineshop_shipping` | `onlineshop_shipping` |
| 12 | `onlineshop_sitesettings` | `onlineshop_sitesettings` |

> **نکته:** می‌توانید برای همه یک رمز مشترک بگذارید. اگر هاست به شما `host:port` مخصوص SQL Server داد (مثلاً `sql.example.com,1433`) همان را یادداشت کنید.

**نکتهٔ مهم دربارهٔ نسخهٔ نام‌دار SQL Server:** روی این سرور، SQL Server به صورت نسخهٔ نام‌دار `.\MSSQLSERVER2025` اجرا می‌شود. برای اتصال به آن:
- در `DB_SERVER` مقدار `.\MSSQLSERVER2025` یا `localhost\MSSQLSERVER2025` را بگذارید.
- مطمئن شوید سرویس **SQL Server Browser** روی پورت UDP 1434 فعال است (برای resolve کردن نام نسخه به پورت).
- اگر Browser service غیرفعال است، باید پورت TCP مستقیم را پیدا کرده و در `DB_SERVER` به صورت `localhost,PORT` بگذارید (مثلاً `localhost,49217`).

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
| `DB_SERVER` | آدرس SQL Server هاست. چون روی سرور از نسخهٔ نام‌دار `.\MSSQLSERVER2025` استفاده می‌شود، این مقدار را بگذارید: `.\MSSQLSERVER2025` یا `localhost\MSSQLSERVER2025` |
| `DB_PASSWORD` | رمز یکسان دیتابیس‌ها |
| `DB_NAME_PREFIX` | `onlineshop_` |
| `DB_USER_PREFIX` | `onlineshop_` |
| `AUTH_SIGNING_KEY` | یک رشته تصادفی **حداقل ۳۲ کاراکتری** (مثلاً خروجی `openssl rand -base64 48`) |
| `ADMIN_EMAIL` | ایمیل ادمین پروداکشن، مثلاً `admin@myshop.ir` |
| `ADMIN_PASSWORD` | رمز ادمین پروداکشن (حداقل ۸ کاراکتر، شامل حروف بزرگ، عدد و نویسه‌ی خاص) |
| `PLESK_API_TOKEN` | فقط برای ساخت خودکار دیتابیس — اختیاری |

### تب Variables (مقادیر عمومی)

| نام Variable | مثال |
|-------------|------|
| `API_BASE_URL` | `https://api.myshop.ir/` (حتماً با `/` انتهایی) |
| `WEBAPP_URL` | `https://shop.myshop.ir` |
| `BACKOFFICE_URL` | `https://admin.myshop.ir` |
| `FTP_DIR_API` | `./Api.hobootein.ir/` |
| `FTP_DIR_WEBAPP` | `./httpdocs/` |
| `FTP_DIR_BACKOFFICE` | `./Admin.hobootein.ir/` |
| `FTP_PORT` | `21` (اختیاری) |

> مسیرهای `FTP_DIR_*` بسته به تنظیمات هاست متفاوت است. بعد از اولین اجرا، اگر فایل‌ها در جای درست نبود، مسیر را از پنل هاست پیدا و اصلاح کنید. هر ساب‌دامنه در Plesk معمولاً `httpdocs` خودش را دارد.

---

## ۳) ساخت خودکار دیتابیس‌ها با Plesk REST API (اختیاری)

اگر می‌خواهید CI خودش ۱۲ دیتابیس را بسازد:

1. در پنل Plesk به **Tools & Settings → API → Enable API** بروید و یک **API Access Key** بسازید.
2. در GitHub این متغیرها/سکرت را تنظیم کنید:
   - Variable: `ENABLE_PLESK_DB_API` = `true`
   - Variable: `PLESK_URL` = `https://myshop.ir:8443`
   - Variable: `PLESK_DOMAIN` = `myshop.ir` (دامنه‌ی اصلی که ساب‌دامنه‌ها زیرمجموعه‌ی آن‌اند)
   - Secret: `PLESK_API_TOKEN` = کلید API

اگر این قابلیت در هاست شما غیرفعال است، همان بخش جدول دستی (بخش ۱-ج) کافی است.

---

## ۴) اجرای اولین دیپلوی

1. تغییرات را commit و push کنید:
   ```bash
   git add .
   git commit -m "ci: add plesk deployment pipeline"
   git push origin master
   ```
2. در تب **Actions** گیت‌هاب، workflow با نام `CI/CD` را دنبال کنید.
3. مراحل: `Build & Test` → `Publish` → `Generate appsettings.Production.json` → `Deploy (FTP)` برای هر سه اپ.
4. بعد از آپلود Api، در پنل Plesk روی ساب‌دامنه‌ی `api` گزینه‌ی **Restart Application** (یا Recycle App Pool) را بزنید تا مایگریشن‌ها اجرا شوند.

### بررسی سلامت
- `https://api.myshop.ir/swagger` فقط در Development نمایش داده می‌شود؛ برای بررسی سلامت می‌توانید یک endpoint ساده مثل `https://api.myshop.ir/` را باز کنید.
- ورود به BackOffice: `https://admin.myshop.ir` با `ADMIN_EMAIL` و `ADMIN_PASSWORD`.

---

## ۵) نکات فنی مهم

### مایگریشن دیتابیس
در `appsettings.Production.json` که CI می‌سازد، `Database:MigrateOnStartup=true` است. در اولین استارت Api، هر ۱۲ DbContext به‌صورت خودکار مایگریت می‌شوند؛ یعنی جداول و `__EFMigrationsHistory` ساخته می‌شوند. برای اینکار اپ باید یک‌بار بالا بیاید (نیازی به دستور جداگانه نیست).

### سید داده‌ها
- **کاربران دمو** (`admin@onlineshop.local` و ...) در پروداکشن ساخته **نمی‌شوند** (`Seed:CreateDemoUsers=false`).
- کاربر ادمین پروداکشن از `Seed:Admin:Email` و `Seed:Admin:Password` ساخته می‌شود.
- نقش‌ها (`Admin`, `BackOffice`, `Customer`) همیشه ساخته می‌شوند.

### CORS
origins مجاز از `Cors:Origins` خوانده می‌شوند که CI آن را با `WEBAPP_URL` و `BACKOFFICE_URL` پر می‌کند.

### وب‌سرور (IIS/Plesk)
هر دو اپ Blazor یک `web.config` دارند که:
- MIME typeهای لازم Blazor WASM (`.wasm`, `.dat`, `.blat`, `.dll`) را ثبت می‌کند.
- قانون SPA fallback دارد تا URLهایی مثل `/products/123` به `index.html` برگردند (بدون این، رفرش صفحه‌ی داخلی 404 می‌دهد).

> **پیش‌نیاز:** ماژول **URL Rewrite** باید روی IIS هاست نصب باشد (معمولاً روی هاست‌های Plesk ویندوز نصب است).

### HTTPS
حتماً برای هر سه ساب‌دامنه در Plesk گواهی SSL بگیرید (رایگان: **Let's Encrypt** از بخش SSL/TLS Certificates).

---

## ۷) دیپلوی دستی (بدون CI)

اگر می‌خواهید خودتان به‌صورت دستی (self-deployment) پابلیش کنید، یک اسکریپت آماده هست:

```powershell
.\publish-self-contained.ps1
```

این اسکریپت Api را به صورت **self-contained** (با runtime داخلی) منتشر می‌کند، یعنی روی هاست نیازی به نصب .NET 10 نیست. خروجی در `.\publish\api`، `.\publish\webapp` و `.\publish\backoffice` قرار می‌گیرد؛ فقط کافی است آن‌ها را با FTP آپلود کنید.

> **نکتهٔ مهم:** حتی در حالت self-contained، روی IIS/Plesk ماژول **ASP.NET Core Hosting Bundle** (ANCM) باید روی سرور نصب باشد (این ماژول بخشی از .NET Hosting Bundle است و معمولاً روی هاست‌های Plesk ویندوز نصب است). اگر هاست این ماژول را هم نداشت، تنها راه استفاده از VPS یا هاستی با پشتیبانی ASP.NET Core است.


| مشکل | راه‌حل |
|------|--------|
| خطای `Authentication:SigningKey باید ... تأمین شود` | Secret `AUTH_SIGNING_KEY` تنظیم نشده یا کوتاه‌تر از ۳۲ کاراکتر است. |
| خطای اتصال دیتابیس | `DB_SERVER`، نام دیتابیس‌ها و رمز را با پنل هاست تطبیق دهید. همچنین مطمئن شوید سرویس **SQL Server Browser** روی پورت UDP 1434 فعال است (برای نسخهٔ نام‌دار `.\MSSQLSERVER2025` ضروری است). |
| اپلود FTP ناموفق (SSL/TLS) | اگر هاست فقط FTPS را پشتیبانی می‌کند، در workflow خط `set ftp:ssl-allow no` را به `set ftp:ssl-allow yes` و `set ftp:ssl-force true` تغییر دهید. |
| صفحه‌ی اصلی WebApp بالا نمی‌آید | MIME type `.wasm` و ماژول URL Rewrite را چک کنید؛ `web.config` باید در ریشه‌ی سایت باشد. |
| بعد از دیپلوی، نسخه‌ی قدیمی دیده می‌شود | کش سرویس‌ورکر؛ در Plesk یا با Ctrl+F5 رفرش کنید. همچنین `service-worker.js` با `updateViaCache: 'none'` ثبت شده تا خودش را به‌روز کند. |
| تست `Storefront.Tests` قبلاً fail می‌شد | دو تست قدیمی (متن انگلیسی loading و سازنده‌ی `CommerceApiClient`) اصلاح شدند. |
