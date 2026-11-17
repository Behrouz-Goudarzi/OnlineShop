**نکات امنیتی**:
- JWT Signing Key Development در کد hardcoded است (`development-only-signing-key-not-for-production`) — در Production باید secret خارجی باشد.
- OTP challenges در `ConcurrentDictionary` در حافظه (in-memory) — در Restart از بین می‌رود.
- Refresh Token hash شده (SHA256) در دیتابیس ذخیره می‌شود.
- Access Token 15 دقیقه، Refresh 14 روز.
