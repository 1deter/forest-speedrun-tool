# PC tester "tester-1", part 18, 2026-12-22: PR 105 (T-0451) at d7b3b148 + main 7dd035f8

Checkout `.claude/worktrees/tester1-105` (fd675e45, local merge). Real mouse and keys, 2560x1664. Goes on from `pc-2026-12-22-tester-1/run.md`.

## Faults
1. **ESC with the overlay open over a flight closes the overlay and ends noclip with the same press** (3 of 3: ticked in Views then ESC; F2 in
   flight then ESC, twice). Log: `PauseEntry: Esc closed the overlay`, `Esc - back to the game`, `Noclip: off (Esc)`. Closing with F2 keeps the flight.
   Expected (forest-ux, qa 11): the window closes, noclip stays on. Likely (from code, not proved): TickNoclip reads GetKeyDown(Escape) in the
   frame the menu is gone. Freecam does the same (1 of 1); not compared with main.
2. **ESC while typing in the Go to row closes the whole overlay** (5 of 5, key held 0.03-0.1 s, also after ENTER on "1 2"); expected: the row gets its
   old text back, the overlay stays. Log: `PauseEntry: Esc - back to the game`. Likely (not proved): the row ends its typing on the key event, the
   game reads the same Esc a frame later and finds nothing typing, as in T-1038. Whether other typed values of the overlay do the same on main:
   NOT CHECKED (a click on Draw distance's number did not start typing).

## Steps of T-0451's qa line
| Step | Result |
|---|---|
| 1 typing, letters refused, GO yellow for three numbers, grey for two; ENTER and a click on GO | PASS, same view direction |
| 2 Ctrl+V of "(x, y, z)" into Cave 6 and back | PASS; all cave scenes stream, frames to 137 ms and one of 386 ms |
| 3 "1 2" ENTER | red, nothing moves: PASS; ESC: fault 2 |
| 4 captured after a first death, pause menu: Go to; Practice tab RESTART (a click); `go` over the bridge with the menu open | PASS 3 of 3: menu closed, timeScale 1, he walks |
| 5 no jump on leaving | PASS (view equal before and after) |
| 5 wheel in freecam | PASS: 41 -> 96 -> 64, two items held; held items before the wheel not compared |
| 6 3 m under the ground, god mode off | PASS: lifted 3.1 m, health 100 |
| 7 through the roof into Cave 6 | PASS: cave state, light and props on, put down 1.5 m; the 0.25 s was not timed |
| 7 edge of a cave wall | PASS: moved 0.19 m; deep in a wall NOT CHECKED |
| 7 inside a cliff cap on the surface | PASS: lifted 5.7 m on top; a free-standing boulder NOT CHECKED |
| 8 ESC 100 m up | PASS: falls from rest; the game's own fall damage left health 2 |
| 9 one-sided roof, built house | NOT CHECKED |
| 10 under water, rebreather, god mode off, about 50 s | PASS: its air stayed 209.5, health 100 |
| 10 lungs only (`UseRebreather` set false by hand), 36 s of a 25 s breath | PASS: timer 0, health 100; without noclip the timer runs (4.2 s) |
| 11 overlay in flight | hangs still, mouse and W do nothing, view does not jump, flies on after F2: PASS; ESC: fault 1; the game's own pause list NOT CHECKED (ESC ends noclip) |
| 12 freecam and noclip end each other | PASS both ways |
| 13 timed attempt | PASS, ended as "placed at a spot" |
| 13 the restart key (R here) in flight | PASS, noclip off, spot restored; "armed" was not in the lines I read |
| 13 capture in flight, restore | PASS: hung still, flew on, the restored player fell, landed with 100 and walked |
| 13 Save spot here (QuickSaveSpot over the bridge) in flight | PASS: hung still, flew on; that spot was not restarted |
| 13 Save game here; ESC during the save; a cutscene or death taking him in flight | NOT CHECKED, but see "died" below |
| 14 rope, cliff, raft, sitting (the game's flags set by hand, not the real thing) and hanging after a death | PASS, refused with the notice |
| 15 fullbright shots 20 / 60 / 100, 16 Settings > KEYS, 17 frame time, 1080p and 1366x768 look, e2e with runmode | NOT DONE |

## Seen, cause not found
- **He died once in noclip** in deep sea (1400, 20, 700), god mode off: in the first lungs run noclip went "off (a cutscene)" at a moment I did not
  sample, health 0, then the game's GameOver. The second run of 36 s, sampled every 1.5 s, was clean. A shark is a guess; I saw none.
- Rebreather: the game puts it on in the sea and it stays on after a teleport to land, with no noclip too. After a Quick load to a spot saved without
  it, it is still worn (seen on screen twice; log: "held at capture: nothing ... one too many taken out of the bag: Rebreather"). Not this PR's as far as seen; not compared with main.
- After the capture a click on RESTART showed a leafy plant close to the camera at the spot; not there on the next restarts.
- One line, twice in this launch: `[Exception] ArgumentOutOfRangeException ... List<GameObject>.get_Item`; not looked into.

## Handover (stopped at the 250k context cap)
Left: the NOT DONE / NOT CHECKED rows above; then PR 106 at 1c00213f, PR 115 at ad3f22a8, PR 101 at 1d9f3dfb, PR 112, the Trees pool error, T-1036.
Tools (`tools/`): `back.py` holds a scratchpad path to change, `m.py` a worktree with the MCP server built (tester1-107; tester1-105 has none).
`h.py`: `R` bridge, `S` shot, `cl(x,y)` click in 1300 px shot pixels, `key`, `typ`, `hot`. `fly.py`: `nc`, `flyto`, `land`. `die.py`: capture after a first death.
God mode is a plugin setting: `setting game.godmode false`. The window stays 2560x1664 after `Screen.SetResolution` (borderless option): turn that off for 1024x768.
State: game closed, `game` lock free, config and plugins equal to the starting copies, Slot saves equal to C:\ForestCopies\saves-backup-2026-12-22c,
`runner.txt` (made by my launch, dead address only) removed. Sends off, speedrun.com key empty, nothing submitted.
