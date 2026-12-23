# PC tester-2, 2026-12-23 from 00:04 UTC

Follows `pc-2026-12-22zv-tester2`. No game was started: the session reached its context cap (T-0319) after items 1 to 3.

| What | Commit | Result |
|---|---|---|
| Bag upgrades, code read | game IL | can be put back safely with `SetMaxAmountBonus` |
| Dive lamp, recorded? | 22153e96 | **yes**; the fault is in showing it |
| COMPARE with two real YouTube videos (PR 164) | 15d7d0bb | PASS in a visible window; one open point below |
| T-1210 steps 11, 13, 14, rest of 8, 12d | 22153e96 | **not started** |

## Bag upgrades (IL, `Assembly-CSharp`)
- `InventoryItem.MaxAmount` = `_maxAmount + _maxAmountBonus`; the bonus sits on the item a pouch makes room for. Written only by `SetMaxAmountBonus`, `AddMaxAmountBonus`, `FixMaxAmountBonuses`.
- `SetMaxAmountBonus(id, bonus)`: sets that one item's `_maxAmountBonus`. No entry in `_possessedItemCache`: makes one with `_amount` 0 (cache and `_possessedItems`). Never changes an existing `_amount`. Skips the log item. No caller in `Assembly-CSharp`.
- `FixMaxAmountBonuses()`: every positive bonus to 0, then for each owned item with `_ownedStatEffect` applies ALL its effects `_amount` times and clamps that item's OWN `_amount` to `MaxAmount`. It writes no count of the items the pouches make room for. Risks: other stat effects would be added again (which items have some is asset data, not read); a bonus target with no cache entry is added while the dictionary is walked, which should throw, be caught and leave later pouches without a bonus (inferred, not seen).
- `_upgradeCounters`: only the save form of `ItemsUpgradeCounters` (item id -> upgrade id -> count, from `UpgradeCog.ApplyBonus`), the weapons' upgrades. Not the bag, no item count.
- So: note `_maxAmountBonus` per item before a replay, put it back with `SetMaxAmountBonus`. Not together with `RemoveItem` of the pouch, which takes the bonus off by itself.

## Dive lamp
`20261222_235910_8.763.run`: `sx|` lamp 1.000 from 0.005 to 8.722 s, then 0.979. `..._235824_9.199` has none (dived without the rebreather). Unpack with `tools/RunUnpack`.
Likely cause, from the code, not proved live: `ScreenFxShow.LateUpdate` lights the lamp only while it is a child of the replay's camera, but the flown view's `Begin` (`DebugViews.cs`, about 875) moves the camera's gameplay children to `ForestOverlay_CamStandIn`. Also the mouthpiece above the lamp is off when the watcher wears no rebreather; only the lamp's own object is switched on.

## COMPARE (`compare.jpg`: after a pause, after Set and Go, after a step while playing, after 4 steps)
Local site on localhost:5094, videos `poWDZB7FphM` and `RUeF_tmoKoQ` (its picture has a timer). No sign-in, no bot check. Two browsers: the app's built-in one (its pane was hidden) and LibreWolf headless with a throwaway profile (page visible), where the picture's own time was read with `requestVideoFrameCallback`.
- Playing 20 s: both within 0.05 s, no seek, no pause.
- Step while playing, 3 times: the picture is exactly the frame shown.
- Pause, 4 times, both sides: picture and frame number within 1 frame. Set, 10 on, Go: timer 34.05 after the pause, 34.02 after Go, one picture apart: YouTube served 30 pictures a second at this size, the page counts 60, so two frames share a picture.
- B at 0.6x for 8 s: A paused and went on 12 times, at most 0.44 s ahead, no seek on either. Back at 1x: one more pause, then steady at 0.05 to 0.09 s.
- B's data held back: A stopped 0.42 s ahead and waited, SYNCING shown; data back: both played after 0.9 s, 0.1 to 0.2 s apart. No loop.
- **Open:** in the hidden pane the picture after a plain pause was 8 to 12 frames older than the frame number (3 of 3: 4817, 5169, 5530), so Set noted a frame not on screen; a step or Go put it right. Guess: a browser refreshes a hidden page's video only about 4 times a second. Not seen in the visible page. Not tried: Chrome or Edge in a visible window (neither is installed). Placing the video on its frame after a pause would settle it either way.
- In LibreWolf headless a jump to 120 s never got data, on both videos and without any of my hooks; the built-in browser played a jump to 212 s. Taken as YouTube's or that browser's limit, not looked into.

## Handover
Next: T-1210 steps 11, 13, 14 (section "everything that moves"), the rest of step 8, then 12d with bow, other held items, held meat and fish (same item in the own hand, and empty hands).
- Tools `C:\ForestCopies\t43\tools` (a copy of t42's) name the checkout practical-lederberg-f09b1a, where ILScan, BridgeMcp and RunUnpack are built; a new session changes that name in `mcp.py`, `build.sh`, `click.py`, `il.sh`, `step.sh`, `t1017.py` and writes `.forest-root` with `game-copy.py use C:\ForestCopies\2 --slot 4`. Dev build ready: `t43\dll\22153e96`. Browser scripts: `fx.py`, `cmplib.py`, `cmp2.py`, `cmp4.py`, `cmp3.py`, `cmp7.py`; local site `site6.py`.
- Start of the game: as in the previous handover (`dll.py 22153e96`, `spots0.py`, `cfgset.py dead`, Slot4 to `0\SinglePlayer`, `mcp.py game action=launch`, `up.py`).

State: the game, its config, the saves, `runner.txt` and the window size were not touched; lock game-2 was never taken; local site and browsers closed; checkout unbound.
