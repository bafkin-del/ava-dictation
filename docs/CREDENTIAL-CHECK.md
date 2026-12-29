# Release privacy checks · بررسی حریم خصوصی انتشار

For the beta, I checked the candidate files and the existing Git snapshot for common OpenAI, Google, GitHub, Hugging Face and AWS credentials, private key headers, embedded credential assignments, machine-specific paths and unexpected package files. I excluded internal reviews that referenced local working directories. The release scan checks the committed source archive again and compares it with the Git tree. These checks cover known patterns and cannot establish that every kind of sensitive material is absent.

The app reads API keys for optional providers at runtime. Environment variable names and dummy credentials used in tests are expected. Never commit a key value, saved preferences, a recovery note, an audio fixture, personal training data or a local installation. Inspect screenshots and issue attachments separately. Avoid posting secrets to bug reports.

[Beta checks](BETA-VERIFICATION.md) · [Instructions for maintainers](PUBLISHING.md) · [Historical scan](verification/accuracy-upgrade/credential-scan.txt)

فایل‌های انتشار و نسخهٔ قبلی مخزن برای الگوهای شناخته‌شدهٔ کلیدهای دسترسی و مسیرهای شخصی بررسی شده‌اند. این بررسی تضمین نمی‌کند که همهٔ اطلاعات حساس شناسایی شده‌اند. پیش از ارسال گزارش یا تصویر، اطلاعات خصوصی، کلیدها، یادداشت‌ها و صدای ضبط‌شده را حذف کنید.
