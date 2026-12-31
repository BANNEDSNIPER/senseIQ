# Current handoff — 2026-12-31

0.6.3.0 manual test targets Warzone reporting 0 presses, 0 sampled, 0 reviewed. Old source returned early before model ready, required an exact window handle, and depended on raw mouse events alone. New version uses foreground process matching, counts passive button events during startup and adds 12 ms button-state fallback when raw transitions are absent. Raw/polled edge bookkeeping avoids normal duplicates; extremely brief clicks may be missed if raw events are unavailable. Frame diagnostics distinguish unavailable capture from model errors; actual model responses remain required for all hit/miss counts. Raw mouse movement is still necessary for the calibrated recommendation. Windows native build and standalone regression QA passed, including simulated input transition checks; Warzone and the actual downloaded AI have not been tested. If capture is blocked, use supported borderless windowed mode rather than bypassing protections. Signed update channel unchanged.

# Previous handoff — 0.6.2

0.6.2.0 manual test adds Local AI → Open AI installation and a selectable, read-only installation path. The path is computed from the active executable's private dependencies directory, not any system AI installation. If absent, show the expected path and prompt to download. No settings, models or runtime files are modified by the button. Build and standalone QA passed; minimum-window layout visually verified. Opening Explorer on the user's installed copy has not been tested. Signed update channel remains unchanged.

# Previous handoff — 0.6.1

0.6.1.0 manual test adds App updates → Uninstall SenseIQ. The owner requested removal of the app plus local model and related files. Confirm permanent removal, including optional old saved recordings (checked by default). Uninstall only this running executable and recognized app-managed dependencies and dedicated SenseIQ app data. Verify helper path, parent identity and matching executable hash, wait for app exit and mutex; do not traverse links or remove unrelated neighboring files. Retry marker retains positively identified model/runtime ownership if a removal is blocked. Temporary helper cleans itself via a bounded Windows PowerShell command without recursive shell deletion.

Native build and console fixture QA passed: full removal, optional recordings retention, model/runtime/settings deletion, unrelated file preservation, locked-file failure retains app and retry completes. Console harness rendered default/min update-page previews. WinForms executable launch in the test shell stalled, so actual helper process launch, reparse-device test and final self-deletion need testing on device. No real user files deleted. Binary 8f1b988f9c7ee651e558393f66e7873012458bc4931cae23da9bbac940ec1b83, 121856 bytes. Keep existing official 0.5.8 signed channel unchanged; original signer unavailable, test build remains manual.

## Previous handoff
# Current handoff — 2026-12-30

Owner requested a live local-only sensitivity coach without recordings. Recovered official 0.5.8 source from GitHub after previous local project directory was not found. Private signing key not found; the owner explicitly chose preserving the old key and building for testing first. Version 0.6.0.0 is an isolated test branch, not a signed release; main stays intact.

Native test build successful. New live session uses two small transient JPEG frames per sample, 8 FPS screen sampling, approx 1.3 s shot sampling pace, one vision request at a time, five-queued-sample limit. Old recording/replay/storage code removed from active build. No gameplay saved or uploaded. Local only Qwen3-VL 2B Instruct, explicit portable runtime/model download and real readiness test, default two CPU threads with optional GPU. Review only known visually supported hits/misses; no inferred missing hitmarkers. Session sums across usable observations, clamps average change; requires at least five usable aim outcomes. Unclear/invalid/skipped samples are reported separately. F8 ends the session; no live aim guidance.

Build and synthetic self-test pass, minimum session/model/updates previews checked. 100864 byte test binary SHA-256 45a466d353efe270868da1628a7e44303d90940f953275b56cc7649ad1bacdf7. No real model installed or actual gameplay tested; network-restricted shell, device testing necessary. Model throughput, game capture visibility and precision are unverified; test on a borderless game and compare FPS. Do not claim every bullet is classified or guaranteed optimal gain. Keep previous recordings and dependencies untouched and restore original private key before signed release.

See qa/live-analysis-0.6.0.md.
