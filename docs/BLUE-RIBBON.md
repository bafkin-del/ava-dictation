# Ava 0.9.0-beta.3 for Windows

The floating bar follows the light or dark theme. The blue آ mark and the waveform stand out against a neutral surface. The compact windows use translucent layers and a soft rim. The full editor stays opaque. Windows high contrast and disabled transparency both give the bar a solid background.

![Light bar with an English note](images/glass-light.png)

![Floating bar with a sample Persian note and a text field destination](images/glass-dark.png)

## Dictate and review

1. Place the cursor in a text field. Choose **FA** or **EN** for speech. To change the interface language separately, open **Settings → Appearance**.
2. Press **Ctrl+Space** or click the microphone. Press the shortcut again to finish. The main button also lets you stop recording or cancel transcription.
3. By default, Ava tries to insert the result in the original field. To review first, turn off automatic insertion in **Settings → Notes**.
4. A short note that fits can appear above the bar. Use **Copy**, select the text to edit it or check the destination on the action button before inserting. If focus has changed, Ava keeps the note available for review. Select the intended field again before inserting.
5. For longer notes, flagged words, comparisons and Notes only mode, use the full editor. **Ctrl+Shift+O** shows the original beside the current text. Review names and numbers before inserting.

![Recording settings in dark mode](images/glass-settings.png)

## Fit the bar to your desktop

Drag the bar to move it. Ava remembers the position of the bar and the mini microphone separately. In **Settings → Appearance**, choose light, dark or the Windows theme. Windows high contrast takes priority. **Reduce motion** turns off the moving meter and makes control transitions instant. In the regular mode, buttons compress in place. The FA and EN selection follows the active language, the microphone changes into a stop icon, and a second input reverses an unfinished transition. Drag the Settings heading to move the window. Use the close button or Escape to cancel.

## راهنمای نوار شناور

نشانگر را در کادر دلخواه بگذارید و زبان گفتار را با **FA** یا **EN** انتخاب کنید. برای شروع و پایان ضبط، **Ctrl+Space** را بزنید. برای بازبینی پیش از درج، در تنظیمات یادداشت‌ها درج خودکار را خاموش کنید.

برای ویرایش یادداشت کوتاه، روی متن بالای نوار کلیک کنید. پیش از درج، مقصد را روی دکمهٔ درج بررسی کنید. اگر کادر فعال عوض شده است، دوباره کادر دلخواه را انتخاب کنید. در ویرایشگر با **Ctrl+Shift+O** متن اصلی را کنار متن ویرایش‌شده ببینید.

در تنظیمات ظاهر می‌توانید حالت روشن یا تیره را انتخاب کنید. گزینهٔ کاهش حرکت، جابه‌جایی نشانگر زبان و پویانمایی دکمه‌ها را متوقف می‌کند.

## Beta 3 verification

| Local check | Passed |
| --- | ---: |
| Interface, including 44 floating bar and dialog checks | 167 |
| Core | 21 |
| Performance | 7 |
| Packaged installer and installed CPU smoke tests | 4 |

The UI tests cover rapid reversal, reduced motion, theme changes, closing without saving, keyboard feedback and both reading directions. The installer check used a local model cache. The installed Small model decoded public English speech. The preview video uses rendered controls, sample text and simulated input. This build has no new accuracy measurement.

## Previous beta 2 results

The screenshots show real controls with sample content. The [first public beta report](BETA-VERIFICATION.md) describes the earlier build. See the [setup guide](SETUP.md) for build instructions.

On the Windows development machine, the beta 2 test build passed 271 checks across the following suites.

| Suite | Passed |
| --- | ---: |
| Core | 21 |
| Interface, including 27 floating bar checks | 150 |
| Performance | 7 |
| Application self-test | 23 |
| Offline transcription and field selection | 10 |
| Warm worker | 14 |
| Speech tools | 16 |
| Wording and corrections | 30 |

The interface tests cover English and Persian layouts at widths of 360, 450, 535 and 656 pixels, contrast, reduced motion, moving the strip to fit the screen and preserving edits. Field tests cover changed destinations, password and read-only controls, double clicks and 15 consecutive bilingual insertions.

The 12 interaction measurements used two public clips and the development GPU runtime on one machine. The median time to show recording was 21 ms. From stop to displaying the review, the median was 2.01 seconds with a cold model (six trials) and 0.61 seconds with a reused model (five trials). One additional measurement started the background worker. CPU performance varies. The Windows installer ships the CPU version.

The installer tests used a local cache for Large Turbo, Small and Givia. A separate installation from the packaged installer used Small and Givia and transcribed a public clip on the CPU. All 15 speech preparation tests passed, including M4A conversion. These checks used public or synthetic inputs, isolated fields and simulated cloud responses. They do not measure microphone quality, recognition accuracy or compatibility with every third-party application.
