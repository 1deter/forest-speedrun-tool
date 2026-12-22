# PC tester "tester-1", part 35, 2026-12-22

Goes on from `pc-2026-12-22-tester-1r/run.md` (branch claude/project-thread-ifb920). Main install, Slot 1, 1920x1080 window. Stopped at the 250k context cap.

## v0.24.490, the release's own files (T-1217, what was left): PASS
No bridge in a release: real keys and mouse (`tools/g.py`), desktop grabs, the log. Spot `zzrel`: the saved start of zzt119w (18 cannibals), walk forward to the finish.

| Check | Result |
|---|---|
| Files | Both DLLs match SHA256SUMS.txt |
| Start, 2 times | v0.24.490, practice file, "Replay actors: recording is on", no error line (counted in the first start, before the runs), Updates: v0.24.490, up to date |
| Run and WATCH | 9.58 s run, 11 actors, 1524 keys. The cannibals on the rock stand and walk as in the live grabs at the same run times; "live enemies 18 hidden" |
| ESC | 18 live back, seen walking; spear in hand; own place |
| RESTART from F2 at 4.2 s of a replay | "Replay camera: off - a restart", 18 back, spot waits for the first move |
| Sounds row | Off by default. Audio level of the game's own session (`tools/g7.py`), quiet spot: on 0.02 before, 0.45 after at checkpoint and finish in one run, 0.13 at the checkpoint in another; off never above 0.06 in 3 runs. Not heard by a person |
| Upload, throwaway local site | Registered, 8 runs arrived, one with 13 actors in 690 keys; its stored file holds the enemy lines |

Findings:
- The finish card stays over the game's ESC > OPTIONS and covers the Interface rows of GAMEPLAY (`shots/optcard.jpg`). Not checked on an older version.
- Enemies attack while a spot waits for the first move: blood on the screen after a wait. God mode was on (the author's setting), so health loss is NOT shown.
- `game launch` answers `NullReferenceException` for a release build with the launcher still open; `tools/start.sh` presses Play instead.
- R and F3 keycaps: all four edges at 1920x1080 windowed (`shots/finish-card-1080.png`). PR 143 has the fix, tester-2 checks it.

## PR 139 at 9c8ca2da (holds main), Dev build
Spot `zzcab`: saved start inside the small log cabin at (-486, 83, 22), drying rack 3.2 m and cabin 3.9 m away. Run `cabin.run.gz`: a real timed bomb at the feet.

| Check | Result |
|---|---|
| Control, the real bomb, god mode off | Health 60 to 35, rack gone, cabin 800 to 300 |
| WATCH, 3 replayed blasts, player on the same spot | Rack 100, cabin 800, position the same. Health 100, but the replay holds god mode itself, so that says nothing |
| The same with that hold taken out (one line in my checkout, `PracticeRunModule.Camera.cs:413`, put back, never committed) | PASS: god mode off, health 60 before and after each of 3 blasts, rack 100, cabin 800 |
| Sound run (`sounds.run.gz`, 37 s) | 44 sounds of 18 kinds; probe: 79 starts, 0 unreadable, 0.016 ms mean, 0.32 worst |
| T-1196 step 5, the ear | PASS: `FMOD_Listener` sits on `MainCamNew` and stands where the replay camera stands in all 4 views, about 860 m from the player |
| Pause with the tick running | PASS: 1 loop, 0 at once, still 0 and nothing played after 1.5 s; back on play |
| Jumps | 7 jumps over the whole run in about 1 s: 11 played. 4 jumps inside the tick: 5 played (it starts again after each jump) |
| Left at the scene's root, bomb in the air | PASS for ESC, RESTART, WATCH again and a quick load of another spot: 2 to 6 `ForestOverlay_*` objects before, 0 after. 0 error lines |

- `roots` needs its filter word (`roots ForestOverlay`); without it the list is cut and reads 0. That is why earlier counts proved nothing.
- `event:/ambient/fauna/.../deer_silka` and the blast are marked as running on and have no `ye` line. The blast may simply still have run at the finish; the deer, at 3.4 s of 37 s, is open.
- In the sound run the bag and the book did not open (wrong keys in `snr.py`: the bag is Tab, 0F), so those sounds are NOT covered. Neither are a hit tree or a cannibal.

NOT done: cave panel next to a blast, multi-thrower's bomb, dynamite, 0.1x and 2x, started sounds against recorded over a whole WATCH, WATCH with no bomb in the bag and of an old run, heard by a person, all timing.

## PR 139 at 03e19408, one start only
One 2.2 s run, no error line, nothing "not found" among the recorders:
- `Replay bodies: watching - ragdolls yes, geese yes, cannibals by dummyTypeSetup.Awake.`
- `Replay prompts: watching the game's key prompts.`
- `Replay menus: watching the book and the inventory.`
- `Replay sounds: watching the game's sounds.` and `Replay props: watching bombs and explosions.`

## Handover, in this order
1. The rest of PR 139 above, on 9c8ca2da. After PR 142 its new parts on 03e19408: T-1192 (its two ILScan look-ups first), T-1191, T-1196, T-1193, T-1194, steps in `tasks/notes` on claude/project-thread-vl2mf7.
2. PR 142 at 9b7766f5, stay on it: steps 1 to 15 in its body. `tester1-109` is that commit, built Dev.
3. Timed checks and the leftovers on main: the list in the coordinator's first message to this part and `pc-2026-12-22-tester-1q/run.md`, handover items 1 to 3. Ask for `alone` first.
4. New, last: PR 119 at 15e58245 (T-1179, a spot waiting for the first move): do real key presses end the wait, does the real mouse turn the camera during it, option on and off. Background: `tasks/notes/pc-2026-12-22-tester3a/run.md` on claude/project-thread-ub3bjz. Seen on v0.24.490: a real W ends it; a real mouse turn did not turn the view.

- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\888431369814\scratchpad\t` (all earlier ones, this part's on top and in `tools/`). `nc.py` / `m.py` use `tester1-110` (PR 139, now at 03e19408): change `W` for another build, and the session number in `back.py` and `e2e.sh`.
- God mode comes from the author's config and is written again every frame: `gm.py off` switches the setting itself.
- The game's sound effects volume on this PC is 0. Clicks on its slider miss, only a drag of the thin handle works, and not always; set `static:PlayerPreferences Volume` and call `Save` over the bridge.

## End
Game closed, local site stopped. The install has v0.24.490's own two files (hashes checked); config equal to the copy from my start (checked), saves equal too, volume 0 again. `runner.txt` made by my games removed (it named a local address only). `game` and `alone` free. No upload to the live site, no submission.
