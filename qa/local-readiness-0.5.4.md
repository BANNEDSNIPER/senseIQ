# SenseIQ 0.5.4 local readiness QA

- Build, self-test, lifecycle UI and all previous regression checks passed. No new third-party dependency.
- UI: diagnostic fixture success green, different model resets, navigation preserves, historical restored status neutral, failed test neutral. Default and min window screenshots inspected.
- Receipt: missing no verified claim, actual success receipt reload, interrupted retry clears prior success, failed check remains not verified. Synthetic receipts only.
- Protocol: private loopback fixture received a real PNG challenge and inspected its color, answered with schema-conforming fixture JSON. Incorrect color, other model and incomplete response rejected. This fixture is not actual AI inference and never runs in normal production.
- Real local vision model invocation and performance NEEDS DEVICE TEST: canonical project has no downloaded runtime/model. No system-installed dependencies used.
- Signed feed verified by previous updater ChannelTest; SHA-256 matches release manifest.
- The user should install update, click Test local model if already downloaded, wait for real vision test, check green Downloaded and working or fix indicated failure. Exit/relaunch and confirm last-check history. Then test real completed gameplay.
