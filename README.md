# SenseIQ 0.6.3 — live local analysis test

**Experimental manual test build**. Main remains the official signed 0.5.8 channel. This branch does not change the signed manifest or release signing key. The original private signing material was not available; the owner requested the test build first.

## Use

1. Download `test-builds/SenseIQ-0.6.3-test.exe`. Close the existing app. Replace only the executable in its existing directory (or test in a separate directory); keep dependencies intact. This test binary is not a signed automatic update.
2. Open Local AI, download or test the private Qwen3-VL 2B Instruct model. The model is approximately 1.9 GB plus the portable runtime, all installed inside the app's dependencies folder. Click **Open AI installation** on the Local AI page to open the app's private dependencies folder in Explorer; the selectable installation path is shown directly beneath the buttons. If the folder does not exist, the app displays its expected location without creating it. CPU mode uses two inference threads by default; GPU acceleration is optional.
3. Select game, enter the current sensitivity and horizontal FOV, then Start session. Switch to the intended game window in five seconds.
4. Play normally, using left mouse button. For Warzone, borderless windowed mode is recommended if visible screen capture fails. Confirm the Selected window line names your game. The diagnostic row shows frames, raw/polled mouse presses, raw events, ignored samples and AI errors. Presses may count while the model starts, but only real visible paired frames are sent to the model. F8 ends the session (or use End session). The remaining bounded queue drains, then SenseIQ shows observed hit/miss/uncertain samples and a suggested sensitivity when enough evidence exists.

No recording library, replay, saved gameplay images, cloud API, live aim overlay or output to the game. The sampler uses ordinary visible foreground game pixels and passive raw mouse input. Temporary pre/post shot frames exist only in RAM, with a bounded five-sample queue and one request at a time. It samples firing windows at most roughly once per 1.3 seconds, including sustained fire; the model can fall behind and older queued samples are discarded and counted as skipped. Counts are model-observed combat samples, not exact game-verified bullets. The model must provide visible evidence for a known outcome; unidentifiable targets and ambiguous outcomes remain uncertain. A recommendation is an estimate across usable observations, not a proven optimum. If enough reliable evidence is unavailable, no recommendation is invented.

Previous recordings are not migrated, touched or deleted. This version simply does not create or load gameplay recordings.

## Build and checks

```powershell
& .\src\build.ps1
& .\tests\run-qa.ps1
```

No system dependencies: Windows-provided .NET/Win32, app-owned portable Ollama. Local model download and actual game performance/vision accuracy require a real device test. The current shell could not reach the external download endpoint. Synthetic math/parser checks are test-only and are not runtime analysis.

Test executable SHA-256: `986a2221f6e115f30c74bce7747cb69441c22db072e0b552f48f2a360fd1fda6` (127488 bytes).

## Uninstall

Open **App updates → Uninstall SenseIQ** while no session, model setup or update is running. Confirm permanent removal of this installed executable, app-owned model blobs/manifests, portable runtime, settings and app data. Choose whether to also delete recordings from older versions (selected by default). A temporary helper validates and waits for the running app to close. Unrecognized neighboring files and linked folders are preserved; a locked-file failure retains the executable for retry. No admin rights or system Ollama removal. End-to-end helper execution on the user's actual PC remains a device test.
