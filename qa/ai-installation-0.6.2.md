# SenseIQ 0.6.2 test QA

- Windows x64 compilation: exit 0 (existing unused-field warnings only).
- Standalone console regression suite: exit 0, including uninstall fixture and locked-file retry.
- Local AI page preview: verified minimum window with selectable path, new button and status visible. No model downloads were started.
- Explorer launches only on explicit button click and existing folder; the missing-folder message is based on Directory.Exists. Not tested on a physical downloaded local model.
- Executable: 123392 bytes; SHA-256 `cc579ef91bbf6bf2671e88f4e7e97c9b654d05f3f3e812e1783b5931fb663d37`.
- Manual test only; original signed updater untouched.
