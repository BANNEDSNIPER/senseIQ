# Project skills

The canonical skill files live here. Run `powershell -NoProfile -File .\install-skills.ps1` from SenseIQ to refresh project-only discovery copies in `.agents/skills` (Codex/ChatGPT coding sessions) and `.claude/skills` (Claude Code). Both use the same skills and project rules. Restart/reopen the coding session with SenseIQ as the project root if discovery is cached.

- design: supplied Tastify design workflow, adapted from Jarvis to SenseIQ.
- unslop: original installed Unslop by Damir Sokolovsky, CC BY 4.0 (credit and references retained); project rules override web-only steps.
- motionify and app-lifecycle-qa: full later-supplied skills, scoped to native SenseIQ.
- handoff: supplied Jarvis workflow adapted to the shared SenseIQ context and local release feed.
- website-launch-checks: supplied public launch checklist, scoped to future releases rather than deploying a site.

Never install skill dependencies on Windows globally. Web-specific optional Unslop scripts are bundled reference material only; not needed for the WinForms app. Do not invoke them unless explicitly requested and supported by project-local tooling. The supplied launchers are preserved in source-launchers for traceability.

