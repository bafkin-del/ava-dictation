# Recognition on public speech

[English overview](../../README.md) · [راهنمای فارسی](../../README.fa.md) · [Beta verification](../BETA-3-VERIFICATION.md) · [Try your hardware](TESTING.md)

The tables summarize **earlier offline tests on recorded audio**. They measure automatic word recognition before any human correction. The beta installer uses a CPU build of whisper.cpp. The earlier Whisper runs used a GPU-equipped system. For this release’s device checks, see [beta verification](../BETA-3-VERIFICATION.md).

## Models available through Setup

| Sample | Model | Clips | Reference words | Word edits | Accuracy |
|---|---|---:|---:|---:|---:|
| [LibriSpeech test-clean](https://www.openslr.org/12) | Large Turbo | 100 | 1,818 | 34 | 98.13% |
| LibriSpeech test-other | Large Turbo | 100 | 1,719 | 66 | 96.16% |
| [Neyshekar](https://huggingface.co/datasets/shekar-ai/Neyshekar) · Persian | Givia | 150 | 1,837 | 114 | 93.79% |
| [Perle](https://huggingface.co/datasets/Perle-ai/ASR_Code_Switch) · Persian and English | Givia | 248 | 3,993 | 1,206 | 69.80% |
| Same Perle clips | Givia with bilingual example | 248 | 3,993 | 1,087 | 72.78% |

All five rows use raw recognition. The last row uses **Persian Turbo · FA + EN review** with Persian selected. The example guides the model to write English words in Latin letters. These runs used the warm worker, with `warm-beam5` for the first four rows and `warm-example` for the fifth. The data here does not establish a score for Small or for Persian speech on Large Turbo.

## Separate research models

These options require additional files outside the installer. Their scores describe those configurations only. The Lombalo evaluation used a larger Persian sample than the Givia evaluation above.

| Sample | Model | Clips | Reference words | Word edits | Accuracy |
|---|---|---:|---:|---:|---:|
| Neyshekar · distinct audio | Lombalo CPU | 2,132 | 24,502 | 1,216 | 95.04% |
| Perle · same mixed sample | Ava Combined before cleanup | 248 | 3,993 | 495 | 87.60% |
| Perle · same mixed sample | Ava Combined with Tidy | 248 | 3,993 | 458 | 88.53% |

- **Lombalo** used the final Persian file decoder with cleanup off. The test split had 30 speakers and 2,149 rows. Removing 17 repeated recordings left 2,132. Another check excluded 46 sentences matching text in the local training pool and scored 95.03%. The 95% bootstrap interval on the distinct recordings was 93.85–95.77%, resampling speakers.
- **Combined** merged the Conversation and Lombalo readings. Tidy applied automatic spelling and Persian formatting rules with an empty glossary and medical replacements off. Compared with the merged reading, **53 clips improved, 21 worsened and 174 had the same edit count**. Only 67 of 248 clips had zero word edits after cleanup. The 95% bootstrap interval was 87.22–89.74%, resampling clips.
- **Script choice** remained difficult. After Tidy, 796 of 966 reference Latin-script words matched in the same clip, counting repetitions and ignoring order. There were 107 extra Latin words. The main score below accounts for word order.

## Read the data

[Download the numeric scores](benchmark-counts.csv). Each row gives the series, clip number within that series, reference word count and edit counts. For example, clip 1 in `test-clean` has 38 reference words and 2 errors. Clip 2 in `perle-combined` has 15 words, 2 errors before cleanup and 1 afterward. A blank Tidy cell means that stage is omitted. The Perle series share the same clip order. The two Neyshekar series use separate numbering.

**Word accuracy = 100 × (1 − total word edits ÷ total reference words).** Add substitutions, deletions and insertions across clips before dividing. Each clip is aligned separately. The [scorer](../ACCURACY-BENCHMARK.md) normalizes letter case, Persian and Arabic forms of ی and ک, digits and whitespace. It removes punctuation and symbols and treats the Persian half-space as a space. An English word transcribed phonetically in Persian script can still count as an error.

Run this in PowerShell from the repository root to verify the raw and Tidy totals.

```powershell
Import-Csv .\docs\beta\benchmark-counts.csv | Group-Object series | ForEach-Object {
    $rows = $_.Group
    $words = ($rows | Measure-Object reference_words -Sum).Sum
    foreach ($field in 'raw_word_edits', 'tidy_word_edits') {
        if ($rows[0].$field -eq '') { continue }
        $edits = ($rows | Measure-Object $field -Sum).Sum
        [pscustomobject]@{
            Series = $_.Name
            Stage = $field
            Clips = $rows.Count
            Words = $words
            Edits = $edits
            Accuracy = [math]::Round(100 * (1 - $edits / $words), 2)
        }
    }
} | Format-Table
```

The scores omit personal speech, live drafts, manually accepted suggestions and microphone quality. The mixed sample has been reused for development comparisons. Independence by speaker and overlap with upstream pretraining are unknown. The intervals reflect sampling variability within each test. Always check important words, especially names, doses, units and negations. [Model sources and terms](../../THIRD-PARTY.md)

## دقت تشخیص گفتار

جدول اول نتیجهٔ آزمون‌های پیشین مدل‌هایی است که با نصب‌کننده می‌گیرید. در این آزمون‌ها از فایل صوتی عمومی و رایانهٔ مجهز به کارت گرافیک استفاده شده است. برای بررسی اجرای نسخهٔ فعلی روی پردازندهٔ اصلی، [گزارش آزمون بتا](../BETA-3-VERIFICATION.md) را ببینید.

در گفتار دوزبانه، افزودن مثال به مدل Givia روی همان ۲۴۸ قطعه دقت را از ۶۹٫۸۰٪ به ۷۲٫۷۸٪ رساند. اگر متن مرجع با خط لاتین نوشته شده باشد، ثبت تلفظ انگلیسی با خط فارسی هم خطا به حساب می‌آید. اعداد ۹۵٫۰۴٪ برای فارسی و ۸۸٫۵۳٪ برای گفتار دوزبانه به مدل‌های پژوهشی جداگانهٔ جدول دوم مربوط‌اند. فایل‌های این مدل‌ها در نصب‌کننده نیستند.

برای محاسبهٔ دقت، مجموع تعداد واژه‌های حذف‌شده، افزوده‌شده و جایگزین‌شده را بر تعداد کل واژه‌های متن مرجع تقسیم می‌کنیم. حاصل را از یک کم می‌کنیم و در صد ضرب می‌کنیم. [داده‌های هر قطعه](benchmark-counts.csv) برای بازبینی محاسبات در دسترس است. این آزمون‌ها نتیجهٔ ضبط با صدای شما، کیفیت میکروفون یا دقت متن پزشکی را پیش‌بینی نمی‌کنند.
