# v0.24.517 tagged and played, then the gate of v0.24.518. "tester-1", 2026-12-26 from 00:04 UTC

## v0.24.517: tag and smoke T-2124: PASS

Tagged at 40cfd8a77 (its build green) and pushed at the first try. Release run 51868518200 green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version.

| T-2124 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed, local site | **PASS** 2/2, first try |
| Update from v0.24.516, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.517)" |
| Release files, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.339 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke517-watch.jpg`) |
| Exceptions in the logs | **PASS**: 0 in the Dev start, v0.24.516, v0.24.517's spot start |

- What `e2e.py --release` wrote on the released tasks was taken out again.
- The window size read 2560x1664 at the start.

# The gate of v0.24.518, session 1 (T-2125, T-2518.md), commit dc95b3671: FAIL at step 6, not finished

Dev build (calls itself v0.24.517), both files, main install, slot 5 of saves folder 0, 1920x1080, enemies on, god mode, uploads off, `RecordActors` on, tester-2's game closed.
"live" = the game's `activeCannibals`, compared by object and place. ESC = seconds after Enter on WATCH, real key.

| T-2518.md | State |
|---|---|
| 1 Surface player (`e2e-g-camp`), cave start, ESC at 1.5 and 2.0 s | **PASS**, 2 tries waiting for the first move: 11 of 11 at their places at +3 s, the same 11 objects 10 and 20 s after he moves; 6 to 7 others come, none nearer than 698 m. 2 more tries already moving: 11 live at +3 s, 16 and 18 later (objects not followed there). v0.24.517, one try: 0 of his 11 left |
| 3 Cave player over 30 s (`e2e-g-cv`), surface start (`e2e-g-cld`), ESC at 1.5, 2.0, 2.5 s, no `tp` out | **PASS**, 3 of 3: 1 live before, 1 at +5, +12 and +31 s, none of the start's 11 (`surface: 11 cannibal(s) ... sent away`). v0.24.517, one try: 12 live at +5 and +12 s |
| 3 His own cave cannibal at its place | One is there each time, 2 to 7 m from the old place (`0 of 1 placed ... 1 not spawned`); v0.24.517 the same (6 m, same line). In one of the step 4 tries 3 were live before and 1 after |
| 3, 4 Babies as before WATCH | **Not so, and not new**: 3 or 4 before, 0 after, in every try that had any. v0.24.517 the same, 2 of 2 |
| 4 Out by `tp` at +12 and +40 s | **PASS**: 13 live at +2, +10 and +60 s, none doubled. Fewer than the 15 to 21 of the list, but two controls without a replay gave 16 and 6 |
| 4 Nothing alive before WATCH, out **on foot** (Cave 5's door) at 12, 20, 28 s | **PASS**, 3 of 3: 0 live in the cave, none of the start's; 18, 14, 18 live at +2 and +10 s outside |
| 5 In the cave under 30 s | **Partly**: his 11 surface ones rebuilt (`11 of 11 placed`), none twice, in 2 of 2. The spot waited for the first move and my script did not move him, so the world stood still: "gone after 30 s" and the count after the way out are **not checked** |
| **6 Cave player, cave start (`e2e-g-cvl`)** | **FAIL, new in this build**, see below |
| 9 A cave in and out on foot, no replay | **PASS**: 21 outside, 0 inside after 35 s, 19 outside again and 10 s later. The hook's line reads `SetupHold: hooked.` |
| 2, 7, 8, 10; 9's death; the plain RESTART of `e2e-g-cld` twice; T-2515.md step 3; sessions 2 and 3 | **Not played** |

## Step 6: after ESC the cave is empty

`e2e-g-cv`, WATCH `e2e-g-cvl`, ESC while the start loads; `tools/g86.py e2e-g-cv <esc> <seconds in the cave>`.

| | tries with his cave cannibal alive before | live in the cave at +3 s | at +10 and +20 s |
|---|---|---|---|
| this build, ESC 1.5, 1.5, 1.5, 2.0 s | 4 | 2 others, about 22 m above him | **0, 4 of 4** |
| v0.24.517, ESC 1.5, 2.0, 1.5, 7.5 s | 4 | 0 | 3, 4 of 4 (one near him, two above) |

- In the first of the four his 18 surface cannibals came back (`18 of 18 placed`); only the cave's were gone.
- The log each time: `the family setup that still waited in the cave ran first, 1.5 s`, then `cave: 1 of 1 cave family found, 1 spawned anew | positions: 0 of 1 placed ... 1 not spawned, 2 extra despawned`.
- My reading, not proved: the last line is the same in v0.24.517, but there the waiting setup runs after it and fills the cave again. Now that setup has already run, so what the "extra" clean-up takes away stays away.
- The next RESTART of `e2e-g-cv` in the same game then had 0 live as well, before any replay (3 of 3 looked at). Not looked into.
- With 0 alive before WATCH (ESC 1.6, 7.5, 7.5 s) 3 live at +10 s: the known I-1539.
- v0.24.517 does not meet step 6 as written either: the 3 are not the one he had.

Exceptions: `ArgumentOutOfRangeException` (`List<GameObject>.get_Item`) 4 times on this build in two starts and twice in v0.24.517's start, known from earlier rounds, and the known `Trees` one once. None names a class of the release list.

## Next

- `tools/g85.py` needs a `move()` after its +3 s reading. The rest runs as it is: `pr.py 2` for the plain RESTART.
- Set up again: scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\909574490126\scratchpad`: `t/dll` (rel517, tag517, dev518), `bak` (start), `bak517` + `restore517.py go` (end state), spots from `C:\ForestCopies\gate514-spots`, `t/tools/tc.sh http://127.0.0.1:9`, then in `g/t` `a_start.py` and `swap.sh <dll folder>`.

## The PC afterwards

Released v0.24.517 files and denis's own config back, byte for byte; slot 5 and denis's own saves unchanged; `runner.txt` lists the live site's line only; window size 2560x1664, BorderlessWindowed true; Steam runs; my game is closed, all locks free. Nothing was sent. The problem reports the plugin held went with the test's files, unopened.
