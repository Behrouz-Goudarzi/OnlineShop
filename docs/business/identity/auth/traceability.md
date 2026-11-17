## ۱۱. هویت و دسترسی (FR-IDN)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-IDN-001 | Existing | ثبت‌نام و ورود | `AuthEndpoints` (Register, Login) | JWT + Refresh Token | Implemented | — | — |
| FR-IDN-002 | Existing | OTP | `RequestOtpAsync`, `VerifyOtpAsync` | ۶ رقمی، ۵ دقیقه، ۵ تلاش | Implemented | Provider SMS در Production | — |
| FR-IDN-003 | Existing | نقش و مجوز | `IdentityRegistration` (Policyها) | BackOffice, AdminOnly, Customer | Implemented | — | — |
| FR-IDN-004 | Existing | پروفایل و تغییر رمز | `UpdateProfileAsync`, `ChangePasswordAsync` | DisplayName، Password | Implemented | — | — |
| DEC-IDN-001 | Proposed | persist کردن توکن | — | localStorage vs فقط حافظه | Missing | DEC-IDN-001 | امنیت |

---
