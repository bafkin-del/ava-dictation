# Ava 0.9.0-beta.1 · Persian and English dictation on Windows

Try Ava on Windows 10 or 11 x64. Dictate a note in Persian or English, check the wording against the original and insert it without sending the message. Offline mode runs on your PC.

**Get started**

1. Download AvaSetup.exe and SHA256SUMS.txt. The installer is unsigned. Compare the full SHA-256 before opening it. Follow the [setup guide](../SETUP.md) for prerequisites and offline installation.
2. Choose Large Turbo for quality or Small for a lighter installation. Setup downloads the CPU engine and selected models directly from GitHub and Hugging Face and verifies them. Givia Persian is optional.
3. On first launch try a sample. To dictate, focus an empty text field and press Ctrl+Space to start and stop. Turn off automatic insertion if you want to review every result.

**What to try**

- Switch between Persian and English, compare the original, edit and export a note.
- Save technical spellings for review. Try the Persian interface, dark theme and compact toolbar.
- Run the [short hardware test](TESTING.md). Please report the model, Windows version, microphone type and destination app using made-up examples.

**Limitations**

Large Turbo may take tens of seconds per short clip on a CPU. Mixed speech can produce incorrect names, numbers or negations. Keep the target field focused. Some controls reject insertion. Copy and insertion replace clipboard contents. Imported files require the optional decoder. Live drafts, Lombalo and Ava Combined require additional components outside Setup. See [measurements](BENCHMARKS.md) and [beta checks](../BETA-VERIFICATION.md).

## آوا ۰٫۹٫۰ آزمایشی · گفتار فارسی و انگلیسی در ویندوز

فایل AvaSetup.exe را همراه SHA256SUMS.txt دریافت کنید. نصب‌کننده امضای دیجیتال ندارد. پیش از اجرا، هش کامل فایل را مطابق [راهنمای نصب](../SETUP.md) بررسی کنید. مدل Small سبک‌تر است و Large Turbo برای دقت بیشتر پیشنهاد می‌شود. نصب‌کننده موتور و مدل‌های انتخابی را از منابع اصلی دریافت و بررسی می‌کند.

برای شروع و پایان ضبط در یک کادر خالی Ctrl+Space را بزنید. اگر می‌خواهید هر یادداشت را پیش از درج بازبینی کنید، درج خودکار را خاموش کنید. نام‌ها، اعداد و جمله‌های منفی را با دقت بررسی کنید. مدل‌های پژوهشی آوا و ابزار ورود فایل صوتی جداگانه‌اند.

نتیجهٔ [آزمون کوتاه](TESTING.md) را با متن ساختگی گزارش کنید. صدا، یادداشت شخصی یا اطلاعات پزشکی را در گزارش عمومی نفرستید.
