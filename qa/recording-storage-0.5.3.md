# SenseIQ 0.5.3 recording storage QA

2026-12-22. All fixtures in workspace, no actual user recordings touched.
- Build, --fixture, --self-test and --ui-test passed. UI selection persisted across navigation in memory; cap and cleanup controls tested in diagnostic mode. Hour display verified at 01:01:01.
- Retention: disabled policy preserves old sessions. Enabled policy removes oldest completed fixture first; active/recovery/unknown-file directories survive. If current footage exceeds budget, stop preserved protected content. Fixture pressure is simulated with byte counts; no multi-GB disk fill.
- Long loader regression: 18,001 frame-index rows, 20,001 clicks, 150,001 motion rows, 7-digit frame name; one repeated synthetic JPEG to avoid generating excessive test files.
- Compact JPEG: 55,102 bytes vs 151,693 bytes default JPEG on deterministic synthetic 640x360 sample; decodes to identical dimensions. Not a gameplay compression benchmark.
- Existing checkpoint, model fail-closed, stream progress, mutex checks passed.
- Signed release verified with prior ChannelTest and executable hash.
- Preview screenshots saved in qa/run-8d6c8c7da2cc413cb5fb1297daccda8e.
- Pending real match capture, performance, image quality and real model inference. Quota accounting is conservative and covers managed ordinary recording files; unknown/nested/reparse content is not removed. Settings are written to the application's dependencies folder. No system installs.
