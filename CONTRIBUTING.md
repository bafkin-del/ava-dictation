# Contributing / مشارکت

Keep changes focused and preserve the Windows Forms/.NET Framework toolchain. Build with `build.cmd`, then run `tests\run.ps1`. For changes to recognition or worker lifetime, run the Offline/Warm suites with the documented local dependencies. For preview/typing changes, run Performance too. Use public or synthetic speech in reports.

Include Windows version, selected provider/model, reproduction steps, expected result, and redacted test output in a bug report. Do not attach API keys, personal recordings, recovery notes, real medical information, or your local settings. Desktop and GPU tests must run in an unlocked session; build-only CI is not runtime verification.

تغییرها را محدود به موضوع نگه دارید و از ابزار ساخت فعلی استفاده کنید. پیش از پیشنهاد تغییر، ساخت و آزمایش‌های مرتبط را اجرا کنید. در گزارش مشکل، نسخهٔ ویندوز، مدل انتخابی، مراحل تکرار و نتیجهٔ مورد انتظار را بنویسید. کلید API، صدای شخصی، یادداشت بازیابی، اطلاعات واقعی بیمار یا تنظیمات محلی را ضمیمه نکنید.
