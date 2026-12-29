# Persian dictation fixes / اصلاحات دیکتهٔ فارسی

Updated: 2026-10-18. These changes finish the OpenCode handoff while preserving its incoming normalization and prompt changes.

## Fixed

- Leading standalone suffixes such as ` ها` and ` ترین` no longer index a nonexistent previous word or lose a transcript segment.
- Persian sentence commas are converted while numeric separators and commas inside HTTP/HTTPS/www URLs remain intact.
- Vocabulary hints return empty text for nonpositive budgets, keep whole tokens, accept exact fits, and use consistent whitespace handling. Both cloud and offline prompts remain within 600 characters.
- Language tests inspect actual multipart `languages[]` fields for Persian and English, rather than incidental words in a serialized request.
- The regression runner now exercises cleanup directly and through the enabled/disabled transcript pipeline.

The desktop shortcut now points to the corrected local executable. The existing local speech runtime and models were moved into that installation, and the confirmed older installation was deleted at the owner's request. Existing saved settings and recovery notes were verified byte-for-byte unchanged. The corrected app was launched through the shortcut and its visible windows were verified.

## Verification

- [23 regression checks passed](verification/persian-fixes/regression.txt).
- [Seven performance checks passed](verification/persian-fixes/performance.txt).
- [Real cold/warm Persian and English recognition plus cleanup passed](verification/persian-fixes/speech.txt), using the existing Large Turbo model and public fixtures. Zero cloud HTTP requests.
- [One complete native self-test passed all 22 checkpoints](verification/persian-fixes/native-success.txt), including microphone capture, Unicode insertion, preview editing, shortcuts, settings and cancellation.
- Desktop focus is a known test constraint: [the final native attempt could not acquire foreground focus](verification/persian-fixes/native-focus-limitation.txt). Other full offline insertion attempts recognized speech but declined insertion because the foreground window changed. Temporary diagnostics confirmed the mismatch; the app's insertion safeguards were preserved.
- The independent code re-review approved the finished code with no blockers. The build passed with warnings treated as errors. No temporary production instrumentation remains.

Live cloud requests and recognition of the owner's original problematic recording were not tested. Public samples establish that both local language paths work on this PC; they do not prove that every recognition error or English-output symptom is solved. Provider defaults remain offline Large Turbo; the owner's saved Persian language, cleanup, medical-English and warm-mode preferences were preserved.

These fixes are local and have not been committed or pushed to GitHub.

## فارسی

ایراد پردازش پسوند در ابتدای خط برطرف شد؛ عبارت‌هایی مثل « ها» و « ترین» دیگر خطا نمی‌دهند. جداکنندهٔ عددها و ویرگول داخل لینک‌ها حفظ می‌شود. محدودسازی واژگان دیگر کلمه را نصف نمی‌کند و با ظرفیت صفر یا منفی خطا نمی‌دهد. آزمایش زبان هم مقدار واقعی فیلد درخواست را بررسی می‌کند.

میان‌بر دسکتاپ به نسخهٔ اصلاح‌شده وصل شد. موتور و مدل‌های موجود به همین نصب منتقل شدند و نصب قدیمی طبق درخواست شما حذف شد. فایل‌های تنظیمات و یادداشت بازیابی بدون تغییر باقی ماندند و اجرای برنامه از میان‌بر تازه بررسی شد.

۲۳ بررسی رگرسیون، هفت بررسی عملکرد و تشخیص واقعی فارسی و انگلیسی در هر دو حالت سرد و گرم موفق بودند. یک اجرای کامل آزمایش بومی هم ۲۲ مرحله را گذراند. برخی اجراهای دسکتاپ به‌دلیل تغییر فوکوس پنجره متوقف شدند؛ بررسی‌ها تأیید کردند که آوا برای جلوگیری از درج در کادر اشتباه، متن را در پیش‌نمایش نگه می‌دارد.

هیچ درخواست واقعی ابری انجام نشد و این نتیجه تضمین رفع همهٔ خطاهای تشخیص گفتار نیست. تغییرهای این مرحله هنوز در گیت‌هاب ثبت یا بارگذاری نشده‌اند.
