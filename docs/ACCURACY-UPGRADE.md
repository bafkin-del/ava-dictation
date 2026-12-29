# Ava accuracy update / به‌روزرسانی دقت آوا

Date: 2026-10-19

## Changes

- Persian number cleanup preserves ordinary conjunctions, ambiguous standalone «یک»/«نه», punctuation and separate number phrases. Valid compounds and half fractions still convert; repeated-scale phrases such as «دو هزار و سه هزار» now become `2000 و 3000`.
- The custom glossary works independently of medical mode. Disabling Persian cleanup also disables number and spoken-punctuation rewriting. Glossary replacements remain protected from later built-in passes.
- Persian and English spelling suggestions use a finite set of guarded clinical/negative contrasts. Ambiguous opposite conditions are suppressed. Punctuation stays outside a suggestion's replacement span. Suggestions still require a user choice; the guards do not cover every possible negation or clinical term.
- Microphone buffers drain in chronological ring order, including the final partial buffer. Invalid native pointers, capacity, byte counts and sample alignment are rejected before reading. Failed final drains release resources. Default pre-roll remains one second; the internal 1.5-second experiment is not a user setting or a changed default.
- **Original** shows the unedited recognition beside the editor. **Use original** supports Undo and refuses to overwrite manual edits. Raw recognition remains in memory for the session; it is not added to note recovery storage.
- Offline CLI and warm-server confidence pieces are combined into complete words. Punctuation and special tokens do not create marks. Marks now identify individual uncertain occurrences; edited or ambiguous matches are suppressed. They do not guarantee an error.
- A repeatable local benchmark validates explicit audio/reference/language inputs and reports recognition/cleanup errors, aligned boundary deletions, selected critical phrases, latency and process memory. It leaves model defaults unchanged.

## Verification

The final source builds with C#5 x64 and warnings as errors. The resumed Windows run passed **73 regression checks**, **7 performance checks**, **22 native application checkpoints**, and compilation of all five test entry points. Invalid native-buffer tests and repeated-scale number tests were captured failing before the fixes and passing after them. A restricted-sandbox preference-save failure passed with normal Windows file access; the test was preserved. C# LSP was unavailable because its installation was previously declined.

Real microphone checks in the earlier run preserved partial PCM when stopped at 350 ms and 1100 ms; audio was discarded. A 150 ms capture returned no samples during device startup, so these changes do not prove zero onset loss or improved acoustic boundaries on every microphone.

The completed [32-run public-sample comparison](MODEL-COMPARISON.md) used both installed models, four configurations and two repetitions of each of two clips. All English JFK rows had 0% lexical WER. The mixed Persian/English clip remained error-prone: Large Turbo's best WER was 66.7%, versus Small's 86.7%. The reference uses Latin English spellings; the output includes Persian transliterations and actual word errors. This is not a general accuracy estimate or a before/after recognition improvement. More varied recordings of the user's own voice are needed before changing recognition settings.

Final review, visual evidence and credential/package results are summarized in [the review](REVIEW.md). Build/test reports and the public metric CSV are under [verification](verification/accuracy-upgrade/). No live cloud provider call was needed. No personal settings or model defaults were changed, and this update has not been committed or pushed.

## فارسی

اصلاحات شامل حفظ «و»، نفی، نشانه‌گذاری و عددهای جداگانه در پاک‌سازی فارسی است. «دو هزار و سه هزار» اکنون به `2000 و 3000` تبدیل می‌شود، نه دو مقدار اشتباه. واژه‌نامهٔ شخصی مستقل از حالت پزشکی است و خاموش‌کردن پاک‌سازی، بازنویسی عدد و نشانه‌گذاری گفتاری را هم متوقف می‌کند.

پیشنهادهای املایی از یک فهرست محدود برای محافظت از واژه‌های منفی و متضاد استفاده می‌کنند و بدون انتخاب کاربر اعمال نمی‌شوند. ترتیب بافرهای ضبط و تخلیهٔ آخرین بخش صدا اصلاح شده و دادهٔ نامعتبر میکروفن پیش از خواندن رد می‌شود. زمان‌های پیش‌فرض تشخیص سکوت و مدل انتخابی تغییر نکرده‌اند.

دکمهٔ **Original** متن اصلی را کنار نسخهٔ ویرایش‌شده نشان می‌دهد. **Use original** قابل برگشت است و نوشتهٔ دستی را جایگزین نمی‌کند. خط زیر واژه‌ها نشانهٔ احتمال کمترِ موتور است و فقط همان تکرار نامطمئن را دربر می‌گیرد و اگر محل آن مبهم شود حذف می‌شود؛ تضمین خطا یا درستی نیست.

ساخت نهایی، **۷۳ آزمون بازگشتی، ۷ آزمون کارایی، ۲۲ مرحلهٔ بومی ویندوز** و کامپایل هر پنج ورودی آزمون موفق بودند. خطای ذخیرهٔ تنظیمات در محیط محدود با دسترسی عادی ویندوز برطرف شد؛ آزمون حذف یا ضعیف نشد. این بررسی با درخواست واقعی به سرویس ابری انجام نشده است.

مقایسهٔ دو مدل روی دو نمونهٔ عمومی در۳۲ اجرا کامل شد. خطای واژهٔ نمونهٔ انگلیسی صفر بود، اما جملهٔ ترکیبی فارسی و انگلیسی همچنان خطای زیادی داشت: بهترین نتیجهٔ Large Turbo برابر۶۶٫۷٪ و Small برابر۸۶٫۷٪ خطای واژه بود. بخشی از اختلاف به لاتین‌بودن واژه‌های مرجع و فارسی‌نویسی آن‌ها در خروجی مربوط است و بخشی خطای واقعی تشخیص است. از این دو نمونه نمی‌توان افزایش دقت عمومی یا عملکرد روی صدای خود کاربر را نتیجه گرفت.

تنظیمات شخصی و مدل پیش‌فرض دست‌نخورده‌اند. تغییرات جدید هنوز commit یا به گیت‌هاب ارسال نشده‌اند. نتایج کامل، محدودیت‌ها و روش اجرای دوباره در سندهای پیوندشده آمده‌اند.
The [Argon follow-up](ARGON-FOLLOWUP.md) adds mode-aware medical suggestions, per-result occurrence marks, opt-in prompt experiments and export-link protection. It records the additional 16 public-sample comparisons and current checks.
