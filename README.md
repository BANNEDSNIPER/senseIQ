# SenseIQ development project

Current local signed release: **0.5.4** (Windows x64 native WinForms).

Launch SenseIQ.exe or update your existing installation using Updates → Check for updates. The checked-in dependencies directory is only a placeholder. Cloud API is default; local models require explicitly approved portable downloads inside the application's dependencies folder. The AI models page shows live runtime bytes/total/percentage and model file progress; verification and extraction are shown separately. The local model is marked Downloaded and working only after a real private image test completes correctly. Click Test local model to verify an existing download; last check history is saved without keeping the model loaded.

## Shared AI-agent memory

Open this SenseIQ directory as a project in Codex/ChatGPT or Claude Code. Root AGENTS.md and CLAUDE.md load shared rules and context. Start with context/handoff.md, context/context.md, context/agents.md, and context/claude.md. Canonical source is src/.

Canonical skills are in skills/. The project has installed copies under .agents/skills/ and .claude/skills/. From SenseIQ run PowerShell: `& .\install-skills.ps1` after changes. No system-wide skill setup or third-party runtime installation is required.

Skills: design, unslop, motionify, app-lifecycle-qa, handoff, website-launch-checks. Actual supplied full versions are retained or adapted only to the project; Jarvis-specific paths and Git/deployment behavior are not used.

## Build and verify

```powershell
& .\src\build.ps1
& .\tests\run-qa.ps1
```

The build uses the Windows-provided .NET Framework compiler. QA is local and synthetic, without real AI calls. Optionally pass `-Feed <absolute path>` to verify signed release metadata.

In Record gameplay, set the library cap (1-1000 GB; default 5 GB), then optionally enable Auto-clear oldest completed matches and confirm. Capture has no fixed duration cap; JPEG quality 50 keeps the same maximum 15 FPS and 640px capture width. The current match and recovered checkpoints are protected. Recording stops and saves safely if it cannot fit within the selected budget or free disk space. Cleanup only touches recognized completed sessions in the managed library.

Existing saved recordings remain in the user's LocalAppData SenseIQ/Recordings library. Active captures write an initial checkpoint and update it periodically; unexpected shutdown can still lose recent uncheckpointed data. Do not place keys, recordings, model weights, or private signing materials in project archives. The existing local update release feed and signing maintenance are external to this source directory. Source builds default to a sibling SenseIQ-update-feed directory relative to the executable; the Updates page accepts a configured signed feed. This repository does not distribute private signing keys or model binaries.
