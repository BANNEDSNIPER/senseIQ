# Local AI download progress — 0.5.2

User request: show download progress when installing local AI.

## Implementation
- Portable ZIP: byte count from writes and HTTP Content-Length when available; real percentage when total known. Hash verification and extraction separately labeled.
- Model: private loopback Ollama pull request with streaming enabled; JSON progress read as it arrives. Model blob byte counts use 64-bit values; individual file progress resets for successive files and is labeled per-file, not whole-model. Unknown-total phases are indeterminate. Incomplete or error streams fail closed.
- WinForms: static dark progress track, violet measured fill, bytes plus percentage, no simulated progress. Coalesced updates at 500 ms during download only; progress survives page navigation. Buttons remain disabled while setup works; success/error hides meter.

## Evidence
- tests/run-qa.ps1 exit 0; native build, self-test, UI test and console lifecycle checks passed.
- Runtime size known/unknown, model 4 GiB blob, 75% count, second blob reset, verification, terminal success, interrupted and error streams tested with labeled parser fixtures.
- Local TCP protocol fixture confirmed request has stream=true and first 50% callback arrives before terminal response. No actual model, key, or external transfer was used.
- Diagnostic screenshot at default and minimum size confirms bar shows actual fixture fill and label. Screenshot is clearly labeled QA fixture. Existing disabled native radio captions remain low-contrast; progress label and track are readable.
- Signed manifest 0.5.2.0 verified by ChannelTest and LifecycleChecks; SHA-256 10869aebb35ddfb2ca7443a8e1238294688cf3453993ba4193d8fb1fada92f99.

## Remaining
Real runtime archive and model downloads are multi-GB and require user consent. Actual runtime/model behavior and throughput are not benchmarked; no full download was initiated during QA. User should update and verify the bar during the approved download.
