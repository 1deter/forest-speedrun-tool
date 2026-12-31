# Session AN. "tester-2", 2026-12-31, from 19:26 UTC: first part of the game test for version 543. NOT FINISHED

Dev build of e5aa225cf (it calls itself v0.24.542), test copy 2, slot 5 (list looked at: ANONYMOUS), reports, uploads and sends off, website address a local one, site token empty.
One start of the game, 18 pieces through `scripts/play-hands.py` (`tools/`, `pre.py` goes before each), no crash. All printed: `output.txt`.
Ended at this session's context cap, not by a fault. No task got an evidence line: none of them is done.

## Verdict: not yet. What was played passes, but steps that decide are still open (list at the end)

Watcher at (650, -693), 1.2 to 1.3 km from the suitcases at (1048, 521) and the flare cases at (747, 622).

| Step of T-2847.md | Result | Seen |
|---|---|---|
| 1 (decides) | PASS | No line `not all stands far from the watcher, not found`. Paused jump: the zone's `currentlyVisible` True, all things in the first picture and the second (asked for 2 and 5 s, taken from about 2 s and 5 s on, each up to 2.5 s long); with `ReplayFarViews` off False and nothing there (`far-run-on-off.jpg`). Flare cases: open crate with its arrows as in the run (`flare-case-run-replay.jpg`; the arrows shine more there, one moment only, not looked into). 8 of 8 crates there |
| 2 (decides) | PASS, with two faults beside it | Played over it: shut, opens, the white roll goes as it is taken, nothing twice (`opened-run-replay-taken-run-replay.jpg`). The faults: see below |
| 3 (decides) | **half** | 8 s after ESC (read once): none of the three zones visible, `MpSync` True on them, no warning. The watcher went there: that suitcase shut, `Interior` off, as nobody opened it in their world (`after-esc-watcher-there.jpg`). **Not played: the save made right after ESC and loaded; whether each zone's `Data` is in the manager's array** (it holds 1688). The names of all 83 zones: piece 1 of `output.txt` |
| 4, 5, 7, 8 (decide) | not played | |
| 6, 9 | not played | |

T-2269.md: not played. Of the clean start and the loads: the start was clean, a Full load came back to its place seven times; the log of the whole session holds no error of the plugin's own (Unity's: Steam's usual lines of a copy, and once "GameObjects can not be made active when they are being destroyed", known). No Quick load was played.

## Two faults seen in step 2, both filed

1. **I-1320: the padlock stays.** Over the suitcase the replay goes on drawing the lock of a shut one after it has opened, to the end; in the run it goes as it opens. Same picture.
2. **I-1321: a suitcase that was pushed before it was opened stays shut in the replay**, and at its old place. Suitcases are loose: four of my runs shoved it 0.7 to 3.2 m (three times by a `tp` past it, once by walking into it), and in the
   two of these that were watched (3.0 and 3.2 m) it never opened. `PartStage.Reach` is 0.3 m, which would explain it (by the code, not proved). A run that shoved it 0.17 m was fine. Whether it is so beside the watcher too was not looked at, so it may be older than this change.

A suitcase and a crate do not lie quite alike each time they are put up: one crate on a slope lay up to 0.7 m apart in three looks, two of them live.

## The two questions

- **Does a paused world move longer than about 6 s after a jump?** Not answered for caves, where the 6 s come from. On the surface: a jump of over 30 m gave 1.50 s of the game's time and then none; with far views off none at all.
- **How much does it visibly move when stepping through a paused replay?** Not played.

## The PC afterwards

Game closed by the script, Steam runs and was not restarted, window 2560x1664 (read again after `back`), saves 0 of 48 changed, `game-copy.py off` run here, all locks free. Copy 2 holds both files of e5aa225cf.
The saves' backup: `C:\ForestCopies\keep-tester2-1231-an`. No picture of Settings > GENERAL was taken. No Windows Firewall question was seen in the pictures.

## Left for the second tester, in this order

1. T-2847.md 3: save after ESC and load it; the zones' `Data`. 2. Steps 4 and 5. 3. Steps 7 and 8 (sapling, looking round). 4. T-2269.md 1 and 2. 5. A Quick load. 6. The two questions. 7. Steps 6 and 9 if there is room.

Saves time: `tools/pre.py` has what is needed (`fresh()` = Full load of a state `e2e-tan-s0` that must be captured first, `refind()` = the zones' handles after a load, `inst()` = what a zone has put up, `world()` = game time a paused replay gets).
A closed suitcase zone in this save: (1048.4, 521.65), another at (955.47, -607.48), 317 m from the start place. Those at (728, 607) are all open and empty. `tp` shoves a suitcase it passes: come down 7 m off and walk up to 2.5 m. One `Take` picks up one thing.
