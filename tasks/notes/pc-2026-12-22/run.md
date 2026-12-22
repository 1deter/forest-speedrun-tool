# PC tester run l4gle8, 2026-12-21 23:55 to 2026-12-22 00:20 UTC - handover

Stopped at the PC session's 250k context cap (T-0319).

## Done
- PR 104 recheck (b1489b4f): **PASS**, `pr104.md`.
- PR 107: IL (`pr107-il-spawns.txt`), the spawn-loop count (`pr107-spawn-loop-count.md`), interim head e10a144b (`pr107-e10a144b.md`).

## Left, in the coordinator's order
**First: PR 107 at 7e9c2b3d** (coordinator, 00:15 UTC; not started, a later commit may follow). Items 1 to 3 first, sent at once:
1. Frames: 3 surface restarts and 1 cave restart, enemies on, profiler off; the same with `[Performance] RestoreMapAtOnce` off.
2. The held map: log "the held map drawn at once (n cells)"; the map taken out 3 s after a restart shows the same cells with the
   switch on and off (a shot each); walking into an unvisited cell still fades it in.
3. Copy three "in place: done" lines (they name each step of 5 ms or more).
4. Bag counts: axe pressed 0.1 and 0.3 s into a restore, book open at capture, mid-blueprint capture. Read the stick count at capture too.
5. Enemies on, 10 restarts and 5 pairs 0.8 s apart: every captured cannibal placed, none doubled 2 s later.
6. Steps 4 and 7 of its tasks/notes/T-1046.md. Then `RestoreMapAtOnce` back to its default.

Then items 3 to 8 of `../pc-2026-12-21b/run.md` on
claude/project-thread-yvdg3l, unchanged: PR 109, T-0451, PR 105, PR 106, dcydgl, PR 103 with PR 108, the replay research, T-1036.
- PR 109: %APPDATA%/ForestOverlay did not exist before or after this run (seen from the Claude app's shell).

## How (beside the notes there)
- Never print the config file whole: it holds a site token and the speedrun.com key. Read single settings by name.
- `tools/` needs the scripts of `../t1046-tools` (yvdg3l branch) in the same folder. `newrun_watch.py <tag> <category> <difficulty>` starts
  a new-game run and takes shots from control on; go to the title first (`LoadScene TitleScene`), an open attempt refuses it.
- `Spikes:` log lines land seconds late: read them at the end (`tab.py`), not after each restart.
- After a `-NoPractice` launch put the config back before a build with the practice file.

## State left (00:20 UTC)
Game closed, v0.24.486 Release pair back, all of BepInEx/config as found (every hash compared), saves unchanged, game lock free, worktree
rel486 at 800cd099, clean. This run's spots, savestates, run reports and one held problem zip deleted; the zip pending from
22:53 on 2026-12-21 was left alone.
