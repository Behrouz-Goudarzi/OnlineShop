# راه‌اندازی CI/CD روی هاست اشتراکی Plesk (ویندوز + SQL Server + FTP)

این مخزن CI خودکار و سه workflow دیپلوی دستی دارد. برای هر پروژه، workflow جداگانهٔ **Deploy API**، **Deploy WebApp** یا **Deploy BackOffice** را از تب Actions اجرا کنید:

- **Api** → ساب‌دامنه `api.example.com` (برنامه‌ی ASP.NET Core با یک دیتابیس مشترک SQL Server)
- **WebApp** → ساب‌دامنه `shop.example.com` (فایل‌های استاتیک Blazor WASM)
- **BackOffice** → ساب‌دامنه `admin.example.com` (فایل‌های استاتیک Blazor WASM)

در push و pull request به `master` فقط build و test اجرا می‌شود؛ دیپلوی فقط با اجرای دستی workflow همان پروژه انجام می‌شود. دیتابیس‌ها در اولین استارت Api به‌صورت خودکار مایگریت می‌شوند.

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
| `WEBAPP_URL` | `https://shop.myshop.ir` |
| `BACKOFFICE_URL` | `https://admin.myshop.ir` |
| `FTP_DIR_API` | `./Api.hobootein.ir/` |
| `FTP_DIR_WEBAPP` | `./httpdocs/` |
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
2. در تب **Actions**، workflow پروژهٔ موردنظر را انتخاب کنید: **Deploy API**، **Deploy WebApp** یا **Deploy BackOffice**.
3. روی **Run workflow** بزنید. همان پروژه به‌ترتیب Build، Publish و Deploy می‌شود.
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

### Production frontend origins and ModSecurity

Set the GitHub Actions Variables `WEBAPP_URL=https://hobootein.ir` and `BACKOFFICE_URL=https://admin.hobootein.ir`. The API deployment writes both origins to `Cors:Origins`. After changing either value, run the manual **Deploy API** workflow so CORS is enabled for both the WebApp and BackOffice.

Blazor WebAssembly loads ICU files from `/_framework/*.dat`. OWASP CRS rule `920440` blocks `.dat` URLs under its restricted-extension policy. In Plesk, open **Domains > hobootein.ir > Web Application Firewall (ModSecurity) > Switch off security rules**, add rule ID `920440`, and apply. Repeat for the admin domain if it serves its own WebAssembly app. This disables rule `920440` for that domain; keep ModSecurity enabled. If the admin app is hosted under another Plesk domain, apply the exception there instead.

Keep rule `930130` enabled: it correctly blocks direct requests for `web.config`. The WebApp and BackOffice published service workers now omit `web.config` from their precache requests; deploy both frontends to publish this fix.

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

## Project selection and static configuration

Deploy manually from **Actions** by selecting **Deploy API**, **Deploy WebApp**, or **Deploy BackOffice**, then clicking **Run workflow**. Each workflow runs three ordered jobs: Build, Publish, and Deploy for that project only. Pushes and pull requests to `master` run CI without deploying. The local publishing script accepts a comma-separated selection with `-Projects`, for example `./publish-self-contained.ps1 -Projects "webapp,backoffice"`.

FTP deployment uses `lftp mirror --delete` with its default file comparison, which considers file size and modification time. Files that differ by size or timestamp are uploaded; files removed from the publish output are removed from the destination. FTP mirror does not compare file contents directly.

Blazor's public runtime configuration belongs in `Presentations/WebApp/wwwroot/appsettings.json` (and the corresponding BackOffice `wwwroot` file). The deploy workflows set the production API URL before `dotnet publish`, so both Blazor's boot manifest and service-worker manifest contain the correct integrity hash. FTP uploads the contents of `publish/webapp/wwwroot` and `publish/backoffice/wwwroot` directly to the static site document root, placing `appsettings.json` at `/appsettings.json`. This file is downloadable by design: keep only public values such as the API base URL there. The API URL defaults to `https://api.hobootein.ir/`; override it with the repository variable `API_BASE_URL` if the Plesk API subdomain differs. Put database credentials, signing keys, and other secrets in server-side API configuration; never put them in either Blazor `wwwroot` appsettings file.

The API's checked-in `appsettings.json` files contain defaults only. For local development, store database connection strings and `Authentication:SigningKey` with .NET User Secrets (the API project has a `UserSecretsId`) or environment variables. Production continues to receive API-only settings from GitHub Actions secrets. Because sensitive values were previously present in tracked API settings, rotate the affected database password(s) and signing key; removing them from the current files does not erase prior Git history.
