# SenseIQ 0.5.6 GitHub updater QA

- Native build, synthetic app self-test, lifecycle UI and all previous regression checks passed.
- GitHub feed assertion: fixed official public raw HTTPS address, ignores old settings.
- In-place update test on isolated fixture used signed release from local channel; original path retained, no second executable produced. Renamed executable also replaced exactly. Settings/model marker files unchanged. Corrupted payload refused without changing old executable.
- Staging cleanup protected a newer not-yet-installed update and unknown content. Verified completed stage/helper and generated legacy rollback removed; unrelated manually named executable copies remained.
- Default/min update page previews show GitHub channel, installed/latest version, Update & restart, and in-place explanation.
- 0.5.6 signed by local release maintenance; executable hash and prior updater discovery verified. Existing local channel provides the one-time bridge for old versions.
- Real GitHub HTTPS request and restart on installed user app remain device tests; development shell direct network is restricted. No real user files or recordings modified. No external AI invocation.
