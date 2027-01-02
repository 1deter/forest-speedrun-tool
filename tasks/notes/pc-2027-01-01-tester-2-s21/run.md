# T-2882 to T-2885 for v0.24.554, then sitting 16: tester-2 (a fresh one), 2027-01-01

Dev build of 418bac3f9 (calls itself v0.24.553), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`, real mouse and keys, sends off.
Pieces in `tools/` (`do.sh <piece>`), everything printed in `output.txt`.
Clean start: no error or exception of the plugin in the log; three warnings, the known ones: HarmonyX's isBatchMode, SteamAPI_Init, FirstPersonCharacter not found yet.

## T-2882.md (T-2882, T-2883, T-2884), 1920x1080, a checkpoint of kind EVENT

| Step | Result | Seen |
|---|---|---|
| 1 (T-2884) | **FAIL, one name** | All 780 rows rolled through by the wheel, twelve groups (`event-groups.jpg`). Under the list nothing, only PICK AN EVENT stands there. One name is cut, and it is the tool's own, not the game's: ENDGAME, "KEYCARD DOOR (VAULT, GOLD AUTOMATIC DOO..." (`cut-name.jpg`; `GameEvents.cs:108`, "Keycard door (vault, gold automatic door)"). Read from the list's own record of cut rows: no other row was cut, the game's items, buildings and clothes included. A spot with an unknown event: not played, optional |
| 2 (T-2882) | PASS | `bar.jpg`: the thumb pressed and dragged down, then up with the pointer 250 pixels beside the bar: the list follows, the thumb yellow, nothing picked; let go, it stays there, still open. A press on the track under and over the thumb jumps there. Then a row clicked: PASSENGERS FOUND: 28 picked, the list shut |
| 3 (T-2883) | PASS | `lit-row.jpg`: the pointer held still on a row, one notch: the row now under it is lit; three more: again; ENTER picks that one (GOLD KEYCARD: RED ELEVATOR) |
| 4 | PASS | DOWN twice, the bar to the end, ENTER: STORY PROGRESS (ANY), which was in view and lit |
| 5 | PASS | A press beside the list shuts it, ESC shuts it, the pick unchanged both times |
| 6 | PASS, on another list | RESOLUTION offers three sizes here, so its list has no bar. Played on GRAPHICS > COLOR GRADING, twelve choices (`color-grading.jpg`): drag down, drag up with the pointer beside it, a press on the track; every value of the page and the field of view as before; ESC shuts the list alone |
| 7 | PASS | `group-list.jpg`: nine other groups (made for it, put back), E typed, the list dragged to its end, the pointer on the bar and moved, ENTER: the group is E |

## T-2885.md

The size picked in the game's own RESOLUTION list each time.

| Step | Result | Seen |
|---|---|---|
| 1 | PASS at 1920x1080, 2560x1440 and 2560x1664 | `chevrons.jpg` (RESOLUTION and WINDOW MODE, four times enlarged), PRESET measured too: crisp, no line through them. Chevron 14, 19 and 21 pixels wide beside capitals 13, 18 and 21 pixels high. Against the width of its word it is 0.123, 0.119 and 0.115 (WINDOWED): about 1.5 pixels under the exact share at 2560x1664, not to be seen by eye. The row itself grows 1.42 times from 1080 to 1664, the chevron 1.5, the letters 1.6 |
| 2 | PASS but for the link's arrow | `icons.jpg`, the three sizes: a ticked box, a cap's remove cross and the chevron of Settings > DEATHS, each crisp, no seam, no blur, the same shape and weight; unticked boxes looked at on GAME and WORLD at 2560x1664. The small arrow of a link stands on the run file's Runs page only |

## For who plays next

- `own_size` of `tests/rounds/41_game_options.py` stops with "RESOLUTION's list has no ...": a list leaves out the value it has now, so the old one is never found there. `o4.pick(r, row, o4.items(r, row)["2560x1664"])` does it (`tools/c2.py`).
- `T-2882.md` step 6 names RESOLUTION: with three choices there is no bar on this PC. COLOR GRADING (12) and LANGUAGE (15) have one.

## Sitting 16: T-1712 but for its game save; the rest not played (context full)

T-1712, `CaveEntrySkipSweep` switched by hand over the bridge (`PerfPatches _self.ApplyCaveSweep` / `RemoveCaveSweep`), Cave 5's door on foot, God mode on, enemies off,
frames from 20 ms, private memory of the process after each round trip (`tools/t1.py` to `t8.py`). Off again after.

| | Frames of 20 ms and more, in | out | Memory after each trip, MB |
|---|---|---|---|
| off, seven trips | 388, 378, 386 + 144, 379, 380, 382, 386 | 38, 37, 37, 38, 37, 37, 37 | 3004 2995 3000 2997 3001 3001 3002 |
| on, five trips | 25, then none | 35 each | 2997 2990 3001 3001 3001 |

(The first number of each line in `output.txt`, 20, is the limit itself, not a frame.)

| Asked | Result | Seen |
|---|---|---|
| Nothing longer than 50 ms, two `skipped a cave entry's asset clean-up` lines an entry | PASS | as the table; two lines at each entry, no clean-up in the log |
| Memory over five trips | PASS | it does not climb, on or off |
| An exit at once after the entry | PASS | the walk out began as soon as the walk in ended; out at the door, two skipped lines, no error |
| A Quick load out of the cave, into it, out again | PASS | captures made with the switch on; each at its place, world whole (`sweep.jpg`), no error, memory 2871 to 2877 |
| A game save on the surface still logs its clean-up | **not played** | `LocalPlayer Stats.JustSave` only opens the slot screen (last picture); a slot has to be clicked there, slot 5 and no other |

Left of sitting 16: T-1712's game save, T-0953, T-1603 step 9, T-1358, T-1424. Left of T-0593: the small arrow of a link, run file's Runs page, at the three sizes;
it goes with the `--run-file` start that T-0953 and T-1358 need.

## The PC afterwards

One start, ended by the script with exit code 1: the known 1920x1080 line, and an undo of a mistyped call of mine (the switch had been put off by hand, read as False).
Copy 2 holds both Dev files of 418bac3f9 (e617a7cb4bc6, 6634aa9f62b9). Saves put back from `C:\ForestCopies\keep-tester2-0101-554`. Window 2560x1664, read again after the game had closed.
One click of mine picked 2560x1440 in the game's RESOLUTION; 1920x1080, as it was, picked again afterwards. No other game option touched, field of view 95. Steam running, not restarted. Locks free, `game-copy.py off` run.
