# GitHub preparation / آماده‌سازی برای گیت‌هاب

The source folder is prepared locally. Nothing has been uploaded. The local GitHub CLI was signed out during preparation. No application source license has been chosen; choose one before advertising the project as open source. Start with a private repository if you want to decide later.

پوشهٔ کد برای انتشار آماده شده، اما چیزی بارگذاری نشده است. ابزار GitHub هنگام بررسی وارد حساب نبود. مجوز متن‌باز کد هم هنوز انتخاب نشده؛ می‌توانید ابتدا مخزن خصوصی بسازید و بعد دربارهٔ مجوز تصمیم بگیرید.

Suggested repository name: `ava-dictation`.

Suggested description: **Offline Persian and English voice dictation for Windows, with a floating editor and optional cloud providers.**

توضیح فارسی: **ابزار دیکتهٔ فارسی و انگلیسی برای ویندوز با پردازش آفلاین، پیش‌نمایش شناور و پشتیبانی اختیاری از سرویس‌های ابری.**

## Upload when ready

In PowerShell, open this source folder. The commands below are instructions for the owner, not actions already performed:

```powershell
git init -b main
git status --short
git add .
git diff --cached --stat
git diff --cached --check
git commit -m "Prepare Ava source and bilingual documentation"
gh auth login
gh repo create ava-dictation --private --source . --remote origin --push
```

If Git asks for your author identity, configure your own name and a verified or GitHub no-reply email. Never put an API key in a Git command, commit message, README, remote URL, or workflow.

Before committing, inspect staged files. `runtime/`, `models/`, compiled binaries, `.env` files, local settings, recordings, and recovery notes must stay excluded. Do not add them with `git add -f`. No `.env` file is needed to build Ava.

پیش از ثبت، فایل‌های آمادهٔ ثبت را ببینید. مدل‌ها، موتور، فایل اجرایی، فایل‌های محیطی، تنظیمات، ضبط‌ها و یادداشت بازیابی نباید وارد مخزن شوند. کلید را در دستور، متن commit، آدرس remote یا workflow قرار ندهید. برای ساخت آوا فایل `.env` لازم نیست.

## Release packaging

Keep the Git repository small. If distributing a runnable Windows package, build from the reviewed source and package the required runtime/models separately with their notices, after checking redistribution terms. The source ZIP provided here deliberately excludes those large components. A compiled source-only artifact cannot perform offline recognition until its dependencies are provisioned.

For an initial public release, include requirements, known limitations, installation steps, dependency notices, a source license chosen by the owner, and a checksum for the release archive. Do not claim recognition accuracy from the small smoke-test sample set.

برای بستهٔ اجرایی، شرایط بازتوزیع موتور و مدل‌ها و فایل‌های مجوز آن‌ها را بررسی کنید. ZIP فعلی فقط کد و مستندات است. پیش از انتشار عمومی، پیش‌نیازها، محدودیت‌ها، روش نصب، مجوز انتخابی و هش بستهٔ اجرایی را مشخص کنید.
