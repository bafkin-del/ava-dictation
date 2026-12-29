# Historical review / گزارش بررسی پیشین آوا

For the current Windows beta, see [beta verification](BETA-VERIFICATION.md).

Date: 2026-10-19

This review covers the prepared native Windows application and the six-stage accuracy update. The initial private GitHub snapshot is older; the current improvement remains local. The existing desktop shortcut targets this source tree's rebuilt `Ava.exe`.

## Results

| Check | Result |
| --- | --- |
| C#5 x64 application build, warnings as errors | Passed |
| Final regression suite |73 passed |
| Performance suite |7 passed |
| Native application self-test |22 checkpoints passed |
| Five test entry points compiled with CI commands | Passed |
| Public model comparison |32 successful rows; both models and languages |
| Final code, security, goal/context and visual review | See final review evidence |
| Source bundle and ZIP credential checks | See credential scan |

The [accuracy update](ACCURACY-UPGRADE.md) explains behavior, tests and remaining limits. The [model comparison](MODEL-COMPARISON.md) records the small dataset results. The [credential check](CREDENTIAL-CHECK.md) describes what is excluded and scanned.

## Fixes verified

Persian suffix and hint bounds, multipart language selection, numeric/URL comma preservation, conservative number parsing, independent custom glossary/cleanup toggles, curated suggestion contrasts and punctuation-safe replacement spans, FIFO/final audio draining with native boundary validation, raw preview with manual-edit protection, complete-word confidence metadata, and the offline benchmark runner.

Red/green evidence covers each subtle bug, including repeated-scale numbers and invalid native buffer headers. Native tests exercise actual Windows controls, Undo, focus checks, shortcuts, microphone capture and isolated preference storage. Provider responses in the native self-test are simulated; the separate benchmark calls the real local engine and loopback worker.

A preference-save regression failed inside the restricted process sandbox and passed with ordinary Windows file/desktop access. No assertion was weakened. Foreground activation can also interfere with native UI automation; captures and final QA reports identify the method used. Earlier successful offline insertion and 125-second warm idle-unload checks remain historical evidence, not new runs of those entire suites in this update.

## Limits and publication state

- Two public clips cannot establish general Persian accuracy, clinical safety, quiet-boundary performance or accuracy on the user's voice. Mixed-language errors remain substantial. Model and silence-detection defaults were retained.
- Whole-word confidence marks use engine probability heuristics and now follow individual occurrences, suppressing ambiguous cleanup or edited matches. Suggestion guards cover a finite dictionary of contrasts. Review names, values, units and negation manually.
- Windows microphone startup can return no audio for a very short capture. Final-drain correctness does not prove that the driver captured the first sound.
- Live OpenAI/Gemini availability was not tested. No cloud key was needed for local verification. CPU-only, other GPUs and every destination application were not comprehensively tested.
- Native insertion preserves focus/password/read-only/elevation checks. Some custom fields or foreground changes can prevent insertion; the transcript remains in notes.
- The updated workflow was compiled locally; it has not been pushed or run remotely. The initial private repository and an earlier CI run already exist. No new commit, push, release or license choice was performed.

## فارسی

این گزارش نسخهٔ محلیِ به‌روزشده را پوشش می‌دهد؛ نسخهٔ اولیه در مخزن خصوصی قدیمی‌تر است. ساخت نهایی،۷۳ آزمون بازگشتی، ۷ آزمون کارایی، ۲۲ مرحلهٔ بومی ویندوز و کامپایل پنج ورودی آزمون موفق‌اند. مقایسهٔ مدل‌ها نیز در۳۲ اجرای واقعی و آفلاین کامل شد.

اصلاحات اصلی شامل حفظ عدد و نفی، استقلال واژه‌نامه، پیشنهادهای محافظت‌شده، ترتیب صحیح ضبط و حفظ بخش پایانی صدا، نمایش متن اصلی بدون ازبین‌بردن ویرایش دستی و علامت‌گذاری واژهٔ کامل است. خطای ذخیره در محیط محدود با دسترسی عادی ویندوز تکرار نشد و آزمون ضعیف یا حذف نشده است.

این بررسی دقت عمومی فارسی، ایمنی متن پزشکی یا عملکرد روی صدای خود کاربر را تضمین نمی‌کند. نمونهٔ دوزبانه هنوز خطای قابل‌توجه دارد. تنظیمات و مدل پیش‌فرض تغییر نکرده‌اند. سرویس‌های ابری به‌صورت زنده آزمایش نشدند و کلیدی برای بررسی محلی لازم نبود. به‌روزرسانی فعلی هنوز به گیت‌هاب ارسال نشده و مجوز متن‌باز انتخاب نشده است.

## Evidence

Current reports: [regression](verification/accuracy-upgrade/regression.txt), [performance](verification/accuracy-upgrade/performance.txt), [native app](verification/accuracy-upgrade/native.txt), [CI compilation](verification/accuracy-upgrade/ci.txt), [benchmark metrics](verification/accuracy-upgrade/accuracy.csv) and [credential scan](verification/accuracy-upgrade/credential-scan.txt). Historical reports remain in the earlier verification folder with their original dates.
## Argon follow-up, 2026-10-19

The [current follow-up report](ARGON-FOLLOWUP.md) supersedes the earlier 63-check result and confidence-mark limitation. Its [verification folder](verification/argon-followup/) contains the 73-check regression report, refreshed native/performance/CI reports, 16-row prompt comparison and passing independent reviews. No model default changed. The updated source exporter rejects reparse points before reading source files.
