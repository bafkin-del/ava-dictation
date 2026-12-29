# Ava per-user installer

From a Windows PowerShell prompt in the repository root, build Ava and its standalone x64 installer.

```powershell
.\build.cmd
if ($LASTEXITCODE) { throw 'Ava build failed' }
.\installer\build.ps1 -OutputDirectory .\installer\bin
```

The build uses the Windows .NET Framework compiler. The executable contains Ava, its icon and license notices. The setup program downloads only the CPU archive and selected model files listed in [Payload.cs](Payload.cs). Pinned sizes and SHA-256 digests are checked before installation. Setup uses the [Microsoft Visual C++ x64 runtime](https://aka.ms/vc14/vc_redist.x64.exe) already installed on the PC. If required DLLs are absent, it offers the official download link.

## Installation and maintenance

Run `AvaSetup.exe` as your normal user. Choose Large Turbo, Small or both. Givia Persian is optional. For an offline install, use a folder containing `whisper-bin-x64.zip` and the selected files named `ggml-large-v3-turbo-q5_0.bin`, `ggml-small-q5_1.bin` or `ggml-persian-v3-turbo.bin`.

```powershell
.\installer\bin\AvaSetup.exe --cache C:\AvaCache
```

Quit Ava before running setup again. Repair keeps models already installed and verifies their hashes. A full replacement copy is staged next to the installation, so leave enough disk space for both copies. Setup refuses to replace folders with unrelated files or links. Move optional extensions aside before an update and restore them afterward.

To uninstall, quit Ava, remove the `Ava Dictation` shortcuts from Start and the desktop if present, then delete the installation folder `%LOCALAPPDATA%\Programs\Ava Dictation` after checking for any personal additions. This leaves your app preferences, recovery data and offline cache in place.

## Headless checks

The test executable uses the same installer and embedded files, directing the install and shortcuts into a fresh, isolated folder. It never opens Ava. Tests leave the QA copy under the printed path for inspection. Use a disposable output directory. The offline checks include cancellation and repair. Online mode exercises real downloads and defaults to Small.

```powershell
.\installer\test.ps1 -CacheDirectory C:\AvaCache -OutputDirectory .\installer\bin\qa -AllModels
.\installer\test.ps1 -Online -OutputDirectory .\installer\bin\qa
```
