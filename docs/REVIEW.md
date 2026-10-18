# Ava review / گزارش بررسی آوا

Date: 2026-10-18

## Scope

Focused review of the Windows Forms app's recording/transcription lifecycle, local storage, provider routing, insertion, worker isolation, and test/build scripts. This is a practical readiness review, not a full security audit or recognition-accuracy benchmark. The original installation was preserved; changes are in this prepared source copy.

## Findings and changes

1. **Fixed: warm-model idle cleanup could stop scheduling itself.** The worker used a one-shot timer and released only when the callback's time was at least two minutes after last use. If a callback arrived slightly early, it did nothing and never scheduled another check. A focused real-worker probe reproduced that failure. The fix schedules the remaining delay when the callback is early. The Warm suite now includes that regression as well as the real two-minute check.
2. **Fixed: icon generator depended on the author's absolute local path.** It now resolves both output locations from its own directory. It generated all icons successfully in a separate test folder.
3. **Fixed: offline test fixtures were tied to the old workspace layout.** `tests/run.ps1` now accepts `-SamplesDirectory`, preserving the original fallback. Offline and Warm checks use the explicit fixture path.
4. **Prepared repository hygiene.** Added English/Persian READMEs, setup and user guides, contribution/publishing instructions, Git ignores, line-ending rules, and Windows build CI. Large models, runtime binaries, recordings, personal settings, and old development reports are excluded.

## Verification

| Check | Result |
| --- | --- |
| x64 application build, warnings as errors | Passed |
| Existing reliability/preview regressions | 15 passed |
| Native application self-test | 22 checkpoints passed |
| Performance suite | 7 checks passed |
| Real offline Persian/English recognition and native insertion | Passed |
| Retry keeps original recording language | Passed |
| Offline cancellation, temporary cleanup, zero cloud calls | Passed |
| Final Windows CI compilation block: app plus all four test entry points | Passed locally |
| Portable icon generation and PowerShell syntax | Passed |
| Warm worker: reuse, language isolation, local-only routing, settings, insertion, cancellation, model changes and crash cleanup | Passed |
| Added early idle callback regression and real two-minute idle unload | Passed |

The native self-test exercised real microphone capture, Unicode insertion without Enter, keyboard editing, global shortcuts, focus validation, preview behavior, settings, and cancellation. Its provider responses were simulated. The offline suite used the existing public Persian/English recording and JFK sample with the bundled GPU engine.

The final Warm suite exited successfully, including a real 125-second wait for idle unload after the fix. Repeated recognition of the public mixed-language fixture was about 0.44 seconds after warm-up on this PC; this is a single-fixture timing, not a general benchmark.

One regression run inside the restricted sandbox failed at Windows file replacement; the unchanged test passed outside the sandbox. Native tests also encountered foreground-focus interference on initial runs. The offline rerun passed. The initial warm insertion failure passed on rerun, which then exposed the idle cleanup bug described above. Failures were investigated, not hidden by removing checks.

## Limitations

- Live OpenAI/Gemini requests were not made, and no keys were used for cloud verification. Mocked request/error/cancellation checks are not proof of live provider availability. The configured OpenAI model is listed in the [official model reference](https://developers.openai.com/api/docs/models/gpt-transcribe).
- Public sample recognition proves the local pipeline works on this PC; it does not establish general transcription accuracy or safety for clinical use.
- Native insertion was verified with isolated Windows text fields, not every Word/browser/custom control. Desktop focus changes can prevent insertion.
- CPU-only and other GPU configurations were not tested. The optional warm worker must run without administrator privileges.
- The new workflow's compilation commands passed locally; the workflow has not run on GitHub. Its checkout configuration follows the [official action documentation](https://github.com/actions/checkout).
- No source-code license has been chosen. No remote repository, commit, push, release, or authentication was performed.

## فارسی

ساخت برنامه، ۱۵ بررسی رگرسیون، ۲۲ مرحلهٔ آزمایش بومی رابط ویندوز، ۷ بررسی عملکرد و تشخیص گفتار آفلاین فارسی و انگلیسی موفق بودند. درج واقعی متن، حفظ زبان ضبط هنگام پردازش دوباره و لغو پردازش هم بررسی شدند. آزمایش سرویس‌های ابری با پاسخ شبیه‌سازی‌شده انجام شد؛ هیچ درخواست واقعی ابری و هیچ مصرف کلید API انجام نشد.

در حالت گرم یک ایراد پیدا شد: اگر زمان‌سنج کمی زودتر اجرا می‌شد، آزادسازی مدل دیگر برنامه‌ریزی نمی‌شد. این رفتار با نمونهٔ مستقل تکرار و در نسخهٔ آماده‌شده اصلاح شد. مسیر ثابت تولید آیکون و وابستگی مسیر نمونه‌های صوتی به پوشهٔ قدیمی هم اصلاح شدند.

پس از اصلاح، مجموعهٔ کامل حالت گرم هم موفق بود؛ از جمله استفادهٔ دوباره از مدل، جداسازی زبان درخواست‌ها، درج متن، لغو، تغییر مدل، آزادسازی پس از بسته‌شدن یا ازکارافتادن برنامه، آزمایش اجرای زودهنگام زمان‌سنج و انتظار واقعی ۱۲۵ ثانیه‌ای برای آزادسازی مدل در حالت بیکار.

این بررسی، سنجش جامع امنیت یا دقت تشخیص گفتار نیست. روی همهٔ کارت‌های گرافیک و همهٔ برنامه‌های مقصد آزمایش نشده است. فایل‌های آماده‌شده شامل مستندات دوزبانه و تنظیمات مخزن هستند؛ هنوز چیزی در گیت‌هاب منتشر نشده و مجوز متن‌باز کد انتخاب نشده است.

## Evidence

Fresh local reports: [regression](verification/regression.txt), [native app](verification/native.txt), [offline](verification/offline.txt), [performance](verification/performance.txt), and [warm worker](verification/warm.txt). The [credential check](CREDENTIAL-CHECK.md) describes the publication scan.

The final rebuilt app used for the post-fix native check had SHA-256 `7C8099FF7E6E0D5C350BE433C2004199D60EE421E63C42FF4C1949141027F208`. The source ZIP excludes executables. All production C# files except the focused idle-timer change remain identical to the original installation.
