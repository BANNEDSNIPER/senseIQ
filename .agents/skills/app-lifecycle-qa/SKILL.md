---
name: app-lifecycle-qa
description: Audit applications for real-world interruptions, lifecycle bugs, and state loss. Use for backgrounding, process death, lock and resume, failed saves, connectivity changes, audio interruptions, draft recovery, updates, and deep-link QA.
---

# App lifecycle QA

SenseIQ scope: read context/context.md and context/agents.md first. Only run authorized, non-destructive tests; keep footage, credentials and model downloads private. Apply native Windows equivalents.

1. Identify the target app, platform, and code revision. Map lifecycle hooks, state persistence and rehydration, background jobs, and audio, video, and camera ownership. Identify which state only exists in memory.
2. Run or trace each applicable scenario below. Translate platform-specific events to meaningful equivalents, such as suspend and resume, Windows session lock, or browser tab eviction. Mark unsupported features not applicable with a reason. Use test data and sandbox services for destructive cases or payments.
3. For each case, record status (PASS, FAIL, NEEDS DEVICE TEST, BLOCKED, or NOT APPLICABLE), severity, user impact, evidence with file and line references, the proposed fix, and exact reproduction steps. Distinguish code analysis from observed runtime behavior. Require runtime evidence for device-dependent behavior and mark blocked cases honestly.
4. Rank up to five fixes, prioritizing lost work, duplicate transactions, and sensitive data exposure. Provide implementation-ready changes where the evidence supports them. Give a 15-minute smoke test with the scenarios that fit and a follow-up list for hardware, long-idle, and upgrade tests. Review and propose fixes before changing code unless the user has authorized implementation.

## Core interruption tests

1. **Call during checkout.** Interrupt before and after payment submission. Reconcile the result with the server or transaction listener and check for duplicate charges or unfinished transactions after relaunch.
2. **Power loss during save.** Terminate around the write. Check atomicity, draft recovery, and retrying pending changes without duplication.
3. **App switch during upload.** Check background continuation or resumption, accurate progress, and duplicate-safe retry.
4. **Leave to copy a verification code.** Preserve the challenge and verify autofill and pasting a full code, including into split fields.
5. **Lock during playback or recording.** Verify playback policy, recovery after unlock, and preservation of captured media.
6. **Biometric failure.** Test failure, lockout, cancellation, disabled permissions, and fallback sign-in.
7. **Low-power mode.** Check foreground catch-up and review persistent background timers, polling, animation, and location use.
8. **Alarm or call during recording.** Preserve captured media, show the interrupted state, and recover or resume explicitly.
9. **Transient system overlay.** Open system controls or notifications mid-task. Check inactive versus background transitions and recovery of camera, timers, and drafts.
10. **Banner over an action.** Check safe areas and whether native banners or app toasts obstruct actions across window or screen sizes.
11. **Headphone or audio-route change.** Disconnect wired or Bluetooth output mid-playback. Check intentional pause or routing without unexpected speaker audio.
12. **OS terminates a background process.** Simulate system eviction using platform-appropriate tooling. Relaunch and check restored navigation, drafts, and pending work.
13. **Return after extended idle.** Simulate stale data, tokens, and links. Check refresh, expired-session recovery, and retention of unsent work.

## Additional scenarios

14. **Network handoff.** Switch networks mid-request and try a captive portal. Verify timeouts, feedback, and idempotent retry.
15. **Storage exhaustion.** Trigger write failure for save, capture, or download. Verify error feedback and recovery of existing data.
16. **Silent mode.** Check how intentional playback and incidental UI audio behave under system sound settings.
17. **Dismiss an unfinished form.** Test back, swipe-to-dismiss, and close. Verify a draft or a discard confirmation.
18. **Notification or deep link during editing.** Verify interrupted work can be recovered when navigation changes.
19. **Task-switcher preview.** Check whether app previews expose private screens and whether sensitive views are covered when appropriate.
20. **Background countdown.** Check elapsed time after resume and relaunch against persisted timestamps.
21. **Picture in Picture.** Verify entering and exiting PiP restores the correct media and playback position where supported.
22. **Update with existing data.** Upgrade from a supported older build with settings and saved records. Verify migrations and recovery.
23. **Resize or split-screen mid-task.** Check layout, focus, and preservation of typed input and operation state.
24. **Screenshot or screen recording.** Verify that exposure of sensitive content matches the app's policy and platform capabilities.
25. **Launch from a widget, shortcut, or system search.** Test signed-in and signed-out routing, fresh data, and account isolation.

## Real-world data and account cases

1. **Double-tapped Pay.** Submit twice rapidly and confirm one charge and one order. Prevent duplicate client submissions and enforce idempotency at the server or payment provider. [Stripe idempotency reference](https://docs.stripe.com/api/idempotent_requests)
2. **Email with capitals.** Verify signup, sign-in, and recovery with case variations under the product’s documented identity rules.
3. **Apostrophe in a name.** Check input, storage, search, display, and export with names such as O’Connor.
4. **iPhone photo upload.** Exercise actual device formats, orientation, large files, and a clear recovery path when a format is unsupported.
5. **Password reset email.** Verify delivery, expired links, resends, and recovery without disclosing whether an account exists.
6. **Another time zone.** Verify display, schedules, daylight-saving changes, and which time zone applies to a deadline.
7. **Lost signal after paying.** Reconnect and reconcile the original payment’s status before offering another charge. Show a recoverable pending state while status is unknown. [Stripe payment status reference](https://docs.stripe.com/payments/payment-intents/verifying-status)
8. **No delete button.** Where removal is supported, verify that users can find it, understand its scope, and recover when possible.
9. **Hide My Email.** Verify that supported relay aliases can register and receive verification and recovery messages end to end.
10. **10,000 at once.** Define whether the scenario is concurrent users, simultaneous requests, or a bulk operation. Test the relevant load in an authorized environment and verify limits, visible errors, and data integrity.

Source: [Interruption and lifecycle test prompt](https://docs.google.com/document/d/1OFRmnm-KDSYazS6yATEX3GMYI36AMAUF6T98K5j7hrE/edit).
