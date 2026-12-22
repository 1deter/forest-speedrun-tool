# PC tester-2, 2026-12-22 from 19:41 UTC

Game copy 2, Slot 4, 1920x1080 windowed. Follows `pc-2026-12-22zr-tester2` (on claude/project-thread-itgi4n). Stopped at the context cap.

| What (`tasks/notes/T-1210.md`) | Commit | Result |
|---|---|---|
| Step 9, the dial | 45c5a6e9 | PASS, but see the next line |
| Step 9, the crouch eye | 45c5a6e9 | **FAIL**: not shown |
| Step 9: Full load inside WATCH, SHOW HUD off, a run from before | 45c5a6e9 | not done |
| Step 10, night | 45c5a6e9 | PASS, one remark |
| Step 12a, drawings | 45c5a6e9 | one drawing right; two different ones not covered |
| Step 12b, map | 45c5a6e9 | **not shown in the replay**, one try, see the caveat |
| Steps 11, 12c, 12d, 13, 14 | 45c5a6e9 | not started |
| T-1222, crooked logs, blood, the rest of step 8 | 45c5a6e9 | not started |

Dev build of 45c5a6e9. Stats, armour, clock and items were set over the bridge; crouch and book by pressed keys.

## Step 9
- `dial.jpg` (run above, replay below, 11 moments): health, its target, stamina, energy, stomach, water, armour marks and colours, armour lost, warm suit are the same. Low marks blink, at another point of the blink. In the book the dial is away. `Replay dial: 32 pieces show the run's values.`
- `air-gauge.jpg`: the same length at three moments of a dive.
- The watcher had full stats, once also three bone pieces on: neither shows, in first person nor in free view (third person was not tried). After leaving, own health, food, water and armour as before.
- **Crouch eye** (`eye-and-book.jpg`, top): in the run at the lower middle, missing in the replay. Read at that moment: the copy `EyeIcon_new(Clone)` is active, its camera `ActionIconCamera` is disabled. `PromptStage.HideGame` disables it each frame. So the cause is likely that; not proved by a switch (mine was undone by the next frame). The replay's control bar covers that place too.
- **The book is smaller** (`eye-and-book.jpg`, middle): the game's field of view goes 95 to 70 while the book is open, read live; the replay stays at 95. `docs/replay-coverage.md` lists field of view as not recorded.

## Step 10
Grey of the meadow, the run at night against its replay watched by day (`night.jpg`):

| Run time | Run | Replay played there | Replay jumped to, standing |
|---|---|---|---|
| 5.5 s | 26.4 | 26.1 | 16.3 after 0.3 s, 24.5 after 4 s |
| 10.6 s | 26.0 | 26.1 | - |

- Moon direction, `LdotDown`, `MoonLightIntensity` within 5 %; night sounds on; `Clock.Dark` false; `TimeOfDay` 87.5. After leaving: day's light, sounds, moon.
- **Remark:** `postExposure` was 2.39 after standing 4 s and 2.49 when played. A replay that stands after a jump from day into night stays about 7 % too dark until it plays.
- A day run watched at night: 164 against 157, day sounds; own night back after.
- Cave: only the message `InACave` / `NotInACave`, no real door. Night sounds on in it and after it.

## Step 12 (`drawings-and-map.jpg`)
- Drawing 9: the same picture in the replay, though the watcher's last one was set to 2.
- Drawing 4 is not in the run's own picture either, so two different drawings are **not covered**.
- **Map** (item 169, two pieces and the compass, out from 6 to 16 s): in the replay both hands are there and the map is not. Log: `Held things: 0 of 0 animated, 1 changes of the map, 0 of the film.`
  Caveat: the watcher held their own map when WATCH began. Try again with empty hands before calling it a fault of every replay.
- The watcher's own map was out again after leaving.
- The two cave pictures are worthless: the cave message at the meadow made the runner fall through the ground.
- A small bird that sat on the runner's hand is not in the replay.

Warnings in the log: none from `Replay parts`, `Held things` or `Replay sky`; only the dead site address and the probe being flagged.

## Handover
On 45c5a6e9, in this order: 12b again with empty hands, 12a with two drawings (wait 2.5 s after the first `Equip`), 12c, 12d, 11, 13, 14; then the fight and wall with T-1222; then the rest of step 8.

State: game closed, lock game-2 free, plugins, patchers, config, spots and runs put back and compared, checkout unbound. Slot 4 not saved to. `runner.txt` and the window size not touched; tester-3's game was still running.
Tools `C:\ForestCopies\t41\tools`, they name the checkout lucid-kirch-222455 (build `tools/BridgeMcp` and `tools/ILScan` in your own first). Originals `t41\keep\start41`, my runs, states and log `t41\made41`, last probe number 707. Dev build `t41\dll\45c5a6e9`. Start as in the notes before.
- `s9.py run`, `s9s.py` dial and dive; `s10.py run|watch`, `s10b.py`, `s10d.py` night; `s12a.py run|watch` held things.
- Items: drawing 208, map 169, pieces from 156, compass 173, camcorder 267, tapes 269 and 272, bow 79, flare gun 44, flintlock 230. `Inventory.AddItem <id> 1 true false null`, `Inventory.Equip <id> false`, `Inventory.StashLeftHand`.
- Which drawing: `~Q Of DrawingsInventoryItemView 4` gives the numbers, then `call #<n> DrawingsInventoryItemView.SetLast <0 to 10>`.
- Tape, from IL, not tried: `CamCorderControler.LoadTape(<tape's item id>)`, static.
- Views in the probe are `FirstPerson`, `ThirdPerson`, `Free`. By day the map is blown out: `TimeOfDay` 76.
