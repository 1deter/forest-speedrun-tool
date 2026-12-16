# Run 43: PR 45 (T-0760 the Updates tab) at 55628df5 (Dev build v0.24.469 + practice file)

Shots: tasks/notes/shots/run43-*. Mock: docs/mocks/T-0712-updates.html rev 5 (from PR 36's branch), compared by reading its source, not pixel by pixel (no browser). Backup backup-run43 restored, diff -rq clean (saves, config, plugins, patchers, SKS reg). Site Url set to localhost:5085 (nothing listening); upload module already off. Temp worktree removed, game closed.

## How the states were reached
The update URL is a const (api.github.com), no override. States were faked over the bridge: `set` on modules[update]._checker (State, LatestVersion, Message, ReleaseNotes, Progress; private setters work), `_lastDownload` true for a failed download, `Ctx.Run.Active` true for a run going, `call OpenSwitch` for the tool box, ENTER via sendinput for the restart box. Limit: the bridge cannot put a newline in a value, so every changelog was ONE line (one NEW row); the New / Changed / Fixed ordering and per-line tags were NOT checked in game (ChangeLines tests cover it).

## Result: PASS (changelog grouping NOT CHECKED in game)
- Up to date (run43-07, -01): V0.24.469, grey UP TO DATE, white CHECK FOR UPDATES, Tool row RUN / PRACTICE. Right column empty on the first shot: the latest release (0.24.441) is older than the Dev build, so no changelog by design (I-0050); no "No changelog" text shown.
- An update (run43-02): V0.24.470 AVAILABLE, yellow UPDATE, notes row with grey NEW tag. Matches.
- Downloading (-03): headline + DOWNLOADING + yellow bar at 62 %. Matches.
- Downloaded (-04): yellow RESTART TO INSTALL. Matches. Installer present, so the by-hand variant NOT reached.
- Failed download (-05b): red NOT INSTALLED, yellow TRY AGAIN, grey reason "The download does not match the release". Matches. Note -05: with State=Failed but _lastDownload false it shows NOT CHECKED (as designed).
- Could not check (-06): NOT CHECKED, white CHECK FOR UPDATES, "No connection". Matches.
- Long changelog (-13, -14, 1024): thin scrollbar on the right, text clipped at the bottom, wheel scrolls it (line 45-87 after 10 notches). One 8000-character line, not many rows.
- Switching the tool (-08): box "Switch to the run tool / The game restarts", ESC BACK, yellow ENTER RESTART; ESC closed it, log "box closed (Esc), nothing changed". Matches the mock (box ~540 px at 1920 vs mock 640: slightly narrower).
- Switching in a run (-09): red line added. Wording "Your run ends" vs the mock's "The run ends" (minor).
- Restart in a run (-10): ENTER on RESTART TO INSTALL with Run.Active opens "Restart to install V0.24.470 / The game restarts / Your run ends"; ESC closes. The restart itself was NOT pressed (no real staged file).
- Practice file title (-01 ff.): title bar "FOREST OVERLAY V0.24.469 PRACTICE" with the Tool row PRACTICE underlined. Matches the mock's prac screen.
- Box with DOWNLOAD AND RESTART (-11 at 1920, -1024 shot): fits inside the 400 px box (about 30 px free at 1920; BACK to ENTER gap is tight, ~16 px at 1920). Faked by setting the box fields; the real PackNeedsDownload path was not driven.
- 1024x768 (screenshot after SetResolution, window stayed open): in DOWNLOADED the action sits under the version line; in FAILED it stays on the version line with the reason under it; the DEVELOPER tab is clipped at the right edge (Dev build only); the box fits.
- Log: no errors from the plugin. e2e --smoke from the temp worktree: PASS 2/2 (run43-e2e-smoke-report.md).

## Faults / minor
- "Your run ends" vs mock "The run ends"; box narrower than the mock (wording is the author's).
- Closing-while-state-left-DOWNLOADED (checker minor 4fc5c347) NOT exercised in game (code only).
