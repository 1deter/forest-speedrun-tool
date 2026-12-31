# Session W on the main install, what was left of it. "tester-1", 2026-12-31, 11:20 to 11:31 UTC

Dev build of a7666dbec (it calls itself v0.24.538), main install, PC alone, four starts from the exe, each command played once. Reports, uploads and sends off, speedrun.com key and site token empty, `RecordActors` on. Commands through `../pc-2026-12-31-tester-2-abc/tools/round-looked.py`, which waits before a load until the slot list was looked at. Slot 1 was a copy of slot 5.

| Step | Result | What was seen |
|---|---|---|
| 56, 6k: ENTER in KEY REMAPS, ESC while typing | **PASS** | + by the real mouse, the list scrolled by four: JUMP is the first row and the marked one (`remaps-row.jpg`); a real ENTER takes JUMP, the list still at row 4. A real ESC puts the old name back, the menu stays open |
| 2, 5: abort, abort again, Runs in the next run | **PASS** | RUN ABORTED, then RUN OVER; `F7 STARTS A NEW RUN` under the code; RESTART RUN has no ENTER cap in an open run (`abort-restart-rebind.jpg`) |
| 2, 3l: a save loaded in an open run | **NOT READ, stopped by the script**; what it had pictured is right | The first picture of the load counts, run open and loading before and after it: logo, LOADING, title line, code and timer, nothing else (`load-in-run.jpg`, middle). The second shows the same, but the load ended while the script asked, so it stopped. Not played: the pictures after the load and of the title screen |
| 3, 5: the start key on J | **PASS** | `J STARTS A NEW RUN` in the code box (`abort-restart-rebind.jpg`, last) |
| 7, 1: three minutes, the ghost on | **PASS**, 7 of 7 | longest frame after the finish 33 ms (limit 50) |

## The ghost's longest part (I-1698)

`Ghost's figure: set up after the finish, a part a frame: 9 frame(s), the longest 26.8 ms (clothes and blood).`

Over the 12 ms of the plan: the part is **clothes and blood**. One start, one finish.

## Script faults, for the script's owner

- **2 `3l`, too slow for this PC's load:** GameLoading was on from 11:23:10 to 11:23:20; the second picture was asked for at 11:23:18 and the check after it came too late. One proven picture is enough, or the second wait should be shorter.
- **2 `3l`, INPUTS:** the piece is on (`ElementOn` True) but shows nothing before the load either, as denis's config has `OnlyPressed = true` and no key was held. So "INPUTS gone" can't be seen here. The step should set it to false.
- **2 `3l` loads a save without the slot list:** round 2 starts at the title and the step calls the loader itself, so the guard never asked. In that start only the script's own check stood before the load (the save path is folder 0). The list said ANONYMOUS in the starts before and after it (rounds 56 and 7), not looked at in this one.
- **3 `5`:** the notice of the abort is still up in the picture after the 6 s; the line above it can be read.
- The known line about 1920x1080 in rounds 3 and 7: the app's own copy of the registry.

## Tasks

- **Closed: T-1050** (6k and 2's step 5), **T-2206** (the log names the part; the strips were seen in `../pc-2026-12-31-tester-2-vw`).
- **T-0779 open.** Seen now: title line, code and timer over a load with an attempt open. Not seen by me or found in the notes: INPUTS going away over that load, a load and the title screen after a finish, Attempts shown from Edit HUD, a cut name's ellipsis on the finish panel (`../pr-checks-run51.md` names the last two as not checked).
- **T-0866 open.** Seen: the line between two runs, with F7 and with J. Its other wording, `F7 RESTARTS THE RUN` on a run spot, was seen by nobody I could find (`../pr-checks-pr69.md` 5c: NOT CHECKED); the plan's three commands don't show it.

## The PC afterwards

- v0.24.538's released files are back (sums equal to the release's), denis's config (117 files) and updater byte-equal to the start, 0 of 48 save files changed, my slot 1 gone, `TheForest\TheForest` not touched.
- Window 2560x1664, read through WMI. Game closed by its own exit, Steam running and never restarted, all locks free, `game-copy.py off` run, `runner.txt` lists the live site alone. The hold of jovial-shaw-50e7e6 not touched.
- No crash, no Windows Firewall question seen. Nothing sent to speedrun.com or the live site. Logs: `C:/ForestCopies/t137`; my copy of the config there is deleted.
