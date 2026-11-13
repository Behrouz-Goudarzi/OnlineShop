# Execution model tiers

MACHINE-SPECIFIC: review every row before copying to another machine.
Source of truth for IDs: `opencode models` and `opencode_console.list_models`.
If a model is not listed there, delete its executor file and its row.

Local/offline models are intentionally absent: a local 9B model spent its whole
output budget on reasoning and returned empty text, so it cannot be trusted for
the pipeline stages or for execution.

Availability checked on 2026-11-13 with `opencode run`:

| Tier | Agent ID | Model | $/Mtok in-out | Native gate | Use for |
| --- | --- | --- | --- | --- | --- |
| T1 | `executors/free-deepseek` | `opencode/deepseek-v4.1-flash-free` | 0 / 0 | question | only while the free quota lasts; currently `Free usage limit reached` |
| T2 | `executors/luna` | `opencode/gpt-6-luna` | 0.1 / 0.5 | question | cheapest paid, but currently fails with `Upstream response was not valid JSON` |
| T3 | `executors/deepseek` | `opencode/deepseek-v4.1-flash` | 0.3 / 1.2 | question | default for most work; verified working |
| T4 | `executors/sonnet` | `opencode/claude-sonnet-5-5` | 2 / 10 | question + ask | above budget; never auto-selected |
| T5 | `executors/opus` | `opencode/claude-opus-5-5` | 4 / 20 | question + ask | above budget; never auto-selected |

Console check (full read of opencode.ai/docs/console/models): every ID and per-Mtok price in the
T1–T5 and A1/A3/A4 rows matches the published table, including `claude-sonnet-5-5` (2 / 10) and
`claude-opus-5-5` (4 / 20). `gpt-5.4-nano` is listed at 0.20 / 1.25. The GapGpt pair prices are
NOT checked against the opencode.ai table; they come from GapGpt and need their own check.

T1 and T2 are kept for cost, not for reliability; check them again before recommending either.
`opencode/gpt-5.4-nano` (0.2 / 1.25) is a fallback if T3 degrades.

## Budget

Ceiling: `$0.30 / $1.20` per 1M tokens (in / out), the price of T3 `opencode/deepseek-v4.1-flash`.
Floor: `opencode/gpt-6-luna` at `0.10 / 0.50`; cheaper free tiers come first.
Models above the ceiling (T4, T5, A4) stay documented but are never selected automatically.

## Analyst tiers (Stage 2/3)

Chosen by the user at Stage 1.5, before any analysis. The choice fixes the analyst for Stage 2 and
every Stage 3 clarification round; a tier is never switched silently.

| Tier | Agent ID | Model | $/Mtok in-out | Native gate | Use for |
| --- | --- | --- | --- | --- | --- |
| A1 | `analysts/free` | `opencode/deepseek-v4.1-flash-free` | 0 / 0 | question | quota-limited; currently `Free usage limit reached` |
| A3 | `analysts/cheap` | `opencode/deepseek-v4.1-flash` | 0.3 / 1.2 | question | default analyst: verified working paid tier |
| A4 | `analysts/strong` | `opencode/claude-sonnet-5-5` | 2 / 10 | question + ask | above budget; never auto-selected |

`analysts/strong` is paid: it is offered only when the user names it, the Stage 1.5 answer is its
approval, and any host-level `ask` rule for a paid model still prompts the user. `prompt-engineer`
runs `opencode/deepseek-v4.1-flash-free` with `prompt-engineer-fallback` (`opencode/deepseek-v4.1-flash`,
0.3 / 1.2) as its pre-approved fallback; the `pipeline` orchestrator runs T3. Shared bodies live in
`.opencode/pipeline/analyst-contract.md` and `.opencode/pipeline/executor-contract.md`.

## GapGpt pairs — INACTIVE

Kept for later re-enable; never offered, recommended or auto-selected while inactive. Prices come
from GapGpt and are unverified.

| Pair | Stage | Agent ID | Model | $/Mtok in-out | Role |
| --- | --- | --- | --- | --- | --- |
| P2 | 2, 3 | `analysts/gapgpt` | `gapgpt/deepseek-v4.1-flash` | 0.15 / 0.6 | primary |
| P2 | 2, 3 | `analysts/gapgpt-fallback` | `gapgpt/qwen3.8-flash` | 0.15 / 0.47 | fallback |
| P3 | 5 | `executors/gapgpt` | `gapgpt/deepseek-v4.1-flash` | 0.15 / 0.6 | primary |
| P3 | 5 | `executors/gapgpt-fallback` | `gapgpt/qwen3-coder` | 0.25 / 2 | fallback |

To re-enable: verify the IDs with `opencode models` and the prices with GapGpt, remove `INACTIVE`
from the four agent descriptions, and add the pair back to the Stage 1.5 / Stage 4 options.

## GapCode manual executor (Stage 5, optional)

`gapcode` is a separate agent runtime (Codex-derived CLI), not an OpenCode provider. It uses the
**GapCode wallet**, which GapGpt documents as separate from the API wallet: charging one does not
change the other. It never runs Stage 1, 2/3, 6.5 or 7.

Availability checked on 2026-11-14 with `gapcode 0.164.3`:

| Runtime | Model | Wallet | Use for |
| --- | --- | --- | --- |
| `gapcode` | `deepseek-v4.1-flash` | GapCode | default manual Stage 5 |

`gapcode debug models` lists 12 slugs (`gpt-6-astra`, `gpt-6.1-sol`, `gpt-6.1-terra`, `gpt-6-luna`,
`kimi-3`, `glm-5.3`, `deepseek-v4.1-flash`, `grok-4.6`, `claude-fable-5-2`, `claude-opus-5-5`,
`gapgpt-qwen-3.6`, `claude-sonnet-5-5`). Only the row above is offered; another catalog model needs
its own gate row, a confirmed wallet, and a new `question`. Per-token prices are not published in
that catalog, so the GapCode price is `unknown` and the API ceiling does not move it. Never add a
`gapcode` row to the tier tables: it is a runtime, not a `provider/model`.

## Selection (first match wins)
1. Every `TASK_CLASS` -> T3 `executors/deepseek`. T4 and T5 are above budget and never chosen
   automatically; T1/T2 are offered again only after a fresh availability check. `GapCode manual` is
   never auto-selected: it is an alternative gate option chosen only by the user.
2. Failure (`TIER TOO WEAK`, `TIER UNAVAILABLE`, a quota error, `Model unavailable`, or `Upstream
   response was not valid JSON`) -> report it, stop, and re-ask with the remaining options through
   `question`; never escalate silently and never retry without approval.

## Approval contract
- Stage 1.5 (analyst) offers:
  1. `analysts/cheap` — `opencode/deepseek-v4.1-flash`, 0.3 / 1.2 `(Recommended)`.
  2. `Cancel`.
  `analysts/strong` (2 / 10) is added only when the user names it, after a budget confirmation.
- Stage 4 (executor) offers:
  1. `executors/deepseek` — `opencode/deepseek-v4.1-flash`, 0.3 / 1.2 `(Recommended)`.
  2. `GapCode manual` — `gapcode` CLI, `deepseek-v4.1-flash`, GapCode wallet (no API charge).
  3. `Cancel`.
  `executors/sonnet` (2 / 10) or `executors/opus` (4 / 20) is added only when the user names it,
  after a budget confirmation; both also keep the native subagent permission prompt.
- Choosing an option approves that executor (or the manual runtime and model) AND the exact prompt
  shown in the same message, and nothing else.
- A model name outside this file is rejected and the question is asked again.
- Without an interactive session the pipeline stops with `APPROVAL_REQUIRED: use an interactive
  session`; it never executes unapproved.
