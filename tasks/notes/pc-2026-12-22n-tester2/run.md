# PC tester-2, 2026-12-22 04:36 UTC on: T-0977, PR 118, PR 120, T-0970

Game copy 2 (C:\ForestCopies\2), Slot 4, bridge and a probe DLL only. Follows `pc-2026-12-22m-tester2`. No plugin code changed.

## T-0977: the playback is at fault, not the recording (PR 117's build, online run 527, read only)
- Seen: the runner holds the lighter (item 48) all run; the replay shows a raised, empty left fist (`t0977-empty-fist.jpg`).
- Cause: `playerAnimatorControl.Update` (IL_0000-00c2) turns `leftHandHeld` off while layer 3 (left arm) is in, or in transition
  to, a state tagged idle, and on otherwise. `ArmsReplica` copies the body once, so the copy keeps the live player's value from WATCH. Read live:
  `LighterHeld` on under `leftHandHeld` OFF.
- Proof: lighter equipped on the live player before WATCH, same run: `leftHandHeld` on, lighter there (`t0977-lighter-back.jpg`). Any run with a left-hand item is hit.
- Fix idea: the copy sets its own `leftHandHeld` on when the recorded slots hold a left-hand item, or by the game's rule from layer 3.
- Fine: the right arm stretched out in the air is the game's jump pose (hand 0.7-1.6 to the side in the copy, 0.6-1.6 in a live sprint-jump).
- NOT CHECKED: that this is what the author meant (image 8 shows only the spot page); motion at normal speed (stills only).

## PR 118 at bf9a9c3f: PASS, e2e 6/6 (no runmode)
- Surface spot with a start state, CHASE: 0 live body renderers drawn, log `the runner's body hidden, 305 renderer(s).`; after Esc and after a
  restart body and arms on at the next bridge command; axe in hand in the picture right after Esc.
- No comparison, timed run going: "REPLAY NOT STARTED, a run is going, finish or abort it first", clock runs on (`pr118-refused.jpg`).
- NOT CHECKED: real Esc / F7 / replay key (their methods were called); a frame-exact first frame.

## PR 120 at 421c4f85 (T-0971): e2e 6/6 (no runmode)
| Step | Result |
|---|---|
| 1 fresh game, WATCH before any run | PASS: before: table not bound; in the replay W, SHIFT, CTRL lit at 1.0 s, SPACE too at 1.46 s, as in the file (`pr120-keys.jpg`) |
| 2 live input, FREE view | Crouch, Lighter, Inventory held through the bridge: the cells did not change. A real key or mouse button: NOT CHECKED (tester-1) |
| 3 Edit HUD during the replay | the cells still hold the recorded keys. Inputs was unticked there, so not seen drawn; its page and a real key: NOT CHECKED (tester-1) |
| 4 run with no inputs (keys cut from a copy of the file) | PASS: no key lit, key 2's method says "INPUTS: this run has no recorded inputs." |
| 5 after the replay | the replay feed is off; live keys lighting again needs a real key: NOT CHECKED (tester-1) |

## T-0970: the fat outline found, the broken layout not seen (PR 120's build, 1920x1080)
- With Edit HUD open in a replay an extra line shows under the title: `Replay chase 00:01.460 / 01:39.688 x1 paused`, in the old font with a thick ragged
  outline (`t0970-fat-line.jpg`, top right; without a replay it is not there, bottom right).
- It is `hud.Pair("Replay", _camHud)`, `PracticeRunModule.cs:533`. That it is what the author meant by fat outlines: likely, not proved.
- F2 alone in a replay: the window opens as usual. Leaving Edit HUD: back in the window. `PauseBlur: 2 blur(s) under MainCamNew off while Edit HUD shows.` No error line.
- Window opened by `TogglePanel`, so the pause menu was not under it (view World). F2's own path: NOT CHECKED (tester-1).

## T-0978: part read
Replay ended with the window open: cursor free; window then closed: locked, in play. Right. With the pause menu under it, and at the title: NOT CHECKED.

## Seen, not asked
A live game action still works during a replay: Inventory held through the bridge opened the inventory mat over the replay, and the next WATCH then said "No main camera."

## T-1055, from IL only (not played yet)
`LocalPlayer.Sfx` (PlayerSfx) has short 2D-like events: `PlayTaskAvailable` (`PencilTickEvent`), `PlayTaskCompleted` (`TaskCompletedEvent`),
`PlayTwinkle` (`TwinkleEvent`), `UpgradeSuccessEvent`. `PlayerSfx.PlayEvent` also sends the sound to other players when attached to a multiplayer
session, and plays nothing while the view is 0 or below; `FMOD_StudioSystem.instance.PlayOneShot(path, position, null)` (what PlayBuildingComplete uses) avoids the first.
Next: play each live, note path, length and how it sounds beside the others.

## Next, in this order
PRs 103 + 108 are off the list for now (the coordinator, 04:49 UTC).
1. T-0978 / T-1000 with the pause menu open, T-1004 (each drawing's `_id` and material, then `DrawingsNamed`).
2. Regular / skinny cannibals (22l, step 8). 3. Enemies in replays: steps 3, 5, rest of 6. 4. T-0974. 5. T-1055 live.

## Tools and state
- `C:\ForestCopies\t10\tools` as before; `mcp.py` line 3 names the checkout to drive: change it. `ldr.py <n> build` builds the probe without the game, `ldr.py <n>` loads it.
- Probe (`t10\rprobe\R.cs`, last number 42; `Kinds()` was cut, it needs PR 117: the old file is `t11\R117.cs`). New: `Rep Held <_held|_liveHeld>`, `Chain <id>`, `HandCopy`, `HandLive`, `Body`, `Keys`.
- `an.py <run>`: speed, base layer and yaw of a run every 3 s. `runs\r527.run`, `runs\nokeys.run`.
- Spots with a start state for a restore: `t10\keep` (copy the segments file and the two .fosave files in, relaunch, take them out after).
- e2e leaves the pause menu up: relaunch before looking at anything.
- Left: game closed, copy unbound, lock free, PR 120's Dev build in the copy, spots and savestates as found.
