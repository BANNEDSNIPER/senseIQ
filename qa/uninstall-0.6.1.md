# Portable uninstall test — v0.6.1

- PASS: native build. 121856 byte test executable, SHA-256 8f1b988f9c7ee651e558393f66e7873012458bc4931cae23da9bbac940ec1b83.
- PASS: compiled console QA harness (same app classes) exit 0: controlled sensitivity/parser checks, local endpoint restriction, isolated uninstall fixture removes executable, portable runtime, model store, settings and dedicated app data; opt-out old recordings preserved; unrelated neighboring and model-store files preserved; locked model file preserves the executable, retry ownership marker and completes once unlocked.
- PASS: rendered default/min App updates layout. Confirm dialog code explicitly lists deletion scope, default Cancel, selectable old recordings.
- CODE TRACE: parent and helper verification, wait for process exit/mutex, in-scope paths, reparse-point guards and nonrecursive exact helper cleanup.
- NEEDS DEVICE TEST: WinForms executable launch and actual self-removal helper chain on installed PC; GUI process launch from development shell stalled, while same-source console QA and rendering passed. Real link/junction creation unavailable in the default fixture. No actual user data, app install or model touched.
- Release stays manual test; signed main update manifest and verification key unchanged.
