# PC tester part 15 ("tester-1"), 2026-12-22 01:24 - 01:50 UTC - handover

Stopped at the 250k context cap (T-0319). PC: EXPO off, 2560x1664. Tester-2's copy ran beside every check here.

## Done
PR 107 at 88a778ee + main: everything left of item A, see `pr107.md`. e2e 3 / 3, step 4 passed for what was run, step 7: **the 0.25 s
wait stays** (opened flare crates and the pilot's suitcase stay open without it), E / R ghost prompts are missing on main too.

## Seen on the way
- `scripts/e2e.py` cannot launch the install while the copy runs. `tools/e2eexe.py <checkout> --by tester-1 <journeys>` runs the same suite
  with launches made from the exe. A plain run with the game already up fails too: the launch journey restarts it through Steam.
- **`deploy.ps1 | Select-Object -First n` stops the script before it copies the DLLs** (exit 255). My first "main" ghost run was really
  PR 107's build; it was thrown away and run again. `tools/deploy.ps1 <worktree>` deploys and compares the hashes.
- `capture <name>` with a name that exists writes `<name>-2`, and the old `mk.py` then used the old file: fixed in `tools/mk.py`.
- Brown shapes in the air in some screenshots at (428, 78, -4) are falling leaves.
- The `alone` lock was not used: nothing timed was run. How it behaves on Windows is still open.
- ArgumentOutOfRangeException: not seen; no exception line in the last log, nor in the PR 107 session's when counted.

## Left, in order
1. **B, the stagger: not started.** "Before" at 88a778ee (checkout `.claude/worktrees/pr107`, 88a778ee + main, tools and ILScan built), then the
   eight steps of `tasks/notes/T-1063.md` on 0d4cd0b1 (claude/project-thread-6pvqdn), step 2 and the pause menu first. Read
   from the IL: a bomb = `PlayerStats.Explosion(dist)` with dist < 15; hard landing = `FirstPersonCharacter.HandleLanded`.
2. C, T-1036.
3. D, T-0451 N5 and N5b (`tasks/notes/T-0451.md` on claude/project-thread-9npsjd), and PR 105's typed Go to row (claude/project-thread-otg3t6,
   the coordinator sends the head; Views > WORLD): click the row, letters refused, label yellow with a caret while typing, Ctrl+V
   pastes, ENTER goes, a click on GO goes, ESC gives the old text back. Both only if real input raises no permission prompt.

## State left
Game closed, game lock free, tester-2 untouched. Config folder and the v0.24.487 Release DLL pair equal to the starting copies (compared
file by file). Slots 1 and 2 equal `C:\ForestCopies\saves-backup-2026-12-22c`. `%APPDATA%\ForestOverlay\runner.txt` (dead address only, written by my
launch, absent before) removed. Nothing was sent to the live site or speedrun.com.

## Added by the coordinator after the stop: the missing E / R prompts (after the T-1063 steps, before T-1036)
IL is done, `il/`. Correction to the names: `ShownPlace` is a field of `Create`, not of the grabber (read `LocalPlayer Create.ShownPlace`), and
`Create.Grabber` is a `WallClick`. `Create.Update` calls `Grabber.ShowPlace()` only while `LockPlace` is false, `CreateMode` true and
`ShownPlace` false, then sets `ShownPlace` true. It is written in three places only: `Create.Update`, `PlaceGhostRoutine`,
`OpenBookSequence`. That fits the theory (a restart leaves it true, so the icons are not shown again); **not proved live**.
Live, left to do:
1. Blueprint spot (`tools/ghost.py` makes one): `Create.ShownPlace`, `Create.LockPlace`, `Scene HudGui.PlaceIcon` / `RotateIcon` `.activeSelf`
   before the restart and 1 s after; then `set static:TheForest.Utils.LocalPlayer Create.ShownPlace false`, the same reads 0.2 s later + a shot.
2. The same with a captured custom wall blueprint: the generic icons must not appear over the wall's own.
3. Are the prompts there after a Full load of the blueprint spot?
When PR 112 is in main (the coordinator says when): `build-mcp.py`, reconnect `forest`, report how a plain `game launch` goes beside the copy.
