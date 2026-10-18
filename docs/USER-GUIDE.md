# User guide

## Recording and language

Select Persian or English from the language menu or Settings. Ctrl+Space toggles recording by default; Alt+E temporarily requests English while held. Retry reuses the original recording and language even if the next recording's language selection changes. Auto insertion defaults on. Turn it off to collect text in Ava notes instead.

Use Settings → Microphone and test to choose an input and inspect its level. The microphone is active during recording, microphone testing, or an active Auto session. An error keeps the latest available recording for Retry. Recording is capped at ten minutes per segment.

## Preview and corrections

The chevron opens an editable preview. Collapse or Escape keeps the text. Insert checks the original destination again; Copy lets you paste manually. Ava refuses detected password/read-only fields and does not bypass Windows elevation restrictions. Custom controls and focus changes can prevent insertion.

Suggestion chips offer corrections for some Persian spelling/half-space issues and English medical terms. Applying one changes only the selected occurrence. Undo fix or Ctrl+Z reverses tracked corrections; manual edits end that correction sequence. Suggestions and recognition can be wrong. Review names, numbers, doses, units, and clinical text yourself.

A custom glossary accepts one `source = replacement` pair per line, with up to 30 pairs. User replacements take priority over built-in text transformations. The separate vocabulary field supplies recognition hints. These hints may be sent with audio when a cloud provider is selected.

## Auto and hold-to-talk

Hold-to-talk records while the record shortcut is held. Auto mode instead uses speech detection and pauses to segment a session, then waits up to ten seconds after a result for more speech. The two modes are mutually exclusive. Background speech or music can trigger the speech detector, while very quiet speech may be missed.

The microphone remains open during an active Auto session. Press Stop to end it. During transcription, the record action cancels processing. If insertion cannot be completed, notes appear after the Auto session ends so the preview does not steal focus mid-session.

## Offline models and warming

Large Turbo is the default model; Small uses fewer resources and is labeled faster. Recognition quality varies by language, speaker, microphone, and background noise. The local sample checks are not an accuracy benchmark.

Keep model warm is off by default. When enabled, it retains a local worker and model between requests for lower repeat latency. The worker listens on loopback, uses a randomized route, and unloads after approximately two idle minutes. Disabling the setting or exiting Ava releases it. This option is unavailable when Ava runs as administrator.

## Cloud settings

Choose OpenAI or Google Gemini and supply a key in the masked field to use cloud recognition. Each provider has its own in-memory draft. Cancel discards edits; keys are not written to saved preferences. Environment variables can provide keys locally. Provider availability, quota, billing, and response policies apply. Canceling locally does not prove that provider processing or billing stopped.

Live cloud calls were not part of the current verification. Request routing, authentication-header isolation, error handling, and cancellation were tested with simulated responses.

## Recovery and clipboard

The latest note is saved with a short delay and encrypted using Windows DPAPI for the current user. It is not a full history or backup; recent edits can be lost in a crash. Preferences, including the custom glossary, are ordinary JSON on the local computer. Audio stays in memory for Retry and is saved permanently only when you choose Save recording.

Copy and automatic insertion put the transcript on the Windows clipboard and replace its previous content. Windows clipboard history or sync, if enabled by you, is outside Ava's recovery storage. Temporary-file deletion and ordinary memory release are not secure erasure.
