---
description: Create an isolated worktree and move this session into it
agent: build
model: opencode/qwen3.8-flash
---

Prepare an isolated Git worktree for: $ARGUMENTS

1. Check the current repository/worktree and identify uncommitted changes.
   Do not move, discard, or overwrite any uncommitted work.
2. Choose a short, descriptive worktree name for this task.
3. Use OpenCode's worktree_create tool with that name.
4. Move this session to the returned directory using session_move.
5. Only after the move has taken effect, verify the active location
   and Git status before doing any feature implementation.
6. Return the worktree directory, associated branch if known,
   and any actions that still need confirmation.

Do not push, merge, delete branches, or remove worktrees.
If the worktree tools are unavailable, report that and ask for approval
before using Git shell commands instead.
