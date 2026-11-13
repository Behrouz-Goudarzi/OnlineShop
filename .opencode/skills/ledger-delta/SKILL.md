---
name: ledger-delta
description: Rules for writing the business-delta and tech-delta lines of a run record - what to store, what to leave out, and how to point at documents. Use when archivist writes a ledger entry or when an analyst reads one.
---

# Ledger delta

A run record keeps two short streams of change: what the **business** decided and what the **technical**
side changed. Each stream is one line per decision. The full schema, caps and write triggers stay in
`.opencode/pipeline/ledger.md`; this skill covers only the two delta fields.

## 1. Fields

Add these two fields to the entry, right after `TASK_CLASS`:

```text
business-delta: <none | Q-id: decision -> docs/... pointer>
tech-delta: <none | path: change -> Q-id if any>
```

- `none` is the value when the stream had no decision. Never leave the field out.
- One decision per line. Use `;` only to separate two short items that share one question ID.
- Each line is at most 160 characters.

## 2. What goes in

business-delta:
- A decision the user confirmed (`user-confirmed`), with its question ID.
- A business rule that changed in a document, with the document path and section.
- A question left open, prefixed `open:`.

tech-delta:
- A file created, edited, or deleted, with the symbol touched.
- A schema or migration change, with the module name and migration name.
- A contract change, with both the old and new contract name.
- A verification that failed, prefixed `failed:`.

## 3. What stays out

- Copied document text, code, SQL, or whole files.
- Speculation, a guessed rule, or a plausible reason. Use `unknown` instead.
- Secret values, connection strings, or environment file content. Name the file only.
- A decision that is already in a document and did not change in this run. Cite the document only when it was changed.

## 4. Reading

- Read the delta fields only from the matching entries picked by the bounded read rule in `pipeline-conventions`.
- A delta line names a decision; it is not a rule. Before you cite a line for a new run, re-check it against the
  document or file it points to if that file is newer than the entry.
- If a line has no pointer, treat it as `unknown` and say so.

## 5. Correction

- A correction is a new entry with its own delta lines. The old entry is never edited.
- Write `supersedes: <entry-file>` in the new entry's business-delta or tech-delta line where the old fact changes.

## 6. Limits

- Keep this skill under 60 lines.
- This skill never changes the caps or the schema order in `ledger.md`; if they conflict, `ledger.md` wins and this
  file is corrected.
