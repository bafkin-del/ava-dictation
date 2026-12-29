# Ava • Windows dictation improvement plan

The first measure of success is whether a speaker can safely keep, revise and insert the right text. This release keeps the existing Windows Forms architecture, offline-first startup, local models, keyboard defaults and Persian/English processing. It adds no telemetry, new services or downloads.

## 1. Keep recordings and notes intact · P0

1. Bind each Auto recording to its own result index. Retry after a failed second segment must append. Retrying a successful segment must replace only that segment.
2. Keep edited text across collapse and reopen. Ask before Retry replaces edits, and protect them from Use original across reopen.
3. Reject late completions after cancellation, including providers that ignore cancellation. Never paste from a cancelled request.
4. Detect a disconnected microphone during ordinary recording, retain earlier text, and release capture.
5. Keep Auto destination and language tied to the recording. Once a segment misses its target, collect the rest in notes to preserve order.

## 2. Safer insertion and shortcuts · P0

6. Recheck field identity, editability and passwords. Refuse ambiguous changes in accessibility identity.
7. Prevent concurrent insertions, skip held modifiers, and abandon a paste if another app changes the clipboard.
8. Offer review before inserting uncertain results. Make this opt-in and explain that some engines return no confidence data.
9. Reject unmodified typing keys and duplicate shortcut assignments, show actual bindings, report registration conflicts and release mouse hooks at exit.

## 3. Local data and recovery · P0

10. Recover readable settings from the previous copy after corruption. Preserve a healthy backup on the next save.
11. Provide a persistent recovery opt-out. Make deletion of an existing saved note explicit and prevent accidental re-saving while disabled.
12. Add a confirmed clear action for the transcript, raw recognition, confidence, audio and retry state. Avoid touching exports and the system clipboard.
13. Persist the selected local model while keeping credentials and cloud provider selection session-only.

## 4. Recording controls · P1

14. Provide configurable Auto pause and follow-up windows with existing 3 s and 10 s defaults, bounded values and matching countdowns.
15. End an initial silent Auto recording without sending empty audio to recognition.
16. Bound recording time by provider capacity and use monotonic elapsed time for capture.
17. Add offline file readiness and microphone availability checks without starting capture or a network request.

## 5. Settings and vocabulary · P1

18. Replace the tall scrolling form with a compact, keyboard-accessible settings layout and persistent Save and Cancel actions.
19. Show dictionary and glossary usage, validate line numbers, duplicate normalized keys and limits before saving. Keep the existing first-match behavior when reading old preferences.
20. Provide a local preview of cleanup rules on sample text without recording or sending anything.
21. Keep key masking, separate drafts, mutually exclusive recording modes and cancel semantics.

## 6. Transcript review · P1

22. Make every suggestion reachable when one row overflows. Keep occurrence-specific edits, undo and stale-result checks.
23. Count words and characters, navigate uncertain occurrences with the keyboard, and handle Windows newline offsets.
24. Support explicit UTF-8 text export and an accessible path to preview from mini and tray modes.
25. Avoid repeated whole-note scans for each confidence mark and repeated compilation of identical glossary rules.

## 7. Runtime reliability · P1

26. Bound offline processing time, honor cancellation before starting work, and check the warm worker executable when requested.
27. Handle malformed cloud responses and missing text with actionable errors that omit response content. Keep offline requests local.
28. Protect against a hung recording or worker leaving the app stuck in a busy state.

## 8. Verification and delivery · P0

29. Add executable regressions covering the above behaviors, with isolated storage, mock providers and simulated audio.
30. Build with warnings as errors, exercise UI and performance checks, run available real local speech fixtures, and add automated non-interactive checks to the Windows workflow.
31. Update English and Persian instructions. Verify that only intended files changed against a snapshot of the existing working tree and retain the prior executable for rollback.

### Release boundaries

Keep the existing recognition models and prompt defaults until a representative, consented bilingual benchmark can support any accuracy claim. Do not collect private recordings, send a live cloud request, or publish a release as part of these checks. Record actual verification and any gaps in the release notes.
