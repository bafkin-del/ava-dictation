# Contributing to Ava · مشارکت در آوا

Try the [hardware test](docs/beta/TESTING.md) to help with this Windows beta. A short report in English or Persian about one reproducible issue is useful even if you have never built Ava.

## Report a problem

[Open an issue](https://github.com/bafkin-del/ava-dictation/issues/new?template=bug-report.md) with the app and Windows versions, CPU and RAM, model, input language, microphone type, destination app, steps, expected behavior and actual result. Include the **Settings → Diagnostics** code if available. Use a made-up sentence and say whether the problem repeats.

Keep recordings, clipboard data, recovery notes, personal or clinical text, settings, keys and private file paths out of public reports. Check screenshots and logs before sharing. For a sensitive vulnerability, use a private reporting channel if available and leave exploit details out of public issues.

## Build and test a change

From the checkout on x64 Windows with .NET Framework 4.8, run these commands in PowerShell.

```powershell
.\build.cmd
.\tests\run.ps1 -Core
```

For desktop checks, use an unlocked test session. Follow the [setup guide](docs/SETUP.md#build-from-source) for the local runtime and models, then use the relevant [release checks](docs/RELEASE-CHECKS.md). A focused change to speech recognition should include the model, settings, exact sample counts and results on the same recordings before and after the change. Use permitted public or synthetic speech. Keep evaluation samples separate from training and rule development.

- Match the existing Windows Forms and .NET Framework toolchain. Keep code compatible with the supplied compiler.
- Check keyboard navigation, Persian right-to-left layout and both interface languages for UI changes.
- Preserve offline startup and user control over cloud requests, note recovery and insertion.
- Keep generated executables, local runtime files, models, personal data and build reports outside commits. Preserve applicable third-party notices.
- In the pull request, explain the behavior change and list what you tested. Identify skipped tests and their dependencies. Include screenshots for visual changes when useful.

Ava’s code and documentation use the [MIT license](LICENSE). See [third-party and artwork terms](THIRD-PARTY.md).

## راهنمای مشارکت

برای کمک به آزمون نسخهٔ بتا می‌توانید [راهنمای آزمون سخت‌افزار](docs/beta/TESTING.md) را دنبال کنید و [اشکال را به فارسی یا انگلیسی گزارش دهید](https://github.com/bafkin-del/ava-dictation/issues/new?template=bug-report.md). نسخهٔ آوا و ویندوز، مشخصات سخت‌افزار، مدل، زبان گفتار، نوع میکروفون، برنامهٔ مقصد، مراحل تکرار، نتیجهٔ مورد انتظار و نتیجهٔ واقعی را بنویسید. از جمله‌های ساختگی استفاده کنید. ضبط صدا، متن شخصی یا پزشکی، کلید سرویس‌ها، تنظیمات و مسیرهای خصوصی را منتشر نکنید.

برای تغییر کد، پس از ساخت برنامه آزمون‌های مرتبط را اجرا کنید. در تغییرات رابط کاربری، هر دو زبان، نمایش راست‌به‌چپ و کار با صفحه‌کلید را بررسی کنید. در تغییرات گفتار، نتیجهٔ پیش و پس از تغییر را روی نمونه‌های یکسان گزارش دهید. فایل‌های اجرایی، مدل‌ها، صداها و خروجی محلی آزمون‌ها را وارد مخزن نکنید. هنگام ارسال تغییر، آزمون‌های انجام‌شده و مواردی را که نتوانستید بررسی کنید توضیح دهید.
