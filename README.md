<p align="center"><img src="assets/app-icon-128.png" width="72" alt=""></p>
<h1 align="center">Ava · آوا</h1>
<p align="center"><strong>Offline Persian and English dictation for Windows</strong><br>
Windows 10 and 11 · x64 · 0.9.0-beta.1</p>
<p align="center"><a href="README.fa.md" lang="fa">راهنمای فارسی</a> · <a href="docs/SETUP.md">Installation</a> · <a href="docs/beta/TESTING.md">Test your PC</a> · <a href="docs/BETA-VERIFICATION.md">Beta checks</a></p>

Press **Ctrl+Space**, speak, then press it again. Ava can type into the field where you started or keep the text in a note for review. Choose **FA** or **EN** on the floating toolbar. You can switch the interface language separately.

<p align="center">
  <img src="docs/images/review-v2.png" width="640" alt="Ava’s Persian review window with a bilingual meeting note, the original transcript and edits side by side">
  <br><em>Review a mixed-language note alongside the original before inserting it.</em>
</p>

## Get the Windows beta

[**AvaSetup.exe**](https://github.com/bafkin-del/ava-dictation/releases/download/v0.9.0-beta.1/AvaSetup.exe) · [Watch the demo (MP4)](https://github.com/bafkin-del/ava-dictation/releases/download/v0.9.0-beta.1/Ava-demo.mp4) · [Check SHA-256](https://github.com/bafkin-del/ava-dictation/releases/download/v0.9.0-beta.1/SHA256SUMS.txt)

These files become available when the [prerelease](https://github.com/bafkin-del/ava-dictation/releases/tag/v0.9.0-beta.1) is published. Until then, [build from source](docs/SETUP.md#build-from-source).

1. Verify the installer using the [setup guide](docs/SETUP.md). The beta is unsigned. Run it from your usual Windows account.
2. Keep **Large Turbo** selected for Persian and English. Choose **Small** for a lighter download or add **Givia** for Persian. Setup downloads the CPU engine and selected models once. A [local cache](docs/SETUP.md#install-from-a-local-cache) also works.
3. Launch **Ava Dictation**. Select **Try a sample** to edit without a microphone, or **Test microphone** to check your input.
4. Open a blank Notepad document for your first recording. **Automatic insertion is on by default.** To review first, press **Alt+S**, open **Notes** and clear **Automatically insert into the original text field**.

Offline dictation works without a GPU, account or API key. The installer uses [whisper.cpp](https://github.com/ggml-org/whisper.cpp) on the CPU. CUDA, FFmpeg and the optional TinyASR speech packs are outside this release.

## Review a note

| Action | Default shortcut |
|---|---|
| Start or stop recording | **Ctrl+Space** |
| Compare the original with your edits | **Ctrl+Shift+O** |
| Move between marked words | **F8** / **Shift+F8** |
| Insert the current note into a focused field | **Alt+Insert** |
| Export the note as UTF-8 text | **Ctrl+S** |

For recurring terms like **GitHub** and **Docker**, open **Alt+M → Speech tools → Suggested spellings**. Save a spelling once and approve each occurrence. Entries in the separate glossary apply automatically.

<details>
<summary>See the spelling editor</summary>

![The Software category with GitHub, Docker and Python spellings](docs/beta/spellings-en.png)

</details>

## Recognition on public samples

These are earlier automatic recognition tests with models available in Setup. The [beta verification report](docs/BETA-VERIFICATION.md) covers the current installer and hardware checks separately.

| Speech sample | Model | Clips | Word accuracy |
|---|---|---:|---:|
| English · LibriSpeech test-clean | Large Turbo | 100 | 98.13% |
| English · LibriSpeech test-other | Large Turbo | 100 | 96.16% |
| Persian · Neyshekar | Givia | 150 | 93.79% |
| Persian and English · Perle | Givia with a bilingual example | 248 | 72.78% |

Scores count edits against normalized reference words before manual corrections. English words written in Persian script count as errors when the reference uses Latin letters. Check names, numbers, units and negations yourself. Mixed speech is especially prone to substitutions.

[Benchmarks, limitations and separate research models](docs/beta/BENCHMARKS.md) · [Per-clip counts](docs/beta/benchmark-counts.csv)

## Privacy and known issues

- Ava starts offline. Selecting OpenAI or Google Gemini sends recordings and any vocabulary hints to that provider. Providers may charge for use.
- Copy and insertion replace the Windows clipboard. Clipboard history and sync may retain text. Optional latest-note recovery uses your Windows account’s encryption. Preferences and the automatic glossary are plain JSON.
- Keep the destination focused. Some custom controls block insertion. Ava refuses detected password and read-only fields. If the destination changes, review the note before copying it manually.
- WAV and M4A import requires the [optional audio decoder](docs/SETUP.md#optional-audio-import). Live drafts and some review modes require [additional models](docs/SETUP.md#optional-components-for-a-manual-copy).

[User guide](docs/USER-GUIDE.md) · [Hardware test and issue report](docs/beta/TESTING.md) · [Contributing](CONTRIBUTING.md)

Ava’s original code and documentation use the [MIT license](LICENSE). See [third-party notices and artwork terms](THIRD-PARTY.md) for the name, icons, models and other components.
