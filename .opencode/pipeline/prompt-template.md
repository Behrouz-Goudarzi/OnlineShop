# Vetted prompt skeleton

The analyst (`.opencode/pipeline/analyst-contract.md`) fills this skeleton into OPTIMIZED_PROMPT; every section is required.

## Goal
One sentence, observable outcome.

## Scope
In: files, modules, behaviors that may change.
Out: what must stay untouched.

## Constraints
AGENTS.md rules, style, compatibility, no new dependencies unless listed, no architecture change.
.NET/Blazor: Clean Code, DDD, OOP, SOLID, applied Blazor and .NET design; every cited skill named by ID.

## Acceptance criteria
Checkable statements, each verifiable by a command, a test, or a file inspection.

## Verification
Smallest command that proves the criteria, plus anything that cannot be verified locally.

## Context inspected
Exact files read by the analyst and what each established.

## Files
The verified list: what to touch or read, plus what justifies leaving the rest untouched.

## Executor note
The analysis above is final. Do not repeat it; apply the changes directly. Deviate from the file
list only with a stated reason in the report.

## Assumptions
Decisions taken that do not change behavior. Empty only when the request is genuinely complete.

## Open questions
Only questions whose answer changes behavior, in the numbered pros/cost/risk format with a
`None of these` option. None of them reach an executor.
