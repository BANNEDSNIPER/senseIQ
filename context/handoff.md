# Current handoff

Date: 2026-12-22 (America/Chicago) - GitHub HTTPS transport repair, 0.5.8

- User reported `Could not create SSL/TLS secure channel` when checking GitHub. Old updater used the legacy .NET HTTP client and forced TLS 1.2. Source now uses the Windows native WinHTTP client, requesting TLS 1.2 and 1.3; older Windows rejecting the TLS 1.3 option retries with TLS 1.2 only. Automatic Windows proxy configuration, certificate validation, disabled redirects, timeouts, fresh manifest and bounded streaming. No certificate bypass, plaintext fallback, new dependency, system configuration or registry changes. Specific Windows connection errors guide retry; Open GitHub opens the official update folder.
- Verified signed 0.5.8.0 release: 169472 bytes, SHA-256 0ac138b0fe0de756572d703bb09271fbae0f231abb4a1fbd56ce081482337c87. Existing signature/hash/version verification and in-place replacement unchanged. Older payloads retained.
- Build, self-test, UI/lifecycle checks, local native TLS ClientHello and rejection of plaintext response, plaintext URL rejection, prior signed update/rollback/retention tests passed. Default and minimum UI previews inspected. Prior updater verified signed 0.5.8 manifest. See qa/github-tls-0.5.8.md.
- The test shell cannot resolve raw.githubusercontent.com with either managed or native HTTP, so successful live TLS on the user's installed app is still a device test. Do not claim the exact underlying Windows/network cause was proven. No actual install changed by QA. One-time manual recovery: download official 0.5.8 payload from GitHub, close old app, replace the executable at the same filename/location (do not move dependencies or recordings), reopen and check for updates.

## Previous session (0.5.7)
Date: 2026-12-22 (America/Chicago) - Gameplay sensitivity review, 0.5.7

- User wants the actual sensitivity to try based on gameplay hits and misses, not a target-confirmation workflow or invented analysis. Review gameplay opens after capture and shows the recommendation prominently when enough reliable evidence exists.
- The model receives sampled click images across the full saved match; it must return a hit/miss/unknown outcome, confidence and visible evidence. No missing marker or inaccurate crosshair alone counts as a confirmed miss. The review uses calibrated mouse movement and model aim geometry for bounded directional estimates; observed hits temper changes, conflicting directions may retain the current setting, and high-confidence alignment-only evidence is explicitly labeled. Model schema v2 has a separate cache; old observations cannot masquerade as outcomes. Increasing the request cap preserves earlier sample IDs.
- Verified signed 0.5.7.0 payload: 164864 bytes, SHA-256 b66f9c980ee15c839833d34c081ec3abfde756238f7b67473bff011bf3a7a2d0. Existing in-place GitHub updater unchanged. Keep all previous signed payloads.
- Native build, lifecycle, synthetic outcome/parser/math tests, sample selection, storage regressions, and prior updater tests passed. Default and min review layouts inspected. Previous updater verified the new signed version. See qa/gameplay-review-0.5.7.md.
- Real gameplay accuracy is not yet verified on the user's recordings. No actual cloud/local inference performed during QA. Low resolution/frame rate, recoil, automatic fire, obstructed indicators and movement can make outcomes uncertain; the number is a suggested setting to test, not a proven optimum. Use Review gameplay on a real recording and increase Max shot requests if evidence is insufficient. No live detection, auto aim, or unsolicited uploads.

## Previous session (0.5.6)
Date: 2026-12-22 (America/Chicago) - GitHub-backed in-place updater

- Owner explicitly requires every finished app update to be published to GitHub as well as the local developer build. Check for updates must check GitHub and replace the same executable in place.
- Signed 0.5.6.0 binary: 159232 bytes, SHA-256 666edb847ddc67398a591403f1e67f1b1cf735266a7bf14fc978b9398a22eb84. 0.5.5.0 intermediate local release superseded. Local signed channel retained as one-time bridge for earlier installations.
- Updater.cs: official HTTPS GitHub raw channel fixed to BANNEDSNIPER/senseIQ main/updates; ignore legacy local source preference and request fresh manifest. Preserve RSA/size/hash/assembly checks. Atomic replacement of exact running executable path (including renamed SenseIQ exe), delete temp copies after verified success, cleanup recognized completed stages and legacy backups after restart, protect unknown files and pending releases. No extra installation; transient hidden helper required because Windows locks running executables.
- SenseIQ.cs: GitHub channel shown read-only; Check for updates and Update & restart use existing app in place.
- Build/QA passed fixed GitHub source, tampered payload rejection, in-place signed 0.5.4 -> 0.5.5 replacement in isolated copy, renamed executable, dependencies preserved, stage cleanup, and previous tests. Default and min screenshots inspected. No actual installed user app modified by QA. Direct network in development environment is unavailable; verify remote GitHub artifact hashes via connector and test real HTTPS updater on user's PC after bridge update.
- Release workflow: updates/manifest.txt and exact versioned signed executable are intentionally public; commit with source and documentation in one branch update. No private key, settings, real gameplay or AI models. Keep earlier signed payloads for in-flight clients.
- QA record: qa/github-updater-0.5.6.md. Next: use existing app's Updates page to install this bridge release once, then check again to see GitHub channel.

## Previous session (GitHub setup)
Date: 2026-12-22 (America/Chicago) - SenseIQ public repository

- Repository: https://github.com/BANNEDSNIPER/senseIQ. Owner explicitly changed the requested visibility to public after creating the repository. Publish only reviewed source, project documentation, skills, QA summaries and test code.
- Local Git initialized on main. Machine-specific update-feed default removed from source; use a sibling SenseIQ-update-feed directory or configure the signed feed using the in-app Updates page. The published local executable and existing signed manifest are unchanged.
- Credentials, recordings, runtime/model downloads, private signing material, compiled binaries, generated test screenshots/fixtures and local configuration are excluded. Public signing verification key remains in source by design.
- Public remote main initial source import verified at 5cd1ba8474f7f7b4c073e34981004426c8584d59. Two historical generated QA fixture folders were included (explicitly labeled synthetic, not gameplay); exclude all QA subfolders from the current tree and future commits. Direct Git network access unavailable, so publish using authenticated GitHub connector. Local and remote commit hashes differ; fetch and reconcile without force when CLI networking becomes available.
## Previous session (0.5.4)
Date: 2026-12-22 (America/Chicago) - Codex - Local model readiness checks released

- Signed local release 0.5.4.0, 157184 bytes, SHA-256 32043a96e9546b51219e1983b9ca41caa4df93c7f1ada94f9cc3d2d4596395d8. Previous updater discovers signed release.
- the project owner requested explicit downloaded and working status for local AI. AI models now has distinct status plus Test local model action (works even when cloud is selected); downloading automatically follows pull success with actual model metadata check and a private visual challenge.
- VisionAI.cs: generate small PNG with randomly selected dominant color, send it to private runtime via actual chat request, require completed response from selected model with correct structured answer. No gameplay files uploaded or synthetic answer in production. Test does not prove real-game model accuracy. Portable runtime stopped after check; same app-owned paths.
- LocalModelReadiness persists model-specific last result atomically inside dependencies. Interrupted retry is unverified; failed check is not green. Changing local model name never shows a different model's receipt. Relaunch shows historical last check, not a fresh working claim.
- tests/run-qa.ps1 passed UI navigation, readiness display, wrong/different/incomplete replies, receipt persistence and interrupted/failure state, loopback request/PNG fixture (not actual inference), existing lifecycle/retention/progress/mutex tests. Default and minimum previews checked.
- Real model download/inference and actual gameplay remain untested; no model was installed or downloaded on the user's PC for QA. Next: update and use Test local model for an already-downloaded model.
- QA record: qa/local-readiness-0.5.4.md.

## Previous session (0.5.3)
Date: 2026-12-22 (America/Chicago) - Codex - Full-length recording and storage controls released

- Signed release 0.5.3.0, 148480 bytes, SHA-256 a02631f0793e3e2b1739d9f8997b685e486e50cd8ed24ebaaf8c0d7dd3160c5b. Previous updater discovered new signed manifest and executable.
- User requested full recordings, lower size, in-app adjustable retention; explicitly selected oldest completed recordings first and protection of current match.
- Recorder.cs: removed fixed duration/byte/frame cutoffs and old loader list caps. JPEG quality 50 via OS codec, reused buffer, max 15 FPS and same 640px width/460px height. Checkpoint every ~30 seconds retained. Pause while game not visible; warn on dark frames instead of ending capture. Stop safely at disk/budget constraints.
- RecordingStorage.cs: app-owned storage-settings.json. Default 5 GB, selectable 1-1000 GB, auto-clear optional and confirmed before enabling. Oldest recognized completed sessions are deleted as necessary; active, recovery, linked and unknown contents protected. Cleanup does not run on startup or just changing settings.
- SenseIQ.cs: recording policy controls, library estimate during capture, time display including hours; UI disabled while busy.
- Lifecycle tests passed: synthetic restore, storage opt-in, oldest-first, protected contents, quota stop, >18,000 frame index/>20,000 click index/>150,000 motion index, compact JPEG decode and smaller synthetic file, existing AI download and mutex tests. Minimum and default UI preview generated. No actual full gameplay recording, inference, model download, FPS or disk stress benchmark. Long checkpoints rewrite indexes; extended multi-hour behavior and compression impact on real vision quality require live tests.
- Next: user updates and tests real gameplay. QA details in qa/recording-storage-0.5.3.md.

## Previous session (0.5.2)
Date: 2026-12-22 (America/Chicago) - Codex - Local AI download progress released

## Current state
- Canonical project SenseIQ/src. Signed local release 0.5.2.0, SHA-256 10869aebb35ddfb2ca7443a8e1238294688cf3453993ba4193d8fb1fada92f99, executable 138752 bytes. Verified previous updater discovers it.
- User requested visible progress for local AI downloads. Existing app-owned dependency isolation and cloud default unchanged.

## Changes
- VisionAI.cs: immutable DownloadProgress snapshots; runtime byte counts come from HTTP Content-Length and actual bytes written; no percentage without a known total. Model pull uses stream=true on the private loopback runtime and reads newline-delimited JSON as it arrives. Model percentages are explicitly per-file (digest), not whole-model completion. Verification/extraction/checking shown as distinct indeterminate phases; reject interrupted/error streams without success.
- SenseIQ.cs: dark violet progress meter and bytes/percent label on AI models page. Coalesced snapshots refresh at 500 ms only during download; live state survives navigation; successful/failing setup hides the meter and shows outcome. Unknown-total meter is a static pattern, no animation dependency.
- Updater.cs assembly 0.5.2.0; tests/LifecycleChecks.cs adds 64-bit progress/parser and private loopback streaming protocol fixtures.

## Verified
- tests/run-qa.ps1 passed build, self-test, UI lifecycle tests (including progress after navigation, unknown phase, completion), failure cases, actual protocol fixture: 50% callback delivered before server sent success.
- Diagnostic progress fixture screenshots inspected at default and minimum size; real measured fill paints correctly. No real multi-GB downloads or model inference performed.
- Signed release manifest and actual file hash/version verified by old ChannelTest and LifecycleChecks.
- See qa/download-progress-0.5.2.md.
- Next action: user updates and tests local runtime/model download with consent; live provider accuracy remains pending.

## Previous session (0.5.1)
Date: 2026-12-22 (America/Chicago) - Codex - Complete for local release; live AI/device tests pending

## Current state
- Canonical project: SenseIQ/ (src/, context/, skills/, tests/, qa/). No Git repository/branch detected; no commits or pushes. Historic work/ versions are snapshots only.
- Signed local release: 0.5.1.0, executable SHA-256 e305cb20866b1c08ac1195c175beb212a7a17a9c30ce6d4a31166ed599c7dc3c. Existing 0.4 updater verified new signed feed; user can update in-app.
- the project owner wants shared Codex/Claude memory, project-only skills, and lightweight genuine post-game model analysis. Keep cloud default/local optional, third-party runtime assets app-owned, never system-install or fall back to Python/Ollama.

## Changes and files
- context/{agents,claude,context,handoff}.md, root AGENTS.md/CLAUDE.md, skills/ canonical, install-skills.ps1; six full project skills installed into .agents/skills and .claude/skills.
- Later full Motionify and Lifecycle QA superseded initial adaptations. Design is supplied Tastify, Unslop is local full CC BY 4.0 skill with attribution, Handoff and Website Launch Checks scoped from Jarvis/public-site workflows to SenseIQ. Original inputs retained under skills/source-launchers/.
- src/SenseIQ.cs, SenseButton.cs: graphite UI, original violet accent, sentence-case labels, focus and readable disabled states, finite hover feedback respecting OS settings and busy states, replay pause on deactivate/minimize, clearer model setup and in-memory draft retention.
- src/Recorder.cs: atomic per-file recording indexes, metadata marker last, first-frame and approximately 30-second recoverable checkpoints. Completed sessions and prior formats preserved. Unexpected shutdown can still lose data since latest checkpoint.
- src/Updater.cs version 0.5.1.0; build.ps1 emits SenseIQ.exe beside dependencies/; tests/LifecycleChecks.cs and run-qa.ps1 added.

## Verified this session
- Native x64 build succeeded (existing unused model-error-field warning).
- --self-test and --ui-test on synthetic fixture: exit 0. Countdown/cancel, replay play/pause/seek/deactivation, all page transitions, missing cloud key/local runtime, no invented estimate, navigation draft retention and minimum-window transitions.
- LifecycleChecks.exe passed atomic checkpoint replace/reload, damaged newer session skip, no fake results, missing cloud key/local runtime, contention on named QA mutex, signed manifest/hash/version 0.5.1.0.
- All five pages rendered at default and minimum window. Report button clipping found and fixed. Contrast calculated for primary, secondary, primary button, disabled text and selected navigation: 15.00, 8.13, 7.81, 5.05 and 5.98 respectively. Device accessibility/DPI tests pending.
- See qa/lifecycle-report.md for scenario status, risks and smoke test. No cloud frame transmission, model download, real inference or real game benchmark performed.

## Next action
User tests 0.5.1 via updater with actual gameplay; configure their API key and approve post-game upload, or explicitly download app-owned local runtime/model. Verify estimate against actual aiming and run lock/suspend/power-loss/storage tests with disposable footage. Never fabricate a recommendation.

## Baseline history
0.5.0.0 introduced genuine cloud/local integration, app-owned dependencies, signed updates, saved-recording restore. Earlier heuristic scanner was removed. Previous build validated frame selection on an actual local recording, but no actual AI inference had been completed.
