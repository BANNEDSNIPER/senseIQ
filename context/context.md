# SenseIQ context — 2026-12-30

Official signed channel remains 0.5.8.0. 0.6.3.0 is the experimental test branch; owner asked to preserve previous signing key, recover it if available, and build for testing first. Never rotate the verification key or publish an unsigned manifest.

## Current design
Owner requested removal of recording and replay, small local AI watching gameplay and an overall sensitivity estimate from actual visible hits/misses. Use only private app-owned model runtime and real vision replies. No cloud provider, automated enemy heuristic, game memory access, injection, aim automation, in-game overlay or live positional advice. A live session can show scalar counts; sensitivity appears only after ending the session. Use temporary bounded in-memory frame pairs, sampled firing input including sustained fire, no disk footage. Previous stored recordings remain untouched. No cm/360 measurement. Use native calibrated game units and horizontal FOV. Known hit/miss requires explicit visual outcome evidence, ambiguous unknown. Keep sample/skip counts honest; no claim of exact per-bullet classification or guaranteed optimal sensitivity.

Input fix: select the foreground game by process ID, tolerate new foreground windows within that selected process, accept passive Windows raw mouse events and a low-rate left-button state fallback. Count input even while the model starts; no AI samples until ready. Display window title, successful frame count, raw/polled press counts, raw events, ignored samples and model errors; no synthetic gameplay outcomes. Raw motion remains necessary for the calibrated directional recommendation. Do not bypass protected capture or game policy restrictions.

## Source
- src/SenseIQ.cs: native desktop session, local model setup and signed updater UI.
- src/NativeCapture.cs: passive Win32 input/screen sampling and JPEG encoder.
- src/LiveSession.cs: bounded RAM frames, low-rate foreground sampling, private local model worker, cumulative evidence and mean correction.
- src/VisionAI.cs: app-owned portable runtime, explicit download/progress, private loopback requests, structured vision response parser.
- src/Calibration.cs: game-calibrated angular gain and displayed in-game setting.
- src/Updater.cs: unchanged signature key, native TLS and in-place update.
- src/Uninstaller.cs: confirmed portable in-place uninstall; exact executable, recognized adjacent app-owned artifacts and dedicated LocalAppData data. Temporary helper waits for the app to exit. Skip symlinks and unknown neighboring files; explicitly select deletion of old recordings. Retain app for retry after locked-file failure. Never remove system installations or other copies.
- src/LiveChecks.cs: synthetic tests only. src/build.ps1 compiles active source.

Local AI shows the application-owned installation path, and Open AI installation opens only that folder in Explorer. If missing, show the expected path without creating it. Settings are local under dependencies. Preserve existing app-owned installs; never install dependencies globally. Keep private keys, model files, and user gameplay out of the repository.
