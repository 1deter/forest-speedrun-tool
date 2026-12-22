# C. Interaction prompts (IL)

From the readable listing; order not re-checked with `tools/ILScan`, nothing
proved live.

## 1. Who draws them

A trigger switches two objects: `Sheen` (the far glint) and `MyPickUp` (the
close one) on `GrabEnter` / `GrabExit`. What sits on them registers an icon:

| Component | Used for | How it registers |
|---|---|---|
| `SheenBillboard` (glint quad, seen within 10 m; public `Actions _action`, `_sideIcon`) | things in the world | `OnEnable`, unless `_action` is -1; big icon |
| `TheForest.UI.ActionIconWorld` | world, book, inventory | `OnEnable`; may override depth and height |
| `TheForest.UI.ActionIconUISprite` | icons inside the HUD (build, repair, item tips) | `OnEnable`, again when the input device changes |
| `TheForest.Utils.ActionTriggerEvent` | book | one call |

All four end in **`TheForest.UI.ActionIconSystem.RegisterIcon`** (public
static, returns `ActionIcon` or null) and
**`UnregisterIcon(Transform target, bool alt, bool big)`** (public static).
These are the only callers of `RegisterIcon` in the assembly.

**So one place sees every key icon.** To read instead of patch: private static
`Instance`, private `Dictionary<Transform, ActionIcon> _activeIcons`; also
public static `GetActionIcon(Transform)`.

Not in there: the HUD's own words and widgets around an icon (ingredient
lists, repair ring `HudGui.RepairIcon`, `SleepDelayIcon`, `EnterCavesIcon`,
"can't carry"), which are `HudGui` members switched on and off. Which of them
also carry an `ActionIconUISprite` is data.

**An `ActionIcon`** (public fields): `_action` (enum `Actions`), `_sprite`
(`UISprite`), `_label` (`UILabel`, only on text icons), `_fillSprite`
(`UISprite`), `_fillSpriteAction` (`DelayedAction`), `_sideUpArrowIcon`,
`_middleUpArrowIcon`, `_follow` (`UiFollowTarget`). They are pooled: read the
values while the icon is registered, and do not keep the object.

- **Text or picture:** `InputMappingIcons.UsesText(action)` (public static).
  Keyboard: text, from `InputMappingIcons.GetMappingFor(action)` (the bound
  key, e.g. `E`) over the backing sprite `GetBackingFor(action)`; only mouse
  buttons and mouse axes are pictures. Gamepad: always a picture, its sprite
  name is `GetMappingFor(action)`. **Record the `Actions` value, not the key**,
  and the watcher sees their own binding.
- **Place:** `UiFollowTarget.LateUpdate`: `_target` (+ `_worldOffset`, minus
  camera up * `_verticalOffsetRatio`) -> `LocalPlayer.MainCam`
  viewport, + `_viewportOffsetWorld`, depth clamped to `_minDepth` (default
  1.45) and `_maxDepth`, -> `HudGui.ActionIconCams` world. That camera is a
  perspective one, so an icon **does get smaller with distance**, down from
  its size at `_minDepth`. `_target2` is a second place that takes over when
  nearer or when the first is off screen (`SheenBillboardSlave`).
  `_inHud` icons just sit at the HUD widget; `_inBook` and `_inInventory` use
  the book / inventory cameras.
- **Shown only in some views:** the world holder is on for `PlayerViews`
  World, -1, and 9 and up except 11; the book holder for Book (worked out from
  the listing's branches; check before relying on 9 and up).

## 2. The hold

Class `TheForest.Utils.Input` (all public static):
`GetButtonAfterDelay(string button, float delay, bool autoRepeat)` and its
state `DelayedActionName`, `DelayedActionAlpha` (0 to 1),
`DelayedActionStartTime` (**real** time, `realtimeSinceStartup`),
`DelayedActionIsDown`. **There is one hold at a time in the whole game.**

- `DelayedAction.Update` (on the fill sprite) sets
  `_fillIcon.fillAmount` to `DelayedActionAlpha` when the button's name equals
  its `_actionName` (or that is empty), else 0. So the recording needs only
  `DelayedActionAlpha` and `DelayedActionName`.
- Alpha goes back to 0 in the frame the hold completes, and otherwise within
  two calls of letting go. A full bar is never readable: "completed" is the
  method returning true.
- Which prompts have a bar: those with `DelayedActionSheenBillboard` beside
  them (it turns `_fillSprite` on at `GrabEnter`) or `_useFillSprite`.
- **Lengths are per caller**, a constant 0.5 s nearly everywhere (pickups,
  skinning, sleep, save, cooked food, water, lighting things, clothes).
  Others: `ResetTraps` 3 or 4 s, `RespawnDeadTrigger` 2.5 s, and a `delay`
  field (data) on `mutantPickUp` (default 2), `activateEndCrash`,
  `activateTimmyPickup`.
- Prompts with no hold use `GetButtonDown` directly and never touch this.

## 3. Hiding all prompts

- **`Scene.HudGui.ActionIconCams.enabled = false`** (public `Camera`): this
  camera draws the icons and nothing is unregistered. But
  `HudGui.CheckHudState()` (public) sets it again on every view change, so
  hold it off each frame, and give it back by calling `CheckHudState()`.
- `HudGui.ShowHud(bool)` (public) is a counter (`_hudCameraOffCounter`): one
  `false` needs one `true`. It hides the **whole** HUD, prompts included.
- `HudGui.ToggleAllHud(bool)` does both.
- The glint is not the HUD: `SheenBillboard` draws its own quad in the world.
  It is hidden with `PlayerPreferences.ShowHud` (public static), which is the
  player's saved setting: do not use it as a switch.
- The camera also shows multiplayer names and the ranged-weapon hit mark.
