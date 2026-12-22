# PC tester-2, 2026-12-22 from 11:56 UTC

Game copy 2, Slot 4, bridge and probe only, no keyboard or mouse. Follows `pc-2026-12-22ze-tester2`. Uploads off, speedrun.com key empty.

## Handover (stopped at the session's context cap)
Next, in this order:
1. PR 137 (T-1146 to T-1148), same build 716892f1: NOT STARTED in game. (a) two finished runs at `t29 tags` (it has a checkpoint; `tags.py rec` walks three), then `RD<n>Rep Watch <older file> s-29a000000001`: the timer counts that run's time and shows its splits. (b) a spot whose last checkpoint sits on the finish: add one to `spots.py` with the check box equal to the end box, `SegmentSounds` on (setting `edit.timer.sounds`); the sound goes through `UiSound.Play`; read the FMOD calls with the probe's `Listen` / `Quiet` (SoundProbe is not in this build). (c) type part of a long profile name: the lit row ends in "...".
2. Full e2e on this head: not started.
3. Part B of `tasks/notes/enemies-missing-kinds/questions.md` on claude/project-thread-8ylfrp, B1 to B5, then B8 to B11: not started, the file not read yet.
4. Skinny test: not started. Fresh launch, `slot.py 4`, FIRST `call player GameObject.SendMessage NotInACave`, then `skinny.py <n> cap,restore,full 543 -240 46`.

State: game closed, lock game-2 free, config, spots and run folders as before this start. The copy holds the Dev build of PR 138 at 716892f1; its config still says Hidden without the moved mark, so the next launch moves it to Faint once more. Saves backup `C:\ForestCopies\saves-backup-t29-start`.
Tools `C:\ForestCopies\t29\tools`, probe `t29\rprobe\R.cs` (last number 401, `ldr.py <n>`), output `t29\out` (the two flicker walks as `vidF.gif`, `vidS.gif`), my runs `t29\keep\runs29`.
- Start: `game-copy.py use C:\ForestCopies\2 --slot 4`, `loop.py lock take game --by tester-2`, `scripts/deploy.ps1` through the PowerShell tool, its output NOT piped into `Select-Object -First` (that stops it before the copy), `setup.py on`, launch, `slot.py 4`, `spots.py`, `ldr.py 401`.
- `select` alone does not change the running spot's line; `restart <spot>` does.
- A `shot` takes about a third of a second: for close pictures set `timeScale 0.1`, not `captureFramerate`.
- `RD401 Append <type> <method> <file>` writes a long string answer to a file (the bridge cuts it at about 250 characters).

## Sound probe (T-1190 step 1, for T-1196) at 070ca35e4: PASS
One patch on `EventInstance.start()` sees the sounds asked about; whole lists in `sound-report.txt`, tools `snd.py`, `snd2.py`.

| Done | Seen |
|---|---|
| Walk 8 s, run 6 s | `event:/player/foots/foot_rock` 17 and 13 |
| 2 jumps | `foot_jump_default`, `jump_vox`, `player_land`, 2 each |
| 5 swings at nothing | `axe_whoosh`, `player_swing_melee`, 3 each (5 presses 1.5 s apart; whether 2 presses made no swing was not checked) |
| 3 presses at a tree | 1 swing, 1 `combat/weapons/axe/axe_plane_hits_tree` |
| Bag, book, 2 pages | `open_bag`, `close_bag`, `notebook_open`, `notebook_close`, `notebook_pageturn` 2 |
| Pickup (hairspray; no stick near) | `player/actions/pick_up`, `new_pickups/pickup_aerosol` |
| Timed bomb | `combat/bombs/tick`, `combat/bombs/explosion` (emitters, not one-shot), `player_throw_ball`, `rock_whoosh` |
| 40 s among cannibals | 1199 starts = 1809 a minute; steps, rattles, whooshes, voices |

- Cost of reading one: 0.016 to 0.031 ms mean, 1.06 ms worst (the first run). In the fight 1199 x 0.016 ms = 19 ms in 40 s. Another game was running, so the times are rough.
- 0 unreadable. Ways in: emitter 9 calls, animation 1119 calls, private PlayOneShot 47, against 241 starts. The animation calls without a start fit `playFMODEvent` leaving early when `ShouldBeCulled` says so (read in IL; not matched call by call).
- `Play` of the footstep and of the blast: both answered "played". HEARD: not checked, I have no ears here.
- Not one-shot, so they need a stop as well: `bombs/tick`, `bombs/explosion`, `mutant_running`, `mutant_sleeping`, `breathe_exert`, wind, water, `bird_small_fly`.

## PR 138 (T-1149) at 716892f1: PASS, one new finding (sand)
Pictures: `pr138.jpg` (row 1 tags, row 2 behind the crest Hidden / Faint, row 3 the beach with Hidden, row 4 eight frames of the slope walk).
- **New default and the move: PASS.** The copy's config had `RunLineBehind = Hidden`, no `RunLineBehindMoved`. First launch: the log line once, Faint, moved = true. Then Hidden set by hand, game restarted: no log line, still Hidden.
- **Name tags, three different walked runs** (straight PB, left bow, right bow; extras PB, last, best segments): each tag sits on its own line, right name, right colour, and moves with it. Small: a tag does not avoid a dot's text, "Last run" and "Best segments" print over "3.67 6.3 m/s" when the line's near point is at the finish dot (row 1). Whether it did so before this PR was not checked.
- **Dots and tags behind terrain** (from below the meadow's crest): with Hidden neither shows, with Faint the tags show dimmed. PASS. Behind a rock: not looked at.
- **Older recordings:** the author's run of 2026-12-20 19:03 (copied here, spot L1, cave): the comparison line and a replay's line both draw at the feet in the chase view. PASS. Older than that, or by another version: none on this PC.
- **Replay's line (WATCH): PASS**, chase and first person.
- **Far view, 60 m on open sand:** reads to the finish from the start and on the way; from 45 m to the side a thin line, from 90 m nothing was made out (rocks and water in between).
- **Flicker: none.** Two walks at a tenth of the speed, 48 pictures each (meadow, slope), Faint: all pictures of the second half looked at, the line is whole in each. Pictures are about a third of a second apart in real time, so a flicker of single frames could be missed.
- **FINDING: on the beach the line is under the sand.** Along 50 of 60.7 m it is up to 14 cm (median 12) under `MainTerrain`: the player sinks there (45.76 where the terrain puts him at 46.0), 24 cm lower than on grass, and the drop is fixed at 2.23 m. With Hidden the line is not seen at all on the beach (row 3); with Faint, the new default, it shows, but in the faint strength.
- Not checked: Labskip's old recordings (the lab is not loaded without its start state, the player falls).
