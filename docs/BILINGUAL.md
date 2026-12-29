# Ava Bilingual training record

[Ava Conversation](CONVERSATION.md) continues from this public model and adds a separate everyday speech option.

Ava Bilingual is an optional Persian-led model for speech that contains English words. Select **Ava Bilingual · FA + EN review** under Settings. Leave the input language on Persian. Open an audio file or record normally. The result opens in Review so a wrong name, unit or English word can be corrected before insertion. English input still uses Large Turbo.

**Vocabulary** applies to both imports and microphone recordings. With the new bilingual model, the recognizer uses the bilingual example and your own entries. In the second training run, appending generic clinical hints lowered mixed development accuracy from 85.52% to 82.12% on 50 recordings. Medical cleanup still runs if enabled. A single short recording can also use **Find English spellings**. Check each suggestion.

## Public evaluation

| Condition | Clips | Reference words | Automatic word edits | Word accuracy |
|---|---:|---:|---:|---:|
| Persian Turbo with bilingual example, mixed development | 50 | 822 | 204 | 75.18% |
| Public speech joins only, mixed development | 50 | 822 | 153 | 81.39% |
| Joins and synthetic sentences, mixed development | 50 | 822 | 119 | 85.52% |
| Persian Turbo with bilingual example, mixed test | 248 | 3,993 | 1,087 | 72.78% |
| Second training run, mixed test | 248 | 3,993 | 583 | 85.40% |
| Ava Bilingual, extended training, mixed test | 248 | 3,993 | 556 | 86.08% |
| Ava Bilingual, Persian-only test | 150 | 1,837 | 134 | 92.71% |

These scores use the lexical word metric in [the speech report](SPEECH.md). Prior models were evaluated on the same recordings. The mixed Perle test clips were excluded from training. No full test transcript matched any new training or validation prompt after removing punctuation and spacing. Upstream models may have seen public data. Word accuracy before edits is measured separately for each task. The mixed test needs at most 199 word errors to reach 95%. This model has 357 more errors than that limit.

The new model improved 211 mixed clips, tied 28 and worsened nine. A paired bootstrap with 5,000 clip resamples estimated a 95% interval of +11.75 to +14.84 percentage points for the gain. This treats clips as independent because speaker IDs are unavailable. The score for the additional English spelling simulation was 86.60% after accepting all 100 suggestions. That would improve 45 clips and worsen 31. The simulation uses normalized text and does not measure human editing.

## What was trained

* The first candidate used 400 examples. There were 80 Persian-only clips and 320 artificial joins of Persian speech and English excerpts. The source counts were 580 Neyshekar clips, 400 aligned LibriSpeech cuts and 29 distinct MLCommons keywords. A separate set of 32 examples determined the checkpoint. The adapter at step 90 had the lowest validation loss of the 100-step run.
* The second candidate added 360 bilingual sentences synthesized with six local voices from Hammseda text prompts. A seventh voice read 24 different prompts for validation. A deterministic seed controls prompt selection, joins and rate variation. Some pronunciations use substitutions to approximate Persian-accented English. Synthetic speech can mispronounce words. It cannot measure natural dictation accuracy.
* The second run used 760 training examples and 56 validation examples. It updated 327,680 parameters in rank-8 adapters on decoder query and value projections. Validation loss fell from 0.72935 to 0.39690 at step 190. Only the 16 adapted matrices changed on export. Checkpoint loss and word accuracy have different meanings. The release decision used the natural mixed development sample.
* The extended run added 480 synthetic clips for training and 32 for validation. It shuffled 640 examples including 160 from the previous pool. Validation stopped improving after step 30 and training ended at step 60. Only the step-30 adapter was retained. It improved mixed development accuracy to 86.74%. On the reserved mixed set, it cut another 27 errors, while Persian-only errors on 150 clips rose by nine. Use Lombalo for Persian-only notes.
* No personal speech went into these experiments. Sources and licenses are listed in [third-party credits](../THIRD-PARTY.md).

## Repeat the experiment

Use the isolated training environment from [the speech guide](SPEECH.md). Work from a private experiment folder outside Ava. Prepare the public Neyshekar trainset first. Set $ava to the root of the checkout. The synthesis step can use a separate Python 3.12 environment. Install mix/synthesis-requirements.txt in that environment. Set $synth to its python.exe. Use the training environment for the remaining commands.

~~~powershell
$tools = Join-Path $ava 'tools/speech'
python "$tools/fetch.py" givia mix
python "$tools/fetch.py" givia mix --check
python "$tools/mix/join.py"
& $synth "$tools/mix/synthetic.py"
python "$tools/mix/train.py" round2/run2 --blend
& $synth "$tools/mix/synthetic.py" --extend
python "$tools/mix/train.py" round2/run3 --extend round2/run2/adapter
python "$tools/mix/export.py" round2/run3/adapter candidate.bin
~~~

Use fresh output directories. The scripts check pinned sources and write ordinary files, including unencrypted audio and text. The model loader uses the original Givia fp16 file. Python never loads a remote model implementation. Re-exporting the selected adapter reproduced the installed model byte for byte. Regenerating synthetic speech or retraining can change individual weights.

To run the public mixed evaluation against the installed copy, use the test manifest generated by corpus.py. The optional warm-review configuration is a simulation.

~~~powershell
& "$ava/tests/benchmark.ps1" -Manifest corpus/mixtest.csv -OutputDirectory "$PWD/mixed-scores" -Models offline-bilingual -Configurations warm-example -Repeats 1
python "$tools/fetch.py" lombalo
& "$ava/tests/benchmark.ps1" -Manifest corpus/fatest.csv -OutputDirectory "$PWD/persian-cpu" -Models tiny-lombalo -Configurations tiny-file -Repeats 1
~~~

The downloader puts the verified Lombalo file in round2/lombalo/en-fa.tzf. Ava expects a separate runtime/tinyasr/lombalo.tzf in its own folder. The installed build already has it. Telegram files are never used.

## Optional personal experiment later

Keep the original assessment notes separate. Follow the [reviewed private intake steps](SPEECH.md#optional-personal-experiment) on different recordings. After checking session boundaries, transcriptions and consent, use a fresh output directory.

~~~powershell
python "$tools/mix/train.py" personal-bilingual --blend --private private/cuts
python "$tools/mix/export.py" personal-bilingual/adapter personal-candidate.bin
~~~

Keep candidate weights private. Evaluate against separate sessions. This command never replaces the active model or enables automatic insertion. Personal performance is unknown.
