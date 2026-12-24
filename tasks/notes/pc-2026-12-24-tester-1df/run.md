# PC tester "tester-1", 2026-12-24 10:34 to 10:59 UTC: v0.24.504's smoke (part), v0.24.505's items 1 and 9b (part)

Stopped at the 250k context cap. Main install, folder 0, borrowed Slot 1, local site only, key and token empty.

| What | Result |
|---|---|
| Tag v0.24.504 | **NOT pushed**: auto mode refused it twice; no tag, local or remote. The coordinator puts it to denis |
| T-2098, `e2e.py --smoke` on the Dev build of 389096399 | PASS 2/2 |
| T-2098, the rest (update from v0.24.503 with RESTART TO INSTALL, timed spot, WATCH, ESC, log) | not done, needs the release |
| T-2096 item 1, Dev build of 54f640de1 | PASS: `e2e.py` 7/7; `launch` + `runmode` with the run file alone 2/2. One exception in the log, `Steamworks is not initialized`, as in v0.24.502 and .503's e2e |
| T-2310 1 | PASS: bar `CRAFTED AXE`, list `Crafted axe`; the label's text read over the bridge: `Crafted: Crafted axe` (not seen drawn at the place) |
| T-2310 2 | PASS but for a cannibal and a baby: `Crafted timed bomb`, `USED CHOCOLATE BAR`, `BUILT LEAF SHELTER`, `ENEMY KILLED ARMSY`; Virginia and Cowman right in the labels and on the site. No cannibal or baby died in the run |
| T-2310 3 | PASS: the run's events on the local site have the same names, the attempt's `Items` line reads `+1 Circuit board, +1 Coins, +1 Booze, +1 Watch, +1 Sticky tape`. Read from the site's API, the page not looked at |
| T-2310 4, 5 | not done. The game's own words seen in passing: `ELECTRICAL TAPE` (ours Sticky tape), `WRISTWATCH` (ours Watch), `SNACK` (ours Chocolate bar) |
| T-2199 (item 9) | not done: `alone` was refused, tester-2 held `game-2`; no real input was sent |
| T-2096 item 3, frames ALONE | not started |

The run: official, new game, run file alone, clean, 159.58 s, sent to the local site. Made over the bridge (items, crafts, kills, the end), not by hand.
Its `e|` kinds: AxeCrafted, BombTimed, ChocolateBar, LeafShelter, MaleCreepy_BASE3, female_creepy_BASE, fat_creepy_ANIM_base. A live cannibal's object is `mutant_male_BASE`.

**No fault, but it looks like one:** the replay's ground was black outside. I ended the run by setting the cave id to Cave 2, which writes a `cave-exit` first, so the replay takes the run to have
begun in Cave 2 and lights it so. A real cave entry should not do it; not tried.
**Open:** the site shows 0 buildings for this run though a leaf shelter was built (`Craft_Structure.Build` over the bridge). Not looked into; not compared with v0.24.504.

## Left, in this order
1. T-2199 1 to 5, 7: `d0.py` makes three throwaway spots, `e1.py` (steps 1 and 2) is written and never run: `alone.sh 60 python e1.py`. At 1920x1080 DELETE is at 1685,221. Needs `game-2` free.
2. T-2310: a cannibal's and a baby's name, 4, 5.
3. T-2096 item 3 when the coordinator says so.
4. The tag's update smoke when v0.24.504 is out.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\597069558250\scratchpad\r`: copy without `bak` and `ldata*`, replace `597069558250` and `adoring-khorana-9e993f`. `t\dll\d504`, `d505` = the two Dev builds; `keep505\w.run.fpk` = the run.
- A local site with an older `ldata` answers 409 to the empty token and uploads pause: start it with a fresh `ldata`.
- `nr2.py` starts the official run by the cave door, `ac.py` crafts and eats, `ks.py` builds and spawns (from the `instantMutantSpawner` prefab: a new game has no DebugConsole), `rt.py` puts the run on a test spot, `wt.py <times>` takes the pictures.
  A captured player (first death) lands in a cave.
- The scripts here have `%APPDATA%\..` in place of the user folder; the scratchpad's are the ones that run.

## End
Game closed, local servers stopped, locks free. Plugins (v0.24.503's release files), config, patchers, `steam_appid.txt` and runner.txt equal to the start; borrowed save out; 2560x1664 set in the real registry; Steam running.
Folder 0's Slot 5 changed meanwhile: written at 10:57, when tester-2's game was up and mine was not saving; left alone. denis's own saves equal. Nothing sent to the live site or speedrun.com. No new ids used.
