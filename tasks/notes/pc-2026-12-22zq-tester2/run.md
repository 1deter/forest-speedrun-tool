# PC tester-2, 2026-12-22 from 19:13 UTC

Game copy 2, Slot 4, 1920x1080 windowed. Follows `pc-2026-12-22zp-tester2`. Stopped at the context cap.

| What | Commit | Result |
|---|---|---|
| Installer (T-1280, PR 148) with the real ModAPI 2.0.9623 and UltimateCheatmenu 2.3.6 | e50b0dbf | PASS |
| PR 141 steps 8 to 14, T-1222's lists, crooked logs, blood on the screen | 45c5a6e9 (holds bb5290e5) | not started |

## Installer with the real ModAPI
- **Download:** `modapi.survivetheforest.net/downloadv2/TheForest/7`, the package behind the site's own DOWNLOAD button (ModAPI v2 is its default, v1 is marked deprecated). Defender: no threats in the zip or unpacked. ModAPI.exe is unsigned and asks for no administrator; Updater.exe would, it was not run. No sign-in asked.
- **Order:** the overlay and all of BepInEx taken out of the copy, ModAPI applied the mod (Assembly-CSharp 3fcb3958 -> 11b9fe01), the game started once with ModAPI alone (title), then the installer.
- **Installer:** Windows PowerShell 5.1.26100, the script from the pinned address, `FOREST_DIR` = the copy. Twice: without practice tools it also installed BepInEx 5.4.23.5, with them it kept it. "Done.", no yellow line, exit 0, v0.24.441. `ForestOverlay.Updater.dll` in `patchers` (785ccdd6). ModAPI's Assembly-CSharp unchanged after both.
- **First start after the install:** `ModAPI fix: 3 parameter default(s) repaired in Assembly-CSharp.dll.`, `Loading [ForestOverlay 0.24.441]`, no restart line (`first-start-log.txt`). Title with the overlay's version line and the orange `ModAPI` and `Mods: ultimatecheatmenu.dll` flags, F2 opens the window. Slot 4 loaded: F1 opens the mod's menu, F2 the overlay beside it, the mod's God Mode and Flymode switches turn on.
- **Control,** the same without the updater file: `overlay off until the game is restarted`, no overlay at the title.
- `modapi-starts.jpg`: first start, F2 at the title, both windows in the save, the control.
- Second start after the second install: not looked at in the game with the updater in place.

### Seen beside it
- At the title the two flags cover EXIT TO WINDOWS, and BACK in the menus (v0.24.441; the last handover saw it with one flag).
- `NullReferenceException ... UltimateCheatmenu.UCheatmenu.Update ()`, thousands of times, and one in `writeIni`: known as the mod's own from T-0246, there without BepInEx too. Not measured again here.
- The mod's tab names lie over the overlay's version line, top left.

### Limits of the setup
- The game was started from its exe, not by ModAPI's Start game. Pressed once, it applied the mod and started copy 2, which closed itself after Play!. Likely cause, not proved: started from ModAPI's folder the game does not find `steam_appid.txt` and hands over to Steam. **Do not press it again for a copy: that could start the Steam install.**
- ModAPI's game path, Steam path and the mod's switch were written into its `configs/UserConfiguration.xml`, not clicked. It wants a Steam path even with "Steam connection" off.

### Put back
All of ModAPI's and the installer's files are out of the copy; file names and sizes outside the settings folder are the same as before, `Managed`, `core`, `plugins`, `patchers` and the settings folder compared by content: same. The mod also wrote `test.txt` into the game folder; moved out. ModAPI stays unpacked in `C:\ForestCopies\t39\modapi`, what it made in `t39\used`.

## Handover
On **45c5a6e9** (`claude/project-thread-fkgxi3`, the next release; holds PR 141 at bb5290e5):
1. `tasks/notes/T-1210.md` there, steps 8 to 14 of "everything that moves", new recordings.
2. T-1222: one placed, unfinished wall, the live wall and its replay copy side by side; the list is in `tasks/notes/T-1222.md` on `claude/project-thread-m4auz9`, section "To read live". Send both lists and the pictures' paths.
3. A run with a fight and a wall: do knocked logs lie crooked as in the run (step 5), does the blood on the screen show.

State: game and ModAPI closed, lock game-2 free, plugins (as found), config, spots and runs put back, checkout unbound. Slot 4 not saved to. `runner.txt` and the window size not touched. No Dev build of 45c5a6e9 made yet.
Tools `C:\ForestCopies\t39\tools` (all of t38's and mine), they name the checkout elastic-meninsky-51e915; originals to put back in `t39\keep\start`; last probe number 702. Real keys reach the game only with its window in front: `scripts/sendinput.py` from a checkout aimed at copy 2, checked with a picture, as another tester's game may take the focus back.
