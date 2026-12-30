# Windows beta checks · آزمون‌های نسخهٔ بتا

For **0.9.0-beta.3**, see [the verification report](BETA-3-VERIFICATION.md). The [first public beta](BETA-VERIFICATION.md) has a separate report. This page explains how to repeat the checks. Testers using the installer can start with the [five-minute hardware test](beta/TESTING.md).

## Build and core behavior

Use PowerShell at the repository root on x64 Windows with .NET Framework 4.8. Stop on any nonzero exit code. Keep logs outside the source tree. Record the commit, OS build, CPU, memory, model, input type, test mode and any skipped steps.

```powershell
.\build.cmd
.\tests\run.ps1 -Core
.\tests\benchmark.ps1 -SelfTest
.\installer\build.ps1
```

Check the [Windows workflow](../.github/workflows/build.yml) for its exact coverage. A successful build alone leaves microphone input, focus, display scaling and model execution untested.

## Installer

Prepare a [local cache](SETUP.md#install-from-a-local-cache) with the CPU archive and all three models. The following example uses a folder named `AvaCache` under Downloads. Adjust the path to your copy.

```powershell
$cache = Join-Path $HOME 'Downloads\AvaCache'
.\installer\test.ps1 -CacheDirectory $cache -AllModels
```

The harness uses a fresh test directory. It checks hashes, installation, repair, cancellation, shortcut handling and preservation of unexpected files. Omit `-AllModels` for a Small-only run. The separate `.\installer\test.ps1 -Online` path downloads the CPU engine and Small to test upstream access. Record which path you used. These tests leave a QA copy with model files under the output directory.

On a clean Windows profile, also exercise the release executable itself.

- Launch Setup without elevation. Check the default Large Turbo choice, Small-only installation, optional Givia, shortcut destinations and first launch. Verify every selected model loads with the network disconnected.
- Close Ava from the tray, rerun Setup, add a model and confirm previous models and preferences remain. Check that the installer can stop cleanly when the required files are unavailable.
- Use the [removal instructions](SETUP.md#repair-update-or-remove) on the test profile and verify application files and user data remain separately manageable.

## Desktop, audio and worker checks

Close all copies of Ava. Use an unlocked Windows desktop. Do not type or switch focus while tests run. Run each suite separately. For the last three commands, first provision the [manual development copy](SETUP.md#build-from-source) with the CPU runtime, Large Turbo, Small and the following two fixtures in one external folder.

- `jfk.wav` from [whisper.cpp samples](https://github.com/ggml-org/whisper.cpp/tree/b5454/samples).
- `persian-english.mp3` from the [Perle dataset](https://huggingface.co/datasets/Perle-ai/ASR_Code_Switch), train row 400 at the [documented revision](../THIRD-PARTY.md).

```powershell
.\tests\run.ps1
.\tests\run.ps1 -Performance
$samples = Join-Path $HOME 'Downloads\AvaSamples'
.\tests\run.ps1 -Offline -Isolated -SamplesDirectory $samples
.\tests\run.ps1 -Warm -Beta -Isolated -SamplesDirectory $samples
.\tests\run.ps1 -Interaction -SamplesDirectory $samples
```

The isolated Offline and Warm suites use their own test fields. Run desktop suites one at a time because they use global hotkeys. The Offline suite checks actual Windows foreground changes. Warm with -Isolated uses a private, non-input Windows desktop on a dedicated thread. Only this test build uses the thread’s active window in place of the system foreground window. It cannot change the user’s desktop. To prevent accidental typing in slow CPU tests, their dedicated input ignores interactive keystrokes, clipboard commands and IME input. The isolated paste transport writes the selected text directly to the test control after validating the destination. Tests still verify the destination identity, editability and exact final text. Omitting `-Isolated` exercises desktop paste and replaces the clipboard. The Warm suite includes a real idle timeout. Use the -Beta switch for the CPU package with Large Turbo and Small. Omit -Beta to also exercise the Bilingual and Conversation research weights in a development copy. Interaction measures the capture response, time to review and editing with recorded samples. A physical microphone and real provider requests need separate checks. The `-Speech` and `-Wording` development suites depend on additional components outside Setup.

Reproduce any failure with the same settings. Keep the first failure and rerun result together, including focus changes or timeouts. For recognition changes, retain the exact dataset, reference count, model, prompt, cleanup and edit totals. Review [the earlier benchmarks](beta/BENCHMARKS.md) and [accuracy test protocol](ACCURACY-BENCHMARK.md) before comparing scores.

## راهنمای آزمون

برای آزمون برنامهٔ نصب‌شده، [راهنمای پنج‌دقیقه‌ای](beta/TESTING.md) را بخوانید. [گزارش نسخهٔ بتا](BETA-VERIFICATION.md) نشان می‌دهد کدام آزمون‌ها انجام شده‌اند. دستورهای این صفحه برای تکرار آزمون‌ها در محیط توسعه‌اند.

آزمون‌های رابط کاربری را در ویندوز باز و بدون تغییر پنجرهٔ فعال اجرا کنید. در آزمون‌های Offline و Warm با حذف گزینهٔ `-Isolated` محتوای کلیپ‌بورد ویندوز تغییر می‌کند. آزمون با فایل صوتی جای بررسی میکروفون واقعی را نمی‌گیرد. خطای اولیه و نتیجهٔ تکرار آزمون را با مشخصات دستگاه، مدل و تنظیمات گزارش کنید.
