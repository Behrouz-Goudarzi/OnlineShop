# Identity session and refresh-token security audit — 2026-12-09

## Scope and evidence

This review covers `Services/Identity/Identity/Features/Auth/AuthEndpoints.cs`,
`Services/Identity/Identity/Persistence/IdentityDbContext.cs`,
`Tests/Integration.Tests/RefreshTokenReplayTests.cs`, and
`Tests/Integration.Tests/AccountLockoutTests.cs`. It does not inspect live credentials,
production databases, or deployed secret values.

## Existing controls

- Access tokens are signed JWTs using HS256, validated for issuer, audience, signing key,
  lifetime, and allowed algorithm. The configured lifetime is 15 minutes and validation allows
  a one-minute clock skew.
- Refresh tokens are generated from 64 random bytes. Only the SHA-256 hex digest is persisted;
  the database enforces a unique digest index. Tokens expire after 14 days.
- A refresh rotates the presented token. Reusing a revoked token rejects the request and revokes
  all still-active refresh tokens for that user. There is no persisted token-family identifier, so
  replay response is user-wide and can sign out other devices.
- Logout is anonymous so it remains usable after the access token expires. It revokes the exact
  presented active refresh token and returns no content for unknown or already-revoked tokens.
- A successful password change revokes the user's active refresh tokens. Password lockout is
  configured for five failed attempts and 15 minutes.
- OTP challenges are held in a process-local concurrent dictionary, expire after five minutes, and
  allow at most five verification attempts. They do not survive process restart or coordinate
  across multiple API instances.

## Confirmed findings and changes

### Concurrent refresh replay

Before the fix, two simultaneous refresh requests could both read the same token as active before
either request saved its revocation. The new integration test reproduced this: both requests
returned `200 OK`, creating two usable replacements from one single-use token.

Refresh now opens a database transaction, resolves the token owner, and takes a transaction-scoped
SQL application lock for that user's session set. It then reloads and validates the token under the
lock. Rotation, replay-family revocation, and the new token insert commit together. A concurrent
second use sees the first request's revoked token, returns `401`, and revokes the user's remaining
refresh tokens under the existing replay policy.

### Password-change revocation

Password update and refresh-token revocation now share one transaction and the same per-user lock
used by refresh. A successful password change cannot commit while leaving refresh tokens active due
to a partial failure, and a refresh racing the password change rechecks token state after acquiring
the lock. A rejected password change rolls back the transaction.

## Remaining behavior and decisions

- Logout and password change revoke refresh tokens, but already-issued access JWTs are not checked
  against a server-side session or security-stamp record on each request. They remain usable until
  their expiry plus the configured one-minute clock skew. Immediate access-token revocation would
  require an additional shared validation mechanism and a product decision about its latency and
  availability tradeoffs.
- Logout revokes only the presented refresh token. Because refresh-token rows have no family/session
  identifier, a logout request carrying an already-rotated predecessor does not identify and revoke
  its replacement. The intended semantics for concurrent logout and rotation, and whether logout
  should revoke a whole user session or every device, remain product decisions.
- Replay revocation is broader than a device-specific session: any revoked token replay revokes all
  active refresh tokens for the account. This is the current implementation and is covered by the
  existing replay test.
- The business documentation still lists `DEC-IDN-001` (client-side persistence of authentication
  tokens) as open. This audit does not decide that storage policy.
- Production signing-key provisioning and multi-instance OTP delivery were not verified here.

## Verification coverage

`RefreshTokenReplayTests` covers logout revocation, sequential replay-family revocation, concurrent
single-token refresh, refresh-token expiry, and password-change revocation across existing sessions.
`AccountLockoutTests` covers the five-failure, 15-minute lockout behavior. The focused security tests
passed 6/6. `dotnet test OnlineShop.slnx --no-restore` passed all 303 domain tests and 390 integration
tests (693 total).
