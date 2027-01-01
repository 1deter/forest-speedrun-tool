# Sitting 9, most of it: tester-2, 2027-01-01

Dev build of cd0f1b749 (calls itself v0.24.548), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone` held, the round's local site. One start of the game, about 15 minutes of play. All printed: `output.txt`; pieces: `tools/`, started by `tools/do.sh <piece>`, a run's file unpacked by `tools/unpack.sh <spot>`.

| Task | Result | Seen |
|---|---|---|
| T-1190, a multi-thrower's bomb | PASS | Loaded with the real key (C) with a bomb, a rock and a molotov, shot by the game's own `loadItemIntoBasket` and `throwRocks`. `o\|0\|15.787\|MTP_BombTimed`, 357 `op\|` lines, `oe\|0\|18.790\|blew`. WATCH: in the air at the same place, the blast's smoke at the same place and moment (`thrower.jpg`: run left, replay right). Its copy has 1 light; that it shines was not looked at close |
| T-1195, 6 | **FAIL** for the rock and the molotov | Three shots without an error, `the run recorded 1 thrown thing(s)`: the bomb. In WATCH no rock, no molotov, no fire where it broke (`thrower.jpg`, rows 3 and 4). I-1736 |
| T-1195, flare gun | PASS | `o\|0\|17.462\|Flare`, 869 `op\|` and 2 `os\|` lines. The red light on the grass 0.25 s after the shot is the same, gone in both 6 s later (`flare-names.jpg`, rows 1 and 2). The flare itself was too far off to see in either |
| T-1195, slingshot | **FAIL** | Ammunition 25 before, 24 after; no `o\|` line, no copy in WATCH. I-1737 |
| T-1195, 3 | PARTLY | One `o\|` line a thing for what is recorded; the longest had 869 `op\|` lines. No molotov thrown by hand in these runs |
| T-1195, 5 | PASS for the flare | Jumps of -3 to +30 s and of 0.1 s, paused in flight: its copy there from the shot on, gone before it. Over a molotov: not played |
| T-1195, 7 | PASS | `find ForestOverlay_Prop` after ESC: 0, twice |
| T-1195, 8 | NOT PLAYED | the cost with 20 arrows |
| T-2310, 2 (food, a building) | PASS | `Used blueberry`, `Built leaf shelter`, `Pause menu opened`, `Pause menu closed open 4.0 s` in the list; `USED BLUEBERRY` on the bar (`names-list.jpg`) |
| T-2310, 3 | PASS on a spot's page, the attempt's timeline not seen | The site's events of the run: `Used: Soda`, `Used: Generic meat`, `Crafted: Crafted axe`, `Built: Wall`, `Built: Log cabin`; hovered on the map: `13.7 s · Built: Wall`. The local site had no category, so no attempt's page |
| T-2310, 5 | PASS | Hovered: `13.7 s · Wall (built)`, `19.5 s · Log cabin (built)` |
| T-1690, 4 | PASS | On a spot with the practice file: each of 4 meals, the building, pause opened and closed once in the `e\|` lines. A recording (RECORD) with a pause: 2 interactions. A death after the checkpoint: 1 event `death`; after the restart from the checkpoint 0, also once he moves |
| T-1603, 9 | NOT PLAYED | |

No name read like code. No exception and no warning of ours in the pieces that count.

## Two faults, in the inbox

- **I-1736.** The log at the start: `Replay things: watching ...; not found: MultiThrowerProjectile.InitProjectile.` The bridge finds the class as `TheForest.Items.World.MultiThrowerProjectile`, with `InitProjectile(Int32, Transform)`; `src/Game/ThrowWatch.cs:88` asks for it without the namespace. The bomb comes through the watch on bombs. Read from the code, not tried with a mended build.
- **I-1737.** By IL `slingShotController.fireProjectile` makes the stone with `Instantiate`; `ThrowWatch` watches `PlayerInventory.FireRangedWeapon`.

## For the next piece on a multi-thrower

- The first three films (`output.txt`, pieces 03 to 07) are mine to ignore: ammunition set from outside leaves the item's id 0 and `throwRocks` stops with `KeyNotFoundException`; a count left over from it spoils the next load; a target 14 m off broke the thrower. `tools/07.py` is the one that works: `GrabEnter`, `_currentAddItem` (bomb 0, rock 32, molotov 43), the key Craft, then `ammoCount 0`, `loadItemIntoBasket 0`, `throwRocks`.
- Eating: with the bag open, `call <its thing> InventoryItemView.UseEdible`.

## Left

T-1195.md 8, and 3 and 5 with a molotov thrown by hand; T-1603.md 9; the attempt's timeline of T-2310 step 3. After a fix: T-1195.md 6 and the slingshot again.

## The PC afterwards

Game closed by the script, Steam running, not restarted. `C:\ForestCopies\keep-tester2-0101-s9` against the saves: 0 of 48 files differ (kept). Window size 2560x1664. None of the game's options were touched. Copy 2 holds both Dev files. Exit code 1 is for the 1920x1080 line that is known and three things the clean-up found already gone.
