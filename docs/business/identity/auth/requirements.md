#### ۴.۴.8 هویت (Identity)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| Register | `AuthEndpoints.cs` | POST `/api/auth/register` (Customer) |
| Login | `LoginAsync` | POST `/api/auth/login` (JWT+Refresh) |
| LoginBackOffice | `LoginBackOfficeAsync` | POST `/api/auth/login/backoffice` (باید نقش BackOffice/Admin داشته باشد) |
| OTP Request/Verify | `RequestOtpAsync`, `VerifyOtpAsync` | OTP 6 رقمی، 5 دقیقه، حداکثر 5 تلاش (در Development کد نمایش داده می‌شود) |
| Refresh | `RefreshAsync` | Refresh Token چرخشی |
| Me/Profile | `/api/auth/me`, `/api/auth/me` (PUT) | پروفایل کاربر |

**مدل کاربر**: `ApplicationUser : IdentityUser<Guid>` با `DisplayName`, `IsActive`. نقش‌ها: Customer, BackOffice, Admin. Policyها: BackOffice (Admin/BackOffice), Customer, CustomerOrBackOffice, AdminOnly.

### ۶.۲۰ تغییر نقش یا دسترسی کاربر
- **جریان فعلی**: در Identity، کاربر با نقش Customer ثبت می‌شود. تغییر نقش از طریق API کاربران وجود ندارد (فقط لیست کاربران `/api/users`).

### ۷.۱۱ هویت و دسترسی (FR-IDN)

**FR-IDN-001 | ثبت‌نام و ورود**
- **بیان**: سیستم باید ثبت‌نام (Email/Password/DisplayName) و ورود با JWT را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `AuthEndpoints` (Register, Login).

**FR-IDN-002 | OTP**
- **بیان**: سیستم باید درخواست و تایید کد یک‌بارمصرف 6 رقمی را پشتیبانی کند (۵ دقیقه، حداکثر ۵ تلاش).
- **وضعیت**: Implemented (Development کد نمایش داده می‌شود؛ Production نیاز به provider SMS دارد).
- **منبع**: `RequestOtpAsync`, `VerifyOtpAsync`.

**FR-IDN-003 | نقش و مجوز**
- **بیان**: سیستم باید نقش‌های Customer/BackOffice/Admin و policyهای مربوطه را داشته باشد.
- **وضعیت**: Implemented.
- **منبع**: `IdentityRegistration` (AddAuthorization).

**FR-IDN-004 | پروفایل و تغییر رمز**
- **بیان**: سیستم باید ویرایش DisplayName و تغییر رمز عبور را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `UpdateProfileAsync`, `ChangePasswordAsync`.

**DEC-IDN-001 (تصمیم باز)**: آیا توکن باید در localStorage persist شود؟ (فعلاً نیست، فقط در حافظه AuthSession)
