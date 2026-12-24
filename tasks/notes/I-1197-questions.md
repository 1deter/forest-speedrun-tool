# I-1197: one live read, the card with the yellow-door house

From the picture (`shots/2026-12-24-i1197-house.jpg` on 5119a6b84): the **whole card** is larger, not the house alone. House 25 px wide in the run and 33 in the replay,
the R above it larger by the same share and that much farther up. All of it is x 1.33 about one point, at 5 and at 9 m.

What follows from the code. The card is seen by a perspective camera, so its size is its scale over its distance from `HudGui.ActionIconCams`. The game's `UiFollowTarget`
holds that distance between `_minDepth` and `_maxDepth`. Our copy takes both, and the card's scale, **once, as the WATCH starts**, from the watcher's own card, which is
off then. The key prompts take them in the run instead, and their size is right. So either those fields or the scale are others while the runner's card is up, or our copy
is put wrong. This read says which. No fix is built before it: a wrong pick would only move the fault.

## The read (Dev build, the run `e2e-blueprints-103416` and its place; 6 decimals, about 10 minutes)
H = `HudGui/HUD_Ngui/Camera_HUD/AlwaysOnHud/Buildings/HomeWidget Horizontal`. F = the `UiFollowTarget` on it. E = `HudGui.ActionIconCams`.
1. **In the world, the house up**, at 5 m and at 9 m from the shelter:
   a) F: `_minDepth`, `_maxDepth`, `_viewportOffsetWorld`, `_verticalOffsetRatio`, `_worldOffset`, and its class name (one is called `UiFollowTarget2`).
   b) H: `localScale` and `lossyScale`, and of each parent up to `HudGui` the `localScale`.
   c) E: `transform.InverseTransformPoint(H.position)`, `fieldOfView`, `transform.lossyScale`.
   d) `LocalPlayer.MainCam.WorldToViewportPoint(<F._target>.position)`.
2. **In the world, no house up** (30 m away, and once right after a load before any house was seen): a and b again.
3. **In the replay**, paused where the house is up (the 5 m and the 9 m moment):
   a) `ForestOverlay_CardCopy` that has `Grid/1 Yellow`: `localPosition`, `localScale`, `lossyScale`; the `fieldOfView` of `ForestOverlay_CardCamera` beside it.
   b) In our `UiStage`, that card's `Follow`: `Near`, `Far`, `Screen`, `Drop`.
   c) 1 a and b again, on the watcher's own H.
4. Other cards, only if quick: the same picture pair (run and replay) of a log holder's card at 2 m and at 5 m: is it as large in both?

## What each answer means
- 1a is not 2a: the game changes the limits as it shows the card. The recorder writes them with the card's place (new runs only).
- 1b is not 2b: the same for the scale.
- All the same, but 1c's z is not 3a's z: the game's own distance is not what we work out; 1d against 1c gives the rule.
