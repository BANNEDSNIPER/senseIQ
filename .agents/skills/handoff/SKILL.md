---
name: handoff
description: Update SenseIQ shared context and handoff documents so another Codex or Claude session can continue with verified project state.
---

# Handoff for SenseIQ

Adapted from the supplied full Jarvis Handoff skill. Its unchanged original is in skills/source-launchers/handoff-original.md. Do not follow Jarvis-specific paths, global skill installs, release rules, or user names.

1. Work from SenseIQ. Read AGENTS.md, context/agents.md, context/context.md and context/handoff.md. Inspect git branch/status/log/tags/stashes/worktrees if this is actually a Git repo. The current project is a local folder with a signed feed; never invent commit SHAs or branches.
2. Preserve existing work. Never delete, reset, checkout, stash, or discard unrecognized files. Never record credentials, tokens, private footage or signing keys.
3. Add a dated entry to context/handoff.md (America/Chicago date, agent, scope/status, files changed, decisions, observed commands/results including blocked tests, next step). Edit the same session entry if applicable. Keep newest first and around ten entries; archive older entries verbatim to context/handoff-archive.md if needed.
4. Keep context/context.md concise: durable product facts, constraints, latest release/next step and architecture/design. Keep context/agents.md and context/claude.md aligned. Route detailed test evidence into qa/.
5. Verify release claims against signed feed and actual build. Never sign or publish test builds. Confirm verification matches handoff. Do not automatically commit, push, sign or publish; only do so with explicit project authorization.
6. Report handoff location, complete/blocked state and one next step. New session prompt: "Read SenseIQ/context/handoff.md, context/context.md and context/agents.md; continue from the next step."

