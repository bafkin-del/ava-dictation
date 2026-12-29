# Ava 0.9.0-beta.1 verification

**29 December 2026 · Windows 11 x64, build 26300 · Intel Core i5-10400F · NVIDIA RTX 2060**

The final local runs recorded **361 passing checks** on one PC. The count includes repetitions across configurations. See [how to repeat the checks](RELEASE-CHECKS.md), [setup](SETUP.md) and [the five-minute field test](beta/TESTING.md).

## Results

| Area | Passes | Coverage |
|---|---:|---|
| Application | 220 | Core 21, interface 123, performance 7, self-tests 23, speech 16 and wording 30 |
| Offline dictation | 34 | Offline smoke tests 8, GPU worker 14 and CPU worker 12 |
| Installation | 61 | Local cache 29, online 22, installed copies 6 and packaged installer 4 |
| Benchmarks and voice data tools | 22 | Benchmark and draft modes 7, intake 6 and suggested cuts 9 |
| Editing and import | 24 | Spelling editor 18, preview 3 and recording versus WAV import 3 |

The desktop tests used public speech and controlled examples. A separate three-second microphone check detected a signal and stopped capture. Audio stayed in memory and was discarded without transcription or upload.

- **Installation.** The online test fetched the CPU runtime and Small. The local-cache test covered Small, Large Turbo and Givia. A separate test called the packaged installer's installation routine in a fresh directory with Small and Givia. Ava selected Small on first launch, returned to Small for English and transcribed a public clip. The installed CPU engine also decoded a Persian sample with Givia in the cache test.
- **Recognition.** Both CPU and GPU workers matched the cold transcript on the public test clip, passed three consecutive single-insertion checks and unloaded after two real minutes of inactivity. Tests also covered cancellation, model changes and process cleanup. The installer provides the CPU path. The GPU runs used a separate CUDA 11.8 environment.
- **Responsiveness.** Large Turbo took 29.2–29.4 seconds on two cold CPU runs and 30.5–30.9 seconds on two reused CPU runs on the short mixed-language sample. Small took 7.3 seconds on a reused CPU worker. In a separate GPU interaction run with 12 observations, review took 1.79–4.13 seconds on six cold starts, 2.42 seconds at worker startup and 0.47–0.69 seconds on five reuses. These measurements depend on the clip and hardware.
- **Build.** A clean local copy compiled the app, all eight test entry points, benchmark, installer and installer test harness. Core checks also passed with a 194-character output path. The local checks verified the embedded application and notices. The [Windows workflow](../.github/workflows/build.yml) still needs a hosted run.

## What remains uncertain

An earlier CPU insertion test found extra characters in the selected test field. The cause was unresolved. The isolated test field now blocks unrelated keyboard, paste and input-method events while waiting for recognition. The final runs checked the exact contents and number of changes, including 15 consecutive bilingual insertions in the offline suite. They used a controlled field and isolated insertion transport. **Clipboard insertion into third-party apps still needs hands-on testing.** Start in an empty document and keep the field focused. Turn off automatic insertion to review first.

Windows 10, a second physical PC, a clean Windows profile and live cloud providers remain unverified. Cloud responses in the automated checks were simulated. The installer is unsigned. The [word accuracy tables](beta/BENCHMARKS.md) summarize earlier public-data evaluations. This run did not repeat the full accuracy benchmark or evaluate personal recordings.

## خلاصهٔ فارسی

در ویندوز ۱۱ روی یک رایانه، ۳۶۱ بررسی با موفقیت انجام شد. بعضی آزمون‌ها در چند پیکربندی تکرار شدند. آزمایش سه‌ثانیه‌ای میکروفون فقط وجود سیگنال را بررسی کرد و صدایی ذخیره یا ارسال نشد.

در یکی از آزمون‌های اولیه، نویسه‌های اضافه در کادر آزمایش دیده شد. علت قطعی روشن نیست. آزمون‌های نهایی در محیط کنترل‌شده موفق بودند. درج در برنامه‌های دیگر و عملکرد روی ویندوز ۱۰ هنوز به بررسی عملی نیاز دارند. برای شروع، [راهنمای آزمون کوتاه](beta/TESTING.md) را بخوانید.
