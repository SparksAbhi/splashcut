# Test Splashcut on Windows

**One app, one build, one report.** A read-only test is enough to help. We welcome failures, custom installation folders, older builds and different display scales.

[Open the report form](https://github.com/SparksAbhi/splashcut/issues/new?template=compatibility.yml) · [See existing reports](https://github.com/SparksAbhi/splashcut/issues?q=is%3Aissue%20label%3Acompatibility) · [Check the dashboard](https://sparksabhi.github.io/splashcut/#compatibility)

## Start with a file check

1. Use a Windows x64 installation you have permission to test. Record the Adobe release year and exact build from Help → About. Open a disposable document or project, save it and close the app. Stop if it already fails.
2. Get the [Windows release](https://github.com/SparksAbhi/splashcut/releases/latest). The executable is unsigned. Check its SHA-256 against the release checksum and follow your device's software policy.
3. Select the app and exact build. Try **Browse** if automatic detection misses it. Choose **August Line** and click **Test compatibility**. This step leaves the installation unchanged.
4. Stop if the check fails. You can [submit your results now](https://github.com/SparksAbhi/splashcut/issues/new?template=compatibility.yml). Mark every skipped step **Not tested**.

## Optional launch and restore test

Only continue after a passing file check on a backed-up installation you can repair. Close the app and render processes first. This changes local application files. After Effects uses an unsigned modified library. The other three integrations are experimental.

1. Click **Apply splash**, verify the path and confirm. Keep all backup files. Start the Adobe app normally. Check the logo, artwork, credit, transparent edges, loading text and whether the workspace opens.
2. Open your disposable project, make one edit, save a copy and reopen it. In Premiere Pro, also import a short clip and check playback.
3. Close the app, choose the same installation in Splashcut and click **Restore original**. Reopen the app and file. Verify the original splash returns.
4. If anything fails, stop testing, close the app and try to restore. Keep the backups if recovery fails. See [recovery instructions](README.md#restore-and-troubleshoot).

**Reports are public.** Use the [GitHub form](https://github.com/SparksAbhi/splashcut/issues/new?template=compatibility.yml). Leave out names, paths, account details, logs, screenshots, Adobe files, artwork and backups.

## How reports reach the dashboard

Maintainers review issues labeled **compatibility**. Confirm the exact Adobe build, Splashcut version and steps tested. A file check does not establish launch support. Record a full pass only after a successful baseline, file check, apply, visible splash, launch, document test and restore. Record failed steps as an issue. Keep incomplete tests partial. Do not count pre-existing Adobe problems as Splashcut failures.

Add a reviewed result to [compatibility.json](compatibility.json) with the app, numeric year, build, Splashcut version, numeric GitHub issue number and result (`partial`, `files`, `passed` or `issue`). Use one row per issue. Run `node tools/dashboard.mjs` and submit both updated dashboards with the data. After merging, mark the issue **reviewed**. The website and README link to exact builds. Conflicting results stay visible. No issue text is published automatically.

Windows CI runs on main pushes, pull requests and manual dispatch. It checks both dashboards, builds the desktop app, exercises the After Effects preview and tests simulated files for the other apps. It has no Adobe installations or private assets.
