# v0.24.532's gate, session 1, finished but for one step. "tester-1", 2026-12-30, 18:19 to 19:20 UTC

Build 283763a79 (Dev), main install, exe start with Steam closed, slot list ANONYMOUS seen. Follows `pc-2026-12-30-tester-1-gate532/run.md`. Stopped at the context cap (250k). **Nothing found that is new in this build and holds the release.**

| Step | Result |
|---|---|
| T-2805, four categories on a local site | **PASS**. zz-both: rules `Played on Normal or Hard, in survival.`, Normal and Hard offered, nothing else; a run began on each, report and the game's own difficulty Normal / Hard, no mismatch flag; Peaceful and Creative refused. zz-bomb: one rule line, `-No explosives glitch`; a run on Normal. zz-hard: `Played on Hard.`, Hard alone; a run. zz-made: all four offered; a run on Peaceful (`t2805-pages.jpg`) |
| T-2262, 5, meds | **PASS** (taken now: the bag had been full, 5 of 5) |
| T-2262, 5, stick | **PASS** after a Full load: drawn, off after its take, back on a jump back. See finding 1 |
| T-2262, 5, rock | **PASS** (its rock put back by RESTART; loose rocks come at random, else `Not here yet`) |
| T-2262, 5, mushroom (liberty cap) | **PASS** in 3 WATCHes after a Full load. See finding 1 |
| T-2262, 4, three berries in one run | **NOT PLAYED IN FULL**: two of three taken (03, then 02; the third was not taken in 5 tries). 02 goes at its own moment and 01 stays, right. 03 was missing before its take: finding 2 |
| T-2262, 6, names | **PASS**: `Berry1` to `Berry3` (snowberry), `Blackberries_01` to `_03`, `Blueberries_01` to `_03`: no two alike |
| T-2262, 7, an older run | **NOT PLAYED**: denis's kept runs have no spot any more ("No spot"), and the session was full. A run made on v0.24.531 with its spot is needed |
| The recorder's cost, ms | CRAFTING still 0.048 to 0.051, cursor moving 0.039 to 0.043; index 0.053 to 0.055; book, cursor moving 0.046 to 0.054; first opening 0.049. Worst single frame 1.163 on CRAFTING (once), 2.739 at the first opening. The script had no fault |

## Findings

1. **A thing twice at one place, one stays after the take.** Mushroom: 8 of 8 WATCHes, and one before them, while the watcher's world still held the mushroom from an earlier visit he had left by `tp`: the replay's arrival spawns a second one on it. Stick: two in his own world after a RESTART, before any WATCH. None after a Full load (mushroom 3 of 3, stick 2 of 2). The replay hides one. The .532 diff touches the choice of what is hidden, not what spawns. On v0.24.531: the stick once, single there; the mushroom not tried. **So not proved old.**
2. **A berry is missing from the bush after a replay that visits it**, in the replay before its take and in the own world after ESC: own 3, replay 2, after ESC 2; next WATCH 1; then 0. A Full load brings all three. **Old: v0.24.531 gives the same counts** by the same script. There the replay also hid 01, which was never taken (`b3 01F 02F`); v0.24.532 hides 02 alone (`01T 02F`), so it is better here.
3. `newrun`'s refusal names `HardSurvival` among what is allowed, the Runs tab leaves it out. Bridge text; words only.

Log: no new error of the overlay. Seen: SteamAPI (exe start), the game's `CaveMapDrawer` exception (known), 8 times `GameObjects can not be made active when they are being destroyed` (not looked into), `Screen effects: not found` when a new game starts from a running one (known).
The two `new errors` FAIL lines a run in the round printed are SteamAPI's and the game's own sound unloading.

`Replay world: the run changed 5 pickup(s), 0 bush(es), 0 tree(s); 2 found here now (0 pickup(s) by their scene object), 0 trunk(s) fall. Not here yet: pickup 82 at (-439.4, 123.8, 1451.5), pickup 57 at (-1152.2, 131.8, -1253.4), pickup 53 at (-1147.3, 133.8, -1248.4)`
`window size: the author's window size is kept: 2560x1664`
`window size: the author's window size is 2560x1664, as it was`

## Places and tools

Liberty cap (-435.4, 124.8, 1444.7); sticks by (277.6, 67, 1108.7); rocks by (-1150, 62, 771); snow- and blackberries by (-1000, 122, 1000); blueberries (-100, 150, 397). After RESTART the game stands still until a first move (`axis Vertical 1 0.2`), and nothing spawns.
`tools/t2805_round.py` goes to `tests/rounds/87_t2805.py` and runs with `play-round.py 87 --main`; `same-1` to `same-4` are the comparison, through `do.sh`; `sweep.txt` finds the bushes.

## The PC afterwards

v0.24.531's released files and updater, config and saves byte-equal to the start, window 2560x1664, game closed, Steam running, locks free, `game-copy.py off` run. `runner.txt` lists the live site alone. Nothing sent to speedrun.com or the live site. No firewall question seen.
