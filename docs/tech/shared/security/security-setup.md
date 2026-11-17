# پیکربندی امن اسرار

فایل `Presentations/Api/appsettings.Development.json` نباید رمز دیتابیس یا کلید امضای واقعی داشته باشد. تنظیمات توسعه اکنون رشته‌های اتصال خالی و یک کلید ثابتِ مخصوص توسعه دارد؛ برای اجرای محلی، رشته‌های اتصال را با User Secrets یا متغیرهای محیطی تأمین کنید.

## توسعهٔ محلی

شناسهٔ User Secrets از قبل در `Presentations/Api/Api.csproj` تعریف شده است. رشته‌های اتصال را با مقادیر محیط توسعهٔ خود تنظیم کنید:

```powershell
dotnet user-secrets set "ConnectionStrings:Catalog" "<development connection string>" --project Presentations/Api/Api.csproj
dotnet user-secrets set "ConnectionStrings:Inventory" "<development connection string>" --project Presentations/Api/Api.csproj
dotnet user-secrets set "ConnectionStrings:Accounting" "<development connection string>" --project Presentations/Api/Api.csproj
dotnet user-secrets set "ConnectionStrings:Orders" "<development connection string>" --project Presentations/Api/Api.csproj
dotnet user-secrets set "ConnectionStrings:Payments" "<development connection string>" --project Presentations/Api/Api.csproj
dotnet user-secrets set "ConnectionStrings:Cart" "<development connection string>" --project Presentations/Api/Api.csproj
dotnet user-secrets set "ConnectionStrings:Identity" "<development connection string>" --project Presentations/Api/Api.csproj
dotnet user-secrets set "ConnectionStrings:Engagement" "<development connection string>" --project Presentations/Api/Api.csproj
dotnet user-secrets set "ConnectionStrings:Content" "<development connection string>" --project Presentations/Api/Api.csproj
dotnet user-secrets set "ConnectionStrings:Advertising" "<development connection string>" --project Presentations/Api/Api.csproj
dotnet user-secrets set "ConnectionStrings:Shipping" "<development connection string>" --project Presentations/Api/Api.csproj
dotnet user-secrets set "ConnectionStrings:SiteSettings" "<development connection string>" --project Presentations/Api/Api.csproj
dotnet user-secrets set "Authentication:SigningKey" "<random key of at least 32 characters>" --project Presentations/Api/Api.csproj
```

در PowerShell می‌توان یک رشتهٔ اتصال مشترک را در متغیر محلی نگه داشت و برای هر نام ثبت کرد؛ مقدار آن را در فایل پروژه یا history دستورات commit نکنید.

## محیط پروداکشن

اسرار را در secret store محیط استقرار ثبت کنید. نام متغیرهای محیطی از الگوی `ConnectionStrings__Catalog` و `Authentication__SigningKey` پیروی می‌کند. برای هر دیتابیس، نام متناظر را از فهرست بالا به‌کار ببرید. کلید پروداکشن باید جدا از کلید توسعه و حداقل ۳۲ نویسهٔ تصادفی باشد.

اگر رمز یا کلیدی قبلاً در مخزن یا گزارش‌های build ثبت شده، حذف مقدار از فایل فعلی به‌تنهایی آن را باطل نمی‌کند؛ اعتبارنامهٔ دیتابیس و کلید امضا را در سامانهٔ مقصد تعویض کنید و تاریخچهٔ دسترسی را بررسی کنید.
