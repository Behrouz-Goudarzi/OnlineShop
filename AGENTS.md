# Project AI continuity

- Before starting work, read `.ai/PROJECT_CONTEXT.md`; consult only the relevant part of a conversation log when needed. Never load the whole archive by default.
- Keep `.ai/PROJECT_CONTEXT.md` as the concise, current source of durable project context: architecture, important decisions, conventions, active work, and next steps. Update it when work changes that information; do not use it as a raw transcript.
- For each task, create or append to `.ai/conversations/YYYY-MM-DD-<topic>.md`. Preserve the visible user and assistant messages in order, including clarifications and final outcomes. Do not include hidden reasoning. Tool output may be summarized unless it is necessary to reproduce the work.
- Keep older conversation files; do not replace prior task history. Link relevant decisions from the context file to their conversation log.
- Never record passwords, API keys, access tokens, private credentials, or other secrets. Redact them if they appear in a message or tool output.
- Keep these files in the repository so they can be transferred with Git. Do not claim that OpenCode's existing local session database has been moved or backed up by these files.

## Efficient execution

- Make the smallest change that fully satisfies the request; avoid unrelated refactors and speculative features.
- Search narrowly first, then inspect only the target files and the closest relevant examples. Do not scan or reread the whole repository when a targeted search is enough.
- Batch independent reads/searches together; do not parallelize dependent work.
- Reuse existing project patterns and commands. Run the narrowest relevant verification; skip builds/tests for documentation-only changes unless requested.
- Avoid repeated tool calls, duplicate summaries, and unnecessary user-facing progress narration. Ask only when a real ambiguity or blocker affects the result.
- Keep explanations concise and report only the outcome, important caveats, and verification performed. Stop once the request is satisfied.
