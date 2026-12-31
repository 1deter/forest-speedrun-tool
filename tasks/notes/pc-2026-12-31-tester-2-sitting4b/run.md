# Sitting 4b (tasks/notes/hand-sittings.md). tester-2, 2026-12-31

Dev build of 0acaa620e (it calls itself v0.24.543), test copy 2, slot 5 (list looked at: ANONYMOUS), `alone` held, one start, 35 pieces, no crash.
Website a local one. About 30 minutes from the save loaded to the end. 3a was not started.

| Task | Result | Seen | Minutes |
|---|---|---|---|
| T-1172 | 1 PASS, 2 FAIL for a savestate | **1.** Three of 36 planks cut in the run: whole and broken in the replay at the run's moments, also after a jump back (`cave-planks.jpg`; log `Replay breaks: at 33.17 s 3 panel(s) broken`, run 33.18). Played to its end, a real ESC: back at the old place (0.0 m), 36 planks before WATCH and after it. **2.** From a cave moment: Quick load right (0.0 m off), checkpoint right (at the box's edge, clock resumed), a real ESC after each opens the pause menu and moves nobody, log `off - a restart` / `off - a state is restored`, no `cave switch` after it. A **savestate** captured on the surface: 3.4 m under the ground, I-1720 below | 17 |
| T-1181 | PASS | Noclip, health and its target 40 / 40: 20 s with three cannibals called beside him (`angry`), 10 s at 34 m deep in the sea, both stay 40 / 40. WATCH: 40 / 40 before and after (the run's own 100 shown in it). A hit of 20 inside a replay changed nothing. Log `Deaths: no damage` each time | 7 |
| T-1368 | PASS | Three timed bombs thrown by the key, 3 blasts in the log, `3 explosion(s) recorded`. Nine moments, three around each blast: smoke, broken shelter and flying logs as in the run (`three-bombs.jpg`: run above, replay below). Longest frame from WATCH on: 191 ms | 5 |

Minutes are of game, rounded, with the tries that went wrong.

T-1181 was set to confirmed. `tasks.py` refused T-1368 (evidence `--by tester-2`), so it stays open; T-1172 stays open for I-1720.

## I-1720: under the ground after a savestate

`restore hand4b-away` (captured at 620, 95.05, -693) while the replay plays a cave moment. He then stands at y 91.67, `Grounded` False, no fall; W walks him on at that depth, Jump does nothing, the same 12 s later. The picture is from below the grass (`savestate-in-cave-replay-under-ground.jpg`: the one right load, then a wrong one).

| Loaded | Wrong |
|---|---|
| over a cave moment (two runs, one in Cave 5, one at the planks) | 8 of 9 |
| over a surface moment | 0 of 2 |
| without a replay | 0 of 5 |

The Quick load and the checkpoint, once each from a cave moment, were right. Their states lie 30 m from this one; whether the place or the kind of load makes the difference I did not test.
The log says `surface state set, 23 cave mouth(s) blacked out` for the wrong load too.

## Not certain

- T-1181: my first WATCH after the cannibals read 40 before the typed line and 28 when the replay began, 28 after it. The replay kept what it found; the 12 went before it. A second time, no cannibals called: 40 throughout.
- T-1368: the brown dust of the shelter's collapse is in the run and not in the replay: known, I-1243 and I-1500.

## Lines of the page that were wrong (corrected there)

- T-1172: the planks at (-1297, -181, 1225) are in another cave. A `tp` there from inside Cave 5 finds none, even after 25 s: `tp` to the surface first, then there, `wait 5`.
- T-1172: `RestartFromCheckpoint` acts on the spot last restarted, not on the one watched: `restart` it first. `select` is not enough.
- T-1181: `tp` ends noclip (`Noclip: off (the player was moved)`): go there first, then noclip, then God mode off, then the 40s. My first try drowned him; the save was loaded again.

## The PC afterwards

Game closed by the script, Steam runs, `game-copy.py off` run. Saves: 0 of 48 files had changed (backup `C:\ForestCopies\saves-kept-sitting4b`, kept). Window size read after it: 2560x1664.
`play-hands.py` ended with code 1 for the app's own copy of that size (1920x1080), as in 4a. Six `hand4b-*` run folders stay in copy 2.
