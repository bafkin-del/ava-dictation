# Windows setup · راه‌اندازی ویندوز

[Overview](../README.md) · [فارسی](../README.fa.md) · [Try your hardware](beta/TESTING.md) · [Beta checks](BETA-3-VERIFICATION.md)

## Install Ava

Use **64-bit Windows 10 or 11**, .NET Framework 4.8 and the [Microsoft Visual C++ x64 runtime](https://aka.ms/vc14/vc_redist.x64.exe). Setup installs Ava for your Windows account. Installing a missing system prerequisite may require an administrator. A dedicated GPU, CUDA and Python are unnecessary.

1. For [0.9.0-beta.3](https://github.com/bafkin-del/ava-dictation/releases/tag/v0.9.0-beta.3), download [AvaSetup.exe](https://github.com/bafkin-del/ava-dictation/releases/download/v0.9.0-beta.3/AvaSetup.exe) and [SHA256SUMS.txt](https://github.com/bafkin-del/ava-dictation/releases/download/v0.9.0-beta.3/SHA256SUMS.txt) into the same folder. The source archives are for developers. [Source build instructions](#build-from-source) are available for developers.
2. Open PowerShell in that folder. Compare the entire hash with the line for `AvaSetup.exe`. Stop if they differ or the entry is missing. This beta is **unsigned**. A matching checksum checks file integrity but cannot authenticate a publisher. Respect Windows and organizational security policies.

```powershell
Get-FileHash .\AvaSetup.exe -Algorithm SHA256
Select-String -Path .\SHA256SUMS.txt -SimpleMatch 'AvaSetup.exe'
```

3. Run **AvaSetup.exe** as your regular user. It contains Ava and the license notices. It downloads the CPU engine from GitHub and your models from Hugging Face, or reads a [local cache](#install-from-a-local-cache). Setup checks file lengths and SHA-256 digests before installation. If a transfer is interrupted, Setup tries up to two more times. If that fails, use the local cache instructions below. A checksum mismatch stops installation.
4. Select **Large Turbo**, **Small** or both, then add **Givia Persian** if you want it. Choose **Install Ava**. Allow space for the installed files and, when updating, a fresh copy of the models. The engine ZIP is about 9 MB in addition to the model downloads.
5. Select **Open Ava** or open **Ava Dictation** from Start. If the shortcut is unavailable, launch `%LOCALAPPDATA%\Programs\Ava Dictation\Ava.exe`. Choose a model, a dictation language and a shortcut. On first launch Ava selects an available model if the preferred one is missing. **Try a sample** opens an editable practice note without recording. **Test microphone** checks the input level.

| Choice | Download | How to use it |
|---|---:|---|
| Large Turbo · default | 574 MB | Start here for both Persian and English. |
| Small | 190 MB | Lighter multilingual option. You can install Small alone. |
| Givia Persian | 1.62 GB | Select **Persian Turbo** for Persian, or **Persian Turbo · FA + EN review** for a bilingual prompt. Switching either mode to English uses Large Turbo when present and Small otherwise. |

The default shortcut **Ctrl+Space** starts and stops recording. Try an empty Notepad document. To prevent automatic insertion, open **Alt+S → Notes** and clear **Automatically insert into the original text field**. Under **Speech**, select **Offline (this PC)**. No provider account is needed. Under **Appearance**, choose English or فارسی for the menus.

## Install from a local cache

Download the following files from the pinned upstream links on a connected computer. Keep the ZIP intact and preserve the filenames. Copy the files, verified installer and checksum list to the other computer. Install the system prerequisites first.

| Needed for | Exact filename |
|---|---|
| Every install | [whisper-bin-x64.zip](https://github.com/ggml-org/whisper.cpp/releases/download/b5454/whisper-bin-x64.zip) |
| Large Turbo | [ggml-large-v3-turbo-q5_0.bin](https://huggingface.co/ggerganov/whisper.cpp/resolve/5359861c739e955e79d9a303bcbc70fb988958b1/ggml-large-v3-turbo-q5_0.bin) |
| Small | [ggml-small-q5_1.bin](https://huggingface.co/ggerganov/whisper.cpp/resolve/5359861c739e955e79d9a303bcbc70fb988958b1/ggml-small-q5_1.bin) |
| Givia | [ggml-persian-v3-turbo.bin](https://huggingface.co/givia/whisper-large-v3-turbo-persian/resolve/e817c3218df7ef652590f3e53b9035ab8f2c5fb2/ggml-persian-v3-turbo.bin) |

Place the ZIP and chosen model files in a folder named `AvaCache` beside the installer. Run the following in PowerShell, then choose the corresponding models. The cache option reads the engine and models locally. A missing or invalid file stops installation. See [the pinned package list](../installer/Payload.cs) for exact sizes and hashes.

```powershell
.\AvaSetup.exe --cache "$PWD\AvaCache"
```

## Optional audio import

For **WAV or M4A files**, install the decoder separately. Microphone dictation works without it. Open PowerShell in the root of the extracted Ava source archive or checkout. Review the [audio import script](../tools/speech/Install-AudioImport.ps1), then run it without arguments.

```powershell
.\tools\speech\Install-AudioImport.ps1
```

The script downloads the pinned Windows x64 imageio-ffmpeg 0.8.2 package from PyPI, checks SHA-256 for both the archive and executable, and installs the decoder at `%LOCALAPPDATA%\AvaDictation\optional\ava-audio.exe`. Python is unnecessary. For an offline install, pass `-OfflineWheel` with the path to the exact Windows x64 wheel listed in the script. The [FFmpeg license and digest](../THIRD-PARTY.md) apply separately.

In Ava, choose the offline model and language, then **Alt+M → Speech tools → Open audio file**. Choose a local file and review the transcript before exporting. To remove the decoder, exit Ava and remove just `ava-audio.exe` from the optional folder.

## Repair, update or remove

- **Repair or add a model.** Exit Ava from the notification area and run the verified installer again. Setup checks and preserves previously installed models. Previously installed models appear with the **(keep)** label. Keep unrelated files, custom models and linked folders outside the managed installation so Setup can recognize it.
- **Remove the app.** Exit Ava. In File Explorer, inspect `%LOCALAPPDATA%\Programs\Ava Dictation` and remove that application folder and the **Ava Dictation** shortcuts from Start and the desktop. Keep any files you added yourself.
- **Local data.** Preferences, the glossary, the optional audio decoder and recovery data live separately in `%LOCALAPPDATA%\AvaDictation`. Other Ava copies under your account can share this data. Keep the folder to reuse your preferences. To erase it, first export any note you need, exit all copies and remove only that data folder. Exported notes, saved recordings and Windows clipboard history remain separate.

## Build from source

In PowerShell at the repository root, run the supplied build script and core checks. The build uses the x64 .NET Framework compiler and Windows Forms. No package restore is required.

```powershell
.\build.cmd
.\tests\run.ps1 -Core
.\installer\build.ps1
```

After each command check for errors. The last step embeds the freshly built `Ava.exe` and notices in `installer\bin\AvaSetup.exe`. Run the resulting installer as described above. Running `Ava.exe` in the checkout directly requires a separately provisioned runtime and models next to it.

For a manual development copy, extract the CPU files listed in [Payload.cs](../installer/Payload.cs) together, including the DLLs. Verify the downloads against [third-party notices](../THIRD-PARTY.md). Use one or more matching models from the cache table.

```text
Ava.exe
runtime\whisper\whisper-cli.exe
runtime\whisper\whisper-server.exe
runtime\whisper\*.dll
models\ggml-large-v3-turbo-q5_0.bin
```

## Optional components for a manual copy

The app also recognizes manually provisioned speech packs. Conversation, Bilingual, Combined, Lombalo, TinyASR live drafts, the optional file decoder and extra wording models require separate files. The installer does not provide these packs, CUDA or FFmpeg. Use a separate development copy and review [component licenses](../THIRD-PARTY.md). Earlier [speech experiments](SPEECH.md) describe features beyond the beta distribution.

## Troubleshooting

| Symptom | What to check |
|---|---|
| Missing engine, model or worker (101–103) | Select an installed model under **Speech**. Try disabling **Keep model warm**. Exit and rerun Setup to restore missing files. |
| No microphone signal (201) | Check desktop microphone access in Windows. Choose **Recording → Microphone and test** and select an available input. |
| Shortcut conflict (301) | Choose another binding under **Shortcuts**, or use the toolbar. |
| Note stays in Ava | Check **Notes only**, automatic insertion and the selected field. Use an ordinary editable field. Elevated, custom, password and read-only controls can reject insertion. |
| Setup cannot replace the folder | Quit Ava. Check the reported folder for extra files or links, preserve them elsewhere and try again. |

## نصب و راه‌اندازی به فارسی

ویندوز ۱۰ یا ۱۱ با معماری x64، چارچوب ‎.NET Framework 4.8 و بستهٔ Visual C++ نسخهٔ x64 لازم است. فایل نصب آوا برای حساب فعلی اجرا می‌شود. نصب پیش‌نیازهای ویندوز ممکن است به دسترسی مدیر نیاز داشته باشد.

۱. برای [نسخهٔ بتای سوم](https://github.com/bafkin-del/ava-dictation/releases/tag/v0.9.0-beta.3)، فایل‌های `AvaSetup.exe` و `SHA256SUMS.txt` را بگیرید. دو فرمان بخش اول را در همان پوشه اجرا کنید. همهٔ نویسه‌های هش نصب‌کننده باید با سطر مربوط به آن یکسان باشند. اگر سطر را پیدا نکردید یا هش‌ها متفاوت بودند، نصب را ادامه ندهید. نسخهٔ بتا امضای دیجیتال ندارد.

۲. نصب‌کننده را با حساب معمولی اجرا کنید. برای فارسی و انگلیسی مدل **Large Turbo** را نگه دارید یا اگر مدل کم‌حجم‌تری می‌خواهید **Small** را انتخاب کنید. **Givia** را برای فارسی کنار یکی از این دو مدل نصب کنید. وقتی در حالت «Persian Turbo» زبان را به انگلیسی تغییر می‌دهید، آوا از Large Turbo استفاده می‌کند و اگر این مدل نصب نباشد از Small کمک می‌گیرد.

۳. پس از دریافت موتور و مدل‌ها می‌توانید بدون اینترنت کار کنید. برای نصب روی رایانهٔ بدون اینترنت، فایل ZIP و مدل‌های دلخواه را از [جدول فایل‌ها](#install-from-a-local-cache) بگیرید و بدون تغییر نام در پوشهٔ `AvaCache` کنار نصب‌کننده قرار دهید. فرمان همان بخش را اجرا کنید. نیازی به باز کردن ZIP نیست.

۴. از منوی شروع، **Ava Dictation** را باز کنید. «متن نمونه» نیازی به میکروفون ندارد. با «آزمون میکروفون» ورودی صدا را بررسی کنید. برای شروع و پایان ضبط از **Ctrl+Space** استفاده کنید. اگر ترجیح می‌دهید اول یادداشت را ببینید، با **Alt+S** به «یادداشت‌ها» بروید و درج خودکار را خاموش کنید.

برای وارد کردن فایل WAV یا M4A، کد منبع همین نسخه را از حالت فشرده خارج کنید. در پوشهٔ اصلی آن، فرمان `.\tools\speech\Install-AudioImport.ps1` را بدون آرگومان در PowerShell اجرا کنید. [این اسکریپت](#optional-audio-import) رمزگشا را از PyPI می‌گیرد و پس از بررسی هش، آن را در مسیر `%LOCALAPPDATA%\AvaDictation\optional\ava-audio.exe` نصب می‌کند. سپس با **Alt+M** از «ابزارهای گفتار» گزینهٔ «باز کردن فایل صوتی» را انتخاب کنید. ضبط مستقیم با میکروفون به این فایل نیازی ندارد.

۵. برای افزودن مدل یا تعمیر برنامه، از کنار ساعت ویندوز از آوا خارج شوید و نصب‌کننده را دوباره اجرا کنید. مدل‌های نصب‌شده باقی می‌مانند. برای حذف برنامه، پس از خروج، پوشهٔ برنامه و میان‌برهای آن را طبق [راهنمای حذف](#repair-update-or-remove) پاک کنید. پوشهٔ تنظیمات و یادداشت بازیابی جداست و ممکن است نسخه‌های دیگر آوا هم از آن استفاده کنند.
