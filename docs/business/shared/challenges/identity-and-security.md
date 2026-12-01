# Identity and security — challenge scenarios

## Normal flow

1. Customer registers or logs in with password or OTP; the API returns a short-lived access token and a refresh token.
2. The client refreshes silently before expiry; logout revokes the refresh token.
3. Admin signs in through the back-office endpoint and receives role claims.
4. Every endpoint requires authentication (FallbackPolicy) and, for admin writes, an explicit role policy.

## Challenge scenarios

| Trigger | What can go wrong | Rule | API | Message | Compensation | Test | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| OTP brute force | Account takeover | Per-IP `otp-verify` rate limit plus a maximum of 5 attempts per code | `429` with `Retry-After`; `401` for an incorrect or exhausted code | «تعداد درخواست‌ها بیش از حد مجاز است؛ کمی بعد دوباره تلاش کنید.» | Exhausted code cannot authenticate | `T-IDN-001` | Covered (`OtpRateLimitTests.Otp_verification_is_rate_limited_per_ip` and `OtpAttemptLimitTests.Otp_code_is_rejected_after_five_incorrect_attempts`) |
| SMS bombing | Cost and harassment | `otp-request` rate limit per phone and per IP | `429` `auth.otp_throttled` | «درخواست کد زیاد بوده است.» | None | `T-IDN-002` | Covered by rate limiter |
| SIM swap / phone-number change | Account takeover | Phone change requires the current password plus OTP to the old number | `409` `auth.phone_change_requires_verification` | «برای تغییر شماره، تأیید شمارهٔ فعلی لازم است.» | None | `T-IDN-003` | Open |
| Session theft | Long-lived stolen token | Short access TTL plus refresh rotation; logout revokes | `401` | «نشست شما منقضی شده است؛ دوباره وارد شوید.» | Refresh family revoked | `T-IDN-004` | Covered (`RefreshTokenReplayTests` verifies 15-minute access expiry, refresh rotation, logout revocation and family revocation after replay) |
| IDOR on orders, addresses, invoices, files | Reading another customer's data | Ownership filter in the handler, not only in the UI | `404` | «منبع پیدا نشد.» | None | `T-SEC-001` | Covered (`IdorAndMassAssignmentTests` (orders, addresses, wallet, points and returns of another customer)) |
| Mass assignment / over-posting price or role | Privilege escalation | Request DTOs are explicit; unknown fields rejected; price never accepted from the client | `400` `request.unknown_field` | «درخواست نامعتبر است.» | None | `T-SEC-002` | Covered (`IdorAndMassAssignmentTests.A_client_cannot_send_a_price_and_have_it_used` and `A_client_cannot_choose_the_owner_of_an_address`) |
| Lower-privilege admin calls a higher-privilege endpoint | Unauthorized action | Every admin group carries a policy; `AdminOnly` for settings | `403` | «دسترسی لازم را ندارید.» | None | `T-SEC-003` | Covered (`AuthorizationMatrixTests.Every_endpoint_enforces_its_policy` plus `FrontendPermissionParityTests`) |
| Role changed while a token is still valid | Stale privileges | Short TTL plus revoke-on-role-change | `401` | «دسترسی شما تغییر کرد؛ دوباره وارد شوید.» | Refresh tokens revoked | `T-SEC-004` | Open |
| Deactivated customer with open orders | Ghost account | Deactivation keeps order history readable but blocks new orders | `403` `auth.account_disabled` | «حساب شما غیرفعال شده است.» | None | `T-SEC-005` | Open |
| Admin impersonation | Unaudited access | Impersonation is read-only and writes an audit entry | `200` | Admin: «شما در حالت مشاهدهٔ حساب کاربر هستید.» | Audit record | `T-SEC-006` | Covered (`ImpersonationTests.Impersonation_is_read_only_and_the_start_is_audited` verifies the target identity, blocked write, and actor/target audit row) |
| Upload with a fake extension, huge size, or SVG with scripts | Stored XSS / disk exhaustion | Extension, size and magic bytes checked; SVG rejected; uploaded media served with `nosniff` and a restrictive CSP | `400` invalid image; `200` for a safe upload | «فقط تصویر معتبر JPG/PNG/WebP/GIF تا ۵ مگابایت.» | Rejected file is discarded | `T-SEC-007` | Covered (`ImageUploadPolicyTests` covers type, size and signatures; `ImageUploadSecurityTests.Rejects_svg_and_serves_an_accepted_image_with_browser_security_headers` covers endpoint rejection and safe static serving) |
| CSV import with formula injection | Spreadsheet code execution | Cells starting with `=`, `+`, `-`, `@` are prefixed with `'` | `200` | — | Sanitised export | `T-SEC-008` | Open |
| Refresh token replay after rotation | Token reuse | A reused refresh token revokes the whole family | `401` | «نشست شما بسته شد؛ دوباره وارد شوید.» | Family revoked | `T-SEC-009` | Covered (`RefreshTokenReplayTests.Reusing_a_rotated_refresh_token_revokes_the_entire_family`) |
| Login lockout after repeated failures | Brute force | Lockout after 5 failures for 15 minutes | `423` Locked | «حساب موقتاً قفل شد.» | None | `T-SEC-010` | Covered (`AccountLockoutTests.Five_wrong_passwords_lock_the_account_for_fifteen_minutes` asserts five failures, the persisted lockout window and refusal of the correct password while locked) |

## KPIs

| Metric | Computation | Screen |
| --- | --- | --- |
| Failed login rate | failed ÷ attempted logins | dashboard (`screen: —`) |
| OTP delivery success | delivered ÷ requested | notifications (`screen: —`) |
| Privilege-denied count | 403 responses per day | audit (`screen: —`) |
| Active sessions | refresh tokens not revoked | account (`screen: —`) |
