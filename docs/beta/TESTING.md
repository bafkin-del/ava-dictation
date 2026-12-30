# Try Ava on your PC · آزمون آوا روی رایانهٔ شما

[Install the beta](../SETUP.md) · [Existing checks](../BETA-3-VERIFICATION.md) · [Known issues](../../README.md#privacy-and-known-issues) · [Report an issue](https://github.com/bafkin-del/ava-dictation/issues/new?template=bug-report.md)

A short recording in your own voice helps test recognition, shortcuts and insertion on hardware other than the development PC. **Use fictional text. Keep your recordings on your PC.** Reports in English or Persian are welcome.

## Five-minute test

1. **Check the setup.** Launch Ava as a regular user. Press **Alt+S → Speech**. Confirm **Offline (this PC)**, the installed model and your language. Under **Recording**, check your microphone level. Note the Windows version, CPU, RAM, input type and display scale. You can disconnect from the network after setup.
2. **Listen for missing words.** Under **Notes**, switch off automatic insertion. Use **Ctrl+Space** to start and stop. Try the lines below at a normal pace. Use FA for the mixed line. Preserve the first result before editing so you can check first and last words, numbers, negatives and English spellings.
3. **Review and edit.** Expand the note, edit one word and press **Ctrl+Shift+O**. Confirm the original stays unchanged. Collapse and reopen the editor. Check cursor placement, reading direction and whether the edit survived.
4. **Try insertion.** Use a blank Notepad document. Insertion replaces the clipboard. Enable automatic insertion, keep the same empty field focused and dictate one sentence. Look for missing or duplicated text. Then switch between two empty documents during a second recording and check where the result goes. Report any insertion into the wrong document.
5. **Restore your preferences.** Turn automatic insertion and warming back to your preferred settings. Clear any sample note you no longer want. If a check fails, record the exact action and the code under **Settings → Diagnostics**.

| Language | Original practice line | Check |
|---|---|---|
| EN | Please move the meeting to Thursday, not Tuesday. | Both days and the negative |
| FA | فردا ساعت ده جلسه نداریم، لطفاً به سارا خبر بده. | Time, negation, name |
| FA + EN | لطفاً فایل گزارش رو توی GitHub بذار و لینک رو توی Slack بفرست. | Script, spelling, spacing and text direction |

These are prompts to read aloud. The public benchmark uses separate recordings. A different punctuation choice alone need not signal a recognition problem.

## Optional timing and display checks

- Enable **Keep model warm** under **Speech**. Exit Ava completely and reopen it. Record the same short line three times, with brief gaps. Measure from **Stop** to the first complete result for each trial. Record the length of the spoken phrase separately. Report the first run and both repeats, including any failed attempts.
- Try **Small** and **Large Turbo** if both are installed. Keep the microphone, phrase, distance and language the same. Note whether the laptop is on battery. Setup uses CPU inference even on a PC with a separate GPU.
- If available, try a headset, a noisy room, a second monitor or 125–200% scaling. Change one thing at a time. Check button labels, keyboard navigation, right-to-left text and the position of the floating toolbar after moving it.

## Send a useful report

Paste the relevant lines into a [GitHub issue](https://github.com/bafkin-del/ava-dictation/issues/new?template=bug-report.md). Review screenshots and reports first. Omit names, personal notes, recordings, keys, device identifiers, local paths and anything on the clipboard.

```text
Ava version / installer or source build:
Windows version and build / language / display scale:
CPU / RAM / GPU if present / battery or plugged in:
Microphone type / quiet or noisy room:
Model / FA or EN / Tidy / warm worker on or off:
Target app and version / automatic insertion on or off:
Steps and fictional sample:
Expected result:
Actual result / diagnostic code:
Successful attempts out of total:
Optional timing in seconds, audio / first result / repeat 1 / repeat 2:
```

## آزمون کوتاه و گزارش اشکال

برای آزمون از جمله‌های ساختگی جدول بالا استفاده کنید. ضبط صدا را نزد خودتان نگه دارید. گزارش فارسی هم پذیرفته می‌شود.

۱. با **Alt+S** تنظیمات را باز کنید. در **موتور گفتار** حالت آفلاین، مدل نصب‌شده و زبان را بررسی کنید. در بخش **ضبط صدا** میکروفون را امتحان کنید. پس از نصب می‌توانید اینترنت را قطع کنید.

۲. در **یادداشت‌ها** درج خودکار را خاموش کنید. با **Ctrl+Space** ضبط را شروع و تمام کنید. برای جملهٔ دوزبانه زبان فارسی را انتخاب کنید. ابتدا و انتهای جمله، اعداد، منفی بودن فعل و شیوهٔ نوشتن واژه‌های انگلیسی را بررسی کنید.

۳. یک واژه را ویرایش کنید. با **Ctrl+Shift+O** متن را با نسخهٔ اصلی مقایسه کنید. پنجره را ببندید و دوباره باز کنید. جای نشانگر، جهت متن و باقی ماندن ویرایش را بررسی کنید.

۴. برای آزمون درج خودکار دو سند خالی در Notepad باز کنید. این کار محتوای کلیپ‌بورد را تغییر می‌دهد. بار اول کادر را عوض نکنید. بار دوم هنگام ضبط به سند دیگر بروید. اگر متن در سند اشتباه درج شد یا تکرار شد، مراحل را بنویسید. در پایان تنظیمات قبلی خود را برگردانید.

۵. برای سنجش سرعت، نگهداری مدل در حافظه را روشن کنید، از آوا کاملاً خارج شوید و دوباره آن را اجرا کنید. یک جمله را سه بار با فاصلهٔ کوتاه بخوانید. مدت گفتار و زمان بین پایان ضبط و نمایش متن کامل را برای هر بار جداگانه بنویسید.

در [گزارش اشکال](https://github.com/bafkin-del/ava-dictation/issues/new?template=bug-report.md) نسخهٔ آوا و ویندوز، پردازنده، مقدار حافظه، نوع میکروفون، مقیاس نمایش، مدل، زبان، نام برنامهٔ مقصد، مراحل آزمون، نتیجهٔ مورد انتظار، نتیجهٔ واقعی و کد **عیب‌یابی** را ذکر کنید. اطلاعات شخصی، مسیر فایل‌ها، کلید سرویس‌ها، صدا یا متن خصوصی را منتشر نکنید.
