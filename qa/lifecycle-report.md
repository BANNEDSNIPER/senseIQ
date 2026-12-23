# SenseIQ 0.5.1 — design and lifecycle QA (2026-12-22)

Scope: native Windows desktop private alpha; no real game input, live-model calls, external publication, or destructive user-data tests. Fixtures are synthetic and labeled. Evidence is from build, screenshots, app diagnostic methods and the lifecycle harness; traces and exercised behavior are distinct.

## Design and motion

Direction: focused, precise, direct; graphite/ink match-review software, existing violet accent; actual gameplay and model evidence are the main visual. Quiet status and post-game model-reported reticle are the signature. Kept product structure and applied Design, Unslop and Motionify via native WinForms.

- Fixed all-caps labels, redundant copy, dominant secondary actions, invisible disabled labels, cluttered sidebar borders and clipped report action at minimum size. Minimum window is now 1110×790; default client remains 1180×800.
- Five pages rendered at both sizes; minimum views and default AI model page inspected. Analysis screenshot revealed clipping; fixed and re-rendered. Fixture screenshots are not model outputs.
- Button hover: finite 120 ms event-driven paint, stopped on disposal, skipped while busy/replaying or when Windows disables menu animation. Visible focus and press feedback; no ongoing decorative animation. Idle polling lowered from 5 Hz to 1 Hz. No measured performance claim.
- Token contrast: body 15.00:1, secondary 8.13:1, primary action 7.81:1, disabled text 5.05:1, selected nav 5.98:1. Full screen-reader, keyboard, DPI and high-contrast verification pending.

## Lifecycle evidence

| Scenario | Status | Severity / outcome, evidence and reproduction |
| --- | --- | --- |
| Startup + existing saved data | PASS (fixture) | Create with --fixture; load and restore. Newer folder with missing image skipped. LifecycleChecks.cs and RecordingLibrary.cs. Prior user sessions untouched. |
| Power loss near save | PASS (checkpoint reload); NEEDS DEVICE TEST (forced OS loss) | Recorder.cs AtomicWrite/Save, first-frame and ~30 s checkpoints, atomic complete TSV replacements, session marker last. LifecycleChecks saves twice, reloads and checks no tmp remains, simulates a damaged session. Real OS shutdown untested; may lose recent uncheckpointed material. Per-file replacement is not a multi-file database transaction. |
| Countdown / cancel | PASS (diagnostic) | --ui-test starts and cancels countdown, worker never started. Actual suspend/resume still needs device test. |
| Page switch / resize | PASS (diagnostic) | --ui-test visits all pages at two sizes and preserves unsaved model name across navigation. Draft is process-only; close without Save can lose it. |
| Replay play, pause, seek, deactivate | PASS (diagnostic) | --ui-test exercises controls and deactivation handler. Cannot replay while other job active. Real lock/resume and minimize need device testing. |
| Cloud with no API key | PASS | --ui-test routes to AI Models; LifecycleChecks rejects missing key locally. No fake estimate. |
| Local with no runtime | PASS | Isolated test directory; missing portable runtime rejected locally. No system fallback. |
| Cloud upload / network interruption | BLOCKED | Need authorized key, approved frames and disruption test. Per-response cache traced, not live-tested. Requests may incur charges even on interruption. |
| Idle / low power | PASS (trace and UI diagnostic); NEEDS DEVICE TEST | Idle timer 1 Hz, hover stops after 120 ms, replay pauses on deactivate. No CPU/RAM/FPS benchmark. |
| Single instance | PASS (mutex contention harness); NEEDS DEVICE TEST | Second test thread denied acquisition. Actual launch activation not re-tested to avoid disturbing existing production app. |
| Signed updater preservation | PASS (signature/hash/version) | Old ChannelTest.exe found 0.5.1.0, LifecycleChecks verifies manifest and executable. In-place replacement on installed copy not executed. |
| Storage exhaustion / OS suspend | NEEDS DEVICE TEST | Capture/save errors surfaced; test with isolated quota or disposable footage; inspect recoverability. |
| Task preview / screenshot | NEEDS DEVICE TEST | Footage visible in review by design; masked API input, optional DPAPI encryption. No upload without explicit approval. |
| Checkout/payment, signup, biometric, OTP, audio routing, PiP, deep links, widgets, website cookies | NOT APPLICABLE | No such feature in desktop alpha. API charges are provider/account-side; explicit upload consent precedes gameplay transfer. |

## Highest-value fixes applied

1. Protect captured work with atomic file writes and periodic recoverable checkpoints.
2. Fail closed for missing AI, disable report until genuine observations. Actual model confidence/accuracy still needs testing.
3. Preserve unsaved model form drafts in memory on page switches.
4. Pause replay when inactive, reduce idle polling, and avoid unnecessary animation.
5. Fix compact-window action clipping and visible disabled/focus feedback.

## Private-alpha launch review

Website Launch Checks applied proportionally: cloud consent and separate billing notice present; user provides credentials; local mode stores model/runtime beside the app. No fabricated testimonials, guaranteed improvement claims, trackers or website-only banners added. Before public distribution decide actual support route and appropriate data-handling disclosures; verify runtime/model licenses, game/platform policies, provider behavior and accessibility. This review is not legal compliance certification and does not publish a site.

## 15-minute user smoke test

1. Update from previous build; restart and confirm previous recordings remain.
2. Start capture on visible game window; switch away/back, stop with F8; confirm recording after restart.
3. Without API key click Analyze and confirm setup warning/no sensitivity result. Switch AI Models pages with an unsaved model name, check retained input.
4. Play, seek, pause replay; Alt-Tab to verify pause. Resize to minimum; confirm report button visible.
5. Verify dependencies remains beside exe; no system runtime starts. With explicit approval only, configure cloud or download local model and evaluate AI accuracy. Run separate lock/suspend/storage/network checks with disposable footage.

## Repeat

From SenseIQ: `& .\src\build.ps1`; `& .\tests\run-qa.ps1 -Feed <signed feed directory>`. The underlying diagnostic commands ran manually; the reusable runner combines them. No added system runtime.
