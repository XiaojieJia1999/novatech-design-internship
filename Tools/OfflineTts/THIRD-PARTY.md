# Bundled Offline Speech

The Unity application communicates with a separate, user-replaceable Windows
worker over standard input/output. No sherpa, ONNX Runtime or eSpeak library is
loaded into the Unity process. This is not an HTTP server and opens no port.

## Components

- Kokoro v1.0 model: Apache-2.0. https://huggingface.co/hexgrad/Kokoro-82M
- Quantized sherpa model package: `kokoro-int8-multi-lang-v1_0.tar.bz2`.
  https://github.com/k2-fsa/sherpa-onnx/releases/tag/tts-models
  SHA256: `4c3052abaa60943a341f193888cf6abd68787dae6ab8ae5c925a706caa247e4e`.
- sherpa-onnx 1.13.8 source and C# bindings: Apache-2.0.
  https://github.com/k2-fsa/sherpa-onnx/tree/v1.13.8
- Native binary package: `sherpa-onnx-v1.13.8-win-x64-shared-MT-Release-lib.tar.bz2`.
  SHA256: `b8eedf41bd6d3779218887b48367bb7a3ece5aaa7667f01f69ee823a12b0a9e7`.
- ONNX Runtime: MIT. Version/build information is supplied by the sherpa binary distribution.
  https://github.com/microsoft/onnxruntime
- eSpeak NG phonemization code/data: GPL-3.0-or-later.
  sherpa's build pins https://github.com/csukuangfj/espeak-ng/tree/ed530aa113046142eb5115cf2fc9157854d0ffe1
- .NET 8 self-contained runtime: MIT and associated third-party notices.
  Runtime license and notices are included inside `KokoroRuntime.zip`.
- Custom `KokoroWorker` program: GPL-3.0-or-later. Source is included in
  `KokoroWorkerSource.zip` and the project's `Tools/OfflineTts/Worker` directory.
  This license declaration applies to that standalone worker, not to existing game code.

`GPL-3.0.txt`, the model LICENSE, upstream source notices, and runtime licenses
must accompany redistribution. The binary dependency chain contains GPL code;
the Apache license of the model or sherpa repository does not override that.
Before public distribution, complete the corresponding-source delivery for the
native binaries and their pinned dependencies/build scripts as required by their
licenses. Source links alone are not a substitute for those obligations.

Only English lexicons are configured. The underlying published weights and
voice bank are multilingual; no Chinese UI, Chinese lexicon or Chinese text
normalization rules are installed by this integration.
