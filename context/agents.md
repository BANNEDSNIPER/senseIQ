# Shared agent instructions

These rules apply to both Codex/ChatGPT and Claude/Claude Code while working on SenseIQ.

## Start each task
1. Read context.md and handoff.md; inspect source and current instructions, not stale chat assumptions.
2. Restate scope if ambiguous; use canonical src/ for changes. Historical work folders outside SenseIQ are snapshots, not the source of truth.
3. Select relevant project skills from skills/ and read their SKILL.md, plus referenced sections as needed. Explicitly requested skill takes priority. Do not install global tooling.

## Implementation
- Maintain invariants in context.md. Prefer simple native C# and existing project-local dependencies. Do not change stack, add an engine or replace actual AI with heuristics without authorization.
- Preserve recording format, single instance, signed updater, privacy and app-owned dependency isolation. Fail closed on missing/uncertain model results.
- Keep changes focused; no unnecessary UI, invented metrics, mock data presented as real or resource-heavy motion. No unrelated cleanup.
- No credentials, private signing key, runtime downloads, dependencies/models or user recordings in repository artifacts. Use explicit consent for transfers and charges.

## Verification and handoff
- Build, run self-test, exercise relevant lifecycle states and inspect actual UI at default/min width. Mark untested cases. No fake model answers.
- Record observed checks, changed files, open blockers and next steps in handoff.md; append dated QA records when useful.
- If shipping a release, increase both version attributes, verify production build and signed manifest, keep current feed/private key in external maintenance directory. Do not sign test builds.
- On completion give user concise changes and how to use them; disclose material limitations and decisions.

