# IL answers, 2026-12-22

Read from the installed `Assembly-CSharp.dll` / `-firstpass.dll` (no game
started), for T-1190 and T-1210: what a replay needs to know. "Data" means the
value sits in a prefab, a scene or the item database, so IL can't say it: read
it over the bridge. Numbers marked *default* are constructor values a prefab
may override. **Nothing here was proved live.**

All reader branches are merged here (nlrdfw, c7jjte, il-enemy-state). All parts
are read; what is left is data, listed in each file.

| You want to know | File | Part |
|---|---|---|
| Bombs, dynamite, blasts | `a-bombs.md` | T-1190 A |
| Dead bodies, skinning, cutting up | `b-carcasses.md` | T-1190 B |
| Key prompts and hold bars | `c-prompts.md` | T-1190 C |
| The survival book, its pages, the map page | `d-book.md` | T-1190 D |
| The bag, the crafting mat, item icons, views | `e-inventory.md` | T-1190 E |
| How sounds are played, looped, stopped | `f-sound.md` | T-1190 F |
| Effects on the runner's screen (breath and rain drops: by name search only) | `g-screen.md` | T-1190 G |
| Lighter, flashlight, burning items | `lights.md` | T-1190 |
| Animals, fish, birds, traps on them | `animals.md` | A1 to A9 |
| Cannibals: state, pose, fire, wounds, sounds; babies' health and removal | `enemies.md` | A10 to A12, rest of A8 |
| Trees, bushes, pickups | `world-1-trees-pickups.md` | T-1210 block 1 |
| Doors, elevators, crates, endgame devices | `world-2-doors-devices.md` | block 2 |
| Clock, weather, wind, clouds | `world-3-clock-weather.md` | block 3 |
| Fires, traps, buildings, damage | `world-4-fires-traps.md` | block 4 |
| Sled, raft, glider, other rides | `world-5-rides.md` | block 5 |
| Cutscenes, the plane opening, the red man, black screens, sleep | `world-6-cutscenes-sleep.md` | block 6 |
| Notes, pictures, tapes, map pieces, toys in the hand | `world-6-cutscenes-sleep.md` Q3 | block 6 |

Reading tip: the old UnityScript classes (`TurnOffLeaves`, `SuitCase`, `Berry`,
`BreakWood` and more) are in `Assembly-UnityScript.dll`; a search of
`Assembly-CSharp` alone misses them.

The readable listing prints a local's `x--` wrongly: `v = (v - 1)` then
`if (v <= 0)` is a test of the value **before** the step. Where a count hangs
on it, check with `ilscan body`.
