# Ava • Complete desktop redesign

[Open the interactive walkthrough](REDESIGN.html) in a browser to compare nine proposed screens in English and Persian.

## Recommendation

Keep the microphone close to the cursor’s destination. Use one compact toolbar for capture and one expandable editor for decisions. Show the destination, recording language and audio route before the first word. When Ava cannot verify a destination, keep the note open and explain how to choose a field.

The Windows app now implements this design. See the [usage guide](USER-GUIDE.md) and [verification record](RELEASE-CHECKS.md) for what shipped and which checks remain open. The original targets below remain the acceptance criteria. The interactive concept uses local example text and simulated controls. It never opens a microphone, transmits audio or writes to another app.

## Evidence and priorities

- The original toolbar fits 388 × 68 logical pixels. Its secondary label alternates between destination, time and shortcuts. Keep the target and microphone state in stable positions.
- The previous settings design was 916 pixels tall. The five-tab version was an intermediate step. The proposed version puts frequently changed recording choices first, and makes data handling visible on every provider choice.
- A single-line row could hide corrections. The current overflow menu prevents clipping. The new editor pairs each flagged occurrence with an inline review action and a keyboard path.
- In the two-clip benchmark, English had zero word edits on 22 reference words. The 15-word mixed clip had 10 word edits with Large Turbo and 14 with Small. The three selected Latin phrases were missed in both configurations. Prioritize a fast comparison and correction loop. Benchmark a wider speaker set before recommending a different model.

## 01 • Capture without stealing focus

**Toolbar.** Start at 360 × 64 logical pixels. Use a 44-pixel microphone button at the leading edge, two stable lines of text, an FA/EN switch, a preview chevron and a menu. The top line states the action or elapsed time. The second names the destination and route, for example “Word · Offline”. Never expose document titles or field contents. Offer the configured shortcut in a tooltip and accessible name. Allow dragging from the status area and clamp to the current monitor.

**States.** Ready → Listening → Transcribing → Inserted or Review. While listening, replace the microphone with a stop square and show measured audio level. Keep Stop at the same coordinate. During Auto waiting, display “Mic on · 8 s left” and an explicit End action. During processing, Cancel stays available. A late result cannot overwrite text after cancellation. Return to Ready after a short insertion confirmation. Missing input, missing model, registration conflicts and unavailable providers open a specific recovery action.

**Mini and tray.** Offer a 56-pixel compact circle with a visible microphone-on badge, a stop symbol and a recording timer on hover or focus. Right-click exposes preview, language, full toolbar, settings and exit. Double-clicking the tray icon restores the toolbar. Remember separate positions for mini and full views by monitor. Reset an off-screen position when a display disappears.

## 02 • Review and insert

**Editor.** Open a 460-pixel-wide panel below the toolbar, above it when necessary. Expand to 640 pixels for side-by-side comparison when space permits. On narrower displays, stack the original below the editable text. Keep the primary action visible while the note scrolls. A collapsed note retains text, selection, scroll position and undo history.

**Review.** State the count of flagged words. F8 and Shift+F8 cycle through occurrences, keeping the selected word in view. Show the original phrase, the proposed spelling, “Keep” and “Undo” by that occurrence. Use a dotted underline plus a text label. Avoid percentage confidence badges. Keep uncertain words, glossary substitutions and manual edits visually distinct. A glossary addition shows the normalized source, replacement and duplicate check before Save.

**Insertion.** Label the primary action “Insert into Word” when the saved field still matches. If focus moved, replace it with “Choose a field”, keep Copy available and give the configured insert shortcut. Never paste into a password box or send Enter. Keep review-before-insertion optional. Once any Auto segment misses its target, hold later segments together. Retry reuses the recorded language, labels the recording being retried and warns before replacing edits.

**Recovery and export.** Show whether the current note is recoverable on this PC. Ctrl+S exports UTF-8 text. Put audio export, Retry, original view and confirmed clearing in the note menu. Show a persistent recovery-write failure until it is resolved or the text is copied. Do not retain an additional history by default.

## 03 • First run and preferences

1. **First launch.** Detect local files and available inputs without opening the microphone. Offer the installed model, Persian or English and a recording shortcut. Start a level test only on request and stop it when the screen closes. Provide Skip and a sample note that needs no recording.
2. **Recording.** Show the input, noise suppression, toggle, hold or Auto as exclusive modes. Reveal pause and follow-up controls for Auto. Include compact view, theme and reduced motion.
3. **Language and vocabulary.** Choose the next recording language separately from interface language. Explain the temporary English override. Provide a searchable glossary with inline validation and a local cleanup sample. Keep the user’s mapping above automatic transformations.
4. **Speech engine.** Present installed model status and memory use, an explicit warm switch and a local check. Separate cloud providers and their masked session fields. Explain which provider receives audio and vocabulary. Never switch to a cloud provider after a local failure.
5. **Shortcuts.** Show actions and current bindings, a capture control, inline conflicts and Restore defaults. Do not overwrite a working binding until its replacement registers.
6. **Notes and privacy.** Group automatic insertion, review of uncertain words, local recovery, clipboard behavior and clearing. Display the exact scope of deletion before confirmation. Save and Cancel stay outside the scroll area.
7. **Diagnostics.** Report engine files, input presence and shortcut registration. A user-triggered diagnostic export must exclude transcripts, audio, keys, vocabulary, document titles and user paths. Include a way to copy a short error code.

## 04 • Visual system and bilingual behavior

- Keep Ava’s blue A and the existing brand guide. Use #2563EB for primary actions, #0F172A for light-theme text, #475569 for supporting text and #F8FAFC for the canvas. Dark mode uses #070A12, #0F172A, #1E293B and #F8FAFC. Use a stop icon and “Listening” alongside red recording cues.
- Use Segoe UI for controls and Tahoma or an installed Persian-capable fallback for Persian text. Start at 14 px for controls, 12 px for metadata and 17–18 px with generous line height for notes. Use 4, 8, 12, 16 and 24 px spacing. Use a 12 px panel radius, 8 px controls, 32 px minimum secondary buttons and a 44 px recording target.
- Keep interface direction independent of transcription language. Mirror navigation and field alignment for فارسی. Preserve left-to-right shortcut names, English terms, decimals, units and URLs with directional isolation at presentation time. Do not insert direction controls into copied text. Test mixed punctuation, ZWNJ, repeated words, selection, paste and Undo.
- Give each action a keyboard route, visible focus and a meaningful accessible name. Announce state changes without reading every timer tick. Target at least 4.5:1 normal-text contrast, 3:1 control contrast, Windows high contrast and 100–200% scaling. Respect reduced motion. Show a steady level indicator in that mode.
- Keep idle UI still. Update the audio meter only during capture. Bound transition durations to 120–180 ms, pause animations when hidden and avoid animated layouts that move Stop or Insert.

## 05 • Build order and exit criteria

**Phase A · Baseline and state model.** Extract capture, waiting, recognition, review and insertion transitions from FloatingForm into a testable coordinator. Keep Native, Recorder, Transcriber and LocalStore behind their existing boundaries. Add tests for cancellation races, Auto retry, lost focus, language, permissions and recovery. Exit when all existing suites pass without changing defaults.

**Phase B · Shared controls and capture.** Add shared layout metrics, theme resources, localized strings, accessible buttons and a monitor-aware placement helper. Build the toolbar, mini view and tray first. Exit when recording remains non-activating, shortcuts work with either view and the recording state is legible without color.

**Phase C · Note editor.** Introduce a single draft model for original text, reviewed text, revision, spans and undo history. Connect review, comparison, selection, export and safe insertion. Exit when a repeated word can be corrected and undone without changing another occurrence, even across collapse, line endings and RTL paragraphs.

**Phase D · Setup and preferences.** Build onboarding, microphone checks, glossary editor, local diagnostics, privacy and shortcut conflict handling. Migrate settings with a versioned reader, preserve old values and retain a readable backup. Exit when Cancel produces no preference writes, offline startup makes no cloud call and a missing engine offers a direct remedy.

**Phase E · Release and rollback.** Keep the new shell opt-in during comparison. Run keyboard-only, Persian-first, screen-reader, multi-monitor and scale checks. Exercise Word, a browser field, a read-only control and a password field. Compare latency and idle CPU on the same hardware with the same samples. Keep the current shell available until the new one passes. Roll back by switching the shell and retaining the user’s latest draft and compatible preferences.

## 06 • How to judge the result

- Run five tasks with Persian-first and English-first users. Start dictation, switch language, correct a repeated word, recover after a target change and turn off recovery. Target at least 90% unaided completion across tasks. Record counts and failures, not dictated text.
- Require zero wrong-field pastes, unexpected sends, unintended cloud requests or lost manual edits in the scripted matrix. Verify Ctrl+Space, Alt+Insert and any user overrides.
- Measure time to visible recording feedback, stop-to-review latency, correction time and idle repaint count. Target under 100 ms for visual acknowledgment and no more than 10% regression in median stop-to-review time on matched hardware. Report cold and warm runs separately.
- Validate at 100%, 125%, 150% and 200% scaling on light, dark and Windows high contrast. Include a 1366 × 768 screen and a second monitor with a different scale. No clipped primary action or off-screen editor is acceptable.
- Treat recognition accuracy as a separate experiment. Compare the same consented samples across models and report mixed-script phrase retention, numeric fidelity and word errors by language. The redesign alone carries no accuracy claim.
