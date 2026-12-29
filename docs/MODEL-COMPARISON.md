# Ava local model comparison / مقایسهٔ محلی مدل‌های آوا

Measured on 2026-10-19 with the installed RTX 2060. The complete matrix contains **32 successful rows**: two public recordings, two installed models, four configurations and two repetitions. Execution took 52.87 seconds. Metric self-tests, input validation, matrix completeness and worker cleanup passed. No settings or production defaults changed. These rows were recorded before the final repeated-scale parser and native-buffer validation fixes; recognition parameters, models and runtime were unchanged. Neither clip contains a repeated-scale number phrase. Final source tests ran after those fixes.

Inputs: 11-second English JFK recording and a 7.177-second Persian/English code-switching recording. VLC, already installed, converted the latter from MP3 to 16 kHz mono 16-bit PCM WAV offline. References are the existing JFK text and public dataset transcript, not model-generated references. The dataset uses Latin spellings for English words inside Persian sentences. Models are Small Q5_1 and Large v3 Turbo Q5_0.

All 16 JFK rows had **0% lexical WER** before and after text processing. The selected critical tokens `not` and `country` were preserved in those rows. This is one familiar short clip, not a general accuracy estimate.

The mixed-language sample remains difficult. Results below are averages of two repetitions of that sample only. Raw and processed WER were identical. Lower WER is better; 0% is a perfect match to this reference.

| Model | Configuration | WER | CER | Mean latency |
| --- | --- | ---: | ---: | ---: |
| Small | CLI greedy | 86.7% | 49.4% | 0.99 s |
| Small | CLI beam 5 | 86.7% | 48.2% | 1.24 s |
| Small | CLI beam 5 + prompt | 93.3% | 47.0% | 1.03 s |
| Small | Warm beam 5 | 93.3% | 47.0% | 1.07 s |
| Large Turbo | CLI greedy | 73.3% | 39.8% | 1.33 s |
| Large Turbo | CLI beam 5 | 73.3% | 38.6% | 1.47 s |
| Large Turbo | CLI beam 5 + prompt | 66.7% | 37.3% | 2.15 s |
| Large Turbo | Warm beam 5 | 66.7% | 37.3% | 0.55 s |

One additional public transcript inspection confirmed that English terms were rendered in Persian script and several Persian words were also misrecognized. For example, reference `saving money` became `سیوینگ مانی`, and `budget` became `باجات`. Thus strict mixed-script WER counts both spelling/transliteration differences and actual recognition errors. All mixed-sample rows scored 0 recall for the three exact Latin reference phrases `saving money`, `budget`, `impulse`. This does not mean every concept or word was absent acoustically. It does show that these configurations did not preserve the required Latin spellings.

Warm latency above measures reuse: each worker had already processed JFK. First warm requests, including model startup, took 1.04 s for Small and 1.69 s for Large Turbo; the second JFK requests took 0.294 s and 0.394 s. CLI rows start a new process each time and include model loading; the first CLI calls took 7.12 s and 6.07 s, showing that cache/startup conditions affect latency. CLI decoding disabled temperature fallback, whereas warm inference used Ava's production behavior, so this is an operational comparison rather than a controlled decoding-only experiment.

Device GPU memory snapshots were 451 MiB before and 450 MiB after the matrix. These are whole-device snapshots, **not per-model VRAM peaks**. CSV worker-memory columns are process lifetime CPU working-set peaks. GPU peak memory was not measured. No speech worker remained after completion.

On these samples Large Turbo handled the bilingual sentence better, but errors remain substantial and the result does not establish accuracy on the user's voice, quiet boundaries, medical vocabulary or numbers. More varied, reviewed recordings are needed before changing defaults or claiming a general improvement. This benchmark uses prerecorded audio and does not test microphone capture or prove that clipping was fixed.

Evidence: `accuracy.csv`, `mixed-summary.csv`, `verification.txt`, `run.log`, `source-input-sha256.csv`, GPU snapshots and the single public diagnostic transcript. CSV SHA-256: `7D315B2E2B90260BEF326368A6CB105A3EE2B942C377722BA8FC4057F3101F55`.

## فارسی

مقایسه روی RTX 2060 و با فایل‌های محلی انجام شد: **۳۲ اجرای موفق** شامل دو نمونهٔ عمومی، دو مدل، چهار حالت و دو تکرار. کل ماتریس ۵۲٫۸۷ ثانیه طول کشید. آزمون معیارها، اعتبارسنجی ورودی‌ها، کامل‌بودن نتایج و بسته‌شدن پردازش‌ها تأیید شد. هیچ تنظیم یا مدل پیش‌فرضی تغییر نکرد. ردیف‌های اندازه‌گیری پیش از اصلاح نهاییِ عددهای با مقیاس تکراری و اعتبارسنجی بافر ثبت شدند؛ پارامترهای تشخیص، مدل‌ها و موتور ثابت بودند. هیچ‌یک از این دو قطعه عبارت عددی با مقیاس تکراری ندارد و آزمون‌های کد نهایی پس از آن اصلاحات اجرا شدند.

نمونهٔ انگلیسی JFK در هر ۱۶ اجرا خطای واژهٔ صفر داشت و واژه‌های حساس انتخاب‌شدهٔ `not` و `country` حفظ شدند. این نتیجه فقط دربارهٔ همین قطعهٔ کوتاه است.

در نمونهٔ فارسی و انگلیسیِ ترکیبی، مدل Large Turbo بهتر از Small بود، اما خطا همچنان زیاد است. جدول بالا میانگین دو اجرای همین نمونه را نشان می‌دهد: بهترین خطای واژه برای Large Turbo برابر ۶۶٫۷٪ و برای Small برابر ۸۶٫۷٪ بود. پاک‌سازی متن نرخ خطای واژه را در این نمونه عوض نکرد.

بخشی از خطا از تفاوت خط می‌آید: مرجع، اصطلاحات انگلیسی را با حروف لاتین نوشته است، ولی مدل مثلاً `saving money` را «سیوینگ مانی» نوشته است. چند واژهٔ فارسی هم واقعاً اشتباه تشخیص داده شدند. هیچ‌یک از حالت‌ها سه عبارت انگلیسیِ انتخاب‌شده را دقیقاً با املای لاتین مرجع حفظ نکردند. بنابراین نتیجه را نباید به معنای حذف کامل مفهوم یا همهٔ کلمات دانست، ولی حفظ املای موردنیاز هم موفق نبود.

برای همین جملهٔ ترکیبی، میانگین زمان مدل گرم Large Turbo حدود ۰٫۵۵ ثانیه و Small حدود ۱٫۰۷ ثانیه بود. مدل‌ها پیش از آن فایل JFK را پردازش کرده بودند. اولین درخواستِ شامل بارگذاری مدل گرم، به‌ترتیب ۱٫۶۹ و ۱٫۰۴ ثانیه طول کشید. شرایط کش و بارگذاری بر زمان مؤثر است؛ حالت CLI و حالت گرم نیز دقیقاً یک تنظیم بازگشت دمایی ندارند.

حافظهٔ کل دستگاه GPU پیش از ماتریس ۴۵۱ و پس از آن ۴۵۰ مگابایت بود. این دو عدد، اوج مصرف GPU هر مدل نیستند؛ آن معیار اندازه‌گیری نشد. پس از پایان، هیچ پردازش تشخیص گفتاری باقی نماند.

این آزمایش محدود نشان می‌دهد Large Turbo در همین جملهٔ دوزبانه بهتر بود، ولی برای ادعای افزایش دقت عمومی یا تغییر تنظیمات، نمونه‌های متنوع‌تر و بازبینی‌شده لازم است. صدای خود کاربر، نفی‌های پزشکی، اعداد، گفتار آرام و ضبط میکروفن در این مجموعه آزمایش نشده‌اند. نتایج کامل در `accuracy.csv` و کنترل‌های اجرا در `verification.txt` قرار دارند.
