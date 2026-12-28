# Astra Local

**A Telugu and English practice assistant for Windows.** Type a short command, check the proposed change and approve it once. Start in the temporary Practice pad. The built-in commands work offline without an API key, subscription or language model.

**0.3.1 preview** · Windows 11 x64 · C# and .NET Framework 4.8 · [MIT](LICENSE)

[Quick start](#quick-start-on-windows) · [తెలుగులో ప్రారంభించండి](docs/TELUGU.md) · [Privacy and safety](SECURITY.md) · [Contributing](CONTRIBUTING.md)

## Try it without installing anything

Download the source ZIP from **Code → Download ZIP** and extract it. Open **[docs/index.html](docs/index.html)** in a modern browser from your extracted folder. The browser demo can only type into its own pad and add new lines. It has no desktop, speech or screen integration.

1. Select **తెలుగు** and press **Review command**.
2. Check that the proposed line reads **రేపు మీటింగ్ ఉంది**.
3. Press **Approve once**. The pad should contain that line exactly once.
4. Try **New line** and then **English**, reviewing each edit separately.

## Quick start on Windows

Use a standard Windows 11 x64 account with the [.NET Framework 4.8 family](https://learn.microsoft.com/en-us/dotnet/framework/install/on-windows-and-server). You need the 64-bit Framework C# compiler. The source is unsigned. Inspect the scripts before running them and follow your device's software policies.

1. Extract the complete ZIP to a fresh writable folder. Keep the subfolders together. Leave all model downloads for later.
2. Run **Test-Astra.cmd**. Continue when it prints **All offline checks passed.** If it fails, keep the first error and see the setup guide.
3. Run **Start-Astra.cmd**. It builds the desktop executable and starts Astra.
4. Select **Practice**, keep **Dry run** checked and choose **Review quick command**. Verify the proposed text. The pad should remain empty.
5. If you want to test live input, uncheck **Dry run**, review the same instruction again and click **Approve once**. Release the keyboard and mouse. Check the pad for the exact insertion.

**Ctrl+Shift+F9 stops pending work** and restores Dry run. It cannot undo an action already sent. Check the destination before retrying. The Practice pad is discarded when closed.

For screen previews, model setup, recovery and uninstall instructions, open [Astra-Local-Guide.html](Astra-Local-Guide.html) from the extracted folder.

## Examples

| Command | Proposed step |
| --- | --- |
| `type Hello from Astra!` | Insert one line of English text. |
| `రేపు మీటింగ్ ఉంది అని టైప్ చేయి` | Insert `రేపు మీటింగ్ ఉంది`. |
| `type నమస్తే! See you at 5.` | Insert the mixed-language line. |
| `కొత్త లైన్` or `kotha line` | Press Enter once in the selected editor. |
| `click editor` | Propose a click at the centre of the editor preview. |
| `పైకి స్క్రోల్ చేయి` or `scroll down` | Scroll the selected supported window. |
| `Notepad open cheyyi` or `open calculator` | Ask to open the named Windows app. |

Only the first four rows are available in the browser demo. Each approval is single-use and expires after 45 seconds. The maximum insertion is 320 UTF-16 units. A new line is a separate step.

## Desktop boundaries

| Selected target | What the app can propose |
| --- | --- |
| Practice or a supported Notepad document | Insert text at a single caret, start a line, click inside the editor or scroll. |
| Edge, Chrome or Firefox | Scroll and inspect the preview. The app refuses browser clicks and typing. |
| Other eligible windows | View the preview or display guidance when a local model is installed. |

Keep the chosen window visible beside Astra on one monitor. Modern Notepad versions, custom editors, overlapping windows and moving content can prevent input. A window can change between checks. Keep confidential information off screen and avoid sensitive forms.

## Optional speech and screen guidance

| Feature | Setup | What to expect |
| --- | --- | --- |
| Speech | Run `Setup-Voice.cmd` and select Small or Medium. | A separate whisper.cpp process transcribes a recording of up to 20 seconds. Check and edit the transcript before review. |
| Local AI | Install [Ollama](https://ollama.com/download/windows) and run `Setup-Vision.cmd`. | Choose Qwen3-VL 2B or 4B. The Windows client contacts `127.0.0.1:11434`. Attaching one frame requires opting in. |

Downloads require internet access and disk space. Model performance depends on your hardware. `Check-Models.cmd` expects both engines and uses synthetic inputs. If you skip both downloads you can still use the quick commands.

See [external software and download sources](THIRD_PARTY.md) and [how to report a privacy or safety issue](SECURITY.md).

## Build and test

Run these from Command Prompt in the repository root. No paid service or model is needed.

```bat
build.cmd
Test-Astra.cmd quiet
```

The offline suite uses mock model replies, generated audio and a private test editor. It does not record the microphone, capture your desktop or send global input. Real input, audio accuracy and visual model quality require the [manual release checks](docs/RELEASING.md).

With Node.js 22 or newer, run the practice demo tests on any platform.

```sh
node --test tests/demo.test.cjs
```

## Help improve Telugu support

Have a natural way to say a command that Astra misses? Open a **Suggest a phrase** issue with an invented example and the one action you expected. Please keep personal details, recordings and screenshots out of reports. See [contributor instructions](CONTRIBUTING.md) and [changes in this preview](CHANGELOG.md).
