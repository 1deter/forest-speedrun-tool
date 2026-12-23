# PC tester-2, 2026-12-23: 67531306a (Dev), T-1210 steps 21 (a) and 23, T-1603 steps 4 and 5

Copy 2, slot 5, 1920x1080, beside tester-1's game. New recordings on `zz flat`. The task file is not touched: evidence is still to be recorded from here. Stopped at the context cap.

| Step | Result |
|---|---|
| **T-1210 21 (a), armour (T-1587)** | **PASS**, two new recordings: bare, one piece, two pieces (`bag-and-armour.jpg`), two from behind, one off again (`armour-first.jpg`). The replay shows just those pieces at each moment, while the live mannequin still wore one. NOT TESTED: after loading the save from before; the live mannequin after ESC by eye |
| 21 (a), food holder | **PASS**: one, two, one off (`food.jpg`) |
| **T-1210 23, the test tool (T-1589)** | **PASS**: 11 kinds, no heap in any look (`report-ten-kinds.md`). Cross 5075 too much before, now 1 (the far model); FirePlace 4175, now 1; BonFire 49, now 2 |
| **T-1210 23, real axe** | **PASS for a bonfire** (`axe-bonfire.jpg`): one bonfire after the first blow, and as it falls apart at the second the same logs fly and lie there. **The cross could not be hit with the axe**: its health stayed 100 at five places and angles, so a cross left crooked by a real axe is NOT TESTED (the tool's hit on it passes) |
| T-1603 5, lines against the bar | **PASS** (`fade.jpg`): bar up = no lines; away = all lines; a key takes them away at once; pictures at 0.89, 0.76 and 0.63 of the bar: text, numbers, icons and the key fade together. NOT TESTED: cursor free, the end, auto-hide off, hide-all key, F2 |
| T-1603 4, bag open | **PASS** (`bag-and-armour.jpg`, second row): no lines, back when it closes |

NOT TESTED of step 23: a lit fire, a jump back by hand, loading the save and watching the axe run again, a raft on the water, hit and steered, a weapon rack hit twice.

## Seen in the tool's report, still there
- A raft that stands on land and slid: the live one is drawn beside the copy with everything still standing (the known gap over 5 cm). Raft 19 parts, RaftEx 77. Gone once the save is loaded again.
- LogHolderLarge: one log missing after the hit. FirePlace and Dogeffigy did not change when hit, so for them the tool proves little.

## Two traps
- Copy 2's config had `[Runs] RecordActors = false`: such a run has no lines, prompts or bag in its replay. It is read at the start of the game. **Now true.** My first armour recording was made with it off; the armour itself is recorded either way.
- During a run the ghost of the best run draws its buildings too, see-through, over the live ones. In a comparison leave out what stands under `ForestOverlay_ReplayBuildings` (`tools/cmpy.py`).

## End
Game closed, lock free, copy 2 off. Slot 5 equals my starting copy, config as at the start but for `RecordActors`. Uploads off, speedrun.com key and token empty. My recordings are left in the copy's `runs\s-28a000000008` (17:40 to 17:54). Tools: `C:\Users\user\AppData\Local\Temp\claude\s\433248697828\scratchpad`, `t` and `t44`; run `zzspots.py` before the game starts.
