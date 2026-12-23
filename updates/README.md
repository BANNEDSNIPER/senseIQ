# Signed update channel

SenseIQ reads manifest.txt and downloads the versioned executable listed in that file. It validates the pinned RSA signature, SHA-256 hash, byte count and assembly version before replacing the existing installation. Keep old release payloads available so a client with a previous verified manifest can finish downloading.

Every new release updates source, manifest and payload in one GitHub commit. The private signing key never belongs in this repository. Do not manually edit a signed manifest or replace a published payload using the same version. A fresh installation may download the latest versioned executable; existing installations should use their Updates page instead.
