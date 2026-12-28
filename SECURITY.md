# Reporting a safety or privacy issue

If typing reaches the wrong place, press **Ctrl+Shift+F9**. Check the target for partial input. Close Astra if it stops responding. Avoid testing with real credentials, customer data, payment forms or private documents.

Use **Security → Advisories → Report a vulnerability** in the repository if available. Otherwise open an issue asking the maintainer to enable private reporting. Keep sensitive details out of the public issue. Use a blank Practice pad and synthetic text in any reproduction.

Include the preview version, the Windows build, the feature involved and the behaviour you expected. Please omit screenshots, recordings, document contents, tokens, personal paths and account details. Only the newest preview is being developed.

## What the app does

- A pinned preview captures visible pixels within a chosen window. Transient overlays can still appear. The client checks geometry, focus and editor state, but the screen can change before Windows receives input.
- The emergency shortcut cancels remaining work. It cannot undo input already sent. The assistant disables desktop actions if it cannot register the shortcut.
- The Windows application has no arbitrary command runner. Its quick commands can request Notepad and Calculator. The local language model cannot launch programs. Any model output used for an action goes through the same scope checks and approval.
- Model requests go to the Ollama service on the local computer. Any process able to occupy that endpoint could receive those requests. Use a trusted installation. A local service can have its own logs or network settings.
- Voice setup downloads a pinned runtime and a selected model, checking the SHA-256 of each. Keep the project and Voice folders writable only by trusted users. Verify the source of updates before building.
- Recordings and frames are handled in memory. Windows, the page file, crash dumps and third-party software can retain information. The browser practice page keeps its text in the current page only.

## Maintainer response

Reproduce privately with invented input. Disable any affected path before recommending live use. Add a regression check and explain the fix and any remaining limitations in the release notes.
