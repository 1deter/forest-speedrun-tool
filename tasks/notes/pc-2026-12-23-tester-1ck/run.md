# PC tester "tester-1", part 79, 2026-12-23: v0.24.498 released and smoked

Main install, 1920x1080, started from its exe (tester-2's copy ran beside it for most of it), sends off. Follows `pc-2026-12-23-tester-1cj`. Stopped at the context cap.

## T-1620.md, Dev build of 4eea80cb4, before the tag: PASS, all five
| Step | Result |
|---|---|
| 1 config true, no line | PASS: config true, the log line, the file gets `true`; second start without the log line |
| 2 config false, no line | PASS: false stays, `false` in the file |
| 3 switch in Edit HUD | PASS: without the line: on (also coming from a profile with it off), line written; with `false`: off |
| 4 file held open by another program | PASS: "not read (Sharing violation...)", config stays true, also after closing; next start with the file free: true, line written |
| 5 New, Reset, new install | PASS: off each time (New and Reset from a profile with it on). New install = no plugin config and folder, but for the bridge switch and the dead site address |

## Release: done
Tag v0.24.498 on 4eea80cb4, pre-release, both DLLs and `SHA256SUMS.txt`.

## T-1621
| Step | Result |
|---|---|
| Dev build of the tag | PASS: `e2e.py --smoke --release v0.24.498` 2/2 |
| Update from v0.24.497 in the game | PASS: AVAILABLE, UPDATE, DOWNLOADED, installed at the next start, both hashes equal the release |
| RESTART TO INSTALL | **NOT TESTED**: tester-2's game was running |
| Timed spot | PASS: 3.568 s at a walk (v0.24.497: the same), 1.617 s sprinting, 11.582 s with a stop |
| WATCH | PASS (`watch-bar-esc.jpg`): the timeline and the key row end before the dial, the bar goes and comes back with SPACE |
| ESC | PASS: the view from before; log: health 100, stamina 53 as before |
| Death, On death = RELOAD SAVE | PASS (`death-reload-save-clock-stands.jpg`): log `unfinished after 00:02.069 (reload on death`, after the load ABORTED and 2.07, the same 3 s later |
| Death, On death = DEFAULT (denis' setting) | **The clock runs on** (`death-default-clock-runs-on.jpg`): fall death, twice the game's capture, the clock goes from about 2 s through the black screen to 19.99 s, until R. See below |
| R during the capture | PASS (`restart-out-of-capture.jpg`): back at the spot, new run |
| Death in an official run, release files | **NOT TESTED** (the run file has no way to fall on demand without the bridge) |
| Log | no error of the plugin's: `SteamAPI_Init() failed` (exe start), and once, in the reload after the death, Unity's "GameObjects can not be made active when they are being destroyed." Whether that one is old was not checked |

**DEFAULT and the clock:** `plugin-concepts.md` *Deaths* names a stopped clock for run mode and for the two reloads, nothing for a practice run whose first death is the capture. The game goes on after it, so I take it for meant, not for a fault of this release; v0.24.497 was not compared. If it should stop, that is a decision for denis.

## Seen beside
After a left click during the capture and R at once, the input overlay showed M1 as pressed for at least 25 s, through the next fall and capture, with the button up (`restart-out-of-capture.jpg`, bottom; `sendinput` click, down 50 ms). Tried once. Whether a real mouse does it, or an older build, is not known.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\241154574631\scratchpad`: `t`, `t44`, `restore.py`, `keep` (both logs of the release files). Copy, replace that id and `competent-brahmagupta-61e684`, take your own `bak` first.
- New, also here: `fl.sh` = start to the title in 18 s; `tc.sh` = denis' config with the test values (key and token empty); `hp.py` = the ShowRunTimer line in profile files; `pick.py` = clicks in Edit HUD; `hold.py` = holds a file open; `fallx.py` = the fall with pictures. The fall spot: spawn 650 185 -693, start box 6 6 6 there, God mode off: a death with the run still going, no bridge needed.
- Left: RESTART TO INSTALL with no second game; the death in an official run on the release files.

## End
Game closed, my locks free. v0.24.498's release files installed, v0.24.497 as `.bak`, last start: title at 2560x1664. Config, patchers, runner.txt and saves equal my start copy, all 94 registry values unchanged, nothing imported. Slot 1 taken out. Only files of my own runs removed. Key and token were empty in the test config, none printed. Tester-2's game was never touched.
