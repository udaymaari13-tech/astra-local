# External software and downloads

The source archive contains the Astra application, its tests, setup scripts and documentation. It includes no pretrained weights, third-party runtime binaries or copied model code. The project license applies to Astra's own files. Each optional dependency retains its own terms.

| Component | How it is used | Upstream |
| --- | --- | --- |
| Windows and .NET Framework | Desktop environment and compiler | [Microsoft installation guide](https://learn.microsoft.com/en-us/dotnet/framework/install/on-windows-and-server) |
| whisper.cpp | Optional speech process downloaded by the voice helper | [Windows release b5907](https://github.com/ggml-org/whisper.cpp/releases/tag/b5907) |
| Whisper multilingual models | Choose Small Q5 or Medium Q5 during voice setup | [Model files](https://huggingface.co/ggerganov/whisper.cpp) |
| Ollama | Optional local model service installed separately | [Windows installer](https://ollama.com/download/windows) |
| Qwen3-VL | Local text and image models downloaded with Ollama | [2B](https://ollama.com/library/qwen3-vl:2b) and [4B](https://ollama.com/library/qwen3-vl:4b) |

## Voice downloads

The expected SHA-256 values are in [the setup source](tools/VoiceSetup.cs). Cross-check the runtime against the [Scoop manifest](https://github.com/ScoopInstaller/Main/blob/master/bucket/whisper-cpp.json) for the same build and the data against the [Small](https://huggingface.co/ggerganov/whisper.cpp/blob/c521a4b02f422512d734391fdf08bb08c0862f68/ggml-small-q5_1.bin) and [Medium](https://huggingface.co/ggerganov/whisper.cpp/blob/main/ggml-medium-q5_0.bin) file records. A changed file stops installation. Never disable the check. When updating, verify the new files independently and test a clean installation.

The demo needs a modern browser. The development tests for the demo use the built-in Node.js test runner. GitHub Actions uses the official checkout action, pinned in the workflow. None of these tools are needed to run the desktop quick commands.
