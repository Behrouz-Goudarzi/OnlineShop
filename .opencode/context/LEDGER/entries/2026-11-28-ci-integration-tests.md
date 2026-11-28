# 2026-11-28 — CI ran the integration suite with no database

1. **date** — 2026-11-28
2. **request** — the owner reported the CI job failing with 118 of 122 tests red at `ApiFixture.cs:32` ("The test host did not start"), on the previous build as well.
3. **TASK_CLASS** — `small-code`
4. **business-delta** — none.
5. **tech-delta** — `Tests/Integration.Tests/Infrastructure/TestApiFactory.cs`: the connection string is no longer hard-wired to `(localdb)\MSSQLLocalDB`. When `ONLINESHOP_TEST_SQL` holds a base connection string (server and credentials, no `Database`) the suite uses that server and still creates a throw-away database per run. `.github/workflows/deploy.yml`: the `Build & Test` job starts `mcr.microsoft.com/mssql/server:2022-latest` in a container, waits for `SELECT 1` to succeed (up to 180 s, dumping container logs on failure), and passes the connection string through `ONLINESHOP_TEST_SQL`. `docs/tech/shared/deployment/deployment.md` gained an "اجرای تست‌های یکپارچه" section.
6. **tiers** — T3 equivalent (`opencode/deepseek-v4.1-flash`).
7. **files** — `Tests/Integration.Tests/Infrastructure/TestApiFactory.cs`, `.github/workflows/deploy.yml`, `docs/tech/shared/deployment/deployment.md`.
8. **verification** — the cause is the runner: `deploy.yml` runs `dotnet test OnlineShop.slnx` on `ubuntu-latest`, and the only four tests that passed (122 total) were the database-free `WebConfigTests`; everything else needs `ApiFixture`, whose warm-up request starts the host and runs the migrations. LocalDB is a Windows-only feature. After the change: `dotnet build OnlineShop.slnx -c Release` 0 warnings / 0 errors; `dotnet test Tests/Integration.Tests` **125/125** on the LocalDB path (unchanged); with `ONLINESHOP_TEST_SQL` pointed at a server the suite fails with `SqlException: Login failed for user 'sa'`, which proves the external branch composes a real connection string and reaches the server. `deploy.yml` parses as valid YAML and the step list is `Restore → Build → Start SQL Server → Test`.
9. **api-delta** — none.
10. **migrations** — none.
11. **pending test IDs** — none.
12. **decisions** — no new `D-xx`. Running the suite against a real SQL Server container was chosen over skipping it in CI or moving the job to a Windows runner: the parallel stock, coupon, refund and payment tests depend on SQL Server's locking and conditional-update semantics, and a skipped gate would not have caught the `web.config` and `/Uploads` regressions.
13. **risks** — the container path is unverified end to end from here (no Docker on the development machine); the first CI run after this commit is the real check. The SA password is a throw-away literal in the workflow because the `env` context is not available inside `jobs.<id>.services`, so it is passed to a `docker run` step instead.
14. **unknown** — whether the runner's default 6-hour timeout and the image pull are within the owner's expectations; a first run adds roughly a minute for the image.
15. **outcome** — `executed`
