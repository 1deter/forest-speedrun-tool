# The gate of v0.24.521, its last checks. "tester-1", 2026-12-27 from 16:55 UTC

Goes on from `pc-2026-12-27-tester-1-gate521/run.md`. Dev build of 9df17347e's sources (calls itself v0.24.520), both files, main install, slot 5 of saves folder 0 (ANONYMOUS), uploads and sends off, key and site token empty, site address dead, `RecordActors` on, `alone` held. Scripts: `tools/`.

## T-2611.md step 6, the cost: first play

Not good enough as proof alone: after 11 s he fell into the sinkhole and stood in the dark of a cave for the rest (178 m). The figures all the same: the run recorded 67 stones and sticks; `88 stones, 497 in the pools; 1952 readings, 0.015 ms each, worst 0.057 ms, 0 over 0.5 ms`. Played again on the surface, below.
File: 234510 bytes with the stones (73.8 s), 228974 without (71.3 s).

## T-2611.md step 6, the cost: PASS

Second start, 55 s of sprint to and fro on the surface through grass and trees, from (448.7, 109.6), 620 m (`cost-where.jpg`). `Replay stones: the run recorded 416 loose stone(s) and stick(s).` No `no more of them are recorded`.
All: 1936 readings, **0.014 ms each** (limit 0.1), worst **0.051 ms**, 0 over 0.5 ms. `LooseWatch Spent` after each 11 s, whole:

- `62 stones, 242 in the pools; 355 readings, 0.013 ms each, worst 0.026 ms, 0 over 0.5 ms`
- `69 stones, 260 in the pools; 395 readings, 0.014 ms each, worst 0.042 ms, 0 over 0.5 ms`
- `73 stones, 264 in the pools; 397 readings, 0.014 ms each, worst 0.044 ms, 0 over 0.5 ms`
- `76 stones, 268 in the pools; 395 readings, 0.014 ms each, worst 0.051 ms, 0 over 0.5 ms`
- `78 stones, 299 in the pools; 394 readings, 0.015 ms each, worst 0.035 ms, 0 over 0.5 ms`

With `_recordStones` off: 0 readings.

A third start, the same way: 419 stones, 1946 readings, 0.014 ms each, worst 0.045 ms, 0 over 0.5 ms, 617 m.

## T-2611.md step 10, the file's size: no limit given; the stones are 6 KB of a 72 s run

| Play | with the stones | without |
|---|---|---|
| in the cave, 178 m, 67 stones | 234510 bytes (73.8 s) | 228974 (71.3 s) |
| surface, 620 m, 416 stones | 38490 (71.7 s) | 77085 (72.1 s) |
| surface, 617 m, 419 stones | 64477 (71.9 s) | 33102 (72.1 s) |

Two runs side by side say nothing of the stones: the animals and creatures that happened to be near weigh far more (the third pair's first file has 161 `cb` lines, 48 KB, and three times the `xk` lines; its second has no `cb`).
So the stones' own lines (`ns`, `nx`) were taken out of the third pair's first file and both packed again with `tools/RunUnpack`: **64225 bytes with, 58121 without: 6104 bytes, about 10%**, 814 lines, 33030 of 734982 bytes unpacked. About 15 bytes a stone.

## T-2613: a fire replay left by the real ESC: PASS

`94 --alone --only esc` (`FireRockPit` where the first `Fire` broke), one real key press. `ESC left: True`, the game's own menu did not open with it. The own first fire: lit, one, 59 particles before WATCH and 70 after leaving; by eye the same fire in the same place, flames and all (`fire-real-esc.jpg`, second row).
Round it the glassy outline of the run's second fire (the comparison drawing, `ForestOverlay_ReplayBuildings`), as after the replay's own toggle; gone after the next RESTART. The five paused jumps and the six pictures played at x1 are right too.

## T-2611.md step 7, nothing left behind: PASS

`95 --alone --only own`. Three stones dropped out of the bag by the game's own `PlayerInventory.FakeDrop` (one taken from the bag for each), WATCH of a run made at the same place, five seconds in, then out.

| Out by | Own three after it | Picked up |
|---|---|---|
| real ESC key | 3, each 0.00 m from its place, drawn | 3 in the bag, 0 left |
| GO to another spot (2 plays) | 3, each 0.00 m, drawn | 3 in the bag, 0 left, both |
| the replay's end, then the replay's own toggle | 3, each 0.00 m, drawn | 3 in the bag, 0 left |

- In the replay none of the three is there; the run's own stones and sticks are drawn. After it as many rocks and sticks are drawn within 25 m as before (3 and 3).
- By eye the same three in the same places, with the game's own icons (`own-stones.jpg`: a row each for ESC, GO, END; before, in the replay, after).
- The stones are new objects after a replay (new handles), so they are compared by place. The first full play compared handles and said FAIL six times: the script's fault, the drawn lists and pictures of that play show all three back too.
- In the second play GO's pick-up said FAIL (2 in the bag): the player's feet had pushed the third 2.1 m off, out of my script's reach; it was in the list. Searched wider, GO was played twice more: 3 and 3.
- The replay's end holds the last picture; it does not leave by itself. The toggle left it.

## Every start's log: 0 exceptions in all eight

No `[Error`, no `[Fatal`, no `no more of them are recorded`. The only warnings: Steam not running (`SteamAPI_Init() failed`, Steam was closed on purpose), the dead site address, two known start-up lines.
The problem reports the plugin put aside were that same Steam line: the first was read whole, the later two by their summary. All held, none sent, gone with the clean-up.

## The PC afterwards

v0.24.520's files, denis's config folder and patchers byte-equal to the start, the test save unchanged, `runner.txt` untouched, window 2560x1664 borderless (read through WMI), game closed, all locks free, Steam started again. My copy of the config is deleted. Nothing was sent.

**All of session 1 of T-2131.md has been played with this. Left: its sessions 2 and 3.**
