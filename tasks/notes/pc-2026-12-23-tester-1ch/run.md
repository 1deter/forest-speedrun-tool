# PC tester "tester-1", part 76, 2026-12-23: v0.24.497 released, smoked, and T-0922's open steps

Main install, 1920x1080 unless a row says otherwise, started from its exe because tester-2's copy ran beside it. Real keys and mouse under the `game` lock: `alone` is refused while game-2 is held. Follows `pc-2026-12-23-tester-1cg`. Stopped at the context cap.

## Release: done
Tag v0.24.497 on 751131f6d, pre-release, CI green, both DLLs and `SHA256SUMS.txt`. Between the game-tested 67531306a and the tag only the version number differs in the plugin's sources (`src`, `practice`, `patcher`, `collectibles`, csproj).

## T-1611: PASS, two things not proved
| Step | Result |
|---|---|
| Dev build of the tag | PASS: `e2e.py --smoke --release v0.24.497` 2/2 |
| Update from v0.24.496 in the game | PASS: UPDATE, DOWNLOADED, installed at the next start, hashes equal the release |
| RESTART TO INSTALL (ENTER) | It closed the game. **Coming back by itself NOT PROVED**: it starts through Steam, which said "Game already running" because of the copy. I closed that box and started the exe |
| Timed spot, release files | PASS: 3.568 s and 14.749 s |
| WATCH, replay bar | PASS: there at 1.5 and 3 s, fading at about 5 s with the runner's lines coming in, gone at 7 s, back with SPACE |
| ESC | PASS: same view as before WATCH; the log says health 100, stamina 52 as before |
| Death and restart | PASS: a fall (`Death (Capture, GameDeath)`), R about 1 s later, armed at the spot, still in the game 11 s after, next run 3.567 s. **The clock stopping at the death was NOT seen**: going to noclip had ended the run |
| Log | no error of the plugin's; only `SteamAPI_Init() failed` (exe start) and the dead test address |

## T-0922 step 4, Dev build of the tag
| Part | Result |
|---|---|
| Empty Practice page [K] | PASS (`empty-practice-f6.jpg`): F6 NEW SPOT HERE white, gold under the mouse; F6 and a click each make a spot; grey at the title |
| Runs, ENTER PLAY | PASS: white, gold under the mouse, starts the run |
| Runs, PLAY ANYWAY and the box's ESC BACK | PASS: same. PLAY ANYWAY was not pressed |
| Runs, RULES and CHECK NOW | **DIFFERENT** (`runs-hover.jpg`): at rest 219 grey-white, under the mouse pale yellow (255,237,140); PLAY is 255 white and (195,167,0). They use `CHover` |
| Send box | PASS: ESC BACK, CTRL V PASTE and ENTER SEND white, (197,170,2) under the mouse; SEND grey until a link is in. Sent to `scripts/fake-src.py` with a made-up key, nothing went to speedrun.com. DELETE and OPEN ON SPEEDRUN.COM seen, not pressed |
| Finish screen's keys [I] | PASS (`finish-keys.jpg`) at 1920x1080, 1440x1080, 1024x768: default width one row; narrowest two rows at the default width's size, nothing cut. Width set over the bridge, not dragged |

## Found
1. **CHECK NOW hides a failure** (`check-now-failed.jpg`): with the site gone and an empty board already read, the page keeps "NO RUNS YET." and "checked a moment ago"; only the log has the warning. In `RunsTabModule.Layout.cs` (about line 942) the "no runs" branch comes before the one that shows the error. CHECK NOW was brought up by turning the automatic refresh off.
2. RULES / CHECK NOW colours, above.
3. At 1440x1080 and 1024x768 the finish screen stands about 60 and 42 px right of the middle; at 1920x1080 it is centred. Reason not looked into.

## Not done
T-0922 step 3 (old config back, HUD profile without the ShowRunTimer line), the first-start box's ENTER under the mouse, step 2's key rows at 1440x1080 and 1024x768; RESTART TO INSTALL with no second game running; the clock at a death in the release files.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\245328078527\scratchpad`: `t`, `t44`, `restore.py`, `keep` (logs). Copy, replace that id and `gracious-mayer-80ef16`. **Take your own `bak` first**: `restore.py` puts `bak` back.
- New in `t\tools`: `ks.py <name> k:<scancode> c:x,y p:x,y h:code,secs w:s` = keys and a picture, works on release files; `hov.py` = words at rest and hovered with their colours; `finall.py` = finish screen at three sizes; `putcat.py` = the local category without the bridge allowed, which brings the warning box; `clippaste.py` = pastes a link, puts the clipboard back.
- denis' settings have god mode on: a fall does nothing until Settings > GAME > God mode is off.
- Slot 1 is out again: `t44\keep\slot1-1ca`.

## End
Game closed, all my locks free, local site and stand-in stopped. v0.24.497's release files installed, v0.24.496 as `.bak`, started once to the title. Config, saves and runner.txt equal my start copy, all 94 registry values unchanged (window 2560x1664), nothing imported. Only files of my own runs removed. Slot 1 taken out. The speedrun.com key was empty in the test config, or made up for the stand-in; no token printed. Tester-2's game was never touched.
