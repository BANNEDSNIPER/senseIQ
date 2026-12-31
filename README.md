# SenseIQ 0.6.0 — live local analysis test

**Experimental manual test build**. Main remains the official signed 0.5.8 channel. This branch does not change the signed manifest or release signing key. The original private signing material was not available; the owner requested the test build first.

## Use

1. Download `test-builds/SenseIQ-0.6.0-test.exe`. Close the existing app. Replace only the executable in its existing directory (or test in a separate directory); keep dependencies intact. This test binary is not a signed automatic update.
2. Open Local AI, download or test the private Qwen3-VL 2B Instruct model. The model is approximately 1.9 GB plus the portable runtime, all installed inside the app's dependencies folder. CPU mode uses two inference threads by default; GPU acceleration is optional.
3. Select game, enter the current sensitivity and horizontal FOV, then Start session. Switch to the intended game window in five seconds.
4. Play normally. F8 ends the session (or use End session). The remaining bounded queue drains, then SenseIQ shows observed hit/miss/uncertain samples and a suggested sensitivity when enough evidence exists.

No recording library, replay, saved gameplay images, cloud API, live aim overlay or output to the game. The sampler uses ordinary visible foreground game pixels and passive raw mouse input. Temporary pre/post shot frames exist only in RAM, with a bounded five-sample queue and one request at a time. It samples firing windows at most roughly once per 1.3 seconds, including sustained fire; the model can fall behind and older queued samples are discarded and counted as skipped. Counts are model-observed combat samples, not exact game-verified bullets. The model must provide visible evidence for a known outcome; unidentifiable targets and ambiguous outcomes remain uncertain. A recommendation is an estimate across usable observations, not a proven optimum. If enough reliable evidence is unavailable, no recommendation is invented.

Previous recordings are not migrated, touched or deleted. This version simply does not create or load gameplay recordings.

## Build and checks

```powershell
& .\src\build.ps1
& .\tests\run-qa.ps1
```

No system dependencies: Windows-provided .NET/Win32, app-owned portable Ollama. Local model download and actual game performance/vision accuracy require a real device test. The current shell could not reach the external download endpoint. Synthetic math/parser checks are test-only and are not runtime analysis.

Test executable SHA-256: `45a466d353efe270868da1628a7e44303d90940f953275b56cc7649ad1bacdf7` (100864 bytes).
