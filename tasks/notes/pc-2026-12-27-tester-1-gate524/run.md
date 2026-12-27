# The gate of v0.24.524, commit 258913c74 (T-2140.md session 1). "tester-1", 2026-12-27 from 21:35 UTC

Dev build of 258913c74 (calls itself v0.24.523), main install, slot 5 of saves folder 0, exe starts with Steam closed, test settings in first.
Compared with the Dev build of v0.24.523 (5e05ce84e), same evening. Pictures and `tools/` beside this file.

**Not through: WATCH is still over 300 ms, and an axe break logs a Unity error that v0.24.523 does not. Steps 2 and 3 were not played.**

| T-2140 step | State |
|---|---|
| 1, round 36 `5m`, two starts | **FAIL twice**: 5mb 324 and 317 ms, limit 300 (v0.24.523: 406 and 328) |
| 2, birds and geese in a replay | **NOT CHECKED**: no picture looked at. The log of round 36 has 6 copies for 6 recorded actors and 2 goose flocks found |
| 3, round 37 step 2 twice; a night run | **NOT PLAYED** |
| 4, a crate broken with the axe | **FAIL on the log, PASS on the rest**, see below |
| 5, a crate with something in it | **PASS** |
| 6, two captures | **PASS** for the crate; its flares: see below |
| 7, a cave left and come back | **PASS**, left by the bridge, not on foot |
| 8, a Full load; the frame of a break | **PASS** |
| 7 of the list, the rules in the game | **PASS** |

## Round 36

Whole lines: `replay-start-lines.txt`. No memory clean-up is named in either. The two parts T-2630 went for are smaller: enemies and animals 19 and 18 ms (were 71 and 95), dial and sky 4 and 4 (were 31 and 29).
What is left: "not timed" 177 and 168 (71 in v0.24.523's 328), arms 34 and 34, HUD cards 34 and 33, buildings 21 and 22. So most of what was won is now in "not timed"; why was not looked into.
5ma, known: 0.28 and 0.23 ms a frame. A file search (ILScan) ran on the PC during the second play.

## Crates

Real mouse, plane axe, `BreakableCrate_Flares` in Cave 9 and in Cave 7. The game's script gives a crate 1 health: one hit that lands breaks it. (From 1.9 m the axe did not reach, 18 clicks without a hit; the counts are from 1.5 m.)

- **Broken by the axe, Quick load, three times in a row**: 1 hit each time, before and after; whole each time, same place and look, pieces gone.
- **What falls out: flares, four pickups** (3 or 4 found within 6 m after the pieces had rolled). After the load: 0 on the ground, the crate whole. Never there twice.
- **Taken with a real E**: 4 held, 5 after taking one, Quick load: 4 held and the crate whole; broken again, 6 after taking two, load: 4. The first tries took none: he held 10, the most he can carry.
- **Two captures**: A (whole), B (broken, 3 flares on the ground): A whole, B broken, A whole. **After A, B's flares and pieces were not there** (0 of 3): the load of A removes them and B does not bring them back. T-2631 plans that for the pieces; that the flares are lost too is not written there.
- **Cave 7 left** (moved to the surface by the bridge; its objects were gone from the world), Quick load of the capture inside: one crate, "1 spare copy dropped", could be broken again.
- **Full load after a break** (9 s): one crate, whole, no flares on the ground.
- **The frame of a break**: 10 ms at most in three breaks; v0.24.523 7 to 11 ms.
- The old step `k` (broken by a call): 3, 2, 3; it was 3, 2, 2.

**The Unity error**: `Destroying GameObjects immediately is not permitted during physics trigger/contact, animation event callbacks or OnValidate. You must use Destroy instead.` It came at the moment of the first axe break and the log counted it on through the later ones (`unity-error.txt`). v0.24.523: three axe breaks of the same crate, none. Nothing was seen to go wrong in the game from it. Likely, not proved: the copy laid by in `CrateKeeper.Breaks`, which runs inside the axe's trigger; a break by a call has no trigger around it, which fits step `k` having no such line.

A crate has a body and can be pushed: the wooden one beside it moved during the test and did not go back with a Quick load. Not compared with v0.24.523.

## The rules in the game

Local copy of the site, port 5187, its own admin token. It read speedrun.com's public category list once by itself, as the step says: 24 drafts. There is no "Any% - Normal" among them; taken: "Any% - Creative". On /admin bomb boosts banned, fall damage cancels allowed, the rest undecided, saved and **published** (version 2; the public list holds it).

- Both builds log `Run mode: 1 category from the site`.
- This build (`rules-this-build.jpg`): the five written rules and "No bomb boosts" once, nothing about fall damage cancels or the undecided moves.
- v0.24.523 (`rules-v0.24.523.jpg`): the category opens, the five written rules, no such line, no error.
- The Runs tab is there only without the practice file, so this was done with the run file alone.

## A slip of mine

The first load of the save (round 36, first play) came before I had seen the slot list: my picture showed the main menu, and the load was already chained behind it. The game itself named `TheForest/0/SinglePlayer/Slot5`, and the save is unchanged. Before the second start the list was opened by real clicks: ANONYMOUS, slot 5 alone.

## Not played

Round 37 step 2, the night run, birds and geese by eye; loose sticks, birds and animals after a Quick load (T-2616.md step 7). This session reached its context limit.

## The PC afterwards

v0.24.523's released files and updater, denis's config, spots and saves byte-equal to the start; `runner.txt` lists the live site's line only; saved window size 2560x1664 (read through WMI), BorderlessWindowed true; game closed, Steam runs, locks free, local site stopped. My copy of the config is deleted. Nothing was sent to speedrun.com or the live site.
