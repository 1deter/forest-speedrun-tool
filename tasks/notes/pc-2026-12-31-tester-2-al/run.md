# Three leftovers of the test plan. "tester-2", 2026-12-31, from 17:40 UTC

Dev build of 98492a850 (it calls itself v0.24.541), test copy 2, slot 5, reports, uploads and sends off, speedrun.com key and site token empty. One try each, no second by hand. Both slot lists were looked at before the load: ANONYMOUS. Whole output: `output-*.txt`.

| Command | Result | What was seen |
|---|---|---|
| `38 --only 1t` | 2 pass, pictures right, **1 FAIL that is the script's** | The held Take set the trap again and it stood until sprung. Set, sprung, set again, sprung again: 0 meshes, flames or lights differ (`38-trap.jpg`, left the run, right the replay). The FAIL, "1 mesh short": see below |
| `45 --only 7` | PASS, 2 of 2, 2 pictures right | The QA tab: nothing cut or crossed; its boxes end at the page's right edge (`45-qa.jpg`); the list opens in its row, the pick on top (`45-qa-list.jpg`) |
| `1 --only 6`, run file alone | PASS, 2 of 2, 2 pictures right | Four ticks turned over, all kept over a restart of the game, among them GENERAL's "No freeze when closing the inventory" (`01-general.jpg`); no exception naming RunsTabModule, SettingsRegistry or UiKit |
| `33 --only 3` | PASS, 4 of 4, 3 pictures right | 82 s of a playing replay: the lit effigy grew 10.4 s older, all outside it; it burns the same before and after; left alone it burnt out at 603 s of its own time (585 to 615 allowed), then no flames, no light, only stones (`33-effigy.jpg`; a bird sat on his hand in the middle one, it is night in the last) |

## The tasks

- **Closed: T-2193, T-2151.** T-2193's step 6 was seen on 27 December (T-2503, round 1 step 3k).
- **Open: T-1891.** The trap is seen now. T-1588.md 33 and 34, which the task names, also ask for a load through the title ("if a run can hold one") and a log sled or raft moved and broken: I found no note that anyone saw these for it. Step 35's cost was right on 24 December (`pc-2026-12-24-tester-1cx`, `git show 8ae9d398f`). If the coordinator does not want those two, it can close.

## Script fault

`38` `1tb`: "the most meshes the replay lacked: 1". Compared list by list, the only things the run has and the replay has not are `BillBoardDangerZone` (the skull at a set trap, counts 0 to 13) and `BillBoardResetTrapPickUp` (the prompt to set it again, counts 2 to 11). The game's pictures at a key are left out of the replay's buildings on purpose (`src/Game/SceneWatch.cs`, `_board`) and drawn by `PromptWatch`. No part of the trap is missing in any of the 42 readings, and its log is up from the same reading on (12) in both. `still()` in `tests/rounds/buildings.py` leaves such pictures out only when they do not stand under a building. Not mended; in the inbox. That the replay draws the prompt itself was not looked at: no picture falls in those seconds.

The known line "the saved window size was 1920x1080" (the app's own copy of the registry) came at each round; the real one is 2560x1664.
