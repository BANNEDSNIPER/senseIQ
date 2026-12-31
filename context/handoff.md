# Current handoff — 2026-12-30

Owner requested a live local-only sensitivity coach without recordings. Recovered official 0.5.8 source from GitHub after previous local project directory was not found. Private signing key not found; the owner explicitly chose preserving the old key and building for testing first. Version 0.6.0.0 is an isolated test branch, not a signed release; main stays intact.

Native test build successful. New live session uses two small transient JPEG frames per sample, 8 FPS screen sampling, approx 1.3 s shot sampling pace, one vision request at a time, five-queued-sample limit. Old recording/replay/storage code removed from active build. No gameplay saved or uploaded. Local only Qwen3-VL 2B Instruct, explicit portable runtime/model download and real readiness test, default two CPU threads with optional GPU. Review only known visually supported hits/misses; no inferred missing hitmarkers. Session sums across usable observations, clamps average change; requires at least five usable aim outcomes. Unclear/invalid/skipped samples are reported separately. F8 ends the session; no live aim guidance.

Build and synthetic self-test pass, minimum session/model/updates previews checked. 100864 byte test binary SHA-256 45a466d353efe270868da1628a7e44303d90940f953275b56cc7649ad1bacdf7. No real model installed or actual gameplay tested; network-restricted shell, device testing necessary. Model throughput, game capture visibility and precision are unverified; test on a borderless game and compare FPS. Do not claim every bullet is classified or guaranteed optimal gain. Keep previous recordings and dependencies untouched and restore original private key before signed release.

See qa/live-analysis-0.6.0.md.
