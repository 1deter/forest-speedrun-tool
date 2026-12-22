# PC tester run l4gle8, 2026-12-21 23:55 to 2026-12-22 00:20 UTC - handover

Stopped at the PC session's 250k context cap (T-0319).

## Done
- PR 104 recheck (b1489b4f): **PASS**, `pr104.md`.
- PR 107: IL (`pr107-il-spawns.txt`), the spawn-loop count (`pr107-spawn-loop-count.md`), interim head e10a144b (`pr107-e10a144b.md`).

## Left, in the coordinator's order
PR 107's final head goes next once the coordinator names it. Then items 3 to 8 of `../pc-2026-12-21b/run.md` on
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
