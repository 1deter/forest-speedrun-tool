# PC tester "tester-1", part 19, 2026-12-22

Goes on from `pc-2026-12-22-tester-1b/run.md`. Main install, Slot 1, main at 77fa6be6.

## Which PlayerStats methods ignore Cheats.GodMode (IL only, nothing proved live; for PR 105)
IL: `playerstats-il.txt`. `Cheats.GodMode` is read in three places only: the end of `Update` (health and target back to 100 each frame),
the end of `Hit` (health back to 100 before `CheckDeath`), the start of `CheckDeath` (returns).

| Method | Lowers Health | Death | Called by |
|---|---|---|---|
| **`HitShark(int)`** | yes, no check | **yes: Health < 1 calls `DeathInWater` directly**, past `CheckDeath` | `Fish.OnTriggerEnter` (typeShark, tags Player / PlayerNet / playerHitDetect), `SendMessageUpwards("HitShark", 55)` |
| `DeathInWater(int)` | no | yes: `KillMeFast` in 7 s, `toDeath`, then `GameOver` 6 s later | `HitShark`, `CheckDeath` |
| `Fell()` | yes, -200, no check | yes: `KillPlayer` directly | nothing in Assembly-CSharp by call or string; a scene FSM could, not looked into |
| `Explosion(float, bool)` | yes, no check | no: only through `CheckDeath` | `Explode`, creepy charger, traps, rocks |
| `Bleed()` | yes, -1, then `Hit` | no: only through `CheckDeath` | no starter found |
| `HealthChange(float)` | the shared subtraction, no check | no | all of the above, and food |
| `KillMeFast`, `KillPlayer`, `FallDownDead` | no | yes, no check, but only reached from the methods above (`KillPlayer` also from `PlayerRespawnMP.Update`, multiplayer) | |

All of these go through `Hit`, so god mode covers them: enemies, animals, traps, fire, poison, bad food and water, falls (`HandleLanded`),
and the four `Hit` calls inside `Update` (not told apart here).

- The shark: 55 a bite, so two bites kill from 100 with god mode off. With it on `Update` heals between frames, so only two sharks in one frame would.
- Noclip at d7b3b148 sets no god mode (`src/Game/Noclip.cs` only holds the air), so any of the damage above reaches a flying player.
- `DeathHooks` patches `CheckDeath` and `Fell`, not `HitShark`: a shark death goes past the plugin's death handling too.
- Fits the death at (1400, 20, 700): health 0, "off (a cutscene)", GameOver. No shark was seen, so it stays a likely cause.

## PR 106, T-1068, at 1c00213f + main 77fa6be6 (local merge in tester1-106): steps 2-6 with real clicks, 2560x1664
One line breaks the PR's own rule (fault 1), one ESC fault that the PR's diff does not touch (fault 2). Steps 7-10, 1024x768 and e2e NOT DONE.

### Faults
1. **"Sending 2 runs." stays under On the site after the runs are up and the tick is on** (Practice EDIT; `yA.jpg` y3, y4): 4 s after the tick,
   after the overlay was closed and opened again, and in a shot after that. Seen on one spot. On main the same line is longer; not compared.
2. **ESC in Settings > GENERAL's "Delete the runs from the website?" box closes the whole overlay too** (2 of 2). Log, first time: `delete my runs box closed`,
   then `PauseEntry: Esc - back to the game`. The Practice boxes (replace, delete, stop timing) keep the overlay open. The box's ESC code is not in the PR's
   diff, so main likely does the same: NOT CHECKED there. Looks like the ESC fault of PR 105 (part 18, fault 2).

### Steps
| Step | Result |
|---|---|
| 2 Inputs: ADD KEY, mouse click / W again / F9 / G | PASS: "Use the Mouse buttons tick." (still waits for a key), "W is already added.", "F9 cannot be added.", G lands with no line |
| 2 zero keys (every x clicked), DEFAULT KEYS | PASS: "No keys yet."; the mouse tiles stay; the keys come back with no line |
| 3 KEY REMAPS: add K, same again, K for another action, E, remove | PASS: no line, "Already in the list.", "K already does Jump.", "E already does Take, Build in the game.", no line (`oA.jpg`) |
| 4 website row, address dead | PASS: "Not opened: the website did not answer." OPEN with an answer NOT CHECKED (it opens the browser) |
| 4 held reports: DELETE, SURE?; SEND | PASS: the row goes, no line |
| 4 delete-the-runs box | PASS for its text, one line inside the frame; not confirmed; fault 2 |
| 5 new name + ENTER, DUPLICATE, DELETE box and delete, RESTART on the strip | PASS, no line after any |
| 6 SAVE HERE: no start and no times; over a start; first start with 2 times | PASS: no line; title alone; "2 times leave the comparisons." Over a start that has times NOT CHECKED |
| 6 On the site with no run; off (box, then "Off the website, 2 runs."); on | PASS but fault 1 |
| 6 untick TIMED | PASS for the box: "The start and end zones go."; not confirmed |
| 6 delete the start | NOT CHECKED: I found no control for it on the EDIT page (`DeleteStartState` is called from `PracticeModule.cs:2676`) |
| 6 DELETE STATES, RESTART from a checkpoint | NOT DONE |
| 7, 8, 9, 10; everything at 1024x768; e2e | NOT DONE |

Seen, not judged: after ADD KEY the pointer is still on it, and its hover tip covers the refusal line under it until the mouse moves (`iA.jpg`).
The Inputs page's grey lines and "Press the key to add" are in another typeface than the rest of the page. Neither compared with main.

## Handover (stopped at the 250k context cap)
Left: the rest of PR 106 above; then PR 115 at ad3f22a8, PR 105 (new head from the coordinator), main 77fa6be6 (T-1038, T-1042, T-1045, e2e runmode),
PR 112, the Trees pool error, T-1036. None of those started.
- **Website steps ran against a local site**, never the live one: `dotnet run --project site/ForestSite --urls http://127.0.0.1:5083` with `FOREST_DATA` in a scratch
  folder, `testcfg.py http://127.0.0.1:5083`, `Site.Token` emptied so the game registers there. It answers 503 to problem reports. Good for step 8 too.
  That launch writes `%APPDATA%\ForestOverlay\runner.txt`: remove it after, there was none before.
- Tools: part 18's folder plus `tools/` here (`c.py` click + shot, `sh.py` contact sheet, `d5b.py` makes a timed spot and runs it twice with W, `d7.py` / `d8.py` EDIT page).
  `nc.py` holds the checkout's path, `back.py` the backup's. OPEN and similar words: click their middle, the edge misses.
- State: game closed, config and plugins equal to the copies from the start, `runner.txt` removed, local site stopped, `game` lock freed. No save was made in game.
