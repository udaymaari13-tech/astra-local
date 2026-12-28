# Release checklist

Keep this checklist in the release discussion. Record the source commit, machine configuration, result and date with each check. Mark skipped items explicitly.

## Before publishing a preview

- [ ] Review the staged paths and diff. Exclude personal examples, .env files, binaries, Voice downloads, logs and private screenshots.
- [ ] Check the version in the app, browser demo, guide, README and changelog.
- [ ] Run the demo tests. Inspect a narrow and wide layout. Check a Telugu example, a rejected command and Reset.
- [ ] Check the repository workflow result for this commit. Confirm that both the Windows application and test program compile.
- [ ] Extract a fresh **source** archive on Windows 11 x64. In a standard account run `Test-Astra.cmd` followed by `Start-Astra.cmd`.
- [ ] In Practice confirm that Dry run leaves the pad blank. With Dry run off, review and approve one invented line and check the exact text appears once.
- [ ] Test Discard, editing a reviewed command and moving the window. Let one review expire after 45 seconds. Make sure the old approval cannot be used.
- [ ] Check that Ctrl+Shift+F9 releases the target and restores Dry run. Pause the release if an action reaches the wrong window.
- [ ] If testing optional models, run `Check-Models.cmd` after installation. Try one synthetic image, one short English phrase and one short Telugu phrase. Report accuracy separately from model availability.

## Maintaining a release

- Enable GitHub private vulnerability reporting if available. Check public issue forms and the private contact path.
- Publish from the reviewed commit. Record limitations and the changes relative to the previous version. Keep model downloads separate.
- Ask willing volunteers to test one task with a blank Practice pad. Request only the OS build, command language and whether preview, insertion and Stop worked. Refer people to the issue templates.
- Triage failures first. Prefer a small reproducible fix with a regression test. Record real adoption and feedback only when available. Avoid adding telemetry to track users.
