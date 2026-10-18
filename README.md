<p align="center">
  <img src="assets/app-icon-128.png" width="96" alt="Ava icon">
</p>

<h1 align="center">Ava · آوا</h1>

<p align="center">Persian and English voice dictation for Windows.</p>
<p align="center"><a href="README.fa.md">فارسی</a> · <a href="docs/SETUP.md">Offline setup</a> · <a href="docs/REVIEW.md">Verification report</a></p>

Ava is a small floating dictation app. Record your voice, review the transcript, and insert it into a Windows text field without sending the message or pressing Enter. It supports Persian, English, and mixed sentences, with local speech recognition through whisper.cpp.

![Ava transcript preview](docs/images/preview.png)

## Features

- Offline transcription with Whisper Large v3 Turbo or Small.
- Persian and English language selection; Retry keeps the recording's original language.
- Editable transcript preview, Copy, Retry, and insertion into the selected field.
- Persian spelling and half-space suggestions, English medical terms, and a custom glossary.
- Global shortcuts, hold-to-talk, a compact microphone view, and optional Auto mode.
- Optional model warming for repeated dictation and optional OpenAI/Gemini providers.
- Local recovery of the latest note, encrypted using Windows DPAPI.

## Requirements

Windows 10/11 x64, .NET Framework 4.x, and a microphone. The offline configuration verified here uses an NVIDIA RTX 2060 with the CUDA 11.8 whisper.cpp runtime. Other GPUs and CPU-only configurations have not been verified.

This repository contains the source and artwork. The speech runtime, model files, compiled app, and audio fixtures are excluded from Git. Follow [offline setup](docs/SETUP.md) before using local recognition. Python, Node.js, and a global CUDA toolkit are not required for this build.

## Build

From the repository root in PowerShell:

```powershell
.\build.cmd
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
.\Ava.exe
```

The build uses the Windows .NET Framework C# compiler, targets x64, and treats warnings as errors. It does not download dependencies.

## Use

1. Start `Ava.exe` and select a language from the **…** menu or Settings.
2. Click the destination text field, then press **Ctrl+Space** to start recording.
3. Press **Ctrl+Space** again to stop and transcribe.
4. Review the result. If the target field is still valid, Ava inserts it automatically. Otherwise, the text remains in Ava's preview.

**Alt+Insert** inserts the current transcript into the focused field. Hold **Alt+E** while recording to request English temporarily. Shortcuts are configurable in Settings. Copy and automatic insertion replace the Windows clipboard contents with the transcript.

Optional Auto mode segments speech after a pause and keeps listening briefly for another segment. Exit through Ava's menu or tray icon to release the microphone and shortcuts. See [the detailed user guide](docs/USER-GUIDE.md) for behavior and limitations.

## Privacy

Offline mode uses the local engine and does not fall back to a cloud provider. Standard offline recognition creates temporary audio, prompt, and transcript files and deletes them after completion or cancellation; deletion is not secure erasure. Warm mode sends audio to a worker on this computer over loopback.

Settings and the latest encrypted note live in `%LOCALAPPDATA%\AvaDictation`. API keys and provider/model selections are held in memory for the session. Keys may also be read from `OPENAI_API_KEY`, `GEMINI_API_KEY`, or `GOOGLE_API_KEY` in your local environment. Keep those values out of source files and Git. Cloud mode sends audio and recognition hints to the selected provider; its usage charges and data policies apply.

## Verification

```powershell
.\tests\run.ps1
.\tests\run.ps1 -Performance
.\tests\run.ps1 -Offline -SamplesDirectory 'C:\path\to\public-fixtures'
.\tests\run.ps1 -Warm -SamplesDirectory 'C:\path\to\public-fixtures'
```

Run desktop tests in an unlocked interactive Windows session with Ava closed. Offline/Warm tests require the runtime, models, and public fixtures described in [setup](docs/SETUP.md). They manipulate isolated test windows and the clipboard. The warm suite takes several minutes.

The included GitHub Actions workflow checks compilation of the application and every test entry point. Desktop interaction and GPU recognition require local verification; CI does not claim to exercise them. Fresh local results and remaining limitations are in [the review](docs/REVIEW.md).

## Project layout

```text
src/                  Windows Forms application and speech adapters
tests/                Native regression, performance, and offline suites
assets/               Icons and brand artwork
docs/                 Setup, user guide, review, and publishing instructions
build.cmd             Windows x64 build
```

## Contributing and licensing

See [CONTRIBUTING.md](CONTRIBUTING.md) for checks and safe bug reports. Runtime and model licenses are documented in [THIRD-PARTY.md](THIRD-PARTY.md).

An application source license has not been selected. This preparation does not grant an open-source license or change the ownership of the app or artwork. Choose a license before describing a public release as open source.
