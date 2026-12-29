# Offline accuracy benchmark / سنجش دقت آفلاین

To measure Ava Combined, use a manifest of Persian-led mono 16 kHz PCM16 WAV files and the following command from the project folder. Use a fresh output directory for each run.

~~~powershell
.\tests\benchmark.ps1 -Manifest .\samples.csv -Models offline-combined -Configurations warm-example -Repeats 1 -OutputDirectory "$env:TEMP\Ava-combined-check"
~~~

The combined benchmark requires Persian input and the bilingual example prompt. Each timed request includes Conversation, the separate Lombalo file worker and merging. Its worker memory field tracks the Whisper worker only. Both passes must return speech for a valid measurement. The desktop app can fall back to the first reading if the second pass fails. Processed word edits include Tidy without medical substitutions or glossary entries. For Combined this includes the English spelling list in MixedSpellings.cs and Persian adverb marking. These rules change the text in Review. They do not alter the scoring function. To compare versions, keep the same manifest and record the application build. The latency column excludes formatting and scoring.


Run the same reviewed recordings and references through both installed models before changing Ava's defaults. The benchmark reads local files, invokes the installed engine and loopback worker, and does not call a cloud service or change settings. Use a private output folder outside the repository. Reports contain sample filenames and metrics, so review them before sharing.

Create a UTF-8 CSV manifest. Paths are relative to that manifest unless absolute. Each reference is a manually checked UTF-8 text file containing exactly what was spoken, with the intended punctuation and spelling. Use 16 kHz, mono, 16-bit PCM WAV files. `Critical` is optional: separate reference words or phrases with `|`; include the complete negation, number or unit phrase you want checked. Missing files, empty references, unsupported WAV formats, unknown languages and critical phrases absent from the reference fail validation.

```csv
Audio,Reference,Language,Critical
quiet-fa.wav,quiet-fa.ref.txt,fa,ندارد|۱۵ میلی‌گرم
bilingual-en.wav,bilingual-en.ref.txt,en,not reactive|15 mg
```

Run from the Ava folder in PowerShell:

```powershell
.\tests\benchmark.ps1 -SelfTest
.\tests\benchmark.ps1 -Manifest 'D:\AvaSamples\manifest.csv' -ValidateOnly
.\tests\benchmark.ps1 -Manifest 'D:\AvaSamples\manifest.csv' -OutputDirectory 'D:\AvaResults\run-01'
```

For a shorter comparison:

```powershell
.\tests\benchmark.ps1 -Manifest 'D:\AvaSamples\manifest.csv' -OutputDirectory 'D:\AvaResults\small-01' -Models offline-small -Configurations cli-greedy,cli-beam5-prompt -Repeats 2 -TimeoutSeconds 180
```

The default matrix uses the installed Small Q5_1 and Large Turbo Q5_0 models. Each CLI run starts a fresh process, uses four threads and either beam/best-of 1 or 5, temperature zero and disabled temperature fallback. Each has an unprompted and prompted variant; the prompt is Ava's current language instruction with empty vocabulary. The warm variant calls Ava's actual worker with its production beam/best-of 5 and prompt behavior, including production fallback behavior. It runs the first request as `warm-startup`, then subsequent requests as `warm-reuse`. These are operational comparisons, not a controlled claim that decoding alone caused a difference. No model defaults are changed. Use at least two repetitions, compare identical corpora and keep other GPU work steady.

`accuracy.csv` records:

- Raw and processed lexical WER/CER, plus edit counts and reference lengths for weighted aggregation. Lexical normalization unifies Arabic/Persian ی and ک, digit forms, case and whitespace, removes punctuation/symbols and treats ZWNJ as a space. CER includes normalized spaces. Processing uses Ava's Persian tidy option with medical terms disabled and no custom glossary.
- Processed orthographic WER/CER with ZWNJ retained. This isolates spacing differences more closely; it is not a separate acoustic measurement.
- `punctuation_bag_f1`, a count-based punctuation F1 that ignores punctuation position. It is blank when both strings contain no punctuation.
- Raw and processed critical phrase recall, using whole tokens and occurrence counts. Character/digit variants are unified; decimal separators, numeric signs, percent symbols, unit slashes and letter case are retained. This measures the listed reference phrases, not all clinical safety properties or false additions. It is blank when no phrases were specified.
- First/last reference token deletion indicators from minimum-edit word alignment. Substitutions are separate from deletions; ambiguous alignments can differ, and this is evidence to inspect, not proof that recording clipped audio.
- End-to-end latency, audio duration and real-time factor. CLI latency includes process/model startup; warm startup includes model load. File preparation is outside CLI timing. Worker and benchmark-host **lifetime** peak working sets are separate columns; a reused worker's peak spans preceding calls. Missing memory data stays blank. GPU memory is not measured.

Ctrl+C or a per-request timeout cancels recognition and releases the benchmark's worker. Completed CSV rows remain for inspection. Temporary manifest, CLI arguments, CLI transcript and benchmark executable are removed on normal completion, cancellation or handled failure. Abrupt termination or power loss can leave temporary files. No recordings are copied into the repository, and transcripts are not included in the CSV.

## فارسی

پیش از تغییر مدل یا تنظیمات پیش‌فرض، چند ضبط ثابت و متن مرجعِ بازبینی‌شده را با هر دو مدل مقایسه کنید. فایل‌های صوتی باید WAV با نرخ ۱۶ کیلوهرتز، تک‌کاناله و PCM شانزده‌بیتی باشند. در فایل CSV، زبان را برای هر نمونه صریحاً `fa` یا `en` بنویسید. متن مرجع باید دقیقاً همان گفتار، با املاء و نشانه‌گذاری موردنظر باشد. ستون اختیاری `Critical` عبارت‌های حساس مانند «ندارد» یا «۱۵ میلی‌گرم» را با جداکنندهٔ `|` مشخص می‌کند.

ابتدا فرمان `-SelfTest` و سپس `-ValidateOnly` بالا را اجرا کنید. اجرای اصلی نتیجه را در `accuracy.csv` می‌نویسد. پوشهٔ خروجی را بیرون از مخزن انتخاب کنید؛ گزارش شامل نام فایل‌هاست و باید پیش از اشتراک‌گذاری بازبینی شود. این ابزار فقط موتور محلی و سرویس داخلی همین رایانه را به کار می‌گیرد و تنظیمات آوا را تغییر نمی‌دهد.

گزارش خطای واژه و نویسه را پیش و پس از پاک‌سازی متن مقایسه می‌کند. معیار املایی نیم‌فاصله را نگه می‌دارد. امتیاز نشانه‌گذاری فقط تعداد علائم را مقایسه می‌کند و محل آن‌ها را نمی‌سنجد. معیار عبارت‌های حساس فقط عبارت‌های مشخص‌شده را بررسی می‌کند؛ تضمینِ حفظ همهٔ نفی‌ها یا مقادیر پزشکی نیست. حذف واژهٔ ابتدا یا انتها از هم‌ترازی متن محاسبه می‌شود و به‌تنهایی ثابت نمی‌کند صدا بریده شده است.

زمان اجرای CLI شامل شروع پردازش و بارگذاری مدل است. اولین درخواست مدل گرم با برچسب `warm-startup` و درخواست‌های بعدی با `warm-reuse` ثبت می‌شوند. حافظهٔ گزارش‌شده اوج مصرف فرایند از زمان شروع آن است؛ مصرف GPU اندازه‌گیری نمی‌شود. روش گرم از تنظیمات واقعی آوا استفاده می‌کند، بنابراین با آزمایش CLI که بازگشت دمایی را خاموش کرده یکسان نیست. برای نتیجهٔ قابل اتکا همان مجموعهٔ صوتی را چند بار اجرا کنید و بار کاری GPU را ثابت نگه دارید.

با Ctrl+C یا رسیدن به مهلت هر درخواست، اجرا متوقف و پردازش‌های متعلق به بنچمارک آزاد می‌شوند. ردیف‌های تکمیل‌شدهٔ گزارش باقی می‌مانند. فایل‌های موقت در پایان عادی یا خطای مدیریت‌شده پاک می‌شوند؛ قطع برق یا بستن اجباری ممکن است فایل موقت باقی بگذارد. کلیدها و تنظیمات شخصی خوانده نمی‌شوند و فایل صوتی در گزارش کپی نمی‌شود.

## Optional prompt ablations

`cli-beam5-neutral` and `cli-beam5-bilingual` change only the Persian prompt in the test runner. `cli-beam5` is the no-prompt control, and `cli-beam5-prompt` uses the production prompt. These additional configurations are not in the default matrix and do not change application settings. English retains its existing instruction in both experimental prompted configurations.

```powershell
.\tests\Benchmark.ps1 -Manifest 'D:\AvaSamples\manifest.csv' -OutputDirectory 'D:\AvaResults\prompts-01' -Configurations cli-beam5,cli-beam5-prompt,cli-beam5-neutral,cli-beam5-bilingual -Repeats 2
```

نتایج این مقایسه فقط برای آزمودن متن راهنماست و تنظیمات برنامه را تغییر نمی‌دهد. نمونه‌های بیشتر و تکرارهای کافی برای تصمیم‌گیری لازم‌اند؛ [نتیجهٔ اولیه](ARGON-FOLLOWUP.md) بر پایهٔ فقط دو نمونه است.
## Compare live drafts with finalized speech

Use short clips and the same manual references for both stages. This command measures the last nonempty draft emitted before the worker finalizes the clip, then scores the final TinyASR transcript from the same session.

```powershell
.\tests\benchmark.ps1 -Manifest 'D:\AvaSamples\manifest.csv' -OutputDirectory 'D:\AvaResults\draft-01' -Models tiny -Configurations tiny-stream -StreamBufferMs 500 -MeasureDraft -Repeats 1
```

- The default test cadence is 100 ms for compatibility. Use 500 ms to reproduce the app's default buffer. The other supported cadence is 200 ms. Each setting controls how many audio samples arrive in a callback. Replay runs as fast as the machine allows.
- With `-MeasureDraft`, pair the `tiny-draft` and `tiny-stream` rows by sample, model and repetition. Score each separately. Never add their word counts together. The columns are unchanged. A `tiny-file` run adds no draft row.
- Use `raw_word_edits` for the text in the draft. The last callback can miss the end of the recording or revise earlier words. A clip with no draft counts every reference word as a deletion. Ava retains a rolling window of up to 30 committed words plus pending words, so use short notes to limit clipping.
- `first_draft_compute_seconds` is the elapsed processing time to the first nonempty draft. In a draft row, `latency_seconds` measures time to the last nonempty update. Both are zero when no draft appears. The stream row measures the whole recognition run. These figures exclude capture, scheduling and screen refresh. The preview may skip intermediate callbacks.
- With Whisper selected, the preview and the final transcript use different engines. Compare the Whisper result in a separate run if you need that final accuracy.

برای سنجش پیش‌نویس زنده، گزینهٔ `-MeasureDraft` را همراه با `tiny-stream` به کار ببرید. ردیف `tiny-draft` آخرین متن غیرخالی پیش از پایان ضبط است. ردیف `tiny-stream` متن نهایی همان اجراست. امتیازها را جداگانه حساب کنید. برای بازسازی تنظیم پیش‌فرض برنامه از `-StreamBufferMs 500` استفاده کنید.
