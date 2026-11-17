---
name: pipeline-conventions
description: Durable rules for this AI pipeline — stage gates, bounded analyst reads, run records, and prompt vetting that stay valid in any copy of the repository.
---

# Pipeline conventions

Apply when a task changes `.opencode/` itself, when a run is recorded, or when Stage 2 vets a request.
Every rule here is reusable across repositories. A rule that names a module, a domain concept, or a
path outside `.opencode/` does not belong in this file.

## 1. Stage sequence and gates

- The sequence is 1 → 1.5 → 2 → 3 → 4 → 5 → 6 → 6.5 → 7. Never skip, merge, or rearrange a stage.
- Only the orchestrator asks the user. It never edits files and never runs commands.
- No executor starts before the Stage 4 answer. An earlier "go ahead" is not approval.
- Without an interactive `question` facility a stage that must ask stops with `APPROVAL_REQUIRED` and
  performs no work. That applies to Stage 1.5 and to Stage 4.
- `Cancel` at any question ends the run; nothing executes and nothing is recorded.
- A gate that offers a model pair approves the fallback in the same option text; the fallback launches
  only on a start failure, a quota error, `Model unavailable` or an invalid-JSON reply, and the switch
  is always stated, never silent. A transient transport error is retried on the same pair, not treated
  as a switch.
- Translators only translate. Analysis, skill selection, context inspection, file verification, and
  questioning belong to the analyst; execution belongs to the executor.
- A pair spent by a provider-level error (quota, billing) is not a model defect. Leaving the approved
  pair for another tier is a new gate: ask once, and only that answer authorizes the substitute.
- A gate may offer a manual external executor. The user runs the named command and pastes the report;
  the orchestrator never runs it, never fills a missing section, and never starts an automatic fallback.
- A single-model mode runs every stage on the session model with no subagent, no switch and no fallback,
  and writes its own Stage 6.5 record.

## 2. Bounded reads

- Read the ledger index first, then at most three matching entries, then only the code those entries
  name.
- Documentation is read through its index chain (root → module → feature); a missing or stale index is
  reported as index missing: / stale-index: and never bypassed silently.
- No matching entry — or no ledger — means the normal read sequence, not a failure and not a guess.
- A record older than the files it describes is re-verified before it is cited.
- Never cite a file, skill ID, or path that was not opened in the current session.

## 3. Run records

- One entry per executed run, written after Stage 5 — success or blocked. Blocked before execution is
  recorded as `not executed` with no file changes. A Stage 4 `Cancel` leaves no entry.
- One entry file, one index row. Append-only: a correction is a new entry, and an old entry is never
  rewritten.
- The record states what the approved prompt and the executor report state. Anything else is
  `unknown`.
- A deviation the report ascribes to a compiler or template limitation is recorded with its error
  code and with the statement that the approved file list did not widen.
- The record names the model that actually ran at each stage and every switch, with why the primary
  was abandoned, taken from the orchestrator report only.
- When an attempt dies after writing files, the next attempt verifies and completes that partial state
  instead of restarting, and the record states which artifacts pre-existed it.
- The record stores decisions and pointers, never rules: when a decision lives in the documentation
  set, the entry cites the document path and stops there.
- Never record a credential, a secret value, or the content of an environment file. Name the file,
  never its content.
- When the tree is already dirty or another process stages files, report the edit set as a pre-run
  baseline diff plus a note that the diff does not isolate the run. Never call such a diff clean.

## 4. Prompt vetting

- Label every fact observed in this session, and label every gap `unknown`.
- Every acceptance criterion must be checkable by a command, a test, or a file inspection, and the
  verification names the smallest such command.
- A contradiction, an unverifiable criterion, unclear ownership, or a missing decision becomes a
  question, never a silent choice.
- An open question withholds the final prompt: the analysis is unfinished until the question is `none`.

## 5. Promotion

- Promote a run's lesson into this file only when it holds in a different repository, unmodified.
- Keep this file under 100 lines: merge duplicates and delete stale lines instead of appending.
- Change agents, permissions and this skill independently of application source and documentation.
- Verify an agent or permission change by reloading the configuration and listing loaded agent names,
  step counts and allow/deny entries; a written file is not proof that a rule applied.

## 6. Portability

- Mechanism files use repo-relative `.opencode/` paths only: no absolute path, no module name, no
  domain term, no credential.
- A fresh copy must work with zero entries, zero runs, and no network access.
- Configuration is read on save; never instruct a restart to apply an agent or skill change.

## 7. Concurrency

- A stage starts only after the reply that feeds it. Never overlap two stages except a record write and
  a read-only delivery that both consume the same finished report.
- One turn holds at most one writer. Never split one approved change across parallel agents.
- Batch independent reads; keep sequential any command whose result chooses the next command.
- Verification that shares build output, a database, or a port runs one command at a time; builds and
  tests parallelize internally, not by launching competing processes.
- A running agent is never polled or re-launched: its idle report is the trigger to continue.
