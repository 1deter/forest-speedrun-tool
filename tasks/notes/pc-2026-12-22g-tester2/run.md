# PC tester-2, 2026-12-22 01:53 UTC on - handover

Game copy 2 (C:\ForestCopies\2), slot 4, Dev builds, 1920x1080. Before this: `../pc-2026-12-22f/run.md` on claude/project-thread-0c9qy2.
Stopped at the 250k context cap after PR 106's click-free steps.

## The console question: YES
With `Cheats.DebugConsole` False all along: a GameObject, `SetActive(false)`, then `TheForest.DebugConsole` added to it. `Awake` does not run on an
inactive object, so it does not destroy itself; its private methods answer to reflection.
- `_checkDay "on"`: no error. Where its text goes was not found (nothing in BepInEx's log).
- `_caveLight "on"`: `CaveLight` under the player, mean brightness 12.8 -> 231.4 (noise 0.65), near white in the lab; `"off"`: 11.6 (`console-light.jpg`).
- Destroying the console object leaves `player/CaveLight` (inactive): destroy it too.
- Over the bridge the component goes on with `call #h GameObject.AddComponentInternal DebugConsole`; the plugin can use `AddComponent(Type)`.
- Only these two are proved. Coroutines do not start on an inactive object; read each command's IL for what `Awake` / `Start` set.

## PR 101 (b3356fc6 + main 7dd035f8): PASS
| Step | Result |
|---|---|
| T-1045 finished spot | PASS: F7 RESTART, F3 HIDE, thin light caps (`finish.jpg`); F7's function restarts and arms. "No RESTART on an official run": NOT CHECKED |
| T-1038 pause menu | PASS: 90 typed, Esc: 95 again, Fov 95, Options open; Esc again: the pause list (`esc.jpg`). Esc was the bridge's `press Esc`, typing begun over the bridge: the real key event NOT CHECKED |
| T-1038 title | NOT CHECKED: the bridge's Esc does nothing there even with no typing. Needs a real key |
| T-1042 (on main already) | PASS in game by day: two cubes per choice (`tint.jpg`); title and night not checked |
| e2e without runmode | PASS, 6 of 6 |

## PR 106, T-1068 (1c00213f, main 7dd035f8 inside): no fault in what was checked, about half checked
| Step | Result |
|---|---|
| 1 Edit HUD profile | PASS: SURE? with no line, nothing after RESET / DELETE / NEW / DUPLICATE, taken name refused inside the frame (`p7.jpg`). Seen: that refusal line is in another typeface than the rest of the box; main draws it the same |
| 2 Inputs | Text only, page not seen: "Nonsense cannot be added.", "F9 cannot be added.". Already-added and zero keys NOT CHECKED |
| 5 LOCAL | PASS: "Load a game first." at the title; in game no line after create (group list opens) or duplicate (`p2.jpg`); `Delete` itself leaves no line. The delete box and the strip's restart NOT CHECKED |
| 3, 4, 6, 7, 9, 10 | NOT CHECKED: they need a click (or the run file alone) |
| 8 ONLINE | NOT CHECKED: the copy has a dead website address |
| e2e without runmode | PASS, 6 of 6 |

## Posted clicks do not work
The coordinator allowed mouse messages posted to the copy's own window (`tools/click.py`: checks the exe, the `alone` lock, cursor and foreground
window before / after). First try missed: the script was not DPI-aware (fixed). Second try, right size and place on the VIEWS tab: cursor and
foreground unchanged, and the game did nothing. Stopped there, as agreed: click steps are tester-1's.

## Bridge tricks
- NGUI buttons: `call #h GameObject.SendMessage OnClick` (Options: `MenuMain.OptionsButton.SendMessage OnClick`).
- A list element: `call <path>.SetValue <value> <index>` (`set` cannot). A typing's owner can be the empty string "": it is one shared object (`esc.py`).
- `m.py`: `M[id].` = a module, `H.` = the HUD widgets. The profile section draws only with `H._profileOpen` true.
- `inputs.AddKey` before that page was ever drawn starts from an empty list: it left `W` as the only key (config put back). Not checked by hand.

## Left, in order (coordinator, 02:06 UTC)
1. PR 114 (T-1066 steps in the PR and its task notes) + e2e. Not started.
2. PRs 103 + 108 (claude/project-thread-mdd9px) + their e2e additions. Not started.
3. T-0974, T-0975, T-0979, T-0980, T-1055. Not started.
STOP SOON not met.

## State left
- Game 2 closed, lock `game-2` free, `game-copy.py off` run in serene-gould-c4fb8c. The copy holds PR 106's Dev build (1c00213f).
- All 43 save files equal their hashes from the start. Config, spots and HUD profile put back; my test files removed.
- Held since my run: one problem report (the game's own FMOD "Failed to unload" error, already counted before).
- Backups made here: C:\ForestCopies\saves-backup-t5-start, C:\ForestCopies\t2\config-before-t5.
