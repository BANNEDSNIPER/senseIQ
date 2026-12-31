# SenseIQ development project

## Downloads

- **[Download SenseIQ v0.6.3 Test (.exe)](https://github.com/BANNEDSNIPER/senseIQ/raw/main/test-builds/SenseIQ-0.6.3-test.exe)** — live local-only gameplay analysis, passive input fallback, visible capture/AI diagnostics and confirmed uninstall. Manual test build; [source branch](https://github.com/BANNEDSNIPER/senseIQ/tree/live-analysis-test-v0.6.3).
- [Download SenseIQ v0.5.8 Stable (.exe)](https://github.com/BANNEDSNIPER/senseIQ/raw/main/updates/SenseIQ-0.5.8.0.exe) — current signed automatic-update release.

For the v0.6.3 test, close SenseIQ and replace only the executable in the existing folder, keeping the dependencies folder. If gameplay counts stay zero, confirm the selected window and check the new diagnostic row. Try borderless windowed mode if no visible frames are captured. Open Local AI → Open AI installation to view the private dependencies folder. To remove the app and its local AI, open App updates → Uninstall SenseIQ. The signed automatic-update channel is intentionally unchanged. The test binary SHA-256 is `986a2221f6e115f30c74bce7747cb69441c22db072e0b552f48f2a360fd1fda6`.

Current signed GitHub release: **0.5.8** (Windows x64 native WinForms).

For a first installation, download the current signed executable from updates/. If a pre-0.5.8 installation reports an SSL/TLS error, download the new executable once from the official updates/ folder, close SenseIQ, and replace its existing executable at the same filename/location. Keep dependencies and recordings in place. Existing installations use Updates → Check for updates. The checked-in dependencies directory is only a placeholder. Cloud API is default; local models require explicitly approved portable downloads inside the application's dependencies folder. The AI models page shows live runtime bytes/total/percentage and model file progress; verification and extraction are shown separately. The local model is marked Downloaded and working only after a real private image test completes correctly. Click Test local model to verify an existing download; last check history is saved without keeping the model loaded.

## Gameplay sensitivity review

After stopping capture, choose Review gameplay (or reload an earlier recording). SenseIQ asks the selected real vision model to review sampled click moments throughout the saved match, including pre-click, click and available post-click images. The review shows model-observed hits, misses and uncertain outcomes, plus directional aim evidence from recorded mouse movement. With enough usable evidence, it displays a suggested in-game sensitivity to try; unclear shots are not counted as hits or misses, and the current setting may be recommended if the evidence is mixed. Increase Max shot requests on the AI models page to review more samples. Cloud analysis requires explicit approval; the application never adjusts game settings or analyzes enemies live.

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

Existing saved recordings remain in the user's LocalAppData SenseIQ/Recordings library. Active captures write an initial checkpoint and update it periodically; unexpected shutdown can still lose recent uncheckpointed data. Do not place keys, recordings, model weights, or private signing materials in project archives. The existing local update release feed and signing maintenance are external to this source directory. The Updates page uses the official public GitHub channel at updates/manifest.txt. Each shipped release includes its verified executable and manifest in updates/; signed releases are installed by replacing the original executable in place. The private signing key and downloaded AI model binaries stay outside GitHub.
