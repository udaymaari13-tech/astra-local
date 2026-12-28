# Contributing to Astra Local

A first contribution can be as small as a Telugu phrase a speaker would naturally use. Use the phrase issue form to explain what you expect to see before approval. Replace names and numbers with invented text.

## Code changes

1. Start with an up-to-date branch of the project. Use a clean folder and a standard Windows account.
2. Make a focused change. Preserve the default dry run, explicit frame sharing, single-use approval and stop shortcut. Keep quick commands available without accounts or model downloads.
3. For a new phrase, add a positive test and a similar phrase that should be rejected in `tests/Tests.cs`. Update the demo examples if its supported commands change.
4. In Command Prompt at the repository root, run `build.cmd` and `Test-Astra.cmd quiet`. Run `node --test tests/demo.test.cjs` with Node.js 22 or later to check the browser practice examples on any platform.
5. Describe exactly which checks you ran. Include skipped checks and the reason. Use only synthetic inputs in reports. Review the staged files before opening a pull request.

The Windows workflow compiles the application and runs offline checks. Hardware and local model testing are separate. See [the release checklist](docs/RELEASING.md).

| Area | Files |
| --- | --- |
| Phrases, permissions and approval | `src/Core.cs` |
| Interface and cancellation | `src/App.cs` |
| Window checks and desktop actions | `src/Desktop.cs` |
| Microphone and local models | `src/Mic.cs`, `src/Services.cs` |
| Voice download verification | `tools/VoiceSetup.cs` |
| Standalone practice demo | `docs/index.html` |

## Review etiquette

Be specific and respectful. State the expected action, the observed behaviour and a minimal example. Never request users' private recordings or screen captures. Report sensitive issues following [SECURITY.md](SECURITY.md). Contribute only work you have the right to share under the [project license](LICENSE).
