# SenseIQ — shared project context

Last updated: 2026-12-22. This is the shared factual memory, not an agent-specific chat transcript.
Current signed release: 0.5.8.0. Next step: user-authorized real vision-model inference and Windows gameplay/lock/suspend testing.

## Product
SenseIQ is a lightweight Windows gaming utility that records actual gameplay and mouse input, then estimates sensitivity from genuine vision-model observations of saved shot frames. It is not a cheat, aim trainer, overlay, or automated aim controller. Primary use includes Warzone and Minecraft Java; supported profiles live in Calibration.cs.

## Hard requirements from the project owner
- Cloud vision API default, portable local vision model optional. Use actual model responses, no hardwired enemy detector, no invented analysis, and no recommendation with insufficient evidence.
- Review sampled clicks spread throughout the saved match, including available before/after frames. Require explicit actual model evidence for hit/miss classification; unknown is not a miss. Use clear observed directional error and measured mouse movement for a bounded suggestion; actual hits temper adjustments. Show the numeric in-game sensitivity to try prominently only with enough reliable evidence. Analyze only after gameplay capture finishes. No injection, memory reading, live enemy classification, aim assistance or input automation.
- No user-facing cm/360 measurement task. Keep sensitivity in game units; DPI and horizontal FOV provide calibration. Label estimates and limitations.
- Lightweight native Windows app; no unnecessary CPU/GPU/RAM burden. No idle AI process or unnecessary effects.
- All third-party runtime binaries, models, and dependencies belong inside the application's own dependencies folder next to SenseIQ.exe. No system installation or fallback to installed Ollama/Python. OS-provided .NET/Win32 APIs are the current native platform.
- A private portable runtime can be downloaded only with explicit approval. Download progress reflects actual response byte counts; model percentages are per-file when the total model size is unavailable. Model download success alone is not readiness: show Downloaded and working only after a real private image inference answers the random color challenge correctly. Persist the model-specific last check in dependencies/local-model-status.json; on relaunch label it as historical, not a fresh check. No idle model process or automated inference while recording. Cloud key belongs to the user; do not hardcode or expose it. Cloud frames require approval; no uploads during recording.
- Single running instance and in-place signed updater. Replace the original running executable at the same filename and path; no separate installation, shortcut or versioned executable in the install folder. Preserve settings, dependencies, model files and recordings. Temporary helper/staging files are cleaned after verified installation; rollback files only retained on failure. Never delete other existing installation copies. Check for updates always uses https://raw.githubusercontent.com/BANNEDSNIPER/senseIQ/main/updates/ (no manual source selection). Every finished app update must publish reviewed source, documentation, signed manifest and verified release executable together on the public GitHub main branch. Retain versioned signed release payloads so earlier manifest downloads remain valid.
- Never reveal signing secrets, API keys, or private gameplay. Never delete/move user recordings without permission. the project owner approved oldest completed recordings first, protect current match. In-app auto-clear explicitly opt-in with permanent-delete confirmation; current match and recoverable checkpoints are excluded. Limit is user-selectable 1-1000 GB, default 5 GB. No fixed duration cutoff; stop and preserve current footage if the budget or available disk space is exhausted.

## Architecture
- `src/SenseIQ.cs`: native WinForms UI, window capture control, replay and model lifecycle. SenseButton.cs provides bounded paint-only feedback.
- `src/Recorder.cs`: saved JPEG frames, actual raw mouse input, progressive match-wide click sampling, evidence-based hit/miss/uncertain review, calibrated bounded sensitivity estimates and schema-v2 model cache.
- `src/VisionAI.cs`: cloud API, app-owned portable runtime/model paths, response validation.
- `src/Calibration.cs`: game-specific angular calibration and displayed sensitivity.
- `src/RecordingLibrary.cs`: list and restore completed recordings and recoverable checkpoints (user AppData).
- `src/RecordingStorage.cs`: persistent adjustable library budget, opt-in oldest-first automatic cleanup and protected current/recovery folders.
- `src/Updater.cs`: Windows WinHTTP HTTPS transport (TLS 1.2/1.3, certificate validation, no redirects, bounded transfers), pinned release verification and single-instance mutex.
- `src/build.ps1`: Windows native compiler; outputs SenseIQ.exe in project root beside dependencies; no package manager or additional installation.

User recordings: %LOCALAPPDATA%\SenseIQ\Recordings. App data in dependencies is distinct from saved recordings. The signed local feed and private maintenance directory remain one level above this project; do not copy private maintenance material into distributable packages.

## Design brief (Tastify/Unslop)
- Product: post-match sensitivity review from actual first-person gameplay.
- Character: focused, precise, direct.
- World: a desktop match review station, dark ink/graphite neutrals, existing restrained violet accent.
- Moments: actual replay frame and evidence; sensitivity result only when supported by usable observations. No decorative stock/generative art or fake enemy visuals.
- Signature: a quiet status indicator and model-evidence reticle markers only on recorded frames.
- Keep native controls, stable hierarchy, sentence case, consistent 4 px spacing where practical, restrained one primary action, real disabled/focus states and readable contrast.
- Motion is functional and finite; avoid animation during gameplay, model inference, or replay. Respect system reduced motion.

## Memory maintenance
Durable rules live here and in agents.md, not separate duplicated agent memories. Latest work/evidence goes in handoff.md. Update relevant sections after work; never include keys or personal footage.

