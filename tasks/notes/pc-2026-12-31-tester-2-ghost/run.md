# The ghost's figure in the finish, round 22 step 9n, and the practice file on a teammate's copy. "tester-2", 2026-12-31, 06:39 to 07:10 UTC

Steps 1 and 2: Dev build of a501ad42c in test copy 2, slot 5, nothing loaded before the slot list was looked at (ANONYMOUS). Step 3: Dev build of 4183498d3, copy 2 (host, the run file alone) and copy 3 (teammate, both files), one Steam account. Both builds call themselves v0.24.535.

| Step | Result | What was seen |
|---|---|---|
| T-1234, round 7 `--alone --only 1`, `Ghost = false` | PASS, 7 of 7; **ours 20.1 ms: it is the ghost's figure** | below |
| Round 22 `--alone --only 9n` | 4 right, the rain hardly to be seen, **9nb NOT READ (the script's fault)**, 9ng NOT READ (mine) | below |
| T-2806.10, "RUN NOT STARTED" once more at control | PASS | not in the picture 1.3 s after control was seen, there in the ones at 2.9, 4.6 and 6.2 s; the host's attempt 1 started. In the step 4 play where the host stayed it came again |
| T-2834.4 with the practice file on the teammate's copy | PASS on the second play | the host left at their control, the teammate sat in the plane: no HOST LEFT in any picture before control, both notices in the first picture after it (1.3 s after control was seen) |

## The finish (T-1234)

One play, first finish of a fresh start, nothing else working on the PC: frame 29.2 ms, **ours 20.1** (update 18.4, drawing 1.7), save 4.3; the named steps add up to 11.8 ms (`finish-lines.txt`). With the ghost on, the first finishes of 25ac61eee were 48.9 and 36.3. The reading is clear, so it was not played twice. `Ghost = false` switches off all that is drawn of the ghost; that the figure and not another part of it costs the time is the note's reading.

## 9n

- **9nb:** the game did right, by the log 27 trees cut before `cutdowntrees 50`, 78 after, 51 more. The real answer is `36(0 %) / 27(0 %) / 8628`; the pattern in `quiet` (`22_game_commands.py`) knows no `(0 %)` and so reads nothing. `Cut down/Total trees\D*\d+[^/]*/ (\d+)` would fit it. Not repeated: the same answer would come again. Nothing changed in the script.
- **9ng:** the round starts the game again at its end and asks once more for a look at the slot list. I did not look within its 10 minutes, so it stopped there; nothing was loaded.
- The weather reads Raining, Heavy after 38 s. In the picture (`rain.jpg`, full size) there are only a few thin streaks, and the light is not darker as the round's line asks: the same as in session M.
- The rest: the armsy came and `killclosestenemy` answered done, health 100, 100, then 88 after `poison`; `terrainpixelerror` is no longer offered.
- The registry copy was made and not imported. Before and after 9n only Unity's two session time counters differ.

## To know

- **"Within a second of control" is not proved to the second.** The games were asked about every 1.6 s. HOST LEFT was in the picture 1.3 s after control was seen, and its log line was not there yet at the moment control was seen.
- **The first try of step 4 says nothing about HOST LEFT:** the host's real F7 was refused twice (`Pick a spawn first`, known: `newrun` remembers no spawn), so the host never left (`out/s4-first-refused.txt`, `out/s4-host-stayed.txt`). In the play that counts the host left through the bridge's call of the same F7 function, not the key.
- HOST LEFT and RUN NOT STARTED stand under each other, whole and readable, and cover the game's own HOST NOT RESPONDING (`crops.jpg`: from above 1.3 s and 2.9 s of step 10, 1.3 s and 6.2 s of step 4; the player's name painted over).
- The lock `alone` was taken by tester-1 at 07:01:03, and my two games ran from 07:01 to 07:09 under game-2 and game-3 only. A timed reading taken in those minutes should be repeated.

## Left behind

Both games closed with run_pair's `close`, `game-copy.py off`, my locks free, Steam running and never restarted. Saves: 0 of 48 files changed, the nested folder untouched. Settings of both copies byte-equal to the start (`Ghost` on), sends off, tokens and speedrun.com key empty. Copy 3 has its earlier plugin files again. **Copy 2 has the files of 4183498d3**, the ones it had at the start (25ac61eee) were not kept. New reports of the test category stay in copy 2. The window size read 1920x1080 before and after the rounds. No Windows question. The main install was not used.
