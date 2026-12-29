# Ava speech tools

## Choosing a model

Open Settings with Alt+S and choose **Speech**. Preferences are preserved. For Persian-led recordings, keep the input language on Persian. The Persian review models open the result in Review. They route English mode to Large Turbo.

* **Lombalo · Persian CPU review** runs the Persian model in the isolated local TinyASR worker. It uses no vocabulary hints on the final pass. Live draft uses the streaming model and can change. If comparison is enabled, Ava uses the original Persian TinyASR pack for the alternative. Keep warm applies to Whisper. For the measured raw output, turn off both **Tidy Persian letters, spacing and punctuation** and **Medical terms in English** under Vocabulary and leave the glossary blank. These settings affect other models too. Existing users can keep their settings and compare the original wording in Review.
* **Ava Bilingual · FA + EN review** is the dedicated adaptation for switching between Persian and English. The model improved automatic mixed word accuracy from 72.78% to **86.08%** on the same 248 Perle clips. The [training and reproduction guide](BILINGUAL.md) explains the synthetic examples, separate public tests and optional future personal training.

* **Ava Conversation** is a separate option for everyday Persian and English. It scored 86.58% before cleanup and **87.25%** with **Vocabulary → Tidy Persian text and mark adverbs** on 248 mixed recordings. Clear the glossary and turn off medical replacements to reproduce this comparison. With the optional local model installed, **Check mixed wording** in the transcript menu offers individual edits for short Persian-led notes. [Usage, results and training record](CONVERSATION.md)

### Persian CPU evaluation

The pinned [Neyshekar](https://huggingface.co/datasets/shekar-ai/Neyshekar) test partition contains 2,149 rows from 30 speakers. Seventeen rows repeat audio. The speaker and duplicate checks cover the locally prepared training pool. The upstream model's training overlap is unknown. All word scores below use the same normalized edit-distance metric as the earlier evaluation.

| Sample | Rows | Words | Raw edits | Raw word accuracy |
|---|---:|---:|---:|---:|
| All test rows | 2,149 | 24,718 | 1,228 | 95.03% |
| Distinct recordings | 2,132 | 24,502 | 1,216 | 95.04% |
| Distinct, excluding exact sentence matches with the local Persian training pool | 2,086 | 23,934 | 1,190 | 95.03% |

The initial file decoder using 100 ms blocks and beam width four scored 94.77% on distinct audio. Twelve settings were compared on 160 additional validation clips. A two-second block and beam width twelve tied for the best validation result at 94.84%. The full test was repeated after choosing those settings. A 5,000-draw bootstrap by test speaker gave an interval of 93.85–95.77% for distinct recordings. A different speaker mix could fall below 95%. Tidy alone produced 1,272 errors on distinct clips (94.81%). Tidy plus medical changes produced 1,364 errors (94.43%). Formatting numbers as digits can differ from a correct spoken reference.

The application sends canonical audio to the local worker in the same blocks as the file benchmark. The live stream has its own decoder and the final accuracy numbers do not describe draft text. See [model and data credits](../THIRD-PARTY.md).

Open the toolbar menu with Alt+M. Choose **Speech tools**. Recording settings also contain the live, comparison and Notes only switches. Existing installs retain their model and recording choices.

- **Live draft** uses local TinyASR during offline capture. The words can change. They stay out of automatic insertion and recovery. Closing the draft, a missing pack, an overloaded queue or a language change leaves final Whisper recognition available.
- **Compare both in Review** holds the result for manual review. Use F8 and Shift+F8 for differences or uncertain words. Ctrl+F8 accepts the selected alternative. Undo fix restores it. Editing invalidates comparisons. Open the review menu to see the full second reading and play a selection. Compare original shows Whisper before cleanup.
- **Suggested spellings** accepts one source phrase = preferred spelling per line. Your existing entries open under Everyday. Choose Everyday, Software or Medical, then use the checkbox to turn that group on or off. Press Ctrl+F and Enter to search across all categories, including disabled ones. Selecting a line previews the change. Use Forget line and Save to remove it. Cancel discards all pending edits. A phrase can appear in only one category. Approve an occurrence before its spelling changes. The list is encrypted for this Windows account. The existing glossary still applies its explicit replacements automatically.
- **Notes only** prevents insertion and disables Ava's copy command. Use Ctrl+S to export. Turn off local recovery separately if required. The setting does not prevent other programs or Windows from reading visible text.
- **Microphone check** starts only when requested. Stay quiet for one second, speak for four and listen back. The meter and warnings can help adjust gain. Closing discards the test. The 100 and 200 ms capture choices keep the original half-second detector window. The optional 1.5 s lead-in can keep more background speech. The original 500 ms and 1 s remain the defaults. **Auto · Silero speech detection** uses a separate local process during Auto mode only. If that worker is unavailable, the original detector takes over. The switch is off by default. It can hear quiet speech and may also pick up other voices.
- **Open audio file** reads a local M4A or WAV offline using the selected offline model and language. The three-hour limit includes quiet periods. Review the cuts in sequence and check words near boundaries. Edit, replay or retry a segment. Export all before closing. Cancel preserves finished segments while the window stays open. Import never trains a model.
- **Persian Turbo · FA + EN review** uses the same Persian weights with a bilingual example prompt. Ava holds FA notes for review. On a single offline FA recording up to 45 seconds, open the transcript menu with Alt+M and select **Find English spellings · offline**. Ava runs Large Turbo in English on the recording and checks pronunciations against CMUdict. The second pass can translate or guess words. Only manually approve a match when it fits. Use Keep or Undo fix for individual words. Editing or hiding the note cancels a running pass. Auto sessions and imports do not have this second-pass command.
- **Persian Turbo (experimental)** is in offline model settings. English recordings use Large Turbo. With warming enabled, Ava uses a local worker and releases it after inactivity. Speech tools shows the selected model and lets you unload the worker. **Restore Whisper defaults** selects Large Turbo and disables live drafts, comparison and the longer lead-in. Notes only remains independent. Close Ava before launching the earlier local backup Ava.PreSpeech.exe.

Rebuild both Persian test manifests in a fresh data folder. The full command below scores each distinct waveform once. Use all.csv instead to include every published row.

~~~powershell
$tools = Join-Path $ava 'tools/speech'
python "$tools/fetch.py" ney-test
python "$tools/full_persian.py" persian-test
& "$ava/tests/benchmark.ps1" -Manifest persian-test/distinct.csv -OutputDirectory "$PWD/persian-results" -Models tiny-lombalo -Configurations tiny-file -Repeats 1
python "$tools/report.py" persian-results
~~~

## Earlier public comparisons

One run per clip. Word accuracy is 100 × (1 − total word-level edit distance / total reference words), using the benchmark's normalized tokens. The raw column precedes Ava cleanup. The medical column includes automatic expansions and is evaluated against literal references. Counts come from the full split in each row.

| Evaluation split | Model | Clips | Words | Raw | Tidy | Medical |
|---|---|---:|---:|---:|---:|---:|
| Neyshekar Persian | Givia | 150 | 1837 | 93.79% | 93.52% | 92.87% |
| Perle Persian-English | Givia | 248 | 3993 | 69.80% | 69.70% | 69.70% |
| LibriSpeech test-clean | Large Turbo | 100 | 1818 | 98.13% | 98.13% | 98.13% |
| LibriSpeech test-other | Large Turbo | 100 | 1719 | 96.16% | 96.16% | 96.16% |

### Mixed-language follow-up

Replaying the same 248 reserved Perle clips with a fixed bilingual example gave 72.78% raw accuracy, or 1,087 word edits. A separate local English pass provided possible Latin spellings. A simulation on normalized transcripts that accepted all 395 pronunciation matches would leave 720 edits, or 81.97%. It improved 188 clips, worsened eight and left 52 unchanged. This reuses the same test split. The simulation runs both passes in warmed batches. The interactive spelling command uses a separately cancellable local process. Actual approval decisions and timing will differ. Neither result reaches 95%.

Perle deliberately includes difficult switches. Only 77 of 966 reference Latin tokens matched by count within the same clip. This measure ignores order. The files are public, so overlap with upstream pretraining cannot be ruled out. The user’s accent, hardware microphone, editing effort and clinical terminology require separate evaluation. The earlier Whisper tests fell short of 95% on Persian and mixed speech. The newer CPU measurements above cover Persian.

A local 80-step decoder LoRA trial used 160 draws from a speaker-balanced pool of 1,207 Persian training clips. Checkpoint selection used 16 validation clips. After Q5_1 export, raw development accuracy was 42.17% Persian and 33.58% mixed. The original Small scored 43.37% and 35.77%. The candidate remains outside the app. Validation loss alone is insufficient to select a release.

## Reproduce locally

Use an isolated Python 3.12 environment in a private experiment folder outside this checkout. Install the versions in tools/speech/requirements.txt. Install the CUDA PyTorch build separately for training. Use a fresh output directory per run. Do not copy recordings into the application folder. The training tool stores plaintext audio and labels in the supplied private output directory.

Run from the data directory. Set $ava to the checkout path. The download script checks pinned digests, including upstream checksums for both LibriSpeech archives. Use --check to verify an existing directory offline.

~~~powershell
$tools = Join-Path $ava 'tools/speech'
python "$tools/fetch.py" perle ney english small givia
python "$tools/corpus.py" fa en
python "$tools/prepare.py" ney/data trainset
python "$tools/adapt.py" small trainset pilot --steps 80 --interval 20 --validation 16
python "$tools/export.py" "$ava/models/ggml-small-q5_1.bin" small pilot/adapter candidate.bin
& "$ava/tests/benchmark.ps1" -Manifest corpus/dev.csv -OutputDirectory "$PWD/dev-givia" -Models offline-persian -Configurations warm-beam5,warm-none,warm-neutral,warm-bilingual,warm-example -Repeats 1
& "$ava/tests/benchmark.ps1" -Manifest corpus/dev.csv -OutputDirectory "$PWD/dev-tiny" -Models tiny,tiny-pair -Configurations tiny-file,tiny-stream -Repeats 1
python "$tools/report.py" dev-givia dev-tiny
~~~

To simulate accepting every proposed English spelling on a short mixed-language manifest, use -Models offline-persian -Configurations warm-review -Repeats 1. This runs the two local models in order, compares normalized words, and writes metrics only. No human acceptance is implied. Ignore punctuation and orthographic columns for the simulation because the hypothesis has already been normalized. For the unassisted score use warm-example.

For a trained candidate, use an isolated copy of the app with candidate.bin at models/ggml-adapted.bin and pass -Models offline-adapted. This choice is compiled only into the benchmark. Freeze the choice before a fresh evaluation. The original evaluation used corpus/final-fa.csv and corpus/entest.csv. Repeating these clips measures regressions, without adding independent evidence.

In a small synthetic playback check, Silero crossed a 0.5 probability threshold on 20/20 quiet variants, 11/20 first-600-ms fragments, and 0/10 synthetic click tracks. The current detector triggered on 0, 5 and 10 respectively. These are sound-detection checks, independent of word recognition. Real hardware and room testing remain necessary.

The TinyASR build uses the commit and notices in THIRD-PARTY.md, Rust 1.101.0 x86_64-pc-windows-gnu with the self-contained linker and the upstream source at native/src/lib.rs. Reproduce in a separate build directory.

~~~powershell
rustc --edition 2024 --crate-name tinyasr --crate-type cdylib --cfg 'feature="std"' --cfg 'feature="c-api"' -C opt-level=3 -C panic=abort -C codegen-units=1 -C link-self-contained=yes -C target-feature=+avx2,+fma -C strip=symbols native/src/lib.rs -o tinyasr.dll
~~~

For the optional worker, use the same Rust environment and source. Copy the executable to runtime/tinyasr after verification.

~~~powershell
rustc --edition 2024 --crate-name tinyasr --crate-type rlib --cfg 'feature="std"' -C opt-level=3 -C target-feature=+avx2,+fma native/src/lib.rs -o libtinyasr.rlib
rustc --edition 2024 -C opt-level=3 -C target-feature=+avx2,+fma -C link-self-contained=yes -C strip=symbols --extern tinyasr=libtinyasr.rlib "$tools/voice_gate.rs" -o ava-vad.exe
~~~

Use a compatible x64 CPU with AVX2 and FMA. Unpack the pinned fa, en-fa, en-ru-uk and silero_vad.onnx gzip files in runtime/tinyasr. The worker verifies hashes before use. Build paths may affect binary hashes. Review the exact build and update pins deliberately if rebuilding. Review the licenses and source obligations before distribution.

## Optional personal experiment

### Draft iPhone timestamps locally

For a page of training prompts, record one continuous memo and leave about one second of quiet between sentences. Keep the assessment recordings separate. Place the original M4A or WAV files beside the unapproved training CSV. Each sentence needs a row in recording order with the matching relative audio path, transcript, split, language, session and group. Leave times blank and both consent and verification blank or set to `no`.

~~~powershell
python "$tools/suggest_cuts.py" private/training.csv private/draft.csv
~~~

This optional helper uses the local Ava audio decoder to find pauses in memos up to ten minutes long. It writes a new sheet only if the expected number of ranges is stable across pause thresholds. A mismatch, a repeated sentence or background noise may require manual timing. The helper does not identify words or speakers. Verify each start, end and transcript by listening. If the words differ, update the text. A draft grants no consent, contains no approved cuts and cannot be trained on as written.

### Prepare verified recordings

Keep the iPhone A, B and H recordings outside training. Save future consented recordings separately. Review every transcript against what was actually said. Use local WAV cuts up to 30 seconds, or keep the original iPhone M4A file and label each cut with decimal StartSeconds and EndSeconds. The local decoder reads the specified range. A source recording always stays in one split. Keep each session, sentence and paraphrase family in one split. After review, use a copy of the draft or [the blank intake sheet](../tools/speech/approved-template.csv) in the private folder as approved.csv. Add one row per reviewed cut. Fill StartSeconds and EndSeconds for M4A or long WAV recordings. For a complete short WAV, leave both time fields empty. Use paths relative to the CSV, fa, train or valid, nonempty group IDs, and yes in both consent and verification fields. The script does not infer consent from file names.

~~~powershell
python "$tools/prepare.py" private/approved.csv private/cuts --reviewed-private
python "$tools/adapt.py" small trainset personal-pilot --private private/cuts
~~~

Keep this experiment offline. Save the frozen baseline, score new recordings from another session, and check numbers, units, names and negation manually. Avoid automatic deployment after training.
