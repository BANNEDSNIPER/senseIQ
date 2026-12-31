# 0.6.0 local live session test

- PASS: Windows native build, 100864 bytes, SHA-256 45a466d353efe270868da1628a7e44303d90940f953275b56cc7649ad1bacdf7, self-test exit 0.
- PASS: synthetic parser/math cases, repeated undershoots increase, repeated overshoots decrease, hit anchor, opposing directions retain baseline, missing post frame and low confidence remain uncertain, no suggestion before minimum evidence, private loopback rejects external endpoint.
- PASS: rendered default and minimum window previews; local setup and updater pages also checked. No fabricated gameplay data.
- CODE TRACE: screen pixel sampling visible foreground bound to selected window, bounded queue and RAM-only frame retention, no old recording functions built, old files untouched. No game integration or input automation.
- NEEDS DEVICE TEST: actual model download, real inference throughput/accuracy, gameplay capture in exclusive/borderless windows, CPU/GPU FPS impact, session end/queue and actual long matches. No model inference or real gameplay in this environment.
- RELEASE: manual unsigned test binary only; prior signed manifest, payloads and key retained on main.
