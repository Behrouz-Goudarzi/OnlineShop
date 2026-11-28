# WP-security — Round 3 §12 probes

Run: 2026-11-28, API on `http://localhost:5199`, `ASPNETCORE_ENVIRONMENT=Development`,
database `OnlineShop_Probe`, demo users with `Aa@123456`. Commands were run with
`python _secall.py` (JSON over `urllib`). The Production CSP check ran a second instance on
`http://localhost:5198` with `ASPNETCORE_ENVIRONMENT=Production`.

Each row is a **pending test ID** that §13 must turn into a real automated test unless the row
is marked N/A.

| ID | Check | Observed | Verdict | Pending test |
| --- | --- | --- | --- | --- |
| P-SEC-01 | Hardening headers on a JSON response | `X-Content-Type-Options=nosniff`, `X-Frame-Options=DENY`, `Referrer-Policy=no-referrer`, `Permissions-Policy` closes camera/microphone/geolocation/payment/usb/interest-cohort, `Cross-Origin-Opener-Policy=same-origin`, `Server` and `X-Powered-By` absent | Pass | `T-SEC-001` |
| P-SEC-01P | CSP on a real **Production** response (`/api/...`, `/Uploads/...`, `/api/auth/me`) | every response carried `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'` | Pass | `T-SEC-002` |
| P-SEC-01S | Static upload response headers | `Content-Security-Policy: default-src 'none'; style-src 'unsafe-inline'; img-src 'self' data:; media-src 'self'`, `Cross-Origin-Resource-Policy: cross-origin`, `Cache-Control: public, max-age=86400` | Pass | `T-SEC-003` |
| P-SEC-02 | Disallowed origin gets no `Access-Control-Allow-Origin` | header absent for `https://evil.example` | Pass | `T-SEC-004` |
| P-SEC-03 | Allow-listed origin gets `ACAO` and no wildcard | `http://localhost:5173` echoed | Pass | `T-SEC-005` |
| P-SEC-04 | CORS preflight | `OPTIONS /api/auth/login` → 204, `Access-Control-Allow-Methods: POST` | Pass | `T-SEC-006` |
| P-SEC-05 | Sign-in returns an access token and a refresh token | both present | Pass | `T-SEC-007` |
| P-SEC-06 | Refresh rotates; replay drops the family | rotate 200, replay 401, the rotated token then 401 | Pass | `T-SEC-008` |
| P-SEC-07 | Logout revokes the refresh token | logout 204, refresh afterwards 401 | Pass | `T-SEC-009` |
| P-SEC-08 | Over-posted `userId`/`role` on an address are ignored | 201, owner is the caller | Pass | `T-SEC-010` |
| P-SEC-09 | A real PNG is accepted with a random name | 200, `Uploads/<32-hex>.png` | Pass | `T-SEC-011` |
| P-SEC-10 | A PHP payload renamed `.png` is refused | 400 (magic-byte check) | Pass | `T-SEC-012` |
| P-SEC-11 | SVG is refused | 400 | Pass | `T-SEC-013` |
| P-SEC-12 | Anonymous upload | 401 | Pass | `T-SEC-014` |
| P-SEC-13 | Customer upload | 403 | Pass | `T-SEC-015` |
| P-SEC-14 | A customer cannot read the admin wallet ledger | 403 | Pass | `T-SEC-016` |
| P-SEC-15 | A customer cannot credit a wallet | 403 | Pass | `T-SEC-017` |
| P-SEC-16 | An anonymous caller cannot read a customer's order (IDOR) | 401 | Pass | `T-SEC-018` |
| P-SEC-18 | Client-sent `total`/`price` on an order | 400; the server reads ids and quantities only, prices come from the pricing engine | Pass | `T-SEC-019` |
| P-SEC-19 | Negative `skip` / huge `take` are clamped | 200 | Pass | `T-SEC-020` |
| P-SEC-20 | Admin starts a read-only impersonation | 200, `readOnly=true`, no `refreshToken` in the reply | Pass | `T-SEC-021` |
| P-SEC-21 | The impersonation token can read | 200 | Pass | `T-SEC-022` |
| P-SEC-22 | The impersonation token cannot write | 403, `code=auth.impersonation_read_only` | Pass | `T-SEC-023` |
| P-SEC-23 | A customer cannot start an impersonation | 403 | Pass | `T-SEC-024` |
| P-SEC-24 | An admin cannot impersonate themselves | 400 | Pass | `T-SEC-025` |
| P-SEC-25 | Login flood is throttled per IP | `401, 401, 429 ×12` | Pass | `T-SEC-026` |
| P-SEC-26 | OTP-request flood is throttled per IP | `200 ×5`, then `429 ×3` | Pass | `T-SEC-027` |
| P-SEC-27 | Checkout submit is throttled per IP | `201 ×20`, then `429 ×4` | Pass | `T-SEC-028` |
| P-SEC-28 | Gift-card lookup/redeem is throttled per IP | `429 ×6` (window already spent by the checkout flood) | Pass | `T-SEC-029` |

## Controls that are not applicable (no code path exists)

| §12 item | Status | Evidence |
| --- | --- | --- |
| OTP phone-change re-verification (SIM-swap defence) | N/A | `PUT /api/auth/me` only accepts `DisplayName`; there is no phone or e-mail change endpoint, so there is no unverified change to guard. `ErrorCodes.AuthPhoneChangeRequiresVerification` stays unused until such an endpoint exists. |
| CSV import protection | N/A | no CSV import feature exists in the solution (`rg -n "Csv\|CsvHelper\|Import"` finds none), so there is nothing to protect. The CSV **export** requested in §10 is built with formula-injection escaping instead. |
| OTP hashing, attempt limit, expiry, per-number throttle | Done | `AuthEndpoints`: PBKDF2-SHA256 100k iterations over a per-challenge salt, 5 attempts, 5-minute expiry, 60-second per-e-mail cooldown, `otp-request`/`otp-verify` rate-limit policies (probes P-SEC-26). |

## Dependency audit

| Command | Result |
| --- | --- |
| `dotnet list OnlineShop.slnx package --vulnerable --include-transitive` | no vulnerable packages in any project |
| `npm audit --audit-level=high` (`Presentations/WebApp.React`) | `found 0 vulnerabilities` |
| `npm audit --audit-level=high` (`Presentations/backoffice.react`) | `found 0 vulnerabilities` |
