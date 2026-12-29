# User guide

On first launch, **Getting started** lists the local model, language, recording shortcut and input. Only **Test microphone** requests a level test. **Try a sample** opens a practice note without accessing a microphone or replacing your latest note. Reopen setup from the toolbar menu. Existing installations keep their settings and skip this screen.

## Recording and language

Use **FA / EN** on the toolbar to switch dictation languages. Ctrl+Space toggles recording by default. Hold Alt+E for most of a recording to request English temporarily. Retry reuses the original recording and language even if the next recording's language selection changes. Auto insertion defaults on. Turn it off to collect text in Ava notes instead.

Use Settings → Recording → Microphone and test to choose an input and inspect its level. The microphone is active during recording, microphone testing, or an active Auto session. An error keeps the latest available recording for Retry. A segment lasts at most ten minutes, or seven minutes for Google inline audio. Settings → Speech checks for local files without loading a model. Recording shows the chosen input. Diagnostics counts inputs without opening them.

## Settings

Speech chooses provider, language and model. Ava remembers the local model and always starts offline. Recording controls Auto, hold-to-talk and the input device. Vocabulary includes a local sample field. Shortcuts includes Restore shortcut defaults. A conflict keeps the dialog open so you can select a different binding. Use Ctrl or Alt with a supported key, a function key, or a side mouse button. Notes controls insertion and recovery.

**Appearance** switches the interface between English and فارسی without changing the recorded language. Choose Light, Dark or Follow Windows. Windows high contrast takes priority. Reduce motion removes the meter animation. Enable compact mode here or from the toolbar menu. Right-click the circle or double-click the tray icon to restore the full toolbar. Each position is remembered separately.

**Diagnostics** checks local files, input count and active shortcut registration. The code identifies missing engine (101), model (102), optional worker (103), audio input (201) or shortcut registration (301). Export writes a plain text report containing only these checks and counts. A missing model requires restoring the matching files or selecting another installed model. Check local files again under Speech. Cloud transcription requires your own explicit choice.


## Preview and corrections

Select **Open note** or **Review note** on the floating bar. You can also open a note from the tray or mini menu. Short notes that fit can appear in a strip beside the bar. Select the text to edit the note or use its Copy button. The primary button shows the destination when direct insertion is available. If you have switched fields, check the text and select a destination again. Long notes, flagged words and Notes only mode open the full editor.

See [the floating bar and review controls](BLUE-RIBBON.md) for examples. F8 and Shift+F8 move between underlined occurrences. Enable **Review uncertain words before automatic insertion** under Notes to hold results with remaining confidence marks. Recognition services can omit marks. Review important text manually. **Export** or Ctrl+S writes the edited text as a UTF-8 file. This file is plain text.

Retry requests confirmation when it would replace edited text. A retry of an Auto recording stays in notes for review. If the last phrase originally failed, retry appends it to the earlier phrases. A repeated retry replaces just that last result. An Auto session that loses its destination keeps the remaining phrases in notes to preserve order.

The chevron opens an editable preview. Collapse or Escape keeps the text, selection, scroll and undo stack. Ctrl+Enter rechecks the destination before insertion. If you see **Choose a field**, focus the new field and press your insert shortcut, normally Alt+Insert. Copy lets you paste manually. The note menu opens with Alt+M and settings with Alt+S. Ava refuses detected password/read-only fields and does not bypass Windows elevation restrictions. Custom controls and focus changes can prevent insertion.

The **Compare original** button or Ctrl+Shift+O opens the read-only recognition alongside the edited text. **Use original** is undoable and refuses to replace text after you have edited it manually; you can still copy from the original panel. The original recognition stays in memory for the current session and is not restored with the saved note after restarting Ava.

Suggestion chips offer corrections for some Persian spelling/half-space issues and English medical terms. Applying one changes only the selected occurrence. Undo fix or Ctrl+Z reverses tracked corrections; manual edits end that correction sequence. Suggestions and recognition can be wrong. Review names, numbers, doses, units, and clinical text yourself.

Low-confidence recognition words may be underlined. Marks cover individual whole-word occurrences rather than fragments. Repeated confident occurrences remain unmarked; cleanup or edits suppress ambiguous matches. These are engine probability heuristics, not calibrated accuracy estimates. Cleanup and glossary replacements can remove a match.

Use **Find next** to cycle through glossary matches and **Add pair** to check the normalized spelling before saving. The note menu can start a pair from a selection. A custom glossary accepts one `source = replacement` pair per line, with up to 30 pairs, 60 characters per side and 4,000 characters in total. Invalid lines and duplicate normalized sources show a line number. Fix them before saving. Use Try locally to preview cleanup on example text. User replacements take priority over built-in text transformations and remain active when medical terms are disabled. Disabling Persian cleanup also disables built-in number and spoken-punctuation rewriting. Ambiguous standalone «یک» and «نه» stay words; numeric conversion handles recognized grammatical compounds conservatively. The separate vocabulary field supplies recognition hints. These hints may be sent with audio when a cloud provider is selected.

## Auto and hold-to-talk

Hold-to-talk records while the record shortcut is held. Auto mode instead uses speech detection and pauses to segment a session, then waits for more speech. The pause defaults to three seconds (range 1–8). Initial and follow-up listening default to ten seconds (range 5–60). An initial silence timeout ends Auto without submitting audio. The two modes are mutually exclusive. Background speech or music can trigger the speech detector, while very quiet speech may be missed.

The microphone remains open during an active Auto session. Press Stop to end it. During transcription, the record action cancels processing. If insertion cannot be completed, notes appear after the Auto session ends so the preview does not steal focus mid-session.

## Offline models and warming

Large Turbo is the default model; Small uses fewer resources and is labeled faster. Recognition quality varies by language, speaker, microphone, and background noise. The public-sample comparison in [the accuracy report](ACCURACY-UPGRADE.md) covers only two recordings. Use the [benchmark guide](ACCURACY-BENCHMARK.md) for a broader comparison on your speech.

Keep model warm is off by default. When enabled, it retains a local worker and model between requests for lower repeat latency. The worker listens on loopback, uses a randomized route, and unloads after approximately two idle minutes. Disabling the setting or exiting Ava releases it. This option is unavailable when Ava runs as administrator.

## Cloud settings

Choose OpenAI or Google Gemini and supply a key in the masked field to use cloud recognition. Each provider has its own in-memory draft. Cancel discards edits; keys are not written to saved preferences. Environment variables can provide keys locally. Provider availability, quota, billing, and response policies apply. Canceling locally does not prove that provider processing or billing stopped.

Live cloud calls were not part of the current verification. Request routing, authentication-header isolation, error handling, and cancellation were tested with simulated responses.

## Recovery and clipboard

Turn off **Recover the latest note after restarting Ava** in Notes to stop recovery writes. If a copy exists, Ava asks before deleting it. **Clear current note** in the toolbar menu confirms deletion of the current text, original, recording, and saved recovery copy. This does not clear exports, temporary files held by another process, the clipboard or its history. A corrupt settings file can fall back to the preceding valid copy.


The latest note is saved with a short delay and encrypted using Windows DPAPI for the current user. It is not a full history or backup; recent edits can be lost in a crash. Preferences, including the custom glossary, are ordinary JSON on the local computer. Audio stays in memory for Retry and is saved permanently only when you choose Save recording.

Copy and automatic insertion put the transcript on the Windows clipboard and replace its previous content. Windows clipboard history or sync, if enabled by you, is outside Ava's recovery storage. Temporary-file deletion and ordinary memory release are not secure erasure.

## نمایش متن اصلی و اصلاحات — فارسی

دکمهٔ **Original** متن اصلیِ تشخیص‌داده‌شده را کنار نسخهٔ ویرایش‌شده نشان می‌دهد. **Use original** قابل برگشت با **Undo fix** است؛ اگر متن را دستی ویرایش کرده باشید، آن را جایگزین نمی‌کند. می‌توانید متن را از کادر اصلی کپی کنید. این نسخه فقط در حافظهٔ همان نشست می‌ماند و پس از راه‌اندازی دوباره بازیابی نمی‌شود.

واژه‌نامهٔ شخصی با خاموش‌بودن حالت پزشکی هم کار می‌کند. خاموش‌کردن پاک‌سازی فارسی، بازنویسی عددها و نشانه‌گذاری گفتاری را هم متوقف می‌کند. خط زیر واژه‌ها فقط نشانهٔ اطمینان کمتر موتور است؛ فقط همان تکرارِ نامطمئن را علامت می‌زند و در صورت مبهم‌شدن محل واژه، علامت حذف می‌شود و تضمین درستی یا نادرستی نیست. محافظت از نفی و واژه‌های متضاد بر پایهٔ یک فهرست محدود است. نام‌ها، عددها، واحدها و متن پزشکی را بازبینی کنید.

English medical typo suggestions follow **Medical terms in English**. Persian spelling suggestions and your custom glossary remain available when it is off.

پیشنهاد املای پزشکی انگلیسی از گزینهٔ **Medical terms in English** پیروی می‌کند؛ با خاموش‌بودن آن، پیشنهاد فارسی و واژه‌نامهٔ شخصی باقی می‌مانند.

## Returning to the previous version

The local upgrade includes the preceding executable as Ava.Classic.exe. The toolbar menu checks its exact build before switching. Turn recovery on if you need to bring your latest text with you. Audio, comparison text, undo history and session keys do not transfer. Export anything else you want to keep. Quit the previous app and run Ava.exe to return. Editing preferences in the older version may reset newer appearance and placement options. Source builds without the matching previous executable omit this menu item.
