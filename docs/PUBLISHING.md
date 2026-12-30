# Publishing the Windows beta · انتشار نسخهٔ بتا

Release target **v0.9.0-beta.3** · **Windows x64** · **GitHub prerelease**

## Prepare the candidate

1. Match the app, installer, English and Persian READMEs and release notes to the same version. Review the intended commit and file list. Check the source archive for secrets, local paths, private data and accidental binaries.
2. Keep the runtime, trained weights, datasets, recordings, keys, settings, recovery data and test output outside the source tree. Include [LICENSE](../LICENSE), [third-party notices](../THIRD-PARTY.md), dependency notices and any applicable artwork terms.
3. Build from the reviewed checkout. Run the [release checks](RELEASE-CHECKS.md). Record the actual platform, CPU installer path, models, skipped tests, failures and reruns in [beta verification](BETA-3-VERIFICATION.md). Distinguish recorded public speech from microphone testing and simulated providers from live cloud calls.
4. Review the demo for personal details, keys, paths, unrelated windows and private speech. Confirm the settings and actions shown are available in the described configuration.

## Package the assets

Use a fresh output folder outside the checkout. After building and testing Ava, assemble the release installer and put the reviewed video alongside it. The installer embeds the app and license notices and downloads the pinned CPU engine and selected models during setup. Never upload an installed program directory.

```powershell
$release = Join-Path $env:TEMP ('Ava-beta-' + [guid]::NewGuid().ToString('N'))
$demo = Read-Host 'Full path to the reviewed Ava-demo.mp4'
.\build.cmd
if ($LASTEXITCODE -ne 0) { throw 'Application build failed' }
.\installer\package.ps1 -OutputDirectory $release -Demo $demo
Write-Output $release
```

The [packaging script](../installer/package.ps1) requires a fresh directory outside the checkout. It verifies all embedded resources against the local build and notices, copies the reviewed demo and creates the checksum file. Test that exact installer in a disposable location.

If a binary or video changes, repeat the affected checks and regenerate the hashes. Check the two filenames and complete digests against the final files.

## Review a draft release

- Target the reviewed commit with tag `v0.9.0-beta.3`. Mark the draft as a prerelease. Confirm repository visibility and the intended audience before publishing.
- Attach **AvaSetup.exe**, **Ava-demo.mp4** and **SHA256SUMS.txt**. Keep the automatic source archives separate from the installer instructions.
- Explain the unsigned installer, prerequisites, model download sizes, offline cache, optional components, privacy and limitations in English and Persian. Link [setup](SETUP.md), [testing](beta/TESTING.md) and [benchmark methods](beta/BENCHMARKS.md).
- Once published, verify the release links in both READMEs, download the assets, compare hashes and check that the video plays and the installer starts on the target platform. Report problems against the precise version and asset.

## پیش از انتشار

نسخهٔ برنامه، نصب‌کننده و راهنمای فارسی و انگلیسی را با برچسب انتشار تطبیق دهید. آزمون‌های انجام‌شده، محدودیت‌ها و موارد بررسی‌نشده را ثبت کنید. مطمئن شوید کد منبع و ویدئو عاری از اطلاعات شخصی، ضبط خصوصی، کلید سرویس‌ها و مسیرهای محلی‌اند.

نصب‌کننده، ویدئوی بازبینی‌شده و فایل هش را به پیش‌نویس نسخهٔ آزمایشی پیوست کنید. اندازهٔ مدل‌ها، نبود امضای دیجیتال، روش نصب آفلاین و پیش‌نیازها را توضیح دهید. پس از انتشار، پیوندهای هر دو راهنما، هش فایل‌ها، پخش ویدئو و اجرای نصب‌کننده را بررسی کنید.
