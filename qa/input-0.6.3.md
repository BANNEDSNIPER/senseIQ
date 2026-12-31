# SenseIQ 0.6.3 test QA

- Windows x64 native compile: exit 0 (existing unused-field warnings).
- Standalone regression executable: exit 0. Includes raw/poll transitions, repeated held state, raw/poll deduplication, focus reset/re-entry, prior parser/math rules and scoped uninstall fixtures.
- Minimum-window session UI preview visually verified; no actual gameplay or model response was simulated by the app.
- Pending validation: actual Warzone foreground capture, raw and polling delivery, real local model speed and classification quality. The app does not bypass capture protections. Short clicks can be missed if raw events are unavailable. No accurate sensitivity advice without sufficient reliable directional evidence.
- Executable 127488 bytes; SHA-256 `986a2221f6e115f30c74bce7747cb69441c22db072e0b552f48f2a360fd1fda6`.
- Manual test only; signed update channel left unchanged.
