# Ava 0.9.0-beta.3 verification

**30 December 2026 · Windows 11 x64 build 26300 · Intel Core i5-10400F · NVIDIA RTX 2060**

The release checks covered the CPU installer and a separate development setup with GPU support. The counts below include similar assertions in different configurations. Each suite is counted once, even when repeated.

| Area | Passed | Coverage |
|---|---:|---|
| Application | 264 | Interface 167, core 21, performance 7, self-tests 23, speech 16 and wording 30 |
| Offline dictation | 39 | Windows field checks 11, CPU warm worker 13 and development GPU worker 15 |
| Setup | 67 | Online with Small 30, local cache with all three models 37 |
| Installed copies and upgrade | 13 | Two installed CPU checks with three assertions each, packaged installer 4, upgrade and cancellation 3 |
| Speech preparation tools | 15 | Input checks 6 and suggested cuts 9 |

## Slow results and changed fields

An earlier long CPU run lost its foreground target before insertion. Ava refused to paste. The previous test depended on the desktop staying untouched throughout recognition. In Beta 3, an automatic full review leaves keyboard focus where the user moved it and clears the stale destination. The note stays available for review. Opening the editor manually still allows editing.

The warm tests now use a private Windows desktop in isolated mode. The test build reads the active window on its own UI thread and writes directly into a controlled text box after checking the destination. Three consecutive results appeared exactly once each. Switching fields prevented a write to either one. Additional tests covered cancellation, changing models, closing Ava, a crashed owner and a real two-minute idle timeout.

The separate foreground suite exercised actual Windows focus, password and read-only fields, 15 consecutive bilingual insertions and a delayed result arriving after the destination changed. The new field kept focus. These isolated tests leave the system clipboard alone. They do not establish compatibility with every editor.

## Timing on this PC

With the CPU engine and a 7.19-second public mixed-language clip, Large Turbo took 30.2 and 32.1 seconds on two cold command-line runs. Reusing the loaded model took 27.0 and 28.8 seconds. A Small reuse took 7.7 seconds. Large Turbo used about 828 MiB in the warm worker. Other tests ran during some measurements. For shorter waits on similar CPUs, try **Small** first.

The development GPU setup recorded 12 English and Persian interactions. Stop to review took 1.79–3.85 seconds on six cold trials, 2.38 seconds on startup and 0.47–1.03 seconds on five reuses. Two settled three-second idle samples recorded zero repaints and zero measured CPU milliseconds. The installer ships the CPU engine.

## Setup and reruns

- An online download ended early. Setup now retries interrupted transfers up to twice from byte zero. The live Small download recovered on the third attempt. Tests also covered cancellation, exhausted retries, a bad digest, an incomplete cache and a short display at 150% scaling.
- Cached setup verified Large Turbo, Small and Givia Persian. Installed copies decoded recorded public speech using Small and Givia on CPU. The release installer provisioned Small and Givia in a disposable folder. The installed app matched the packaged build.
- Cancelling an upgrade kept the previous Beta 1 application and model intact. A full upgrade from Beta 1 retained Small and left no staging folders behind.
- A preview test initially reported an invalid Windows handle. A diagnostic run also found a shortcut collision between overlapping suites. The isolated warm test now releases its shortcuts. The handle error did not recur in two successful self-test runs with the packaged application build. Its exact cause remains unconfirmed.

## Limits

This unsigned prerelease was checked on one Windows development PC. A clean Windows installation, a physical microphone, external application clipboard paste and live cloud credentials were outside this run. Cloud responses were simulated. Development speech tools and extra models are separate from Setup. The demo uses rendered controls, simulated input and sample text. No new accuracy score was measured.

[Repeat the checks](RELEASE-CHECKS.md) · [Try your hardware](beta/TESTING.md) · [Setup](SETUP.md) · [Earlier recognition results](beta/BENCHMARKS.md)
