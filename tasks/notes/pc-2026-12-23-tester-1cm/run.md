# PC tester "tester-1", 2026-12-23: v0.24.499 released, its update, Steam

Main install, sends off, key and token empty in the test config. Follows `pc-2026-12-23-tester-1cl`. Stopped at the context cap. denis on Steam and the PC, 21:59 UTC in the project chat, asked whether a tester may restart Steam: "yes, you can do what you will with the computer".

| Step | Result |
|---|---|
| Release | **PASS**: tag v0.24.499 on 7a8b7d55b, pre-release, both DLLs and `SHA256SUMS.txt`, hashes match |
| T-1627, update from v0.24.498 (release files, started through Steam) | **PASS**: AVAILABLE, UPDATE, DOWNLOADED; both files and the updater installed, hashes equal the release; title says v0.24.499 |
| T-1627, RESTART TO INSTALL (click) | **PASS only through the fallback**: Steam refused the start ("Game already running", AppError_16); the script started the exe itself, 112 s after the click. See below |
| T-1627, live site | **PASS**: practice page, a spot page (Andromeda bridge, 1:39.688) plays 1 s a second for the 11 s watched, no console error. The one category with rows links only to speedrun.com, so no run page of ours was there to open |
| T-1627, e2e smoke; timed spot with a building, WATCH, ESC on the release files | **NOT TESTED** |
| T-1617.md step 1, 1920x1080, Dev build of 7a8b7d55b | **PASS** for the labels (`T1617-step1-1920.jpg`): last mark and the x9 mark, FREE CAM: over the key row, clear of it; PLAYER: x9 over the row, the last mark (right of the row's end) just over the timeline. Input overlay at its default place: box 818, 754, 284 x 188, ends at 942, the labels start at about 954. Only the W cap was drawn (a replay shows only keys the run pressed), so its lower rows were judged by the box, not seen. The x9 count has air to the cap below. **NOT TESTED**: KEY HINTS off, 1024x768 |
| T-1617.md 2 to 4, 6 to 9; SEND's colour; T-1588.md | **NOT TESTED**; T-1588.md is tester-2's now |

I-0667's exception was not looked for: no run was recorded.

## Steam does not notice that the game has ended
- Seen after each exit from a Steam start: Quit called over the bridge does not count (that one was an exe start); the plugin's restart, and a real click on EXIT TO WINDOWS at the title, once each. The process was gone from the task list, `Running` in the registry stayed 1, no "no longer tracking" in `gameprocess_log.txt`. **EXIT TO WINDOWS is therefore no cure.** STOP in Steam's library left it at STOPPING.
- No process of the game or of our script was left after EXIT TO WINDOWS (looked by parent and by command line). After the plugin's restart the relaunch script itself was alive, as it should be, waiting for its 90 s; it was handed to explorer, so not the game's child. Whether Steam counts it was not tried.
- The ended process' object still existed, exit code 0, and among the processes readable without admin rights only steam.exe held a handle to it (`zomb.py <pid>`; services were not readable). After Steam's restart it was gone. So I take it for a fault inside Steam; not proved, and other PCs were not looked at.
- Only a restart of Steam cleared it: `stst.sh` (30 s, to the title).

## Starting the exe from its folder
The install has a `steam_appid.txt` (242760, of 30 November); not checked whether a runner's has one, I expect not.

| Start, each with Steam counting an older game as running | Result |
|---|---|
| exe, file there, right after a refused Steam start (21:57, and the fallback at 22:03) | `SteamAPI_Init() failed`; the 22:03 one: build id 12345678. By part 80's notes such a game reads the saves folder `0` |
| exe, file there, 22:05, no refused start in that Steam session | no failure, build id 20229486, Steam tracks it |
| exe, file moved away (two starts) | the game asks Steam itself (`steam://run/242760`), Steam refuses; in the start I watched the game ended by itself after about 10 s |
| exe, file moved away, `SteamAppId` and `SteamGameId` = 242760 in its environment (two starts) | no failure, stays up; build id 20229486 (seen in one) |

So: an exe start is not always "folder 0". **Read the build id at the title before a save is loaded or written: 12345678 = folder 0, 20229486 = denis' own saves.** The plugin's game check was the same in the exe start at 22:03 ("known Steam build", it reads the game's code). The run's stamp was not looked at.

For the relaunch script: on a PC without that file its exe start would likely end by itself where Steam refuses. Setting the two variables before that start is what worked here, twice; it was not tried in the script. I-0680, I-0681.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\546730374336\scratchpad`: `t` (`t\dll\dev499` = the Dev build), `t44`, `lay`, `restore.py`, `rel499` (release files, both logs). Copy, replace that id and `eloquent-fermi-adac9b`, take your own `bak` first.
- Order for the layouts: borrowed save in `0\SinglePlayer\Slot1`, `tc.sh`, `lay`'s two files, `python ..\..\t44\tools\spots0.py`, DLLs, `fl.sh`, **the build id**, `load.py 1`, `python ..\..\t44\tools\ldr.py 730`, `python rw.py old` (the run with marks: 29.022 at x 1501, x9 at x 1117), `s1.py` (sets the input overlay to its default place).
- `m.py` needs `scripts/build-mcp.py` run in the checkout first; without it a close does nothing and says nothing.
- `grab.py`'s clicks are for a 16:9 window; at 2560x1664 its 960-wide y is another.
- Left, in order: T-1627's timed spot with a building, WATCH, ESC on the release files; e2e smoke; T-1617.md 1 (hints off, 1024x768), 3, 4, then 2, 6, 7, 8, then 9; T-1613.md step 1, SEND.

## End
My game closed. v0.24.499's release files installed, v0.24.498 as `.bak`. Config and runner.txt equal my start copy, all saves and the Steam folder's too (compared before the last start, which went to the title only). Borrowed save out, `steam_appid.txt` back under its name. Nothing imported; the registry's window size is 2560x1664 (it was 1920x1080 at my start), beside that only the game's two session timers differ. Steam restarted at 22:09, `Running` 0; tester-2's game was up at that moment.
