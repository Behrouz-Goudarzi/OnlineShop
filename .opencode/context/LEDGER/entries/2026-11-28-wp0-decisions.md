# 2026-11-28 — WP0 decision register

1. **date** — 2026-11-28
2. **request** — Round 2: resolve every open product decision with a default, a reason, a config key and an impact, before any implementation.
3. **TASK_CLASS** — `docs`
4. **business-delta** — D-01..D-20 recorded with defaults -> `docs/business/shared/decisions.md`.
5. **tech-delta** — none
6. **tiers** — session model not listed in `models.md`; executed at the T3 equivalent (`opencode/deepseek-v4.1-flash`).
7. **files** — `docs/business/shared/decisions.md`
8. **verification** — documentation only; no build or test command applies.
9. **decisions** — D-01..D-20 defaults taken from the round-2 prompt; the eleven decisions not yet wired to configuration are listed in the same file under "Decisions that are still not wired to configuration".
10. **risks** — a default that contradicts the owner's intent must be changed through the config key, not by editing behaviour silently.
11. **unknown** — whether the owner accepts the 7-day return window and 15-minute reservation; both are configurable.
12. **outcome** — `executed`
