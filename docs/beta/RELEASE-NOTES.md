# Ava 0.9.0-beta.3 · Windows x64

Dictate in Persian or English with a floating bar that follows your light or dark theme. The new blue آ logo, moving language selector and microphone-to-stop transition make recording easier to follow. **Reduce motion** keeps control changes instant.

- **Review a short note** above the bar. Click the text to edit it or check the destination before inserting. Press **Ctrl+Shift+O** to compare your edits with the original.
- **Keep control of insertion.** Start and stop with **Ctrl+Space** in an empty text field. Keep that field focused while Ava transcribes. If it changes, review the note, select the intended field and press **Alt+Insert**. Turn off automatic insertion in **Settings → Notes** to review every result.
- **Switch tasks safely.** If the destination changed during a long transcription, the full review opens without taking keyboard focus.
- **Install on a smaller screen.** Scroll to reach the controls at high scaling. Interrupted downloads get up to two retries. A checksum mismatch stops setup.
- **Watch Ava-demo.mp4** for a preview with sample text and simulated input.

[Windows installer](https://github.com/bafkin-del/ava-dictation/releases/download/v0.9.0-beta.3/AvaSetup.exe) · [13-second demo](https://github.com/bafkin-del/ava-dictation/releases/download/v0.9.0-beta.3/Ava-demo.mp4) · [SHA-256 checksums](https://github.com/bafkin-del/ava-dictation/releases/download/v0.9.0-beta.3/SHA256SUMS.txt) · [Verification report](https://github.com/bafkin-del/ava-dictation/blob/v0.9.0-beta.3/docs/BETA-3-VERIFICATION.md)

## Install or update

1. Use Windows 10 or 11 x64, .NET Framework 4.8 and the Microsoft Visual C++ x64 runtime. Download **AvaSetup.exe** and **SHA256SUMS.txt**. This prerelease is unsigned. [Compare the full checksum before opening Setup](https://github.com/bafkin-del/ava-dictation/blob/v0.9.0-beta.3/docs/SETUP.md).
2. Quit Ava from the notification area before updating. Setup keeps existing models. Leave space for a second copy while updating.
3. Choose **Small** (190 MB) for quicker CPU transcription or **Large Turbo** (574 MB) for quality. Optional **Givia Persian** adds 1.62 GB. Setup verifies the 9 MB CPU engine and models from GitHub and Hugging Face or a [local cache](https://github.com/bafkin-del/ava-dictation/blob/v0.9.0-beta.3/docs/SETUP.md#install-from-a-local-cache).

Offline dictation stays on this PC. Optional cloud providers receive recordings and vocabulary hints when selected. Copy and insertion replace the clipboard. Large models can take tens of seconds on CPU. Check names, numbers and negations, especially in mixed-language speech. File import and live drafts require extra components.

[Quick test](https://github.com/bafkin-del/ava-dictation/blob/v0.9.0-beta.3/docs/beta/TESTING.md) · [Earlier benchmarks](https://github.com/bafkin-del/ava-dictation/blob/v0.9.0-beta.3/docs/beta/BENCHMARKS.md) · [Report a problem with sample text](https://github.com/bafkin-del/ava-dictation/issues/new/choose)

## آوا · سومین نسخهٔ آزمایشی برای ویندوز

نوار شناور جدید با ظاهر روشن یا تیرهٔ ویندوز هماهنگ می‌شود. نشان آبی «آ»، جابه‌جایی نشانگر زبان و تبدیل میکروفون به دکمهٔ توقف، وضعیت ضبط را نشان می‌دهند. از تنظیمات ظاهر می‌توانید حرکت‌ها را کاهش دهید.

برای شروع و پایان ضبط در یک کادر خالی **Ctrl+Space** را بزنید. تا پایان تبدیل گفتار، همان کادر را فعال نگه دارید. اگر کادر عوض شد، یادداشت را بازبینی کنید، کادر دلخواه را انتخاب کنید و **Alt+Insert** را بزنید. برای ویرایش، روی متن بالای نوار کلیک کنید. **Ctrl+Shift+O** متن اصلی را کنار ویرایش‌ها نشان می‌دهد.

اگر هنگام تبدیل گفتار روی کادر دیگری کلیک کنید، پنجرهٔ بازبینی متن بدون جابه‌جایی تمرکز صفحه‌کلید باز می‌شود. در صفحه‌های کوچک، برای دسترسی به دکمه‌های نصب به پایین بروید. اگر دانلود قطع شود، نصب‌کننده تا دو بار دیگر تلاش می‌کند. در صورت مغایرت هش، نصب متوقف می‌شود.

برای نصب به ویندوز ۱۰ یا ۱۱ نسخهٔ ۶۴ بیتی، ‎.NET Framework 4.8 و Visual C++ x64 نیاز دارید. نصب‌کننده امضای دیجیتال ندارد. پیش از اجرا، هش کامل **AvaSetup.exe** را با **SHA256SUMS.txt** مطابقت دهید. برای به‌روزرسانی، آوا را از کنار ساعت ویندوز ببندید. نصب‌کننده مدل‌های موجود را نگه می‌دارد.

موتور پردازش حدود ۹ مگابایت است. برای سرعت بیشتر **Small** با حجم ۱۹۰ مگابایت و برای کیفیت بالاتر **Large Turbo** با حجم ۵۷۴ مگابایت را انتخاب کنید. مدل اختیاری فارسی **Givia** حدود ۱٫۶۲ گیگابایت است. [راهنمای نصب و استفاده از فایل‌های محلی](https://github.com/bafkin-del/ava-dictation/blob/v0.9.0-beta.3/docs/SETUP.md)

در حالت آفلاین، گفتار روی رایانهٔ شما پردازش می‌شود. با انتخاب سرویس ابری، صدا و راهنمای واژگان برای سرویس انتخابی ارسال می‌شوند. کپی و درج متن، محتوای کلیپ‌بورد را جایگزین می‌کنند. نام‌ها، اعداد و عبارت‌های منفی را بازبینی کنید. در گزارش عمومی از مثال ساختگی استفاده کنید.
