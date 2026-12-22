# IL answers, 2026-12-22

Read from the installed `Assembly-CSharp.dll` / `-firstpass.dll` (no game
started). Answers T-1190's **IL** parts. "Data" means the value sits in a
prefab or in the item database, so IL can't say it: read it over the bridge.
Numbers marked *default* are constructor values a prefab may override.
Nothing here was proved live.

| File | Part | State |
|---|---|---|
| `a-bombs.md` | A: bombs and blasts | done, except what is data |
| `f-sound.md` | F: how sounds are played | done, except event paths that are data |
| `lights.md` | lighter, flashlight, burning items | done |
| `b-carcasses.md` | B: bodies, skinning, cutting up | done, except what is data |
| `c-prompts.md` | C: key prompts and hold bars | done |
| `d-book.md` | D: the survival book | done, except what is data (D3, D4 are live) |
| `e-inventory.md` | E: the inventory and the mat | done |
| `g-screen.md` | G: effects on the runner's screen | done; breath and rain drops by name search only |
| `animals.md` | missing kinds, A1 to A9 | done, except baby AI / health / removal (A8) |
| | missing kinds, A10 to A12 (cannibal actions, sounds, effects) | not started |
| `world-3-clock-weather.md` | T-1210 block 3: clock, weather, sway, clouds, birds' time | done (IL) |
| `world-1-trees-pickups.md` | T-1210 block 1: trees, bushes, pickups | done (IL) |
| `world-2-doors-devices.md` | T-1210 block 2: doors, elevators, crates, endgame | done (IL) |
| `world-5-rides.md` | T-1210 block 5: sled, raft, glider, other rides | done (IL) |
| `world-4-fires-traps.md` | T-1210 block 4: fires, traps, buildings | done (IL) |
| `world-6-cutscenes-sleep.md` | T-1210 block 6: cutscenes, sleep, notes | part done, its *Still open* list is next |

Reading tip: the old UnityScript classes (`TurnOffLeaves`, `SuitCase`, `Berry`,
`BreakWood` and more) are in `Assembly-UnityScript.dll`; a search of
`Assembly-CSharp` alone misses them.

The readable listing prints a local's `x--` wrongly: `v = (v - 1)` then
`if (v <= 0)` is a test of the value **before** the step. Where a count hangs
on it, check with `ilscan body`.
