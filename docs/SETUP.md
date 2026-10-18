# Offline setup / راه‌اندازی آفلاین

## Existing local installation

Copy the `runtime` and `models` directories from a trusted complete Ava installation into this repository's root. Keep their internal structure intact. These directories are ignored by Git. Build with `build.cmd`, then launch `Ava.exe` normally, without administrator privileges.

اگر نسخهٔ کامل آوا را دارید، پوشه‌های `runtime` و `models` را بدون تغییر ساختار کنار `build.cmd` قرار دهید. این پوشه‌ها در Git ثبت نمی‌شوند. سپس برنامه را بسازید و بدون دسترسی مدیر اجرا کنید.

## Manual provisioning

Use the component versions and SHA-256 hashes in [THIRD-PARTY.md](../THIRD-PARTY.md). The original tested runtime is whisper.cpp b5454 Windows CUDA 11.8 x64. Extract the runtime files together into `runtime/whisper/`; do not copy just the executable. Keep the license files with redistributed dependencies. Additional NVIDIA cuBLAS DLLs used by the original bundle are identified in that document.

Expected layout:

```text
Ava.exe
runtime/whisper/whisper-cli.exe
runtime/whisper/whisper-server.exe     # required only for Keep model warm
runtime/whisper/*.dll
models/ggml-large-v3-turbo-q5_0.bin
models/ggml-small-q5_1.bin
```

Install at least the model you intend to select. Large Turbo is the default; select Small in Settings if only that model is installed. Keep runtime DLLs together. Check hashes before running downloaded binaries:

```powershell
Get-FileHash .\models\ggml-large-v3-turbo-q5_0.bin -Algorithm SHA256
Get-FileHash .\models\ggml-small-q5_1.bin -Algorithm SHA256
```

برای تهیهٔ دستی، نسخه‌ها و هش‌ها را از سند اجزای جانبی بررسی کنید. فایل‌های موتور و DLLها باید کنار هم باشند. دست‌کم مدل انتخابی را نصب کنید؛ اگر فقط مدل Small را دارید، آن را از تنظیمات انتخاب کنید. کلید API برای حالت آفلاین لازم نیست.

## Public test fixtures

The Offline and Warm suites expect a directory containing:

- `jfk.wav`: the public speech sample from the whisper.cpp project.
- `persian-english.mp3`: the original public mixed-language fixture described in THIRD-PARTY.md (Perle-ai/ASR_Code_Switch, train row 400, pinned revision).

Fixtures are not bundled or downloaded automatically. Pass their folder with `-SamplesDirectory`. These suites also need both models and an unlocked interactive Windows desktop. Keep Ava closed and avoid typing or changing focus during native insertion tests.

نمونه‌های صوتی آزمایشی داخل مخزن نیستند و خودکار دانلود نمی‌شوند. مسیر پوشهٔ شامل دو فایل بالا را با `-SamplesDirectory` بدهید. هنگام اجرای آزمایش‌های درج، نشست ویندوز باز باشد و فوکوس پنجره‌ها را تغییر ندهید.

## Troubleshooting

- **Offline engine/model is missing:** check the directory layout and selected model.
- **Microphone unavailable:** select the correct input device and allow desktop microphone access in Windows.
- **Cannot insert:** keep the destination field focused. Password, read-only, elevated, or custom controls may reject insertion; use preview Copy and paste manually.
- **Shortcut in use:** change it in Settings or use the on-screen microphone button.
- **Warm worker cannot start:** run normally, disable Keep model warm, and check the server executable/DLLs and available GPU memory.
- **Desktop test fails at focus/insertion:** rerun with Ava closed and no competing window activation. A compilation pass alone does not verify insertion.
