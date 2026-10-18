# Offline components

Ava loads these components locally. No system CUDA toolkit is installed.

- whisper.cpp, official ggml-org nightly b5454 Windows CUDA 11.8 x64 release: https://github.com/ggml-org/whisper.cpp/releases/tag/b5454 . Original ZIP SHA256: e81c86c542be6e3d7b7245392d4e1c52ab6e5c61dbe38721754bc0ab59d4d027 . MIT license included in runtime/whisper/LICENSE-whisper.cpp.txt.
- Optional model-warming executable `runtime/whisper/whisper-server.exe` is `Release/whisper-server.exe` from that same verified, already-local ZIP; SHA256 `99135FA0E14059E026EEF112DA991BDD7BA9B22B01259B31FB58446CA6D245E4`. The bundled CLI reports whisper.cpp 1.9.5; matching v1.9.5 CLI/server source was inspected for argument encoding, multipart fields and decoding parity. No new download or model was introduced. The server shares the existing MIT license and runtime DLLs.
- Multilingual Whisper large-v3-turbo, Q5_0 conversion from the maintainer’s model repository: https://huggingface.co/ggerganov/whisper.cpp/blob/main/ggml-large-v3-turbo-q5_0.bin . SHA256: 394221709cd5ad1f40c46e6031ca61bce88931e6e088c188294c6d5a55ffa7e2 . Original OpenAI Whisper MIT license included in models/LICENSE-Whisper.txt.
- Multilingual Whisper small, Q5_1 conversion: https://huggingface.co/ggerganov/whisper.cpp/blob/main/ggml-small-q5_1.bin . SHA256: ae85e4a935d7a567bd102fe55afc16bb595bdb618e11b2fc7591bc08120411bb . Same model license.
- NVIDIA CUDA 11.8 runtime DLLs from the official whisper.cpp binary distribution. Additional cuBLAS 11.11.3.6 from NVIDIA’s CUDA 11.8 redistribution manifest: https://developer.download.nvidia.com/compute/cuda/redist/redistrib_11.8.0.json . cuBLAS ZIP SHA256: 67b0934a6359e4ee26fff823c356021589d392c4fd49ca12624f570edc08e2b9 . NVIDIA license included with the runtime.

Public QA speech is from Perle-ai/ASR_Code_Switch, train row 400, revision 1cc5950241e02500c43e39e8f37cce93c2dca5fb: https://huggingface.co/datasets/Perle-ai/ASR_Code_Switch . The public QA recording is not included in the app package.
