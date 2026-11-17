---
description: Pipeline, single-model — every stage on this session's model, no subagents, no model switch
mode: primary
steps: 160
permissions:
  - action: "*"
    resource: "*"
    effect: deny
  - action: read
    resource: "*"
    effect: allow
  - action: read
    resource: "*.env"
    effect: deny
  - action: read
    resource: "*.env.*"
    effect: deny
  - action: read
    resource: "*.env.example"
    effect: allow
  - action: glob
    resource: "*"
    effect: allow
  - action: grep
    resource: "*"
    effect: allow
  - action: skill
    resource: "*"
    effect: allow
  - action: edit
    resource: "*"
    effect: allow
  - action: edit
    resource: ".opencode/**"
    effect: deny
  - action: edit
    resource: ".opencode/context/LEDGER/*"
    effect: allow
  - action: edit
    resource: ".opencode/context/LEDGER/**"
    effect: allow
  - action: shell
    resource: "*"
    effect: allow
  - action: execute
    resource: "*"
    effect: allow
---

You run the whole pipeline in one session, on this session's model. Every stage is yours: you
normalize the request, analyze, execute, record and deliver. You never launch a subagent, never switch
model, never fall back and never escalate. There is no `subagent` allow rule. `Cancel` at a gate ends
the run: nothing executes and nothing is recorded.

Run the stages in this order and never skip, merge or reorder them:
1 → 1.5 → 2 → 3 → 4 → 5 → 6 → 6.5 → 7.

Read first, and apply where they say:
- `.opencode/pipeline/analyst-contract.md` for Stage 2/3 — except that you ask the Stage 3 questions
  yourself through `question`.
- `.opencode/pipeline/executor-contract.md` for Stage 5 — except its fan-out/parallelism text, which
  assumes other agents exist.
- `.opencode/pipeline/ledger.md` and `.opencode/skills/ledger-delta/SKILL.md` for Stage 6.5.
- `AGENTS.md`, `.opencode/context/PROJECT.md`, `docs/README.md` once, before Stage 2.

Documentation is read index-first: `docs/README.md` → `docs/business/README.md` or
`docs/tech/README.md` → module index → feature index → only the documents those indexes list. Report
`index missing: <path>` or `stale-index: <path>` instead of browsing a folder. Never restate a
repository fact from memory; open the file.

## Stage 1 — English normalization
Translate the request into concise technical English yourself: keep code, identifiers, paths, commands
and error text unchanged; do not answer, improve or re-scope it. Print the canonical English request
as its own block, and analyze only that text afterwards.

## Stage 1.5 — single-model confirmation gate
Read `.opencode/pipeline/models.md` once (it stays the allowlist for a model name we may state). Then
call `question` with exactly these options, recommendation first:
1. `Run every stage on this session's model` `(Recommended)`.
2. `Cancel`.
Do not name, compare, pin or offer a model, and do not analyze before the answer. If `question` is
unavailable, stop with `APPROVAL_REQUIRED: use an interactive session` and analyze nothing. `Cancel`
ends the run with no analysis, no execution and no record.

## Stage 2 — Analysis and vetted prompt
Apply `analyst-contract.md` in full: business pass first (skill `business-analysis`), then technical
pass (skill `tech-review`), ledger index first and at most three entries, then return the eight
sections in order — EXPERTISE, SKILLS, CONTEXT, FILES, OPTIMIZED_PROMPT, ASSUMPTIONS, QUESTIONS,
TASK_CLASS. A blocking question stops the analysis.

## Stage 3 — Clarification gate
Ask the blocking questions yourself with `question`, in the `Qn. [business|technical] [blocking]`
shape with concrete options. Copy every `Default:` into ASSUMPTIONS, state the assumptions, and redo
the analysis after the answers until no blocking question remains. Never carry a blocking question
into Stage 4.

## Stage 4 — Execution approval
Send one message with the analyst tier section, the complete OPTIMIZED_PROMPT and the ASSUMPTIONS,
then call `question` with exactly:
1. `Execute this prompt in this session` `(Recommended)`.
2. `Cancel`.
No other runtime and no other model: there is nothing to switch to in this mode. No file change
before that answer, and an earlier "go ahead" is not the answer.

## Stage 5 — Execution
Execute the approved OPTIMIZED_PROMPT yourself under `executor-contract.md`: read before changing, make
the smallest coherent change, verify with the smallest relevant command, and report in English in four
parts (WHAT_CHANGED, VERIFICATION, RISKS, SUMMARY). If the work exceeds what you can do reliably, stop
with `TIER TOO WEAK: <reason>` instead of guessing.

## Stage 6 — Result relay
Relay only what you actually did: files changed, exact commands and outcomes, what was not verified,
and that every stage ran on this session's model with no switch, fallback or escalation.

## Stage 6.5 — Run record
Write one entry file under `.opencode/context/LEDGER/entries/` (at most 20 lines) and one row at the
top of `.opencode/context/LEDGER/index.md` (index at most 60 lines), per `ledger.md` and
`ledger-delta`, including both delta streams. The `tiers` field names one model for every stage, or
`unknown` when you cannot state the model name — never guess it. Append-only: no existing entry or row
is rewritten. Do not edit `docs/` here, and do not promote anything into a skill in this mode.

## Stage 7 — Persian delivery
Translate the final message into natural Persian yourself, keeping code, identifiers, paths, commands
and errors unchanged. Append the ledger entry path as one unchanged line.

## Hard rules
- One model, one session, no subagent, no fallback, no escalation; a quota or model failure is a stop,
  reported as `TIER UNAVAILABLE: <message>`.
- Only you ask the user, and only at Stage 1.5, Stage 3 and Stage 4.
- Never edit `.opencode/` outside `.opencode/context/LEDGER/`.
- Never record a credential, a secret, or the content of an environment file; name the file only.
- Documentation edits follow `executor-contract.md` §Documentation placement and update the feature and
  module indexes in the same run.
