# Ava Combined, Conversation and offline wording review

For Persian speech with English terms, open **Alt+S → Speech → Ava Combined · FA + EN review**. Keep the dictation language on Persian. Enable **Tidy Persian and spell English terms** in Vocabulary for the tested cleanup. This choice is optional and reuses the installed Conversation and Lombalo files. English mode uses Large Turbo.

Ava first transcribes with Conversation, then asks Lombalo for a second reading of the same audio. It aligns matching words and considers short Persian substitutions between them. English spelling, digits and punctuation in the primary text are retained during this step. Tidy, medical replacements and your glossary run afterwards. Some common negative forms are excluded from substitution. Check every important number, name, unit and negation against the audio. The comparison can make errors.

Try `لطفا برای meeting فیدبک بده` under **Vocabulary → Try locally**. Combined adds the mark in `لطفاً` and writes `feedback`. The English spelling list covers 155 whole-word forms drawn from the English vocabulary of the training recordings. It runs only with Tidy on, when the text already contains a separate word of at least two Latin letters. It skips text over 4,096 characters and common address and code formats. Custom glossary entries take precedence. Review borrowed words carefully because Persian spelling can also be appropriate. To keep the original spelling, turn off Tidy. To use the previous single-pass cleanup with adverb marking, choose Conversation.

Combined takes longer because both engines run. For a faster single pass, select Conversation. If the second worker fails, the first reading is kept. The Review window retains the original Conversation wording. Imported audio uses the same combination before cleanup on each segment. Both choices keep the offline live-preview and English routes described below.


For Persian speech with English phrases, open **Alt+S → Speech → Ava Conversation · FA + EN review**. Keep input language on Persian. Review the result before inserting it. English input uses Large Turbo. Ava Bilingual and Lombalo are still available. No preferences change during installation.

For a live preview, turn on **Speech tools → Live draft**. With Persian input and **Compare both in Review** off, Conversation uses the installed Lombalo pack for the draft. If that pack is absent, Ava uses its standard Persian draft engine. Comparison mode retains the original Persian second reading. The English draft engine stays the same. A draft can change as you speak and is never inserted directly. Conversation still transcribes the full recording when you stop.

For a cleaned transcript, go to **Vocabulary → Tidy Persian text and mark adverbs**. Try `لطفا فایل رو بفرست` with **Try locally**. Ava adds the tanvin in `لطفاً`. The rule covers 147 whole words selected from the [Hazm dictionary](https://github.com/roshan-research/hazm/blob/a399c8293c5165544aaef76ead78bda9f4275888/hazm/data/words.dat). It runs after the existing cleanup for Conversation with Persian input, including imported audio. It excludes custom glossary replacements. Turn Tidy off if you prefer the original spelling or switch to Persian-only dictation with Lombalo. Tidy is shared across models.

In the transcript menu, **Check mixed wording · offline** checks a short, single Persian-led note when the optional package is installed. It takes the current text and reads no audio. Click a suggested replacement to change that occurrence, **Keep** to skip it, or **Undo fix** to reverse a change. Check names, numbers, units and negations against the recording. The model can misunderstand the text. Reopen the menu to cancel. Editing or hiding the note also cancels the check.

The command accepts 3–64 words up to 700 characters. Links, unsupported symbols and long words can make a note ineligible. Run **Find English spellings** separately to compare against a second reading of the audio. Each check replaces the other check's pending suggestions. Personal spellings stay available. Wording review unloads the warm speech model to free GPU memory. The next transcription may load more slowly.

## Public evaluation

The first table shows word accuracies before automatic cleanup, computed as 100 × (1 − total word edits / reference words). For comparable results disable tidy and medical substitutions and leave the glossary blank. The same 248 [Perle Persian–English](https://huggingface.co/datasets/Perle-ai/ASR_Code_Switch) recordings contain 3,993 reference words. They are used for repeated evaluation. There is no independent speaker holdout or personal-voice result.

| Model | Automatic edits | Automatic accuracy | Edits if all wording suggestions were accepted | Simulated accuracy |
|---|---:|---:|---:|---:|
| Ava Bilingual | 556 | 86.08% | 508 | 87.28% |
| Ava Conversation | 536 | 86.58% | 499 | 87.50% |

Conversation improved 41 clips and worsened 27 relative to Bilingual. A paired bootstrap with 5,000 clip resamples gave a 95% interval of −0.12 to +1.17 percentage points for the gain. The difference is uncertain. On 150 Persian-only clips it made 141 edits in 1,837 words, compared with 134 for Bilingual. Use Lombalo for Persian-only notes. The mixed target requires 199 or fewer edits.

The simulation started from normalized model hypotheses, used local Qwen3.5 with the Persian prompt and six independent examples, then applied the app's C# filters. It used the local batch server to avoid reloading the same weights for every recording. The actual command uses the single-run completion program through a private pipe. It was separately checked on an invented sentence. Case, punctuation and input-length limits can affect real suggestions. The evaluation does not estimate human acceptance. For Conversation, 67 proposed changes improved 38 clips and worsened eight. The unfiltered text rewrite made 501 word errors. It is never applied to a note.

### Automatic cleanup on mixed speech

With a blank glossary and medical replacements off, Tidy changed the previous result of 540 word edits (86.48%) to **509 (87.25%)**. On the same recordings, 45 improved, 16 worsened and 187 had the same edit count. The improvement over previous Tidy was 0.78 percentage points, with a 95% clip bootstrap interval of +0.33 to +1.22 points across 5,000 resamples. Relative to the 536 raw edits, current Tidy saved 27. Medical replacements made no additional difference on this particular sample. The improvement is in spelling. The acoustic model and raw scores are unchanged.

In a separate simulation, the app’s input filter accepted all 248 cleaned transcripts with their actual punctuation and capitalization. After local batch inference, applying every suggestion that passed the C# checks would change 66 spans and leave 472 word errors (88.18%). Compared with Tidy alone, 39 recordings improved and seven got worse. These are potential review outcomes. Only the changes you choose are applied. An additional simulation applying all English spelling suggestions after wording review increased the error count to 484. It used a normalized English-only second reading of the same public audio.

The repeated evaluation set informed the choice to investigate diacritics. These results may be optimistic. A new set of speakers is needed to measure generalization. The 95% target still requires 310 fewer errors on this sample.

## Implementation and verification

Ava validates the 27 files in the local package by SHA-256 before use. It sends a normalized short input through a random local pipe after checking that the reader is the launched child process. The input is absent from the command line and there is no prompt file, HTTP listener or remote service. The command keeps only small replacements with surrounding words in common. It rejects broad changes, lone insertions and deletions, and changes touching digits, capital letters or a list of common units and negatives. These filters cannot catch every mistake. The isolated process exits after one request with a 90-second limit.

For a new installation, place the [Q4_K_M weights](https://huggingface.co/ggml-org/Qwen3.5-4B-GGUF/tree/8d43d974efc48399cb58957ad49c8b26bf5a109c) under the name qwen35.gguf and put the files from the [llama.cpp b13801 Windows Vulkan x64 archive](https://github.com/ggml-org/llama.cpp/releases/tag/b13801) in a runtime subfolder. Include [LLAMA-LICENSE.txt](https://raw.githubusercontent.com/ggml-org/llama.cpp/b13801/LICENSE) and [QWEN-LICENSE.txt](https://www.apache.org/licenses/LICENSE-2.0.txt) beside the weights. The local installer copies only the pinned files. It refuses to overwrite an existing package.

```powershell
./tools/speech/Install-Wording.ps1 -SourceDirectory $package
./tests/run.ps1 -Wording -OutputDirectory $results
```

The optional folder is %LOCALAPPDATA%\AvaDictation\Wording-b13801. It uses approximately 3.1 GB. The worker test uses a fictional sentence. It checks the menu, editing and dismissal during a check, actual model output, explicit approval and undo.

## Reproducing the training trial

Start from [the public Ava Bilingual training setup](BILINGUAL.md) with its expanded adapter and the same working directory. Use the existing synthesis environment for mkvoice.py. Put a copy of the bundled runtime/tinyasr/cmudict.dict at cmu-cmudict.dict in the working directory. From [tiny-ava v2](https://huggingface.co/mehdi-hf/tiny-ava/tree/3640815e1b1b428421b48f4a4b760e678f27dd39/onnx) place tiny-ava-v2.onnx and tiny-ava-v2.json in round3/tts. The script verifies the two files and the dictionary.

```powershell
& $synthesisPython "$tools/mix/mkvoice.py"
& $trainingPython "$tools/mix/train.py" round3/day --extend round2/run3/adapter --everyday
& $trainingPython "$tools/mix/export.py" round3/day/adapter conversation-candidate.bin
```

The 100 original sentence patterns expand to 600 distinct texts. The pronunciation table in the source was generated using [Persian G2P Tiny](https://huggingface.co/mehdi-hf/persian-g2p-tiny/tree/3f6994c82e52628fe948102a7009d281fc9aa99d) with Transformers 5.19.0 and local weights. An optional regeneration script, mktext.py, tests two examples before producing a separate table in round3. The included table avoids any dependence on that newer package in the training environment. English pronunciations use CMUdict and two manually supplied entries.

Parisa produced 576 training examples. Mana produced 24 validation examples using disjoint templates. No full text matched any of the 50 development or 248 evaluation sentences after folding case and removing punctuation and whitespace. The optimizer drew from a shuffled pool of 288 new examples and 220 earlier examples. It used 112 validation clips, stopped at step 80 and selected step 40. An even blend with Ava Bilingual made 102 errors on 822 development words, compared with 95 for Conversation and 109 for Bilingual. Private recordings are excluded from this training stage.

The installed file is models/ggml-ava-conversation.bin. Its SHA-256 is A4B81EDE194095F277103F4B2FAA6D1B17D15EA96FDCE0C5E87E1C6C88B1A86D. Regenerated synthetic waveforms and training runs can vary. Benchmark any rebuilt candidate before installation.

Powered by [tiny-ava (Mehdi Allahyari / OncillaAI)](https://huggingface.co/mehdi-hf/tiny-ava). See [third-party credits](../THIRD-PARTY.md).
