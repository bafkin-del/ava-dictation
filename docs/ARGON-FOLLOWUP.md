# Argon follow-up / اصلاحات پیشنهادی آرگون

Date: 2026-10-19

The unexecuted patch was checked against the complete local source and corrected before implementation. The rebuilt application uses the existing desktop shortcut. No recognition defaults, user settings, recordings or API keys were changed. These changes are local and have not been committed or pushed.

## Changes verified

- English medical typo suggestions follow the existing **Medical terms in English** toggle. Persian spelling suggestions remain available in general mode. Built-in replacement values and custom glossary targets are protected, including English fragments within hyphenated targets. A small set of ordinary English words no longer receives medical typo suggestions.
- Confidence belongs to a single recognition result. Only the uncertain occurrence is underlined, including repeated words across decoder segments. Cold CLI and warm recognition use the same parser. Automatic recording segments retain their own offsets; retry replaces only the last segment's marks. Editing, missing/mismatched metadata, changed word counts or changed neighboring words suppress stale or ambiguous marks. These engine probabilities remain heuristics, not calibrated accuracy scores.
- Neutral Persian and bilingual Latin-preserving prompts are opt-in benchmark configurations. The current production prompt stays unchanged. The no-prompt experiment sends no prompt for either language.
- Source export refuses file/folder reparse points before reading source files, preventing a link inside the project from exporting an outside file. A harmless outside-sentinel fixture reproduced the old behavior and was refused after the fix.

The shared static confidence side channel and vocabulary sentinel in the proposed patch were replaced with explicit result data and a typed mode flag. The existing six-argument preview constructor remains available to its current callers and reflection-based regression test.

## Executed checks

| Check | Result |
| --- | --- |
| C#5 x64 build, warnings as errors | Passed |
| Regression suite | 73 passed, 0 failures |
| Performance suite | 7 passed |
| Native application self-test | 22 checkpoints passed |
| Five test entry points | Compiled |
| Actual installed CLI and warm recognizer | English and Persian public clips passed; 4 Persian uncertain occurrences mapped in each backend |
| Native preview and independent visual review | 8 states plus 2 unmarked references; both reviews passed |
| Goal, code, security, context and QA review | All five passed |

The storage regression failed with an `UnauthorizedAccessException` in the restricted process and passed under the normal desktop account. A minimal probe confirmed the same file-replacement restriction without changing application storage code. Two hidden full self-test launches could not obtain foreground focus; a visible launch passed all 22 checks. Tests were preserved. C# LSP remains unavailable because its installation was previously declined; the native compiler checked all changed C# sources.

## Small public-sample prompt comparison

Both installed models, two public clips and four configurations completed 16 rows with one repetition. This is exploratory evidence, not a voice-accuracy estimate. All eight English rows had 0% lexical WER. For the single mixed Persian/English clip:

| CLI beam-5 prompt | Small WER | Large Turbo WER |
| --- | --- | --- |
| None | 86.7% | 73.3% |
| Current | 93.3% | 66.7% |
| Neutral Persian | 80.0% | 66.7% |
| Bilingual Latin-preserving | 93.3% | 66.7% |

All mixed-clip rows still missed the three selected Latin reference phrases as exact phrases. Transliterations and actual recognition errors both contribute. Neutral wording helped Small on this one clip; neither alternative beat the current prompt on Large. No default was changed. An earlier restricted-process attempt was stopped after eight rows because it was substantially slower; its timing is not mixed with the completed desktop run.

Full metrics: [prompt-accuracy.csv](verification/argon-followup/prompt-accuracy.csv). Existing baseline: [32-run model comparison](MODEL-COMPARISON.md). To repeat the optional comparison, see [benchmark instructions](ACCURACY-BENCHMARK.md). No user voice was recorded for this work.

## OpenCode model access

The user explicitly approved a scanned source-only packet for external GLM/DeepSeek review. OpenCode was isolated from the user's configuration and credentials, its tools were denied, and each requested free model was pinned explicitly. Both model services returned HTTP 403 with a free-tier access error. Neither generated a review or code; local Codex implementation and checks completed the work. No account or provider settings were changed, and no fallback to another paid model was attempted.

## فارسی

پیشنهادهای پزشکی انگلیسی اکنون از گزینهٔ **Medical terms in English** پیروی می‌کنند؛ پیشنهاد املای فارسی در حالت عمومی باقی می‌ماند. خروجی واژه‌نامهٔ شخصی و تبدیل‌های داخلی هم از پیشنهادهای اشتباه محافظت می‌شود.

خط زیر واژه فقط همان تکراری را نشان می‌دهد که موتور درباره‌اش اطمینان کمتری داشته است. اطلاعات هر نتیجه مستقل است و در حالت خودکار و پردازش دوباره جابه‌جا نمی‌شود. اگر ویرایش یا پاک‌سازی، محل واژه را مبهم کند، علامت حذف می‌شود. این علامت تضمین خطا یا درستی نیست.

ساخت نهایی، **۷۳ آزمون بازگشتی، ۷ آزمون کارایی، ۲۲ مرحلهٔ بومی ویندوز** و کامپایل پنج ورودی آزمون موفق بودند. چهار بررسی واقعی با موتور آفلاین و مدل گرم، هشت وضعیت پیش‌نمایش و دو بررسی مستقل تصویری هم موفق‌اند. بسته‌ساز، پیوند به فایل یا پوشهٔ خارج از پروژه را رد می‌کند.

در ۱۶ اجرای آزمایشی روی دو نمونهٔ عمومی، متن راهنمای خنثی برای Small روی همان جمله کمی بهتر بود، ولی برای Large از متن راهنمای فعلی بهتر نشد. خطای جملهٔ دوزبانه همچنان زیاد است؛ این نتیجه برای تغییر پیش‌فرض یا ادعای دقت روی صدای شما کافی نیست. تنظیمات پیش‌فرض تغییر نکرده‌اند و صدای شما ضبط نشده است.

مدل‌های رایگان GLM و DeepSeek در OpenCode هر دو خطای دسترسی ۴۰۳ دادند و هیچ بررسی یا کدی تولید نکردند. کار به‌صورت محلی تکمیل شد. کلیدها، تنظیمات و ضبط‌های شخصی در بستهٔ کد قرار ندارند. میان‌بر موجود دسکتاپ به فایل اجرایی تازه‌ساخته‌شده اشاره می‌کند؛ تغییرات جدید هنوز به گیت‌هاب ارسال نشده‌اند و رایانه خاموش نمی‌شود.

Reports: [verification evidence](verification/argon-followup/), [source fingerprint](verification/argon-followup/source-version.json).