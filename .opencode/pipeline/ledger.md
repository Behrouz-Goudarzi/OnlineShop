# Run ledger — record contract

The ledger answers one question cheaply: *what did earlier runs decide, touch, and verify?*
It exists so Stage 2 starts from a bounded index instead of scanning the repository again.
`archivist` writes it; the analyst reads it; nothing else touches it.

## Files and caps

| Path | Role | Cap |
| --- | --- | --- |
| `.opencode/context/LEDGER/index.md` | newest-first index, one row per entry | 60 lines |
| `.opencode/context/LEDGER/entries/<date>-<slug>.md` | one run, one file | 20 lines |
| `.opencode/skills/pipeline-conventions/SKILL.md` | rules promoted from runs | 100 lines |

One index, one directory of entries. No second index, no per-topic index, no database.

## Entry schema

Twelve fields, in this sequence, one or two lines each:

1. **date** — `YYYY-MM-DD`.
2. **request** — one line, in English, saying what was asked.
3. **TASK_CLASS** — exactly one of `docs`, `analysis`, `small-code`, `large-code`, `refactor`,
   `review`, `config`.
4. **business-delta** — `none`, or one line per business decision: `Q-id: decision -> docs/business/... pointer`.
   Format and rules: `.opencode/skills/ledger-delta/SKILL.md`.
5. **tech-delta** — `none`, or one line per technical change: `path: change -> Q-id if any`. Same skill.
6. **tiers** — the analyst tier chosen at Stage 1.5 and the executor tier/model that ran. A manual
   external executor is written as `<runtime> manual (<model>)`, with its wallet named and its price
   `unknown` when the runtime publishes none.
7. **files** — changed paths with the symbols touched; `none` when nothing changed.
8. **verification** — the exact commands that ran and their outcome; `not run` when none ran.
9. **decisions** — decisions taken, each with a repo-relative `docs/` pointer when the decision is
   recorded there. A decision stated only for a run stays one line, with no rule text copied.
10. **risks** — known risks and follow-ups.
11. **unknown** — anything unverified, labelled `unknown`. Never upgraded later by assumption.
12. **outcome** — `executed`, `blocked`, or `not executed`.

An entry records *pointers and facts about the run*, never repository rules. Delta lines hold one
decision each, never copied document text. A business decision cites `docs/business/`; a technical
change cites a repo path. If a run changed a domain rule, the entry cites the `docs/` location;
it never restates the rule.

## Index row

Fixed column sequence, newest first:

```text
| Date | Task class | Request | Paths | Outcome |
```

The header and separator are always present. With no entry, the table body is a single `_none_` row
that the first entry replaces. Empty state must work with zero entries, and no stage may fail because
an entry is missing.

## Write triggers

- `archivist` runs after Stage 5 for every execution, success or blocked.
- A Stage 4 `APPROVAL_REQUIRED` or any abort before execution is recorded as outcome `not executed`
  with file changes `none`.
- `archivist` never runs after a Stage 4 `Cancel`.
- `archivist` never edits source, tests, configuration, or `docs/`, and never runs shell commands.
- It records only what the approved prompt and the executor report state.

## Append-only and correction

- Entries and index rows are append-only. A corrected fact is a new entry; the old entry stays.
- An entry older than the files it describes must be re-verified against those files before it is
  cited. The re-verification and its result belong in the new entry.
- The index may drop its oldest row to stay within 60 lines. Entry files are never deleted for that.

## Read budget (Stage 2)

- First read: `.opencode/context/LEDGER/index.md`.
- Then at most three matching entries per run, and only the code those entries name.
- No matching entry, or no ledger at all: fall back to the normal read sequence. Absence of a record
  is never a failure and never a reason to skip the inspection.

## Portability

- Every mechanism file uses repo-relative `.opencode/` paths only: no absolute path, no module name,
  no domain vocabulary, no credential.
- A fresh copy with an empty ledger behaves exactly like a repository with history.
- Nothing in the ledger replaces the repository rules: `AGENTS.md`, `.opencode/context/PROJECT.md`
  and `docs/` remain the source of truth, and a ledger entry is evidence about a past run, not a rule.
