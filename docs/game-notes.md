# The Forest — internals reference

Everything here is confirmed from a live `F11` dump or from IL via
`tools/ILScan`. Nothing is guessed.

> The one entry that *was* a guess — `VirtualCursor` filed as
> "gamepad-related" — was wrong, and cost a release. If it is not in here,
> go and look.

---

## Player

Root GameObject **`player`**, tagged `Player`. The static
`LocalPlayer.GameObject` is that root; the `LocalPlayer` component itself
sits on its child `player/ControllerObjects` (bridge, 2026-10-18) and has
no static instance - `GetComponentInChildren` from the static finds it.

### `FirstPersonCharacter`

| Member | Notes |
|---|---|
| `walkSpeed` 6.5 / `runSpeed` 13.5 / `maximumVelocity` 55 | |
| `maxVelocityChange` 4, `gravity` 10, `jumpHeight` 8 | |
| **`Locked`** (bool) | read by `Update`, `FixedUpdate`, `FirstPersonHeadBob` and **`SimpleMouseRotator.Update`** — stops movement *and* camera look |
| `MovementLocked` (bool) | movement only |
| `rb` | the player rigidbody; velocity is best read here |
| `Grounded` | `<Grounded>k__BackingField` |

**Use `LockView(bool)` / `UnLockView()`, not the raw flag:**

```
LockView(true):                    UnLockView():
  if (Grounded) {                    Locked = false; CanJump = true
    rb.Sleep(); isKinematic = true   Input.LockMouse()
    useGravity = false }             isKinematic = false; useGravity = true
  Locked = true; CanJump = false     rb.WakeUp()
  Input.UnLockMouse()
```

**In the air LockView stops nothing but the input** (IL: the rigidbody
part only runs when `Grounded`; bridge 2026-12-09, T-0568): `tp` to 50 m
up, 0.4 s of fall, `LockView(true)` -> `Locked` true, `isKinematic` false,
-37.7 m/s a second later; a held checkpoint restore in a sinkhole fell to
y -3800. Setting `rb.velocity = 0` and `isKinematic = true` by hand holds
him (2 s unchanged) and `UnLockView` + a velocity write let him go again
(`PlayerTeleport.HoldBody`). The `startJumpTimer` coroutine adds
`deltaTime` to `jumpingTimer` every frame while `jumpTimerStarted`,
locked or not, so a held wait in the air counts as air time unless set
back. Under the pause menu `timeScale` is 0, so nothing falls there; its
close runs `UnLockView`, which clears `isKinematic` (about 1 cm of fall
before the next frame re-asserts it).

**A body held kinematic falls in name only** (IL + live, 2026-12-22,
T-1347). `FixedUpdate` clears `Grounded` at its end and only a collision's
stay sets it again; a kinematic or sleeping body gets none. If a step runs
unlocked after that, `HandleStartJumping` starts a fall (`jumping`,
`jumpTimerStarted`, `jumpBool` 0.2 s later, `allowJump` off 0.25 s later) at
an unchanged height, and with `Locked` on nothing lands him until release.
The landing sound is `FirstPersonHeadBob`'s: more than 0.4 s since its
`airborneStartTime`, which stands still under `Locked`.

Writing `Locked` by hand skips the rigidbody handling (you sag through the
floor), `CanJump`, and the cursor. Both also drive `Input.IsMouseLocked`, so
apply the player lock **before** asserting the cursor in a frame.

### Crouch (IL + bridge, v0.24.102)

`crouch` (wanted) and `crouching` (in effect) are plain fields, not in the
save. `Update`: while `crouch` is false it is set from
`GetCrouchInput()` (**toggle crouch**, `PlayerPreferences.UseCrouchToggle`:
`GetButtonDown("Crouch")`; hold crouch: `GetButton`); while true,
`standUp = GetStangUpInput()` (toggle: button down again; hold: button
released). `crouch` and not `crouching` and grounded starts
`EnableCrouch` (capsule 4.7 -> 3, `crouchIdle`, FSM crouch bool, vision
range 12, crouch layers); `standUp` starts `DisableCrouch` (the reverse).
`disableToggledCrouch()` is the game's own stand-up. So with toggle
crouch the stance outlives any restore; with hold crouch the button
decides every frame - setting `crouch = true` without it stands again
the next frame. `Game/Stance` puts the captured one back.

### Camera / look angles

**A Quick load in place leaves the view as it was** (bridge 2026-12-09,
T-0571): capture at yaw 100 / pitch 25, turn to 250 / -30, restore -> still
250 / -30 (the restore keeps the player object; `MainRotator.originalRotation`
kept yaw 250). The capture writes the view (`look` header) and the restore
points it back (`SavestateModule.PutLookBack` -> `ApplyLook`).

`SimpleMouseRotator` does not read the transform — it **recomposes** it every
frame as `originalRotation * Euler(-followAngles.x, followAngles.y, 0)`, where
`followAngles` damps towards `targetAngles` + `xOffset`/`yOffset`. Writing
`transform.rotation` during a teleport never sticks.

Yaw is on the body rotator, **pitch on the camera rotator** (`cameraRotator ==
true`; also the static `LocalPlayer.CamRotator`) — two different transforms,
and they store the view differently. `UpdateRotation` every frame:

| Rotator | Zeroes of `originalRotation` | So the view lives in |
|---|---|---|
| body | `.x`, `.z` | yaw in `originalRotation.y` |
| camera | `.x`, `.y`, `.z` | pitch **only** in `targetAngles.x` / `followAngles.x` |

**Yaw:** set the body rotation and raise **`resetOriginalRotation`**.
`CheckResetOriginalRotation` adopts the current rotation and zeroes the angles.
It is consumed inside `UpdateRotation`, which only runs while unlocked — so
raising it during a locked teleport applies on the first unlocked frame.

**Pitch: never reset the camera rotator** — zeroing its angles *is* zeroing
the pitch (v0.17.0 and earlier snapped the view level on every window close).
Write `targetAngles.x = -pitch - xOffset`, `followAngles.x = -pitch`, and
raise **`fixCameraRotation`**, which snaps `followAngles` instead of damping.
That is what the game does itself in `survivalBookController.FinalCloseBook`.
Pitch here is Unity euler x, positive looking down.

---

## Cursor

`TheForest.UI.VirtualCursor.LateUpdate` owns it:

```
if (TheForest.Utils.Input.IsMouseLocked) {
    Cursor.lockState = Locked;   // WARPS the pointer to screen centre
    Cursor.visible   = false;
}
```

`lockState = Locked` recentres the pointer, so a later write can restore
visibility but never position — which is why "win the frame in OnGUI" failed.

The switch is **`TheForest.Utils.Input.IsMouseLocked`** (`LockMouse()` /
`UnLockMouse()` are one-line flag setters, no side effects). With it false,
`VirtualCursor` unlocks the cursor itself, every frame. Assert it from
`Update()`, not `LateUpdate()` — all Updates run before any LateUpdate.

**Not in the Inventory and Book views** (IL 0187 / 018d, 2026-12-22,
T-1110; full body: tasks/notes/pc-2026-12-22p-tester2/virtualcursor-il.txt):
there it writes Locked + hidden with `IsMouseLocked` false too, whenever its
`_active` is false or the pointer is visible, and shows `HudGui.MouseSprite`.
An overlay window over them got no clicks (seen in game); `Game/CursorShield`
skips the method there while a window is open, and in any view on a frame
where the game locked the mouse after the window's `Update` freed it (one
locked `LateUpdate` recentres the pointer; T-1016, from IL, not seen live yet).

### The inventory's 60 fps cap and the sprite cursor (IL + bridge + SendInput, 2026-12-12, T-0517)

**The inventory is held at 60 frames a second; the book is not.**
`PlayerInventory.PauseTimeInInventory` (invoked by name from `Open`,
0.05 s after opening, 0.25 s when the book was open) sets
`Application.targetFrameRate = 60` outside VR, and `Close` calls
`PlayerPreferences.ApplyMaxFrameRate()` (`targetFrameRate =
PlayerPreferences.MaxFrameRate`, the Max FPS option, default -1, saved as
`MaxFrameRate2`). The only other writers are `TitleScreen.Update` (60,
every frame; `OnDestroy` applies the option), `vhsCameraSetup.Start`, the
debug console and SteamVR - none for the book or the pause menu. Live
(Slot 1, Hard, vsync off): title 60.4 fps, world 277, inventory 60.3,
book 293; `set targetFrameRate -1` with the inventory open gave 306 and
stayed (nothing rewrites it), 363 with `timeScale` 0 as Normal has it.
**With VSync on the cap does nothing** (Unity ignores `targetFrameRate`
while `vSyncCount` > 0): 308 fps in the inventory with the value reading
60.

**The cursor in the inventory and the book is a sprite moved once a
frame.** In the Inventory and Book views `VirtualCursor.LateUpdate` hides
the OS pointer and moves the NGUI sprite `HudGui.MouseSprite` (through
`GuiCamC`, or `BookCam` in the book) to `_position`, which gains
`Input.GetAxis("Mouse X" / "Mouse Y")` x `_mouseSpeed` (10) x
`Screen.height` / 600 x 1.5 each frame - no delta time for a mouse
(a gamepad's stick is scaled by `unscaledDeltaTime` / (1/60)); clamped to
0..width - 20 and 20..height. Rewired's update loop is `Update`
(`ReInput.configuration.updateLoop`), so there is no polling rate apart
from the frame rate. Live with real mouse movement (1 count per ~1.6 ms):
the position changed on every frame in all three cases - by 13.9 px a
frame in the capped inventory, 3.5 px uncapped, 2.7-4 px in the book
(1.35 px a count at 1080p).

### Input states — blocking game input while a UI is open

`TheForest.Utils.Input` keeps `static Dictionary<InputState,bool> States`.
`SetState(InputState, bool)` stores one state and recomputes which Rewired
maps are active from all of them, so states stack. Every game overlay uses
it — `HudGui.TogglePauseMenu`, `SurvivalBook.OnEnable/OnDisable`,
`PlayerInventory.Open/Close`, `ChatBox`, `DebugConsole.ShowConsole`.

`InputState`: `Locked`, `Menu`, `World`, `Inventory`, `Chat`, `Book`,
`RadialWorld`, `SavingMaps` (0..7). The dev console passes `4` (`Chat`); the
pause menu `Menu`.

`SetState` returns early if the value is unchanged, otherwise stores it,
sets `World` on when no other state is on, **`Debug.Log`s every state**, and
calls `ForceRefreshState`. That picks one map by priority —
`Locked` > `Chat` > `Menu` > `RadialWorld` > `Book` > `Inventory` > `World` —
and enables it exclusively (`SetMappingExclusive`). The only readers of
`States` are `SetState`, `ForceRefreshState` and two VR display helpers, so
holding a state switches the key map and nothing else.

The plugin holds `Menu` while its window is open or freecam is on
(`Game/GameInput.cs`), calling `SetState` only on a transition because of the
log line. The game clears `Menu` itself when the pause menu closes, so the
plugin re-checks with `GetState` each frame.

### The default bindings (bridge, 2026-10-10, T-0219)

Rewired's data (`ReInput.UserData`: 53 actions, 5 map categories `Default`
/ `Inventory` / `Chat` / `Menu` / `Book`, 5 keyboard maps, 4 mouse maps).
The keyboard keys any map uses: Esc, W A S D, Space, Left Shift, Left
Ctrl, `\`, `` ` ``, E, G, B, I, **Z** (`RestKey`, action 20), C, P, M, Q, L,
R, Return, Tab, 1-4. **No map binds an arrow key**, so they do nothing in
the game's Options either (real keys, 2026-12-22 and 2026-12-31). Free letters: F H J K N O T U V X Y. The mouse maps
use element ids 0-4 only (X / Y axes, wheel, left, right): the **side
buttons (Mouse 4 / 5, Unity's `Mouse3` / `Mouse4`) are unbound**. Read
with `get static:Rewired.ReInput UserData.keyboardMaps[i].actionElementMaps[j].keyCode`
(mouse: `.elementIdentifierId`); a runner's own rebinds live in their
saved maps, not here.

**Gamepad maps (bridge, 2026-12-13, T-0700; read from Rewired's data, no
pad was connected).** `ReInput.UserData.joystickMaps` holds 8 maps for
two hardware GUIDs. `83b427e4-086f-47f3-bb06-be266abd1ca5` is the
`Dual Analog Gamepad` template (`InputManager.dataFiles
.joystickTemplates[0]`, 80 joysticks under it; the manager object is
`Rewired Input Manager XInput(Clone)`): maps for Default (35 elements),
Menu (15), Inventory (15) and Book (12). `cd9718bf-a87a-44bc-8716
-60a0def28a9f` (name not read) has Default (36), Menu (13), Inventory
(15), Book (12). No joystick map for Chat. The template's element ids: 0 /
1 Left Stick X / Y, 2 / 3 Right Stick X / Y, 4-6 Action Bottom Row 1-3,
7-9 Action Top Row 1-3, 10 / 11 Left Shoulder 1 / 2, 12 / 13 Right
Shoulder 1 / 2, 14-16 Center 1-3, 17 / 18 the stick buttons, 19 D-Pad Up,
20 Right, 21 Down, 22 Left.

The template's Menu map (map category id 2):

| element | action (id) |
|---|---|
| Action Bottom Row 1 (4; A on an Xbox pad, by the template's layout) | `Take` (17), `Rebind` (53) |
| Action Bottom Row 2 (5; B) | `Back` (43) |
| Left Stick Y (1), D-Pad Up (19, positive), D-Pad Down (21, negative) | `Vertical` (8) |
| Left Stick X (0), D-Pad Right (20, positive), D-Pad Left (22, negative) | `SetOption` (54) |
| Right Stick Y (3) / X (2) | `ScrollY` (47) / `ScrollX` (52) |
| Left Shoulder 1 (10) / Right Shoulder 1 (12) | `PreviousPage` (40) / `NextPage` (42) |
| Action Top Row 1 (7) / 2 (8) | `RestoreDefaults` (55) / `SaveBindings` (56) |

Other action ids: `MenuToggle` 2, `Esc` 3, `Submit` 33, `Skip` 57,
`Select` 58. `ReInput.configuration.useXInput` is True (primary source
DirectInput, `ignoreInputWhenAppNotInFocus` True). `Input
.SetMappingExclusive` (IL) switches every map category on or off for an
array of 3 `Rewired.ControllerType` values (not decoded; a joystick's
maps would follow the same `Menu` state as the keyboard's). With no pad:
`UnityEngine.Input.GetJoystickNames()` is empty,
`ReInput.controllers.joystickCount` and
`Input.player.controllers.joystickCount` are 0, `Input.IsGamePad` False.
**Not proved**: any read with a real pad - that Rewired gives the pad to
player 0 with these maps, and which read (`Input.player.GetButton("Take")`
/ `"Back"` / `GetAxis("Vertical")`, the joystick itself, or Unity's
`Input.GetKey("joystick button 0")`) sees A, B and the D-pad while the
plugin's window holds `Menu`. The probe: tasks/notes/T-0700-pad-probe.txt.
**Built on it anyway (T-0700, 2026-12-23):** `Game/PadInput` asks player 0
for `Take`, `Back` and `Vertical` while `Input.IsGamePad`. If the probe shows
another read, only that file changes.
**A step in the game's Options (bridge, 2026-12-24, tester-1, injected
`Vertical`):** `UICamera.selectedObject` is null after it; `hoveredObject`
and `controllerNavigationObject` are the row.

**Keys with two actions, and runners' rebinds (bridge + SendInput,
2026-10-16, T-0361).** The shipped Default keyboard map binds some keys
to two actions: E = Take + Build, C = Save + Craft, Left Ctrl = Crouch +
Batch; the Default mouse map: left = Equip + Fire1, right = Combine +
AltFire (element 3 / 4), X / Y = `Mouse X` / `Mouse Y` (0 / 1); the
wheel (2) is bound only in the Menu map (`ScrollY`). W / S are
`Vertical` +/-, D / A `Horizontal` +/- (`axisContribution`). Action
names and ids: `ReInput.mapping.Actions` (53; e.g. Jump 9, Run 16,
Crouch 21, Fire1 10, AltFire 11, Take 17, Vertical 8, Horizontal 7,
Mouse X 12, Mouse Y 13; `categoryId` is the action category - 6 moves,
2 actions, 3 building, 4 inventory, 1 menus, 7 chat). **Rebinds are
real and live**: the game's rebinding UI (`TheForest.Utils.
InputMappingButton`, IL) saves Rewired XML to PlayerPrefs (registry
`HKCU\Software\SKS\TheForest`, `UserRemapping_v3&playerName=Player&
dataType=ControllerMap&controllerMapType=KeyboardMap&categoryId=0...`),
and `InputMapping.LoadAllMaps` loads it into `Input.player`'s maps, then
`InputMappingIcons.RefreshMappings` rebuilds the HUD's key hints
(`KeyboardMappings[]`, indexed by `InputMappingIcons.Actions`) and
increments the static `InputMappingIcons.Version` (6 on this run). On
the author's install Crouch is on C, Inventory Tab, Book F, Lighter Q,
Craft V, Save E: with Left Ctrl held (SendInput), `Input.player.
GetButton("Crouch")` read False and `"Batch"` True; with C held,
Crouch True, Save / Craft False - Rewired reads the live maps, never
`UserData`. Live maps by reflection: `player.controllers.maps.
GetAllMaps(ControllerType)` -> `ControllerMap.categoryId` / `.enabled`
/ `.AllMaps` -> `ActionElementMap.actionId` / `.keyCode` (a
`UnityEngine.KeyCode`) / `.elementIdentifierId` / `.axisContribution`
(the game's own RefreshMappings walks exactly this - IL).
**Reading an action**: with S held, `GetAxisRaw("Vertical")` and
`GetAxis` both -1 (no ramp: the saved InputBehavior has digital axis
gravity / sensitivity 1000, snap on), `GetNegativeButton("Vertical")`
True, `GetButton("Vertical")` False; both 0 / False on the release
frame. With the plugin's window open (`Menu` state, only the Menu maps
enabled), Space still read `GetButton("Jump")` True (the Menu map binds
Space to Jump) and W read `Vertical` 0. `Player` has `GetButton(int)`,
`GetNegativeButton(int)`, `GetAxisRaw(int)` by id as well.

**Adding a binding at runtime (bridge + SendInput, 2026-10-19, T-0343,
v0.24.372).** The live maps of `Input.player`: keyboard maps in
categories Default 0 (layout **1**, 30 elements on the author's install,
the only one enabled in play), Menu 2 (Esc, Space = Jump), Inventory 3
(Esc, G, 1-4, Tab, F, V), Book 4 (Esc, Tab, F); no Chat keyboard map.
Mouse maps (layout 0): Default 0 (6), Menu 2 (wheel = ScrollY 47, X / Y),
Inventory 3 (left 36, right 37, X / Y), Book 4 (left 58, X / Y).
`ReInput.mapping.MapCategories`: only Default is `userAssignable` - the
only category the game saves, loads and clears. Mouse element ids
(`ReInput.controllers.Mouse.ElementIdentifiers`): 0 Mouse Horizontal, 1
Mouse Vertical, 2 Mouse Wheel (Axis), 3 Left, 4 Right, 5 "Mouse Button
3" (middle), 6 "Mouse Button 4", 7 "Mouse Button 5", 8, 9 (Buttons).
`ControllerMap.CreateElementMap(9, Positive, 2, Axis, Positive, false)`
on the Default mouse map made **one wheel notch up (SendInput +120) jump**
(y 78.48 -> 81.45 -> 78.48); with it deleted the same notch did nothing.
`CreateElementMap(9, Positive, J, None)` on the Default keyboard map:
J jumped. `(9, Positive, 6, Button, Full, false)`: the mouse back side
button (SendInput XBUTTON1, Unity `Mouse3`) jumped. Element map ids are
unique and increasing (918.. keyboard, 1015.. mouse), a new one is
appended last. **What the game does with an added element**:
`InputMappingIcons.RefreshMappings` (run by every `ForceRefreshState`)
lets the last element per action win, so the HUD's key hint for Jump
(`KeyboardMappings[8]`) read "J" until the J element was deleted, then
"Space". `InputMapping.LoadAllMaps` (`InputMappingButtonManager.OnEnable`
/ `OnDisable` = opening / closing the Controls menu, `InitControllers`,
a pad connecting) replaced the Default keyboard and mouse map objects
(new element ids) and the added J was gone. From IL: `SaveAllMaps`
(the Controls menu's Save) writes every element of the Default maps to
PlayerPrefs; `InputMappingButton.GetElementMap` lists every keyboard /
mouse element of the action and a rebind there deletes all of them;
`LoadAllMaps`' `UpdateActionElementRelationships` rewrites a non-Default
keyboard element that shares an element and action with a Default one
(keeping its id). Nothing was written to `HKCU\Software\SKS\TheForest`
by adding / deleting elements (export diffed: only Unity's session
timers changed).

### Mouse and keys as Unity sees them (bridge + SendInput, 2026-10-15, T-0302)

Rewired runs with `ReInput.configuration.windowsStandalonePrimaryInputSource
= DirectInput`, and its mouse comes from Unity's Input. On a frame of real
mouse motion, `UnityEngine.Input.GetAxisRaw("Mouse X")` read 0.6 / 0.8,
`ReInput.controllers.Mouse.GetAxisRaw(0)` read x10 that (6 / 8), and the
action `Input.player.GetAxis("Mouse X")` (what `TheForest.Utils.Input.GetAxis`
returns, the camera's source in `SimpleMouseRotator.GetInput`) read the
same as Unity. Y works the same way, and a move down is negative.
The InputManager asset has Unity's default axes: `Mouse X`, `Mouse Y`,
`Mouse ScrollWheel`, Horizontal, Vertical, Fire1-3, Jump. A wheel notch is
`Input.mouseScrollDelta` (0, 1), or `GetAxisRaw("Mouse ScrollWheel")` 0.1.
A key sent by scan code shows in `Input.GetKey`. With the plugin's window
open (`Menu`, cursor shown), all of these still return the motion; only
the camera stops. The bridge's `axis "Mouse X"` reaches only
`TheForest.Utils.Input.GetAxis`: the camera turns, but the Unity read and
the direct Rewired read stay 0. Real OS input (`scripts/sendinput.py`)
reaches all of them. Look scale in that test: about 69 degrees of yaw per
1000 SendInput counts at the save's sensitivity.

**Mouse look: sensitivity to degrees (IL, 2026-12-30; not yet proved
live).** `SimpleMouseRotator.GetInput`: `GetAxis("Mouse X")` x
`Lerp(0.25, 3, PlayerPreferences.MouseSensitivityX)` and the same for Y
with `MouseSensitivityY` (Y negated by `MouseInvert`); the
`deltaTime / 0.0222` factor is for `Input.IsGamePad` only. `ClampAngles`
adds input x `rotationSpeed` x `VirtualCursor.GamepadSensitivityMult` (1
for a mouse) to `targetAngles`. So degrees per axis unit =
(0.25 + 2.75 s) x `rotationSpeed`: no frame time, no FOV, no zoom factor.
`MainRotator.rotationSpeed` is 5 (live, T-1063), written 0.55 / 0.6 / 0
by a landing, a stuck axe, the chainsaw, an axe on a tree, the sled, and
back to 5; `CamRotator.rotationSpeed` has not been read. `MouseSmoothing`
only sets the `SmoothDamp` time, `Clamp(dampingTime x Lerp(0, 10, v) +
dampingOverride, 0, 0.1)`: where a turn ends does not change. The
settings are never clamped on load or save (`PlayerPrefs` keys
`MouseSensitivity`, `MouseSensitivityY` which defaults to X's,
`MouseSmoothing2`; defaults 0.5, 0.5, 0.1); `Lerp` clamps on read.
`MouseLook.LookRotation` has no caller in Assembly-CSharp. **Measured live**
(tester, 2026-12-31, `tasks/notes/mouse-sensitivity-results.md`): one mouse
count is 0.05 on the axis (a move of 10 counts reads 0.5; Rewired's own
mouse sensitivity is 0.1), `CamRotator.rotationSpeed` is 4, so degrees =
counts x 0.05 x (0.25 + 2.75 s) x 5 sideways, x 4 up and down: a full turn
in X is 3212 counts at 0.0721, 2743 at 0.1, 886 at 0.5. The same in both
directions, at 30 fps, in one move or many; Windows' pointer speed and
"Enhance pointer precision" change nothing. Not covered: a mouse driver's
own changes. Mock: `docs/mocks/mouse-sensitivity.html`.

`ReInput.mapping.Actions` lists **53 actions** (bridge, 2026-10-19,
T-0344; in mapping order `MenuToggle` first, `Jump` index 5, `ItemSlot1`
27); polling each by id on `Input.player` (`GetButton(int)` /
`GetNegativeButton(int)`, no patch) is how to record what was held. A
bridge `hold` reaches only the patched `TheForest.Utils.Input` reads, so
a poll sees it only through `Game/GameActions.Held` (now `HeldAll`, T-0746), which ORs in the
bridge's injected state (bridge: `Held(5, 1)` false, after `hold Jump`
true; `hold ItemSlot1` -> `Held(27, 1)` true).

### Who performed an input: the reader, and the player's FSM (probe build + bridge, 2026-10-16, T-0361)

The game acts on an action where it **reads** it: about 180 call sites of
`TheForest.Utils.Input.GetButtonDown` (141) / `GetButtonUp` (14) /
`GetButtonAfterDelay` (27, a hold-to) / `GetButtonPress` (1) plus
`GetButton`, each in the script that does the thing (`ilscan refs
TheForest.Utils.Input::GetButtonDown`). The context ones read only in
context: in the open world (2 s, `input seen`) the game read AltFire,
checkArms, Crouch, Drop, Esc, Fire1, Inventory, ItemSlot1, Jump, Lighter,
Run, SurvivalBook every frame and never Take, Save, Craft, Build, Batch,
Equip or Combine; `Take` was read only while a stick's `PickUp` had focus
(`GrabEnter`), `Save` only while a tent's `ShelterTrigger` had it; with
the inventory open nothing read Equip / Combine / Batch until an item
is hovered (IL: `InventoryItemView.Update`).
**The reader is on the stack.** A dev-only probe (a postfix after
InputInject's, `new StackTrace(1, false)` on a true result; never
shipped) logged the frames `postfix | TheForest.Utils.Input::DMD<GetButtonDown> | <reader>`:
Take by `PickUp::GetTakeInputDown`; Save by `ShelterTrigger::Update`
(holding Save 1.2 s there opened the save-slot screen: `JustSave`);
Jump by `FirstPersonCharacter::GetJumpInput`; Run by
`FirstPersonCharacter::Update`; Crouch by `GetCrouchInput`, the next
press by `GetStangUpInput` (stand up); Fire1 down by
`PlayerInventory::Update` (-> `Attack` -> pmControl `SendEvent`); Fire1
up by `PlayerInventory`, PlayMaker's `GetButtonUp` and
`playerAnimatorControl+<checkChargeConditions>c__Iterator1::MoveNext`
(an iterator: the outer type is `DeclaringType.DeclaringType`); AltFire
down by `PlayerInventory`, PlayMaker's `GetButtonDown`, `weaponInfo`.
One walk cost 10-50 us (80 us for a deep PlayMaker stack). Mono kept
the small reader `GetTakeInputDown` as its own frame.
**Light vs heavy attack** (Axe Plane, bridge `press` / `hold Fire1`):
the player's `ScriptSetup.pmControl` went `waitForInput` -> `stickAttack`
on the press frame (animator `stickAttack` + `chargingBool` on); a tap
(3 frames) -> `waitForCombo` -> `waitForInput`, `doAttackHeavyBool`
never set; held 1.2 s -> `initCharge` from 0.4 s
(`playerAnimatorControl.checkChargeConditions`: `initChargeAttack` after
0.4 s) -> `doCharge` on release, animator `doAttackHeavyBool` on,
clip `stickHeavyAttack`. Held AltFire -> `doBlock`, back to
`waitForInput` on release. Other attack states: docs/fsm/player-controlFSM.txt.
**Members read by reflection for this (IL, `ilscan type --asm`, T-0361):**
`Rewired.ReInput` public static properties `mapping` (`MappingHelper`:
`Actions`, a list of `InputAction` with `id`, `name`, `type`,
`categoryId` = the action category) and `UserData` (`Rewired.Data.UserData`:
public **fields** `keyboardMaps` / `mouseMaps`, `List<>`; each map is a
`ControllerMap_Editor` with fields `categoryId` and `actionElementMaps`,
a `List<ActionElementMap>`; the property `ActionElementMaps` is the same
list). `ActionElementMap` properties `actionId`, `keyCode`
(`UnityEngine.KeyCode`), `elementIdentifierId`, `axisContribution`
(enum `Pole`: `Positive` / `Negative`), `modifierKey1` (enum
`ModifierKey`, `None` = no chord). The Default map category's id 0 comes
from the live read above, not from IL. `Rewired.Player` has
`GetButton(int)`, `GetNegativeButton(int)`, `GetAxisRaw(int)` (and the
string forms). `PlayMakerFSM.ActiveStateName` is a public `string`
property with a getter. HarmonyX 2.x (`BepInEx/core/0Harmony.dll`):
`HarmonyMethod` has public fields `priority` (int) and `after`
(`string[]`), and `Priority.Last` is a static int.

**BepInEx's own Harmony patches** (live, BepInEx 5.4.23.5, v0.24.348,
T-0112; read from `HarmonyLib.Public.Patching.PatchManager.PatchInfos`, a
static `Dictionary<MethodBase, PatchInfo>` whose `Patch` objects carry
`owner` and `PatchMethod`): at the title screen 100 methods are patched,
94 by us and 6 by BepInEx, all on .NET and all with a patch method in
`BepInEx/core/BepInEx.Preloader.dll` (namespace
`BepInEx.Preloader.RuntimeFixes`): `Console.SetOut` (`ConsoleSetOutFix`,
owner `harmony-auto-<guid>`), `Assembly.LoadFile` / `LoadFrom`
(`HarmonyInteropFix`, `org.bepinex.fixes.harmonyinterop`),
`Assembly.get_Location` / `get_CodeBase` (`UnityPatches`, a second
`harmony-auto-<guid>`), `Trace.DoTrace` (`TraceFix`,
`com.bepis.bepinex.tracefix`). The `harmony-auto` guids differ every
launch, so the owner id alone cannot name BepInEx's patches. A plugin's
`new Harmony(id).Patch` on `File.ReadAllText` (mscorlib) works on this
Mono and shows in the same table.

---

## `timeScale`

Written from 22 places. The one that beats an external write every frame is
**`InventoryItemView.Update`**. Also `HudGui.TogglePauseMenu` (ESC menu),
`PlayerInventory.PauseTimeInInventory` / `.Close`, `MenuMain`, `LoadSave`.

Do not try to freeze the game with `timeScale` (written before the correction
below; a replay and the first-move hold do, re-asserting it: T-1216, T-1179).

**Correction (IL, v0.24.3):** `InventoryItemView.Update` writes
`timeScale = 1` only when an item is **equipped from the open inventory**
(`BubbleUpInventoryView`, unless `_preventClosingInventoryAfterEquip`), not
every frame. With the inventory closed nothing re-asserts it, so the
savestate cutscene fast-forward (`SavestateModule.FastForwardCutscene`)
can drive it; the ESC menu's 0 is left alone.

**The values vanilla writes (IL + bridge, 2026-10-18, T-0109).** Only 0
and 1 during play, plus **0.1 while a save loads**
(`LoadSave.LevelSerializer_Progress` on "Done", before `Scene.FinishGameLoad`
turns true at the end of `LoadSave.Activation`, whose step 5 sets 1; live:
one 0.1 sample over a title -> Continue load of Slot 1, every other
sample 1). The other writers never run in a game: `SlowMoButton`,
`clscameratarget` and `SteamVR_Render` have no instance (bridge `type ...
all`); PlayMaker's `ScaleTime` action is in none of the loaded FSMs (the
player's six, rabbit, mutant male / female exported and searched) nor in
the level files; `UpgradeCleaner` writes 0 / 1 inside the open
inventory; `LevelLoader` / `JSONLevelLoader` restore the value they found.
The debug console's `_timescale <x>` sets any float, `_profile` 0 / 1.
**An external value sticks** (live: 2 held for 3 s, nothing re-asserts
it) until the pause menu or the inventory closes (both set 1 - live, from
2 and 0.5). **The console only exists with `Cheats.DebugConsole` on**
(`DebugConsole.Awake` destroys the component otherwise; live with it
off: the `DebugConsole` root carries only a Transform), so its
`_timescale` / `_speedyrun` come with that cheat; a mod or explorer
setting `Time.timeScale` does not.

All 22 writers (`tools/ILScan refs set_timeScale`, bodies read 2026-10-18):

| Writer | Value | Runs in game? |
|---|---|---|
| `PlayMaker.Actions.ScaleTime.DoTimeScale` | the action's FsmFloat | n (in no loaded FSM) |
| `SlowMoButton.Update` | lerp to `targetTime` (x2 per s) | n (no instance) |
| `ClearStaticVars.Awake` | 1 | y (scene start) |
| `HudGui.TogglePauseMenu` | 0 on open (not in multiplayer), 1 on close | y |
| `UpgradeCleaner.CheckDisassemble` | 1 | y (inside the open inventory) |
| `UpgradeCleaner.ResetTimeScale` | 0 (not in VR) | y (inside the open inventory) |
| `InventoryItemView.Update` | 1 (equip from the open inventory) | y |
| `PlayerInventory.PauseTimeInInventory` | 0 (not in VR) | y |
| `PlayerInventory.Close` | 1 | y |
| `MenuMain.OnLoad` | 1 | y (title screen) |
| `MenuMain.OnExitMenu` | 1 | y (title screen) |
| `LoadSave.Awake` | 1 | y |
| `LoadSave.LevelSerializer_Progress` | 0.1 on "Done" | y (a save loading) |
| `LoadSave.Activation` (iterator) | 1 (step 5) | y |
| `DebugConsole._timescale` | any float typed | only with `Cheats.DebugConsole` |
| `DebugConsole._profile` | 1 (off) | only with the console |
| `DebugConsole.ProfileSetup` (iterator) | 0 | only with the console |
| `JSONLevelLoader.Load` (iterator) | the value found, 1, `timeScaleAfterLoading` | n (not used) |
| `LevelLoader.Load` (iterator) | the value found, 1, `timeScaleAfterLoading` | n (not used) |
| `SteamVR_Render.OnInputFocus` | saved value back / 0 | n (no instance) |
| `clscameratarget.Awake` | 0 if `vargamtimezero` | n (no instance) |
| `clscameratarget.metwatchscenario` | 1 | n (no instance) |

**`_speedyrun` does not touch `timeScale`** (IL): `on` starts the
coroutine `setFastRun`, which sets `LocalPlayer.FpCharacter.runSpeed = 60`
and `swimmingSpeed = 20` every frame; `off` stops it and writes 9 / 3 (not
the player's own values). Vanilla `runSpeed` is **13.5** and
`swimmingSpeed` **3.75** on the player (bridge; the script defaults 8 / 3
are overridden), `walkSpeed` 6.5; `swimmingSpeed` has no other writer,
`runSpeed` only goes **down** - `playerHitReactions.enableControllerFreeze`
1.2, `setControllerSpeed` from the player FSM's `doSeated` (0) and
`initCharge` (1) - and back to the 13.5 `playerHitReactions` kept at
`Start` (`disableControllerFreeze`). Athleticism multiplies at use
(`FirstPersonCharacter`: x up to 1.3), never writes the field.

**The other clocks and the movement constants (IL + bridge, 2026-10-21,
T-0414).**
- **`Time.captureFramerate` has no writer** in any game assembly
  (`ilscan refs set_captureFramerate` over Assembly-CSharp, -firstpass,
  PlayMaker, the UnityScript ones, TheForest.Commons / .Modding, Rewired,
  bolt). Set to 30 it makes `deltaTime` 1/30 a frame whatever the frame
  rate while `unscaledDeltaTime` stays real (live, ~160 fps: `deltaTime`
  0.0333, `unscaledDeltaTime` 0.0063, `timeScale` 1; 16.9 s of game time
  in 3.0 s).
- **`deltaTime` never exceeds `unscaledDeltaTime` in vanilla** (live,
  every frame read at the end of `Update`: ratio max 1.0000 over ~10,000
  frames of play, a Full load, the pause menu and the inventory; it drops
  below 1 only at a load, 0.1, and in menus, 0). `deltaTime` is fixed
  at the frame's start: a `timeScale` written in `LateUpdate` and put
  back first thing in the next `Update` runs that frame at the written
  scale while every later reader sees 1 (live: 2x for 5 s, `timeScale`
  read 1 throughout).
- **`fixedDeltaTime`** is 1/60; writers that run: `PlayerPreferences
  .SetLowQualityPhysics` (1/30 or 1/60, *Frame time* below),
  `LevelLoader.Load` (puts back the value it found), Bolt's
  `BoltCore.BeginStart` (1 / its `framesPerSecond`, multiplayer only).
  `clstimemanager.Awake` (0.01), `SlowMoButton`, `SteamVR_Render`,
  `clscameratarget` and PlayMaker's `ScaleTime` have no instance in game.
- **`Physics.gravity`** (0, -16, 0): its only writer is PlayMaker's
  `SetGravity` action, in none of the exported FSMs.
- **`FirstPersonCharacter`'s constants**, the same in a Normal and a
  Creative (Peaceful) game: `walkSpeed` 6.5 and `strafeSpeed` 6 (written
  only by `playerHitReactions`: 1.2, the FSM's 0 / 1, and back to the
  values kept at `Start` - never higher), `crouchSpeed` 4.5, `jumpHeight`
  8, `gravity` 10 (each written only by the constructor; the prefab's
  values win). `maximumVelocity` is rewritten by the game
  (`ClampVelocity` / `HandleJumpSpeed`: 200 set over the bridge read 55
  again a frame later).

---

## Inventory

`TheForest.Items.Inventory.PlayerInventory`

| Field | Notes |
|---|---|
| `_possessedItems` | `List<InventoryItem>` — read via non-generic `IList` |
| `_possessedItemsCount` | **does not track reliably**; derive totals from the list |
| `_itemDatabase` | `ItemDatabase` |
| `_equipmentSlots` | `InventoryItemView[]` — the held views (`_itemId`; `_noEquipedItem` = empty) |
| `_equipmentSlotsIds` | `int[]` — written only on save (`OnSerializing`), lags the live slots |

`InventoryItem`: `_itemId`, `_amount`, `_maxAmount`, `_maxAmountBonus`.

`ItemDatabase`: static `_instance`, `Items` (`Item[]`), **static**
`ItemById(int)` (reads `_instance._itemsCache`; throws on an unknown id).
Bound as an instance method it is never found — the Inventory tab showed
`item <id>` for every entry until v0.19.4.
`Item`: `_id`, `_name` (internal PascalCase, e.g. `SketchArtifact`).

**Do not cache the inventory component** — it goes stale across a save load and
counters freeze. Read the static `TheForest.Utils.LocalPlayer.Inventory` each
time. Likewise find `ItemDatabase` independently of the player.

### Phantom entries

`_possessedItems` contains things that are not real contents. The author's
LiveSplit autosplitter filters them as `id < 29 || id > 311 || id == 302`
(302 is a dev item; 122 is the MP radio, listed in singleplayer). Observed:

- **An equipped item reads `_amount = 0`** while held — cross-reference
  the live `_equipmentSlots` to tell "equipped" from "gone".
- That id range describes `_possessedItems`, **not the database** — applying it
  to the catalogue hides real items from search.

### Counting an item, and who changes counts (v0.24.160-161)

- `_possessedItems` holds **only what the player owns** (6 entries in a
  mid-game Slot 2 save, bridge 2026-09-27), not every item type.
- `PlayerInventory.AmountOf(int id, bool allowFallback)` (instance) is the
  count to use: it includes the held item (bridge: 2 Molotovs read 2
  before and after `Equip`). `ItemIdByName` answers the `_name` form
  (`Soda` 109, `EnergyMix` 100, `BombTimed` 29, `Meds` 49, `Booze` 37,
  `Coins` 91, `Log` 78); a display name ("Energy Mix") answers 0.
- **What `AmountOf` adds up, and when a pickup counts (IL, 2026-12-22,
  T-1340; not proved live).** `AmountOf` -> `AmountOfNF`: the log item
  answers `Logs.Amount`; else `_possessedItemCache[id]._amount` (0 with no
  entry) **plus 1 when the item is in any of equipment slots 0 to 4**
  (`HasInSlot`), so an item in a slot counts with no `_possessedItems`
  entry. An item waiting in `_equipmentSlotsNext` is not counted
  (`HasInSlotOrNextSlot` sees it). `PickUp.Collect` -> `MainEffect` always
  calls `AddItem(_itemId, _amount, _preventAutoEquip, false, _properties)`.
  A bag item (`Item._maxAmount >= 0`): `_amount` goes up in that call; when
  it auto-equips, `Equip(id, false)` takes 1 off again in the same call and
  the slot is set, so a single item reads `_amount` 0 until it is put away
  (a reader of `_amount` alone, as the LiveSplit autosplitter, sees it only
  then). A held-only item (`_maxAmount < 0`): `Equip(id, true)`, `_amount`
  never written, not when put away either. **`AmountOf` dips**: equipping
  the last one over another held item takes 1 off `_amount` at once and
  fills the slot only after the old item's `_unequipDelay`
  (`InventoryReader.OwnedCount` adds the waiting one back).
- **Every writer of `InventoryItem._amount`** (ilscan `writes`):
  `InventoryItem` `Add` / `Remove` / `RemoveOverflow`; `PlayerInventory`
  `AddItemNF` / `RemoveItemNF` / `FixMaxAmountBonuses` /
  `AddMaxAmountBonus` / `SetMaxAmountBonus`, the `OnDeserialized`
  coroutine; plus `CoopSharableStorageProxy.RefreshStorage` (co-op
  storage, not the player). `Game/ItemCounter` postfixes all but the last
  to know when to re-read.
- **An item's own upgrade** (`ActiveBonus`: 8 `StickyProjectile`, 10
  `BurningAmmo`, 21 `PoisonnedAmmo`, 26 `BoneAmmo`, 29 `ModernAmmo`, -1 none;
  IL, PC code read 2026-12-23, I-0616, tasks/notes/pc-2026-12-23l-tester2;
  not yet proved live): on each *view*, `InventoryItemView.Properties`
  (`ItemProperties._activeBonus`, `_activeBonusValue`), not on the
  `_possessedItems` entry. Views: `PlayerInventory._inventoryItemViewsCache`
  (id -> `List<InventoryItemView>`); the first `AmountOf(id)` of a list are
  the owned ones. `AddItem` / `RemoveItem` without properties never touch it
  (`ItemProperties.Any` is null). Writers: crafting
  (`ApplyWeaponStatsUpgrades`, `SetMultiviewsBonus`), a throw (the thrown
  view to -1), the bow, lighting a cloth, and the load
  (`ActiveBonusMassSaver.OnDeserialized`: `view.Properties.Copy(saved)` on
  the first views of the list). `ItemProperties.Clone()` is virtual (food
  keeps its decay); `Copy(null)` clears to -1 / 0; only the view's
  `ActiveBonus` setter also calls `_bonusListener.ToggleItemViewMat`.
  `SortInventoryViewsByBonus` reorders a list.
- **Bag upgrades** (IL, PC code read 2026-12-23, T-1354; not yet proved
  live): `InventoryItem.MaxAmount = _maxAmount + _maxAmountBonus`; a
  pouch's bonus sits on the item it makes room for. Only
  `SetMaxAmountBonus` / `AddMaxAmountBonus` / `FixMaxAmountBonuses` write
  `_maxAmountBonus`. `PlayerInventory.SetMaxAmountBonus(itemId, bonus)`
  *sets* one item's bonus; with no `_possessedItemCache` entry it makes one
  (`_amount` 0, cache and `_possessedItems`); it never changes an existing
  `_amount`; it skips the log item (and does nothing there without Logs).
  `FixMaxAmountBonuses()` zeroes every positive bonus and re-applies every
  owned item's `_ownedStatEffect` (other effects could apply twice):
  avoid. `RemoveItem` of a pouch subtracts its bonus by itself.
  `_upgradeCounters` is the save form of `ItemsUpgradeCounters` (the
  crafting cog's upgrades), not the bag.

### The backpack's 1-4 quick-select slots (IL + bridge, 2026-10-19, T-0344)

- `PlayerInventory._quickSelectItemIds` (`int[4]`, getter
  `QuickSelectItemIds`) is what keys 1-4 equip: slot i = the item id on
  key i+1, `0` (from `Awake`) or `-1` (a slot emptied when its item moved
  to another) = empty. The keys are the Rewired actions in
  `_quickSelectButtons` = `ItemSlot1` .. `ItemSlot4`;
  `PlayerInventory.CheckQuickSelect` reads `Input.GetButtonDown` of a slot's
  action only while its id is > 0 and owned (bridge: `ItemSlot2` was read
  0 times until slot 2 held an item, 1802 times after), and only in the
  World view, not swimming / on a rope / raft / sitting / attacking /
  building.
- The player sets a slot by dropping an item on the backpack's mat in the
  inventory: `TheForest.UI.QuickSelectCombine.SetItemAsQuickSlot(slot)` on
  `INVENTORY/BackPackVisuals/Renderers/BackPack` (`_isCraft` false; the
  `BackPackCraft` one is the crafting mat) writes `_combiningItemId` into
  the slot. Other writers are element stores, not field writes (so
  `ilscan writes` misses them): `CheckQuickSelectAutoAdd` (an equipped /
  added weapon into the first empty slot), `QuickSelectCombine`
  `OnEnable` / `OnDisable` / `Combine`, MP `PlayerRespawnMP.Respawn`;
  `Awake` / `SetQuickSelectItemIds` replace the array. Read it through
  `LocalPlayer.Inventory` each time (poll the 4 ints; nothing to hook).
- Bridge proof (Slot 1, v0.24.374): slot 1 = 80 (Axe Plane) as saved;
  `set <BackPack> QuickSelectCombine._combiningItemId 53` +
  `call ... SetItemAsQuickSlot 2` -> `_quickSelectItemIds[2]` = 53;
  `press ItemSlot3` -> `RightHand._itemId` 53 (Rock), `press ItemSlot1` ->
  80. The bridge's `set` cannot write an array element; `SetItemAsQuickSlot`
  is the way to change a slot. Names: `ItemDatabase.ItemById(id)._name`.

### Item names

Internal names are nothing like published ones: `MorgueReport` = Autopsy
Report, `RecurveBow` = Modern Bow, `TennisRaquet` = Tennis Racket,
`shippingManifest` = Cargo Manifest, `Walkman` = Cassette Player.

Dump the full catalogue from the **100% tab → Write dumps**
(`ForestOverlayDumps/items_*.txt`, 231 items).

Multi-piece items are **one item holding pieces**, not several items:
`TimmyDrawing` (208) holds all eight drawings, `MapFull` / `MapPiece_*`
likewise. `Toy_Arm` / `Toy_Leg` are single items held **x2**.
`DrawingsInventoryItemView._ids` / `._usedIds` would give per-piece progress.

### Logs (IL + bridge, v0.24.134-135)

Logs are **not** an inventory item. `PlayerInventory.AddItemNF` /
`RemoveItemNF` / `AmountOfNF` / `OwnsNF` short-circuit item 78 (`Log`;
database `_maxAmount -1`, `Equipment, Droppable`, no view on the
inventory mat) to `TheForest.Items.Special.LogControler`
(`PlayerInventory.Logs`):
- `_logs` (`[SerializeThis]`, the save keeps it; `OnDeserialized` sets it
  to 0 and calls `Lift()` that many times; it hides no model and clears no
  bool, so a load over carried logs leaves them on the shoulder, live
  2026-12-25) - the count, at most 2
  (`Lift` refuses at 2, while swimming, pushing a sled, rafting, carrying
  a body, in root motion).
- `Lift()`: `_logs++`, shows `_logsHeld[_logs-1]` (LogHeld1/2 on the
  spine), whoosh; the first log also puts the weapon / utility away
  (`MemorizeItem` + `UnequipItemAtSlot`), sets the animator bools and
  enables the component (its `Update` drops a log on the drop key).
- The carrying pose: `playerAnimatorControl.Update` writes the bool `logHeld` every frame from the two
  models' `activeSelf` (IL, tasks/notes/pc-2026-12-22f-tester1/il).
- `PutDown(bool fake, bool drop, bool equipPrevious, GameObject preSpawned)`
  (types read live on the PC, 2026-12-23): not `fake` = take one
  (`RemoveLog`: hide the model; at 0 clear the bools, re-equip); `drop` =
  spawn `_logPrefab` in front (a raycast to the ground). `FakeDrop(78)` =
  `PutDown(true, true, ...)`. Building / fires / repairs take through
  `RemoveItem(78)` -> `PutDown(false, false, true)`.
- Readers of `Amount` / `HasLogs`: the log sled `LogHolder.Update` (take
  while `Amount < 2`, add while `> 0`, holds 7), `MultiHolder`
  (`LogContentUpdate`, `GrabEnter`), `RepairTool`, `BuildingRepair`; and
  the forced drops before an action (rope top, zipline, crane, glider,
  bench, skinning, eating, cave entry, `FallDownDead`, swimming), energy
  (`GetTired`: 1 log 0.15, 2 logs 0.25) and calories.
- A world log: `Log(Clone)` (layer PickUp), its `Trigger` child's
  `PickUp.Collect` is the pickup.
- **Repairs take logs only for collapsed pieces** (IL, live 2026-10-19,
  T-0121): `CalcMissingRepairLogs = _collapsedLogs / 3 - _repairLogs` on
  `BuildingHealth` and `FoundationHealth`. A `BuildingHealthChunk` collapse
  adds 1 per active renderer tagged `Log`, and a `FoundationChunkTier` break
  adds 1 per renderer. Damage alone needs only repair material (sap). Two
  `RepairTool`s run `Update` (Take -> `RemoveItem(78)`): one on the held log
  `LogHeld1`, so a carried log is added with no tool, and one on
  `RepairToolHeld/collide` (`LocalPlayer.RepairTool`). `OnGrabberEnter`
  targets a plain `BuildingHealth` only while `!HasLogs`, so a plain part
  missing logs takes none even in vanilla. A `FoundationHealth` part takes
  them.
- **A Harmony prefix on `get_HasLogs` / `get_Amount` reaches only callers
  JIT-compiled after the patch** (live, 2026-10-19, T-0431). Mono inlines
  the 10-byte getter into a caller when that caller is compiled, so a
  caller compiled earlier keeps the raw `_logs` read. With the mod on and 2
  stored, `HideRightHand` (first run after the patch) kept both, while
  `HideAllEquiped` (compiled before the patch, same logs branch) dropped
  both. `PlayerInventory.Equip` is compiled at load, so it refused right-hand
  items. Readers that must see a patched answer are transpiled (a fresh
  DMD). The same holds for any tiny game getter.

`Game/LogStore` (the *Logs in the inventory* mod) keeps the count in
`_logs` and patches around it - see its header.

---

## Endgame splits — the separate triggers

The autosplitter reads one bool, `playerAnimatorControl.endGameCutScene` (via
`LocalPlayer.AnimControl`), set by **every** endgame cutscene — which is why
those splits could not be separated from outside the process. Its split list:
Vault Door, Finding Timmy, Approaching Megan, Putting Megan in Artifact, Gold
Keycard (Automatic Door), Gold Keycard (Red Elevator), Game End.

**The shared flag carries no identity; the call site does.** Each cutscene is
a method on the player, started by an `activate*` trigger with
`SendMessage("<routine>")` (`ilscan strings`):

Confirmed against two real endgame runs (2026-09-22, author) unless marked.

| Split | Method (event name) | Flag set |
|---|---|---|
| Vault door | `playerOpenKeypadDoorAction.openDoorRoutine` via `openKeypadDoor`, keycard 210 (`vault-door`; also `keycard-door`, `keycard-door-210`) | after the walk-up, in its `lockPlayerParams` |
| Gold keycard: automatic door | same, keycard 242 (`gold-door`; also `keycard-door`, `keycard-door-242`) | same |
| Gold keycard: red elevator | the same `openDoorRoutine`, sent directly by `ElevatorSystem.Goto` (`red-elevator`) | same |
| Finding Timmy | `PlayerPickupTimmyAction.pickupTimmyRoutine` (`timmy-pickup`) | before first yield |
| Approaching Megan (she transforms) | `PlayerGirlTransformAction.doGirlTransformRoutine` (`megan-transform`) | after first yield |
| Putting Megan in the artifact | `PlayerGirlPickupAction.girlToMachineRoutine` (`megan-to-machine`) | after first yield |
| Game end | `PlayerEndCrashAction.doEndPlaneCrashRoutine` / `doShutDownRoutine` (`end-crash` / `end-shutdown`, both `game-end`) | after first yield (`end-crash` confirmed; `end-shutdown` confirmed 2026-10-18, flag rose 3 s after the call) |
| Goodbye Timmy | `PlayerGoodbyeTimmyAction.goodbyeTimmyRoutine` (`timmy-goodbye`) | before first yield (confirmed 2026-10-18, same frame as the call) |
| Raft out of world | `RaftPush.outOfWorldRoutine` (`raft-out-of-world`) | before first yield (confirmed 2026-10-18, same frame as the call) |
| — | `PlayerGirlPickupAction.pickupGirlRoutine` (`megan-pickup`) | never — fires at routine start |

Other writers of the flag: `playerAnimatorControl.lockPlayerParams`, called
only from `PlayerStats.EndgameWakeUp`.

Because several routines set the flag after a `yield` (and keypad doors only
once the player has walked to the keypad), the plugin fires a split on the
flag's **rising edge**, polled each frame, and uses the postfix only to say
which cutscene it is (`Game/GameEvents.cs`). That keeps split times identical
to the autosplitter's. `endgame-cutscene` fires on every rising edge, exactly
as the autosplitter did.

**The end button: the prompt goes before the flag rises** (IL + bridge,
2026-12-11, T-0536). `activateEndCrash.Update` (view `World`, Take after
`delay`): the first Take shows the confirm prompt (`confirmGo`), the second
calls `BeginEndCrashSequence()` in that frame (multiplayer: once every
player is on the same view and `_mpDelay` ran out). It sends
`doEndPlaneCrashRoutine` / `doShutDownRoutine` (`_altEnding`) to
`LocalPlayer.SpecialActions`, then hides `Sheen` and `MyPickUp` (the E icon)
and disables itself - so speedrun.com's end ("the E interact disappears,
starting the cutscene") is the frame the routine is **called**. The flag
comes later: the crash routine first sends `loadCustomAnimation`
(`operatePanel`) and yields while `AnimControl.loadingAnimation`; the
shutdown routine yields on `Resources.LoadAsync("CutScene/
operatePanelExit")`. Measured by calling `BeginEndCrashSequence` on
`Sections/ControlRoom/endPlaneCrashPrefab1/TriggerDEACTIVATE` /
`TriggerFINISHGAME` (call frame -> `game-end` frame): shutdown 139368 ->
139369; crash 148549 -> 148599 (50 frames, 0.18 s: `operatePanel`'s first
load in the process, the shutdown cutscene still running); crash after a
reload 180345 -> 180347. The 2026-10-18 call saw 3 s. So `game-end` trails
the rule's end by one frame to seconds, by the load. The plugin records its
own event at the call, **`end-button`** (detail `crash` / `shutdown`; the
two routines' postfix, T-0536): an official run ends on it, while
`game-end` / `end-crash` / `end-shutdown` stay on the flag. Reaching the buttons
from a surface save over the bridge: tasks/notes/T-0536.md *Proved live*.

**The end button in multiplayer: the n/n prompt, then 1 s** (IL + bridge,
2026-12-12, T-0536). With `BoltNetwork.isRunning` the confirming Take does
not start the cutscene: it hides `Sheen` and `MyPickUp` (the E icon),
shows `HudGui.MpEndCrashLabel`, calls `ResetMpDelay()` (`_mpDelay = 1`;
static `MpDelayDuration` reads 1) and sets the player's view to
`EndCrash` (10; 12 for the shutdown button). While the view is 10 / 12,
every frame: Esc cancels (view `World`, label off); else it counts the
`Scene.SceneTracker.allPlayerEntities` (the other players) whose
`IPlayerState.CurrentView` equals the local view, writes `(count + 1) +
"/" + (others + 1)` to the label when the count changes (resetting
`_mpDelay`), and once every player is on the view counts `_mpDelay` down
by `Time.deltaTime`, then calls `BeginEndCrashSequence()` and hides the
label. `GrabExit` also returns the view to `World` and hides the label.
Measured in a solo-hosted Creative game at 30 fps (`allPlayerEntities
.Count` 0): the Take in frame 95340, label text "1/1" and view `EndCrash`
right after, `_mpDelay` 0.8669 four frames later, `activateEndCrash
.enabled` False from frame 95372, `end-crash` / `game-end` in 95373 - 31
frames, 1.03 s, from n/n to the cutscene call. Not seen: a second player,
a client, the label drawn (`MpEndCrashIcon` carries
`DisableOnGrabberTargetChange` and read inactive with the trigger enabled
by hand, no grab focus), Esc. Hosting over the bridge: `TitleScreen
.OnCoOp`, `OnMpHost`, `OnNewCreativeGame` (loads `SteamStartSceneNGUI`),
then on its `UI Root` `CoopSteamNGUI.OnHostLobbySetup` (reads the lobby
screen's name / player count / friends-only inputs; ~6 s to `_currentScreen
= Lobby`) and `OnHostStartGame` (~45 s); the host sits in the plane
(`PlayerViews.PlaneCrash`) until Jump.

**The host's lobby screen and the crash site in a hosted game (IL + bridge,
2026-12-13, T-0646).** Each line says how it is known.

- *Live.* `TitleScreen.OnCoOp`, `OnMpHost`, then a difficulty button
  (`OnNewNormalGame` here) load `SteamStartSceneNGUI` with
  `GameSetup.IsMultiplayer` True, `MpType` `Server`, `Init` `New`,
  `Difficulty` `Normal`, `Game` `Standard`: the difficulty is picked as in
  single player, before the lobby.
- *Live.* `CoopSteamNGUI` (on `UI Root`) starts on `_currentScreen` =
  `LobbySetup`, the HOST GAME screen: NAME =
  `_lobbySetupScreen._gameNameInput` (`UIInput`, "The Forest Game"),
  PLAYERS (2 - 8) = `_playerCountInput` (a `UIPopupList` drawn as a < >
  row; `items` "2" .. "8", `value` "4"), PRIVATE = `_privateOnlyToggle`
  (`UIToggle`, on), then CREATE LOBBY and BACK. `set
  ..._playerCountInput.value 2` changes the count.
- *IL.* `OnHostLobbySetup` copies the three into `_hostGameName`,
  `_hostMaxPlayers`, `_hostFriendsOnly`, stores PlayerPrefs `MpGameName`,
  `MpGamePlayerCount` (`GetHostPlayersMax`: `int.Parse` clamped 2..8, 4
  when it does not parse) and `MpGameFriendsOnly` (1 / 0), then
  `CoopSteamServer.Start`; its success callback calls
  `CoopLobbyManager.Create(name, max, friendsOnly, ...)`, which is
  `SteamMatchmaking.CreateLobby(friendsOnly ? k_ELobbyTypeFriendsOnly (1)
  : k_ELobbyTypePublic (2), max)`. PRIVATE on is a friends-only Steam
  lobby, off a public one; the game never makes a private (0) lobby.
- *Live* (count 2, PRIVATE on): 8 s after `OnHostLobbySetup`
  `_currentScreen` = `Lobby`, `_hostFriendsOnly` True,
  `GetHostPlayersMax()` 2, PlayerPrefs 2 and 1, `CoopLobby.IsInLobby`
  True, `CoopLobby.Instance.Info`: `Name` "<game name> (<Steam name>)",
  `MemberLimit` 2, `IsOwner` True, `Joinable` True; `Instance.MemberCount`
  1. Closing the game ends the lobby.
- *IL.* `OnHostStartGame` calls `PlaneCrashAudioState.Spawn()` when
  `GameSetup.IsNewGame` and adds a `CoopSteamServerStarter`.
  `planeCrashHeight.setPlanePosition` has two callers: `beginPlaneCrash`
  (from `TriggerCutScene.beginPlaneCrash`, started by name in
  `PlaneCrashController.InitPlaneCrashSequence`, which has no multiplayer
  branch) and `TriggerCutScene.DedicatedServerPlaneInit`. After the site
  pick (the override or the random draw, *A new game: the plane crash
  site*) it ends with: when `BoltNetwork.isServer`,
  `CoopServerInfo.Instance.state.PlanePosition` / `PlaneRotation` =
  `PlaneCrashLocations.finalPositions[crashSite]`'s position / rotation.
  The readers of `PlanePosition` are `PlaneCrashController
  .SetupCrashedPlane_MP` and `TriggerCutScene.FinalizePlanePosition`: a
  client places the wreck where the host's state says (not seen live).
- *IL (2026-12-30, T-2806; more in tasks/notes/T-2806.md).* The lobby stays
  joined after the game starts, until the exit to the menu or the end
  cutscene; BACK from the host's lobby destroys it and shows HOST GAME again
  without a scene load. A client in a new game runs the same plane opening
  (its stand-up waits a random 1.5 to 2.5 s, the host's a fixed 1.3 s); with a
  saved character (`GameSetup.Init` = `Continue` on that client) there is no
  plane. A client's `GameSetup.Difficulty` is the host's once the server info
  arrives; `GameSetup.Game` is never sent, so a client of a Creative game
  reads Standard. `SceneTracker.allPlayerEntities` holds the other players
  only; `EndDeactivate` is view 12.
- *Live, one sample.* A hosted Normal new game with `overrideCrashSite`
  true and `setCrashSite` 5 set on `planecrash_ANIM_crash/HullTop/Hull`
  during the load (the object answered roughly 10 s after `OnHostStartGame`;
  a bridge script set both every 0.25 s): `PlaneCrashLocations.crashSite`
  5, `state.PlanePosition` (239.32, 69.85, 849.33) = index 5's `HullRef`,
  `BoltNetwork.isServer` True, `allPlayerEntities.Count` 0, the host in
  view `PlaneCrash`; after `press Jump 3` view `World` at (239.74, 72.78,
  851.19), the single-player result for site 5. A chance draw of 5 is 1
  in 12. So the game's own override pins the host's site in co-op too.

**Keypad doors and the red elevator share one action.**
`activateKeypadDoor.DoActorAnimation` sends `setKeycardId(_keycardId)`,
`setShortSequence(shortSequence)`, `setDoorAnimator`, then
`openKeypadDoor(playerPos)`, which calls `openDoorRoutine`. The red elevator
(`TheForest.World.ElevatorSystem.Goto`, when `_playKeycardAnim`) sends
`setKeycardId`, `setShortSequence(true)` and **`openDoorRoutine(_playerPos)`
directly**, skipping `openKeypadDoor`. So the plugin hooks `openDoorRoutine`
and marks calls made from inside `openKeypadDoor`; unmarked means elevator.

Logged in game:

| Door | Path of `playerPos` | Keycard |
|---|---|---|
| Vault | `keypadDoor_animate/keypadDoor_ANIM_base/playerPos` | 210 (Keycard) |
| Gold automatic door | `ElevatorCardReader/Trigger/playerPos` (short sequence) | 242 (Keycard 2) |
| Red elevator | `HellCorridor/Elevator_01a/playerPos` (short sequence) | 242 |

`vault-door` / `gold-door` are keyed on the **keycard id**, not the object
name — `keypadDoor_animate` is a prefab and could appear more than once.

Lesson: search `strings` for **every** method of an action, not just its
entry point — `openDoorRoutine` was sent by name from a second place.

Also present: `TheForest.Tools.TfEvent+Endgame` with static `Completed`,
`FireDetected`, `Shutdown2ndArtifact`.

### The autosplitter's other splits (IL + bridge, v0.24.184)

The LiveSplit ASL (1deter/auto-splitters) reads these; `Game/WorldEvents`
polls the same fields once a frame:

| Event | Field | Notes |
|---|---|---|
| `cave-enter-<cave>` / `cave-exit-<cave>`, `cave-enter` / `cave-exit` | `LocalPlayer.ActiveAreaInfo._currentCave` (`CaveNames`) | Written only by `SetCurrentCave` (from `activateCave` / `CaveTriggers.Update`, `EnterSnowCaveHelper`, `PlayerStats.KillPlayer`) and `SetInCaves`. **A teleport does not change it** (our tp / Go use `GotoCave`: `_currentCave` stays `NotInCaves`), and the endgame lab is `NotInCaves` with `IsInCaves` true - the ASL never splits there. Since v0.24.193 a Go sets it from the spot's `cave` (`GameBridge.SetCurrentCave`); a bridge `tp` still does not. **`CaveOptimizer.Update`**: in caves with `CurrentCave == NotInCaves` it streams **every** cave's props in (16 scenes, `Cave_01_Props_Streaming` ...); with a cave set, only that one (bridge: 2 scenes). **A crawl / climb mouth snaps** (IL + bridge, 2026-10-09, T-0242): `activateCave.Update` on Take calls `SetCurrentCave(CaveNum)` (the inside trigger's `CaveNum` is `NotInCaves`: leaving) and the same frame `enterCave` / `exitCave` -> `playerEnterCaveAction.doCave`, whose first step parents the player to `enterPos` / `exitPos` - the cave 6 crawl (`Cave_EntranceCave3 (1)`, beside `Caves/Cave6Door2`) moved the player 9 m in, 3.6 m out, within a frame. `AnimControl.enteringACave` is true for the whole `doCave` (set at its start, cleared at its end), so WorldEvents counts a cave change during it although the move looks like a placement - but `PlayerClimbRopeAction.enterClimbRope` / `enterClimbRopeTop` set it true as well and only `resetClimbRope` clears it, so it is also true for a whole rope climb: `RopeClimb.IsEnteringCave` excludes a rope climb (a restore onto a rope stays a placement). Rope mouths (`CaveTriggers`, cave 4) set the cave as the player climbs past - no snap. |
| `clothing-<id>` | `LocalPlayer.Clothing._wornClothingItems` (List<int>) | Names: `ClothingItemDatabase._instance._items[i]._displayName` ("RED BEANIE"), 33 items. Written only by `PlayerClothing.SetWornOutfit` (and `CheckInit`): from the inventory's clothing view, and from `AddClothingOutfit(ids, autoEquip)` - **a clothing pickup equips in the frame it is taken** (`ClothingPickup.Update`: Take held 0.5 s -> `AddClothingOutfit(ids, true)` -> `SetWornOutfit`, then `RefreshVisibleClothing`; with 5 outfits carried it drops outfit 0 first). **The bathrobe** is the outfit `[30, 31]` ("Bathrobe", "Bathrobe Pants") in `ClothingSuitCase_bathrobe`, spawned by the greeble zone `Caves/CaveSuitCaseGreebles/Greeble_SuitcaseClothing_Bathrobe_Caves` at (1236.79, -8.8, 328.36) in Cave 6's `C6_secretRoom01` (no `ClothingPickup` exists until the player is near; `SuitCase.Hit` opens it). Bridge 2026-12-12 (T-0536), 30 fps: hold Take from frame 27994, the old list still read in frame 28010, `[30, 31]` and `Game event: clothing-30 (Bathrobe) frame 28011` in the next - the event is at most one frame after the pickup. |
| `passenger-<n>`, `passenger` | `LocalPlayer.PassengerManifest._foundPassengersIdsCount` | The ASL splits on the count, not on who. |
| `hold-interact` | static `TheForest.Utils.Input.DelayedActionIsDown` | Set by `GetButtonAfterDelay` on the button-down frame of any hold action (27 callers: pickups, the plane meal, fires, Timmy / Megan pickups). The ASL's "plane meal start" is this flag rising while `Scene.FinishGameLoad`. A bridge `set` is cleared by the game's `Input.LateUpdate` the same frame - only a real hold shows it. |
| `first-input` | Rewired `Input.player.GetButton(id)` for every action in `ReInput.mapping.Actions` but `Esc`, `Mouse X`, `Mouse Y`, or `Input.GetAxis("Horizontal" / "Vertical")` | After 0.25 s with none; not while `Cursor.visible` (menus, the overlay window); placement resets it (v0.24.193). The game has **50 other actions** (bridge, 2026-10-10). The camera is `Mouse X` / `Mouse Y` (`MouseLook.LookRotation` reads them through `Input.GetAxis` - IL); `Esc` opens the pause menu (`PlayerInventory.Update` -> `TogglePauseMenu` - IL). Bridge 2026-10-10 (T-0282): mouse look (yaw 90 -> 140) and Esc open / close fired nothing, Space fired it, an injected `axis Vertical` fired it. The bridge's injected `press` reaches `Input.GetButton(string)` only, not Rewired by id. The ASL's velocity start (`moving`: speed > 0.15 m/s, `FirstPersonCharacter` + 0x168) is gone (T-0282): the ASL could not read input. |
| `rope-grab` / `rope-leave` | `playerAnimatorControl.onRope` **and** `PlayerClimbRopeAction._currentRopeRoot` set (`RopeClimb.IsOnRope`) | v0.24.193; the rope root since T-0242. `onRope` alone is not a rope (IL writers): `enterClimbMode` (rope, cliff and wall climb actions), `playerEnterCaveAction.doCave` (every crawl / climb cave mouth), `playerOpenKeypadDoorAction.openDoorRoutine` (keycard door, red elevator), `playerPlaceArtifactAction`, `PlayerGoodbyeTimmyAction`, `PlayerStats.dragAwayCutScene`, `playerHitReactions.enableExplodeCamera`, `playerEnterRockThrowerAction.exitThrower` - maks's run logged a "climb" at each cave mouth, the vault door and the red elevator. The game's wall climb (`PlayerClimbWallAction`, `activateClimb.climbType == wallClimb`) has no trigger in the main scene: all 21 `activateClimb` are `ropeClimb` (cave ropes + 12 fishing stands; bridge, 2026-10-09), and the player's built Climbing Rope is `ropeClimb` too (T-0065, *Rope climb entrances*). |

**The ASL's variable viewer (T-0366, ASL read 2026-10-18).** Its numbers and our HUD values: found passengers = `LocalPlayer.PassengerManifest._foundPassengersIdsCount` (HUD "Passengers found", the count alone); load counter = static `LevelLoader.loadingCount` (HUD "Loads"; ILScan `type` shows the `Int32` static, `writes` shows only the `.cctor` and `Load`'s iterator `MoveNext`); speedometer = three floats read at `LocalPlayer.FpCharacter` + 0x168 / 0x16C / 0x170 (the ASL's comment: it was 0x188 / 0x18C / 0x190 before an update), speed = the length of x,z (horizontal) or x,y,z. Three consecutive floats are a `Vector3` on `FirstPersonCharacter`; the IL names four (`inputVelocity`, `velocity`, `storeTargetVelocity`, `prevVelocityXZ`), but a managed offset is not in the IL (Mono lays the object out), so which one sits at +0x168 is **not settled** - a live read would. Our Speed / Total speed HUD values read the rigidbody and are unchanged. Inventory item tracker: our "Pinned items" / Items values.

### Segment events from the game's event bus and the rides (IL, not yet seen live)

`Game/AuditWatch`'s one postfix on `EventRegistry.Publish(object, object)`
(the run audit log's) also raises these, in or out of run mode, while
`WorldEvents.Live` and not within 1.5 s of an overlay placement
(`PlayerRef.JustPlaced`: a Go into the vault entrance sends the game's
`EnterEndgame`). Names in `Data/BusEvents`; a specific name fires first,
the general one as its **companion** (one occurrence: a run moves on once,
`OccurrenceGate` - the same now holds for `cave-enter-<cave>` + `cave-enter`,
`passenger-<n>` + `passenger`, `keycard-door` + `keycard-door-<id>` +
`vault-door`, `endgame-cutscene` + the named cutscene).

| Event | `TfEvent` (publisher) | Specific part |
|---|---|---|
| `built`, `built-<structure>` | `BuiltStructure` (`Craft_Structure.Build`) | `BuildingTypes` value, e.g. `built-log-cabin` |
| `crafted`, `crafted-<item>` | `CraftedItem` (`CraftingCog.DoCraft`, the product id) | ItemDatabase `_name`, e.g. `crafted-bomb-timed`; the id if no name |
| `used`, `used-<item>` | `UsedItem` (`InventoryItemView.UseEdible`, the decaying view, `EdiblePickUp.MainEffect` - eating / drinking from the world too) | as crafted |
| `kill-enemy` | `KilledEnemy` (`EnemyHealth.Die` / `dieExplode` / `DieTrap`) | - (the object name in the log) |
| `kill-animal`, `kill-<animal>` | `KilledRabbit` / `Lizard` / `Raccoon` / `Deer` / `Turtle` / `Bird` / `Shark` | the animal. **A shark ragdolls 3.3 s after `KilledShark`** (IL + bridge, 2026-12-12, T-0536): `Fish.Die` (from `Fish.Hit` / `Fish.Explosion`) publishes it at once and, for `typeShark`, ends with `Invoke("doRagDoll", 3.3f)` (`ragdoll.metgoragdoll()` + `Destroy`; no other caller). `shark_base(Clone)` at the spawner (1437.7, 37.36, 680.6), `health` 30: `Fish.Hit 1000` in frame 29256 logged `kill-animal (shark) frame 29256`, the object lived through frame 29354 and was destroyed by 29356 with `shark_RAGDOLL_base(Clone)` in its place - 99 frames at 30 fps. Speedrun.com's Shark% ends "when the shark ragdolls": that is `doRagDoll`, not the kill. |
| `hit-by-enemy` | `EnemyContact` (`PlayerStats.hitFromEnemy`) | - (the log carries the enemy's kind, `EnemyType`) |
| `tree-cut` | `CutTree` (`TreeHealth.DoFallTree` / `DoFallTreeExplosion`) | - |
| `bomb` | `UsedBomb` (`Bomb.Explode`) | - |
| `slept` | `Slept` (`PlayerStats.GoToSleep`) | - |
| `story`, `story-<element>` | `StoryProgress` (`releaseFromHanging`, `redmanSpawner.removeRedman`, `activateCliffClimbSheen`, Timmy, `activateGirlToMachine`) | `GameStats.StoryElements` value (hanging-scene, red-man-on-yacht, found-climb-wall, timmy-found, megan-found) |
| `endgame-area-enter` / `-leave` | `EnterEndgame` / `ExitEndgame` | - |
| `<ride>-start` / `-end`, `ride-start` / `ride-end` | `RideModes.Current()` (`zipline`, `sled`, `glider`, `cliff-climb`), read at 10 Hz for 3 s after a ride's enter / exit method ran | the ride |

The ASL's settings as a segment (v0.24.186, `Data/LssAutoSplit`): a
LiveSplit split is "the next thing the autosplitter splits on", so an
imported spot's checkpoints are all `event autosplit` and its `autosplit
=` list names what counts. The ASL's per-run memory is kept
(`AutoSplitWatch`): an item splits on its first appearance in the run
(`itemTracker`), again on every change only with `multiItemSplit`; a
clothing id once per run (`equippedClothes`); one split per update.

---

## Survival book (100%)

`TheForest.Player.SerializableSurvivalBookTodo` — one `TodoTask` field per
objective (`_son`, `_camp`, `_cave1..10`, `SinkHoleTodoTask`,
`PassengersTodoTask` (these two may be named otherwise live, see below), …). Each inherits `ACondition`, which carries `_id` and
**`_done`**. Discover them **by shape** (any field whose type has `_done`)
rather than by name, so a game update adds objectives for free.

The older `SurvivalBookTodo` also exists and adds `FindTimmyTodoTask` /
`FindMeganTodoTask` — check which is live.

### The to-do wording and Timmy's drawings (bridge read, 2026-12-17, T-0921)

The book's own to-do text is a `TextMesh.text` under `Pages/12 0 Todo` (lowercase as
the game holds it): Son "Find timmy"; Camp "set up camp"; Food "find and cook food";
Defenses "set up defenses"; Redman "find the red man"; Climbing axe "Find way to
climb rock walls"; Rebreather "Find way to stay underwater longer"; SinkHole "find a
way into the sinkhole"; Passengers "find the missing plane passengers"; Megan "find a
new sacrifice"; Sacrifice "find live sacrifice"; Cave1 "explore dead cave"; Cave2
"explore hanging cave"; Cave3 "explore wet cave"; Cave4 "keep exploring hanging
cave"; Cave5 "explore submerged cave"; Cave6 "explore lawyers cave"; Cave7 "explore
chasm cave"; Cave8 "explore sinkhole cave"; Cave9 "explore ledge cave"; Cave10
"explore waterfall cave". The handles under `Root_Left` / `Root_Right` "11 Megan" and
"11 Sacrifice" map to `_megan` / `_sacrifice`. `Data/BookWords.Todo` uses these
(first letter capitalised, "Timmy" a name). `_megan` (l.956, IL + bridge) and `_sacrifice` (the handle) are confirmed. The C# field names of Defenses, Redman,
Climbing axe, Rebreather are **not read from the game yet** (T-0921): the
names above `_son` .. `_sacrifice` are the only ones confirmed, and the live
`SinkHoleTodoTask` / `PassengersTodoTask` may be named otherwise (a tester's list read them
as words). `SurvivalBookReader.TaskWords` matches only the confirmed names; any other field is
shown as words from its own name.

`Prefabs.Instance.TimmyDrawingsMats` holds 11 materials `TimmyPaper_00..10`; main
texture of each: 0 planecrash, 1 cannibalhead, 2 hellcavedoor, 3 happytimmy, 4
robothero, 5 redmantimmy, 6 sinkhole, 7 sinkholebottom, 8 rebreather, 9 redcorridor,
10 holdingaxe. Every pickup's `DrawingPickUp._id` N renders `TimmyPaper_N` (proven
live, PC tester, 2026-12-22, pc-2026-12-22o-tester2 (tester notes, not in the repo): all pickups with
cave scenes 15, 16, 19, 25 loaded; IL agrees, `TimmyDrawingsMats[_id]`). Ids with a
pickup in the world: 1 2 3 5 6 8 9 10 (0 is only a prefab, 4 and 7 have none). Seen:
2 is a wooden door with crosses in a cave, 3 is dad and Timmy with a plane above.
`Data/BookWords` names them. The plane drawings `TimmyDrawing_04/05/06` are not
pickups and use materials 03 / 04 / 04.

### The open page (IL, v0.24.0)

There is **no page number**. Pages are GameObjects switched on and off by
`SelectPageNumber` (one per link, index entry and tab) in `OnClick`:
a plain link deactivates its own page (`ThisPageOverride`, else
`transform.parent`) and activates `MyPageNew`; an **index** entry runs
`TurnOffAllPages` (every child of its `Pages` container off) and activates
`MyPageNew`; a **tab** does the same, also hides `IndexPage`, and shows
`HighlightedPage` instead when highlighted. Every click ends by copying
`MyPageNew`'s `Renderer.sharedMaterial` onto the static
`LocalPlayer.AnimatedBook` (a `SkinnedMeshRenderer`: the book model seen
while opening and closing). `survivalBookController` only opens and closes
the book (animator, `bookIsOpen`), not the page. A load rebuilds the
player, so the page returns to the prefab's default. `Game/BookPages`
records the on/off of every page object (children of each distinct
`Pages`, then each `IndexPage`, in hierarchy order under
`LocalPlayer.GameObject`) as the savestate's `book` header and restores it
the way a click does. Not yet confirmed in game.

A link and a plan light up under the cursor by a **property block**, not by
their material (live 2026-12-30): FURNITURE's outline material has alpha 1, its
block's `_Color` alpha 0.2 (`SelectPageNumber.MyMatPropertyBlock`); the WOOD
BENCH's (`CreateGui`) has 0.672 against a `_hoveredColor` of 0.098, and its
block holds `_OutlineColor` too. Their
renderer is off while the cursor is away. A copy of the book has no blocks.

Key icons on a page stand under `Camera_Book/IconHolderBook` (layer 8), with
`_follow._inBook`; `HudGui.BookCam` (perspective, 60 degrees, depth 96) draws
them, `ActionIconCams` is off then. Of 46 pages only CRAFTING has any: Tab and
two mouse pictures (live 2026-12-30).

### The to-do list after an in-place load (IL + bridge, v0.24.188)

`TheForest.Player.SurvivalBookTodo` (`player/ControllerObjects/
SpecialItems/TodoList`) saves its tasks whole (`_son`, `_camp`, `_food`,
`_cave1`..`_cave10`, `_megan` ...: `TodoTask : TaskSystem.Task :
ACondition`), so an in-place LoadNow puts **new task objects** in its
fields. Only `DelayedAwake` prepares tasks (`Prepare(GOs, OnStatusChange)`:
the page entry, the status callback, the conditions' subscriptions), and
only once (`_initialized`). Bridge: after a Full load `_son.GOs` is set and
`OnStatusChange` a delegate; after one Quick load both are null - the list
stopped updating until a Full load. `OnDestroy` Clears every task (the
game's unsubscribe). `Game/TodoListKeeper` keeps the old tasks before the
restore, Clears the replaced ones and re-runs DelayedAwake (for a loaded
game it only prepares; the new-game messages wait on `GameSetup.Init`).
`SurvivalBookBestiary` has the TickOff shape (`_doneConditions` int[],
`FoundEnemyInfo[]` not saved) - not runner-facing, not handled.

### Opening and closing the book (IL + bridge, v0.24.44)

Open = `PlayerInventory.CurrentView == Book`, `FpCharacter.Locked`, the
animator's `bookHeld` on, `survivalBookController` active with
`bookIsOpen` / `realBookOpen` and `survivalBookReal` shown; `setOpenBook`
also sets `CamRotator.xOffset = -20`, `rotationRange = 0` and
`dampingOverride = 1`. The book is not equipped, so a Quick load's
`StashHands` left all of it as it was (bridge, v0.24.43). The game's fast
close is `Create.CloseBookForInventory()` (opening the inventory from the
book): `CloseTheBook(true)` -> `showEquipped` at once (view `World`,
`RestoreEquipement`) and `fastCloseBook` (`resetBook`, controller off after
0.2 s). Read live 1 s after it: every value above back to normal
(`xOffset` 0, range 135, `clampSpine` off); `targetAngles.x` stepped -20
as the game's own `FinalCloseBook` does. The cave hanging and endgame
wake-up cutscenes close it with `CloseTheBook(false)` (animated, 0.65 s).
`Game/BookClose` runs the fast close on every reset.

**The pitch lock (v0.24.91, runner sxczurass: "can look sideways, not up
or down").** `setOpenBook` is an animation event as the book reaches its
idle pose; only `FinalCloseBook` (the close animation's event, or
`playerAnimatorControl.runGotHitScripts`) puts `rotationRange` /
`xOffset` back. A reset in the ~0.5 s between `setOpenBook` and the real
book opening takes the fast close without that event: `rotationRange`
stays (0, 0) for good (bridge: reset 0.6 s after `OpenBook` stuck; 0.2 s
and 1.2 s fine). Yaw is the body's `MainRotator`, pitch the camera's
`CamRotator` - hence sideways only. `xOffset = -20` is written only by
`setOpenBook` (and the cave hanging cutscene), so it marks the book's
lock. `BookClose.Tick` applies `FinalCloseBook`'s camera lines once the
reset is done.

### A blueprint in the hands (IL + bridge, v0.24.47)

Build mode lives on `Create` (`LocalPlayer.Create`): `CreateMode`,
`_currentBlueprint` (`BuildingBlueprint._type` = `BuildingTypes`) and
`_currentGhost` - a `Ghost_<X>(Clone)` under
`player/player_BASE/Build/BuildingPlacerClose`, not in the save. Read live:
a Quick load leaves it all as it was (the ghost survives the delete of
unsaved objects); a Full load clears it with the scene. Out =
`CreateBuilding(BuildingTypes)` (the book's pages via `CreateGui.PollInput`,
the console's `_selectBlueprint`): ghost instantiated under the placer,
`CreateMode`/`LockPlace` on, `EquipPreviousUtility(true)`. Away =
`CancelPlace()` (also `PlayerStats.KillPlayer`): destroy the ghost,
`ClearReferences(true)` (placer off, construction HUD icons shut,
`RestoreEquipement`, `CanJump`), `CreateMode` off. `Game/BuildMode` puts
it away on a Quick load and pulls the captured one out after the hands.
The generic place / rotate icons (IL, T-1067): `Create.Update` runs
`Grabber.ShowPlace` once while `CreateMode`, `!LockPlace` and
`!Create.ShownPlace`, then sets `ShownPlace`; `ClearReferences` hides them
without touching the flag, and only `PlaceGhostRoutine` and
`OpenBookSequence` clear it - so a blueprint pulled out without the book
has to clear it too.

**The ghost outlives CreateMode (confirmed live 2026-12-20 by the PC tester, pc-2026-12-20d (tester notes, not in the repo), T-0987).** Opening the overlay / pause puts `Create.CreateMode` down without destroying `Create._currentGhost` (`CreateMode` false, ghost `Ghost_SwapFloor(Clone)` set at andromeda right after F2 opens), so the ghost stays in the hands across a menu restore. `BuildMode.PutAway` therefore also acts on a non-null `_currentGhost` and calls `CancelPlace`.

**The hands around a blueprint (IL + bridge, 2026-12-02, T-0487).**
- Picking a page (`CreateGui.PollInput`) runs `CreateBuilding` and then
  `CloseTheBook(false)`. With `CreateMode` on, that only sets the view to
  `World`: no `showEquipped`, so the axe stays stowed and only the lighter
  comes back (`EquipPreviousUtility(true)`).
- `RestoreEquipement` (run by `CancelPlace` / `ClearReferences(true)` and
  by `showEquipped`) does two things:
  - the left hand at once (`EquipPreviousUtility(false)`);
  - the right hand through `EquipPreviousWeaponDelayed`, which sets
    `_equipPreviousTime = time + 0.45`. `Update` then calls
    `EquipPreviousWeapon`, which equips `_equipmentSlotsPrevious[0]` only
    when it is non-null and not `_noEquipedItem`.

  Live, `CancelPlace` brought the axe back raised about 0.75 s later.
- After an in-place load, `_equipmentSlotsPrevious[0]` and `[1]` are null
  (bridge). So a blueprint pulled out after a restore leaves nothing for
  the game's end of placement: `CancelPlace` gives back the lighter only.
- While placing, the arms rest in `idle2` (tag `idling`, upperBody weight
  0), with lighterHeld on and no axe flags.
- With the book open they rest in `bookIdleClean` (tag `held`), with
  bookHeld on and no item flags.

### A blueprint placed / a structure finished (IL, 2026-10-04 - not yet seen live)

For the replay's building track (`Game/BuildWatch`). **Placed**:
`Create.PlaceGhost(bool)` starts the coroutine `PlaceGhostRoutine`; in
single player it sends `OnPlaced` to `_currentGhost`, sets the ghost's
`Trigger` child active (the `Craft_Structure` lives there) and its
`LastBuiltLocation` child, then calls `ClearReferences(!chain)` while
`_currentGhost` is still the placed blueprint. `CancelPlace` (Destroy the
ghost, then `ClearReferences(true)`) and `OpenBookSequence` also call
`ClearReferences` - on a ghost whose `Trigger` was never switched on. So a
prefix on `ClearReferences` that sees `_currentGhost` with an active
`Trigger` is a placement; the kind is `_currentBlueprint._type`
(`BuildingBlueprint`, a `BuildingTypes`). **Finished**:
`Craft_Structure.Build()` publishes `BuiltStructure` with `_type`, then
sets `_type` = None, then instantiates `Built` at `_ghost`'s position /
rotation (`_ghost` null = the `Craft_Structure`'s parent) and destroys the
ghost in `DelayedDestroy` - a prefix reads `_type` / `_ghost` first.
In multiplayer a blueprint other than a wall is placed without its
`Trigger` switched on (`PlaceGhostRoutine` 0481 -> 0571), so it is not seen.

**Walls, floors and the like (IL, 2026-12-22, T-0972; walls, floors,
fences, stairs, a dock and a log cabin confirmed live).**
`TheForest.Buildings.Creation.*Architect` lay logs out in
`CreateStructure(bool isRepair)`, one `Instantiate` per log from the class's
own `_logPrefab` / `_logPrefabs` / `_stiltPrefab` or a `Prefabs.Instance`
field, with random log rotations, stretched (mostly along z) and some nested;
meshes are never replaced, only blueprints change materials.
- **Finished**: `Build` in frame N, `CreateStructure(false)` in N+1; the logs
  are then under the building's transform. It also runs for a loaded save
  and, with true, for a repair.
  Stairs, docks, coasters and cranes put their logs' root under the
  building only after it returns (`OnDeserialized`, IL; stairs live
  2026-12-22, 11634c05). A finished dock's `Craft_Structure._type` reads
  `Stairs`, not `Dock` (live, one placed by a probe).
- **A placed wall / fence / path** (`WallArchitect` and its subclasses):
  `OnPlaced` makes one `*ChunkArchitect` object per segment a frame later,
  each with its own `Craft_Structure` (`_type` None); each runs
  `CreateStructure(false)` a frame after that, the logs under itself. The
  first blueprint goes 4 frames later. By hand as by a probe: `OnPlaced` itself switches the
  wall's script off. `WallChunkArchitectH` is made from `WallChunkArchitect` and declares no
  `CreateStructure`, so a hook on the base sees it: test for the class with
  `IsInstanceOfType`, not by its exact type (IL, 2026-12-24, T-2327). The wall has two chunk prefabs,
  `_chunkArchitectPrefab` and `_autofillChunkArchitectPrefab` (used when the game fills the wall in). A door or window put in respawns the
  logs without `CreateStructure`.
- **Other placed ones**: at `ClearReferences` the logs are in a separate
  root (`_floorRoot`, `_roofRoot`, `_stairsRoot` ...), moved under the
  blueprint one frame later (floor, roof, stairs, dock, coaster, zipline) or
  two (garden, crane, foundation).
- **Where a log's own place is** (IL arithmetic, 2026-12-24; the pivot itself is in the prefab, not
  read): at one end for a floor's, a roof's and a wall's lying logs, stretched along z by
  length / `_logLength`; in the middle for a foundation's and a stair's.
- A floor's blueprint shows its logs only from three points on (`RefreshCurrentFloor`). One given its points by a
  probe had a single mesh when it was placed and when it was built (live, v0.24.507).
- The finished prefab is `Craft_Structure.Built`; a wall's is behind
  `WallArchitect._chunkArchitectPrefab`. `WasBuilt` is a property (no field
  on the zipline). `Craft_Structure.Build` is the only way to finish, except
  a repair (`BuildingHealth.RespawnBuilding`).
- Far away, plain walls switch to `WallChunkLods` meshes.
- **A reinforcement on a defensive wall**, placed and unfinished (live, 2027-01-02): the blueprint `Ghost_Ex_WallDefensiveChunkReinforcement(Clone)`
  hangs on the wall's `Ex_WallDefensiveChunkBuilt(Clone)` with its own renderer off. What is drawn is under a root of the scene, `WallChunkGhost`
  (a Transform alone): five `Ghost_ExLog_WallDefensiveReinforcement(Clone)` of five meshes each, `GhostClear`. A plain wall's `WallChunkGhost` is under its blueprint.

### Nature guide — `TheForest.Player.TickOffSystem`

The book's tick-off pages (animals, birds, fish, plants). A component on the
player (`## TickOff`), found by the author in dnSpy via `DoneMessage` and
confirmed from IL:

| Member | Notes |
|---|---|
| `Entry[] _entries` | one per tick-off line |
| `Entry._type` | `EntryType`: `CollectItem` / `InspectAnimal` / `InspectPlant` |
| `Entry._animalType` | global `AnimalType` enum — 44 species incl. plants and mushrooms (`MuhshroomPuff` is the game's typo) |
| `Entry._itemId` | for `CollectItem` |
| **`Entry._ticked`** | set by the entry's handler; the live state |
| `Entry._tickGo` | the tick mark on the book page; activated on tick |
| `_tickedEntries` | `int[]` of ticked `_id`s, written only in `OnSerializing` |

Each entry subscribes itself in `Init` to `EventRegistry.Player` —
`TfEvent.AddedItem`/`UsedItem` (payload item id), `TfEvent.InspectedAnimal`
/ `InspectedPlant` (payload `AnimalType`) — and publishes
`TfEvent.TickedOffEntry` when ticked. `InspectedPlant` unboxes `AnimalType`
too, so plants are species in the same enum.

**After an in-place load (v0.24.187).** LoadNow writes `_tickedEntries`
back (bridge: nulled, restored, read back) and OnDeserialized calls
Awake -> DelayedAwake, which applies the array only on its first run
(`_initialized`) - so the entries kept their live ticks. A tick does what
the handler does: `_ticked`, `_tickGo.SetActive(true)`, then
`Entry.Clear()`, which unsubscribes and **nulls `_tickGo`**; an entry
ticked this session keeps its mark only through a prefix on Clear
(`Game/NatureGuideKeeper`). Entries are the same objects across the load
(`_entries` is not saved).

**Which page an entry is on is not recorded.** The plugin derives it from
where `_tickGo` sits in the hierarchy (`Data/PageGrouping.cs`); the
100% tab's **Write dumps** writes `natureguide_*.txt` with each tick's path.

`SurvivalBookBestiary` exists (one component per page, `FoundEnemyInfo[]`,
names from the `EnemyType` enum on `_availableConditionStorage`) but **is not
part of the 100% requirement** and the game carries two of them, so it renders
twice. Not used.

---

### Nature guide page names (bridge, v0.24.132)

Five pages, `SurvivalBook/Pages/15 0 Info_TickOff 1` ... `15 4 Info_TickOff
5`. Each page's `TrTextMesh - Title - NatureGuide` reads "NATURE GUIDE";
the page names are on the links (`SelectPageNumber`, target
`MyPageNew`, text on a `TrTextMesh - Link - ...` child): PLANT LIFE 1,
PLANT LIFE 2, ANIMALS 1, ANIMALS 2, ANIMALS 3. Links to page 1 from the
index, tabs and crafting guide say "NATURE GUIDE". Entry names as
printed: `Texts Left` / `Texts Right` children `TrTextMesh -
NatureGuideL - Aloe` etc. (the L / R in the name does not say which
side; text e.g. "OVAL-LEAVES BLUEBERRIES"); each entry's tick
(`Root/Checkmark (n) <name>`) sits ~5 cm from its name - 43 ticks, 43
texts, 44 `TickOffSystem` entries (one without a tick). Setting a page
active by hand leaves the main index layer drawn over it - switch pages
through a link.

### Passengers (IL + bridge, v0.24.130)

`TheForest.Player.PassengerManifest` on
`player/ControllerObjects/SpecialItems` (`PlayerInventory._specialItems`):
`_displayName` (43 seat names, game order "8C", "1A"...), `_foundGOs`
(43), `_foundPassengersIds` (saved), `_itemId` 197 (the manifest).
`FoundPassenger(id)` (called by `PassengerView.OnTriggerEnter`) counts
only while `Inventory.Owns(197, true)`, not upside down, and for id - 1 <
43; seat = `_displayName[id - 1]` (bridge: id 4 = 6C, 18 = 6D, as the
game's HUD said). `PassengerDatabase._passengers` (56 entries, ids to 59)
has **wrong scene paths**: Cave 6's main cavern holds `PassengerView`
ids 18, 14, 4, 20, 6 (`Greeble_HangingBodies*`); the database puts
those in Caves 1 and 9. Locations would need a per-cave `type
PassengerView all` scan.

## Deaths

All in `PlayerStats` (IL):

| Method | What it does |
|---|---|
| `CheckDeath` | Returns under `Cheats.GodMode`. `Health <= 0` and not `Dead`: swimming → `DeathInWater`, else `Dead = true` → `FallDownDead`. Called from `Hit`, `Explosion` |
| `HitShark(int)` | Never asks `Cheats.GodMode`: 55 a bite, and at `Health < 1` calls `DeathInWater` itself, past `CheckDeath` (IL, 2026-12-22, T-0451). Sent by `Fish.OnTriggerEnter`. With god mode on `Update` puts health back to 100 every frame, so only two bites in one frame kill |
| `Fell` | `Health -= 200`; if `<= 0`, `Dead = true` → `KillPlayer`. No IL callers — sent by name, from fall triggers |
| `hitFromEnemy` | **The last stand**: above `GreyZoneThreshold` (10), a hit that would kill is clamped to leave `Health` just over 1 (bridge: 50 - 80 -> 1.02), and `AdrenalineRush` starts; only the next hit can kill. An "empty" health bar that does not die after cannibal hits is this (runner Tom, v0.24.112). Outside `Hit` it also calls `setSkinDamage` (blood on the player's skin), plays the hit's or block's sound and clears `currentAttacker` (IL). It publishes `EnemyContact` once a call, only while `currentAttacker` is set, then takes the damage: two `hit` marks at one moment are two contacts of an enemy's weapon or hand, not one told twice (IL, T-2329; what each took is not measured yet) |
| `CheckStats` / `RechargeHealth` | **The last stand re-arms**: `CheckStats` (every 2 s) starts `Invoke("RechargeHealth", 12)` while `Health <= 10` (not while `Run`); it sets `Health = 11` (`HealthTarget` stays). 11 is above the grey zone, so the next would-be-lethal enemy hit is clamped to 1 again. Bridge 2026-10-08 (T-0044, god mode off, `hitFromEnemy 28` calls): 100 -> 72 -> 44 -> 16 -> 1, 12-14 s later 11, another 28 -> 1, alive. Only a hit while `Health <= 10` kills - why "the bar was empty, then I died a few hits later" (author, Megan fight, 2026-09-27): Megan hits for 28 (live) |
| `DeathInWater(int)` | drowning (`CheckDeath` hands it 0) or a shark's kill (`HitShark` hands it the bite's 55), no other caller; `Dead` stays unset in single player; `Invoke("KillMeFast", 7)` — **always** a real death |
| `KillMeFast` | death animation, `Invoke("GameOver", …)`, `KillPlayer` |
| `KillPlayer` | `DeadTimes++`. SP: in the endgame and `IsFightingBoss` → `EndgameWakeUp`; `DeadTimes > 1` → dead cam, `Cheats.PermaDeath` deletes the save, `Invoke("GameOver", 6)`; otherwise the **capture** (wake in a cave) |
| `GameOver` | `SceneManager.LoadScene("TitleScene")` |

Full health is 100 (`Health`, `HealthTarget`).

**God mode refills health** (IL, 2026-12-22, T-1181): `PlayerStats.Update`'s last instructions write
`Health` = `HealthTarget` = 100 while `Cheats.GodMode` is on (nothing else: `Energy` / `Stamina`
are `InfiniteEnergy`'s); `Hit` writes `Health` = 100 too. **All damage goes through
`public void HealthChange(float amount)`** (one overload; adds `amount` to both) from
`Hit(int, bool, DamageType)` (enemies, traps, falls, fire, poison, hunger, thirst, drowning,
cold), `Explosion(float, bool)`, `Bleed` and `HitShark`; only `Fell` (-200) and scripted scenes
(28 after a knock-out, 11 after the boss) write the fields past it. `Hit` and `Explosion` also
spend armour, show blood and can infect. `Health` climbs to `HealthTarget` at 0.5 a second.

**The blood overlay** is `BleedBehavior`: static `BloodAmount`, faded in
`Update` by an amount scaled by static `BloodReductionRatio`. What it draws is a value of its
own, `prevBloodAmount`, moved towards `BloodAmount` (through `minBloodAmount`, `minAlpha`,
`maxAlpha`) in `OnRenderImage` by `updateSpeed` 20 x `Time.deltaTime`: at time scale 0 it
stands still, and it is kept while the effect is off (IL, 2026-12-24, I-1196). Thirst's damage
in `PlayerStats.Update` calls `Hit` and then adds 0.6 itself; `KnockOut` adds 1.
`PlayerStats.Awake` resets them to `0` / `1`; `KillPlayer` sets the ratio to
3, `hitFallDown` to 1.

**Loading a save from the title screen** (`TitleScreen`, static `Instance`):
`OnSinglePlayer` → `GameSetup.SetPlayerMode(SP)`; `OnLoad` →
`SetInitType(Continue)`; `OnSlotSelection(int)` → `SetSlot`,
`LoadSave.ShouldLoad = true`, activates `MyLoader`. The current slot is static
`GameSetup.Slot`. **On a return to the title `Instance` is null** (bridge,
2026-10-09, pause menu `MenuMain.OnExitMenu`, with the plugin's
FocusLostAudio clean-up on and off): the scene's one
`TitleSceneMain/TitleScreen` is there but disabled - what its `OnDestroy`
leaves (only `Awake` / `OnDestroy` write `Instance`; why it runs is not
known). A fresh launch has both. Its buttons still work on it
(`OnLoad` + `OnSlotSelection(1)` loaded Slot 1); `Game/TitleLoad.FindTitle`
looks it up by path (T-0247).

The plugin's quick-load and practice revive (`Game/DeathHooks.cs`,
`Modules/DeathReloadModule.cs`, the revive in `Modules/DeathModule.cs`) prefix `CheckDeath`, `Fell` and `DeathInWater`, so nothing of the
death sequence has run when they act.

**The death chain and a restore in place** (decompiled `PlayerStats` +
bridge, 2026-10-09, T-0248). The game's own death is PlayerStats Invokes
and coroutines: `FallDownDead` (`Dead`, inventory / controller / rotator
off, `deathBool`, both FSMs `toDeath`, `Invoke("BlackScreen", 4)`) ->
`BlackScreen` (`SleepCam` on; `DeadTimes == 0` outside a cave:
`dragAwayCutScene`, else `Invoke("KillPlayer", 3 / 0.5)`) ->
`dragAwayCutScene` (two `player_ANIM_dragAway_MUTANT*` clones in
`mutant1` / `mutant2`, root motion + `lockGravity`, ends with
`Invoke("KillPlayer", 0.1)`) -> `KillPlayer` (capture: teleport to a
`DeadSpots` entry, `CaveDeadCam`, `WakeInCave` -> `Dead = false` ->
`hangingInCaveCutScene`: upside down, `hangingBool`, no rotator, the rope
`CutScene/hangingPlayerRopeGo` parented to `hipsJnt`; the release is
`releaseFromHanging` once the plane axe is in hand). A real death:
`DeadCam` + `PlayerDeadCam`, `Invoke("GameOver", 6)`. In the water:
`DeathInWater` (`Dead` stays unset) -> `Invoke("KillMeFast", 7)` -> the
same cameras and `GameOver`; until then every hit calls `CheckDeath` again
(bridge: 35 times in one drowning). **Not in the save:**
`DeadTimes`, `doneDragScene`, `Dead` (bridge: set, capture, change,
restore in place - the live value stays; a Full load gives 0 / false), so
a restore in place after a capture made the next death a real one. **The
chain outlives a restore in place** (bridge): restored during the
drag-away the player was captured anyway; during the hanging, back at the
spot upside down with the rope on the hips; during the dead cam
`GameOver` was still pending (the title screen). `doneHangingScene` *is*
saved. With `useRootMotion` and `lockGravity` set,
`playerAnimatorControl.Update` keeps the body kinematic without gravity;
the game's releases clear `lockGravity` a frame before root motion, which
frees it - clearing both at once leaves it kinematic (bridge). The body
layer's idle is `Base Layer.idle` (its hash matches the `anim` state).
The damage FSM's `death` state returns to `startState` by itself after
4 s (hit layer 31 -> 15). `Game/DeathSequence` ends the chain on a
restore in place or a Go.

**The player's cold is not in the save** (decompiled `PlayerStats` +
bridge, 2026-10-10, T-0269): `BodyTemp` (initializer 37), `IsCold`
(private set, through `SetCold(bool)` - also the skin variation),
`coldSwitch` / `coldFloatBlend` (the animator's `coldFloat`, written
every `UpdateStats`), the screen frost `FrostScript.coverage` (the main
camera's `Frost`) and `FrostDamageSettings.CurrentTimer` / `DoDeFrost` /
`TakingDamage`. A Full load of a spot gives 37 / false / false / 0 / 0 / 0
(bridge, `axe-held` and `tom-c6`); a restore in place kept the live
values. The game clears `IsCold` by itself in daylight on the surface, in
the endgame, and when warm (a fire, sun, a building, the warmsuit) with
no frost left, so a cold player was seen only with frost on the screen.
`Game/ColdReset` sets the load's values on every restore in place.
`ShouldDoWetColdRoll` (the wet-in-the-dark cold roll, set by water) is
left alone on purpose: its load value is not confirmed.

**The hard landing runs after the fall damage.**
`FirstPersonCharacter.HandleLanded` (IL) calls `PlayerStats.Hit` for fall
damage — where a death, and so a revive, happens — and then, for a hard
landing, carries on: `Animator.SetTrigger("landHeavyTrigger")`,
`LocalPlayer.HitReactions.StartCoroutine("doHardfallRoutine")` (sets
`FpCharacter.clampInputVal = 0` and zeroes the rigidbody velocity every
frame for 1 s, then `clampInputVal = 1`), `prevMouseXSpeed =
MainRotator.rotationSpeed; rotationSpeed = 0.55`, layer weights, and
`CanJump = false`, arm layers 1–4 weighted to 0, and
`Invoke("resetAnimSpine", 1)`. `resetAnimSpine` sets `jumpLand = false` and
starts `smoothEnableSpine`, which lerps layer 4 (unless `drawBowBool`) and
layer 1 back to 1 over 0.5 s, then `jumpCoolDown = false`, `CanJump = true`,
`HitReactions.disableControllerFreeze()` (walk/run/strafe speeds back,
`hitByEnemy = false`, rigidbody drag 0) and `MainRotator.rotationSpeed = 5`.
So a revived player still staggered, then had no jump and arms down for
about a second. The plugin's postfix on `HandleLanded`, when a revive
happened inside that call, stops the trigger and the routine,
`CancelInvoke("resetAnimSpine")`, and applies `smoothEnableSpine`'s end
state at once (v0.22.5 did only the first part; v0.22.6 the rest).
A restore in place or a teleport keeps the live player, so a stagger that
had begun played on at the spot (T-1063); `Game/StaggerReset` ends it and
`DeathTools.BloodAsLoad` gives the screen blood the values
`PlayerStats.Awake` writes on a load.

**The other staggers (IL, 2026-12-22).** `PlayerStats.Explosion(dist < 15)`
sets `isExplode` (2.2 s), then the damage FSM's `gotHitFall` (`Wait` 3.45 s,
speeds 1.2, `resetHit` puts them back), `knockBackTrigger` and
`playerHitReactions.enableExplodeCamera`: `MainRotator`, `CamRotator` and
`FirstPersonCharacter` disabled, `useRootMotion`, `knockedDown`, `lockYCam`,
continuous collision - all put back only by the coroutine's last block, once
the full-body layer has left its `explode` state. While that state is current,
`playerAnimatorControl.Update` writes the layer's weight 1 every frame (other
actions fade out with their transition to idle); only the coroutine's
`smoothDisableLayerNew(2)` lowers it, so a cut knockback must, or the body's
idle arms hide the held item until the next attack (live, 5 of 5). An enemy's blow is the
control FSM's (`blockReaction`), with `camShake1` on
`playerHitReactions.camAnimation` (`enableHitState`); an explosion's shake is
`explodeShake`. `FirstPersonCharacter.smoothEnableSpine` is started by name,
so `StopCoroutine` by name stops it.

**What a landing hurts from (IL, v0.23.9).** `FixedUpdate` calls
`HandleLanded` on `Grounded && !prevGrounded` and `HandleStartJumping` on
the opposite edge. `HandleStartJumping` starts the `startJumpTimer`
coroutine (zeroes `jumpingTimer`, sets `jumpTimerStarted`, then adds
`deltaTime` every frame) and `Invoke("fallDamageTimer", 0.35)`, which sets
`allowFallDamage`. `OnCollisionEnterProxied` stores the collision's
`relativeVelocity.y` in `prevVelocity` (and x/z in `prevVelocityXZ`).
`HandleLanded` stops the coroutine (the timer keeps its last value) and
deals damage only when `prevVelocity > 28`, `allowFallDamage`, and
`jumpingTimer > 0.75` (no damage while riding a shell or gliding faster
than 32): `0.9 * v * v / 27.5`, or **1000 when air time is over 3.8 s**
(5 on a shell). So a restore in mid-air carried the air time and speed
into the landing at the restored spot. `PlayerTeleport.EndFall` zeroes the
body's velocity, `prevVelocity`, `prevVelocityXZ` and `jumpingTimer`, and
leaves the coroutine and `allowFallDamage` alone: the game's own landing
then runs soft, and a real fall after the restore still counts from zero.

## Held items across an in-place restore (IL, v0.24.1)

**Swimming re-equips on leaving the water, after a restore too** (IL +
bridge 2026-12-09, T-0572). `playerAnimatorControl.Update`, under the
water level: once (`!swimLayerChange && !waterBlock`) it sets `swimming`,
`MemorizeItem(LeftHand)`, `MemorizeItem(RightHand)` unless the right hand
is empty or held-only, `StashEquipedWeapon(false)`, `waterBlock = true`
(and `StashLeftHand` with the head under). Above it again with `waterBlock`
set: `disableSwimming()` at once when `Grounded` or jumping, else
`Invoke("disableSwimming", 1.2)`. `disableSwimming` ends the swim
(animator bools, gravity, `Diving`, `CanJump`) and, off a rope, calls
`EquipPreviousUtility(false)` and - right hand empty, no logs -
`EquipPreviousWeapon(false)`. A restore from the water to land is such an
exit: the author's checkpoint 2 of 'andromeda bridge' (blueprint
Swap_Floor out, lighter, `heldbefore 0:80`) came back with the Plane Axe
in the right hand beside the blueprint (`RightHand._itemId` 80 within
0.5 s; -1 from land). Setting `waterBlock = false` before the restore does
not help: the next in-water frame sets it again.

It happens only when the hands matched the capture (the lighter held in
the water: "hands kept as captured", no stash) - with the hands stashed for
the restore the axe did not come back - and the exit runs **during the
loader's frames** (the first Update after LoadNow moves the player; seen
live: `swimming` false 0.29 s after the call, before the restore's
continuation), so ending the swim in the continuation alone is too late.
`disableSwimming` tests `onRope` once, right before the two equips, and
nothing else in it (nor `smoothDisableLayerNew`) reads it: called with
`onRope` true it ends the swim the game's way without re-equipping
(bridge, v0.24.442 + T-0572: Plane Axe back without, right hand -1 with,
the blueprint `Swap_Floor` out and the lighter held either way). The
blueprint itself was never lost in 16 restores from the water (surface,
walking in, diving with the head under, start and checkpoint restarts,
with the fix off too): `EquipPreviousWeapon` puts the axe beside it.

`PlayerInventory._equipmentSlotsIds` is **only filled when the game
saves** (`OnSerializing`: each `_equipmentSlots` view's `_itemId`, 0 for
none); live code reads `_equipmentSlots` (InventoryItemView[], slot order
`Item.EquipmentSlot`: RightHand, LeftHand, Chest, Feet) and compares
against `_noEquipedItem`. On a load, `OnDeserialized` runs
`HideAllEquiped`, then per saved id `UnlockEquipmentSlot` + `Equip(id,
true)`, and when `Equip` fails, `AddItem(id, 1, ...)` - with the lighter
already in the bag that is "CANNOT CARRY ANY MORE LIGHTERS".

`StashLeftHand` with the lighter held calls
`LighterControler.StashLighter`, which only **starts** the animated
`StashLighterRoutine`: `IsBusy = true`, `LockEquipmentSlot(LeftHand)`,
animator `lighterIgnite` / `lighterHeld` off, `TurnLighterOff`, and at its
end `UnlockEquipmentSlot` + `UnequipItemAtSlot`. The plugin's in-place
restore stashed the hands and restored at once, so the game's re-equip met
a locked slot (the fallback message), and the routine then put away the
lighter the restore had equipped (runner maks: the lighter came back away,
unlit, every reset). Since v0.24.1 the restore waits (up to 2 s) until
`IsBusy` is false and the left slot unlocked, the capture writes the held
ids to the file (`held = ...`), and 0.3 s after the restore
`SavestateBridge.ReEquip` calls `Equip(id, false)` for each one not held.

**Keeping the hands (IL + bridge, v0.24.191).** The step below runs
only when `_equipmentSlotsIds` is non-null (`brfalse` over the whole
HideAllEquiped / Equip block). When the hands already hold the capture's
`held` items, the in-place restore skips its StashHands and nulls the
restored array right after LoadNow: nothing is hidden or re-equipped and
the lighter stays lit (bridge: lit at 0.35 s and 2 s after the restore).
A capture with the book open saved `[-1, 0]` (stowed): the slots get the
"previously equipped" ids back after the load (v0.24.189) so the game's
step equips them. **That fails for the axe and the lighter (bridge,
2026-12-02, T-0487).** In that save the book had put them in the bag, so
`Equip(id, true)` sees `AmountOf(id) + 1` over the cap of 1 and refuses
(bridge: `AmountOf 80` = 1, `Equip 80 true` False, `Equip 80 false`
True). `AddItem` is then refused as well, and the hands end empty about
1.5 s after the restore. The log shows `Inventory full message hidden:
item 80` / `item 48`.

**The step in full (IL, 2026-12-21, T-1047).** Per saved slot, before
`UnlockEquipmentSlot`: `ItemUtils.ApplyEffectsToStats(item
._equipedStatEffect, false, 1)` - the loaded stats already hold the
equipped item's effect, and `Equip` adds it again. `Equip(int, bool)`
checks the cap (`GetMaxAmountOf`; the caps of loaded entries are only set
earlier in this same step), `Equip(InventoryItemView, bool)` does not.
With `_equipmentSlotsIds` null the failsafes' `Contains` throws inside
their own try blocks: nothing is added. Measured on v0.24.486: hands that
differ from the capture were empty for 1.2-1.3 s after the restart
returned.

**What is worn (IL + bridge, 2026-12-22, T-1081).** `HideAllEquiped`
empties slots 1 and 0 only, never chest or feet. `UnequipItemAtSlot(slot,
drop, stash, equipPrevious)` with stash puts any slot's item in the bag,
its model and effect off in the same frame. The rebreather (143) goes on in
`playerAnimatorControl.Update` while diving, owned, not in the chest slot
**and `LocalPlayer.IsInCaves`**: never by itself in the open sea. Nothing
found takes it off on reaching land. Its effect is `PlayerStats
.UseRebreather(bool)`: it sets `UseRebreather` and `RebreatherIsEquipped`;
on lifts the rebreather's air to the lungs' if lower, off lifts the
lungs' to the rebreather's, up to their cap.

**The fallback's message after restores (IL + bridge, v0.24.129).** The
step runs 1.5 s (scaled) + one frame after the load: `HideAllEquiped`,
then per saved slot `_equipmentSlots[i] = null`, `UnlockEquipmentSlot`,
`Equip(id, true)`, and `AddItem(id)` when that returns false. Before it
the same coroutine adds the default light (48) / default weapon
(`_defaultWeaponItemId`, 80 = Axe Plane) when neither possessed nor in a
saved slot. `Equip(id, true)` refuses when `AmountOf(id) + 1` exceeds the
cap, when logs are carried (right hand), `AnimControl.carry`, build mode
(weapons), or the slot is locked; bridge: `Equip 80 true` on a held axe
returns false. `AddItemNF` at the cap only calls
`HudGui.ToggleFullCapacityHud` and returns false - nothing changes. A
load from the title starts with empty hands, so only a restore reaches
it: Cheesecake's v0.24.97 log had item 80 (a wall blueprint out at F7)
and item 48 twice (hands still busy 2 s, cause unknown). Reproduced by
starting `PlayerInventory.OnDeserialized` over the bridge and lifting a
log inside its 1.5 s wait - the same stack. `FullCapacityWatch` hides
that one message during a restore + 8 s; since v0.24.129 a restore
whose hands stay busy 2 s logs `hands still busy after 2 s - <lighter
routine | left-hand slot locked> | <PlayerHold>`.

### Held weapons and the hit trigger (IL + save + log, v0.24.8)

A hit is one trigger, `hitTrigger` under the player's arm: its
`weaponInfo` has `mainTrigger = true`, and its collider
(`animEventsManager.mainWeaponCollider`, wired in the prefab -
`SetUpWeapons` returns while playing) is switched on and off by the swing's
animation events (`enableWeapon` / `disableWeapon`). `OnTriggerEnter`
returns at once when `currentWeaponScript` is null. That field is set by
the **held weapon's own** `weaponInfo` (`setupHeldWeapon`, from its
`OnEnable`: `mainTriggerScript.currentWeaponScript = this`), which sits on
a child named `collide (n)` (Transform, MeshFilter, SphereCollider,
Rigidbody, touchBendingPlayerListener, weaponInfo, StoreInformation - read
from a savestate's data). A held model that is not in hand is **unparented
to the scene root** (`FakeParent.UnParent`: `parent = null`; `OnEnable`
re-parents it under `target` with its saved local pose), so it is outside
the player's hierarchy. The in-place restore's delete step (objects whose
id the save lacks, skipping the player) deleted ~20 of these `collide`
objects on a cross-save restore (author's log, v0.24.7), and hits stopped
for the rest of the session - re-equipping cannot bring back a destroyed
`weaponInfo`, a load rebuilds it. Since v0.24.8 the delete step skips
anything under a `FakeParent` whose `target` is under the player
(`kept n held-item object(s)` on the restore line).

## Loading the endgame area (IL + bridge + a runner's log, v0.24.25)

The endgame is one additive scene, `endgame_streaming` (root `Sections`,
plus `endgame_animPrefabs` for the boss), loaded by the world's only
`TheForest.World.SceneLoadTrigger`: `EndgameEntrance/LoadEndgame`, tag
`EndgameLoader`, `DelayedLoad` forwards / `DelayedUnload` backwards
(`OnTriggerExit` + a dot product with its forward), `_loadDelay` 0.5. After a
load, `LoadSave.Activation` calls `SetCanLoad(true)` + `ForceLoad()` on it
only if `LocalPlayer.ActiveAreaInfo.HasActiveEndgameArea` - `_isInEndgame`
(saved from `LocalPlayer.IsInEndgame` in `OnSerializing`) **and** an active
area hash (`Area.GetActiveAreaHash()`, `long.MinValue` = none). Out of
bounds in the invisible section after the lab no area is active, so a load
there leaves the endgame out: the runner fell through the map, the area
report read `endgame no` without `endgame_streaming` after every load
restore (at capture: `endgame yes`, with it). In place was fine. A load
restore now force-loads it when the capture had it (`Game/EndgameLoader`).
**The red elevator and the endgame areas after a Quick load** (bridge +
IL, 2026-09-24). Neither is in the save; the ride's effects are scene
state, not scenes (areas: `same as at capture`).
- `TheForest.World.ElevatorSystem` (`Sections/HellCorridor/Elevator_01a/
  Trigger_Elevator`; also `ControlRoom/Elevator_ToSnowCave EG`): the ride
  (`Goto` coroutine) sets `_useCount` (`_useLimit` 1), moves the kinematic
  car `_rb` to the other stop in one step (`_downPosition` p2 is up at the
  overlook, y 705) and ends with `_moving` false. Its UnityEvents only do
  sound, the icons filter, the door and a keycard light. Kept by
  `Game/ElevatorKeeper` (v0.24.40, confirmed: ridable again). `Goto`
  in full: `_useCount++`, `_moving` true, moving / idle objects swapped,
  the keycard animation and **5 s wait**, then the car and the player
  (a `_tracker_` child of the car) moved up in one step, `_duration`
  (25 s) wait, `_moving` false. A restore inside a ride left it running:
  the car and player went up after the restore (maks, v0.24.52;
  reproduced by bridge with `call ... ElevatorSystem.GotoRemotePoint`,
  which starts the ride - `MoveToDownPosition` only moves the car).
  v0.24.64 stops it and applies the end state.
- **A capture during the keycard cutscene** (bridge, v0.24.79-80).
  `playerOpenKeypadDoorAction.openDoorRoutine` parents the player to the
  `playerPos` it is given (red elevator: `Sections/HellCorridor/
  Elevator_01a/playerPos`, a child of the car) for the whole animation,
  so the save holds the player's local position: a Quick load put the
  player ~1300 m off near the world origin, a Full load on the surface
  (`caves no`, the cave scenes never loaded - maks's "textures
  unloaded"). Restores now move the player to the header position when
  they land > 3 m off. The ride is started by the button (`Update`, on
  `Take`: `_sequence.BeginStage(_sequenceStage)` - stage 1 of
  `ElevatorAll`, else `GotoRemotePoint`), and **the stage starts it only
  with the player at the car** (from the overlook: stage set, nothing
  moved). `ElevatorSystem` itself is disabled away from its trigger
  (`GrabEnter` / `GrabExit`, facing check). The cutscene flag rises ~1 s
  after `Goto` starts (the walk to the reader); the car moves 5 s after
  (`_upPosition` = the lab stop, `_downPosition` = the overlook). Replay:
  car at the ride's start, `_useCount` - 1, player at `playerPos`, 0.2 s,
  `BeginStage`, then the usual fast-forward (`ElevatorKeeper.Replay`,
  the capture's fifth `elevators` field = the start stop, from
  `GameEvents.RedElevatorAt`).
- **Every ride goes through `GotoRemotePoint`** (IL + bridge, T-0184,
  2026-10-10). `_moving` is written only by `Goto`'s iterator, and `Goto`
  is started only by `GotoRemotePoint` (refs: `Update` and nothing else;
  no `StartCoroutine("Goto")` string). Live: `ElevatorAll.BeginStage(1)`
  with the player at `playerPos` set `_moving` true and passed through a
  postfix on `GotoRemotePoint` (`Game/ElevatorRides`), as did a bridge
  `call ... GotoRemotePoint`. A `FindObjectsOfType(ElevatorSystem)` costs
  24-26 ms in ForestMain even with none loaded (the surface) - it was the
  whole of a Go's 23-24 ms. In the endgame a Go still cost ~25 ms:
  `AreaKeeper.InsideASection` scanned the 27 `AreaMembers` (all active, on
  the `Sections/*` roots). They never change between scene events (bridge
  + ilscan, 2026-10-11, T-0274): `type AreaMembers all` = the active
  count, the same handles across an elevator ride to the overlook, an
  area entered and Go's, and no game code makes, finds or switches one on
  (`ToggleMembers` switches renderers / lights / probes only) - so
  `SceneCache.Sections` keeps them and an endgame Go is 1-2 ms.
- **Keypad doors the same way** (bridge + IL, v0.24.81-82).
  `activateKeypadDoor` (vault `EndgameEntrance/keypadDoor_animate/
  doorTrigger`, gold `Sections/ArtifactRoom/ElevatorCardReader/Trigger`
  - no `doorAnimator`, the yacht's panel): Update on `Take` with the
  keycard owned (within 4.75 m, idle / walking) -> `sequence.BeginStage(0)`
  -> DoActorAnimation (the player's `openKeypadDoor`) + DoEnvironmentAnimation
  -> DoLateCompletion at once (`doorOpen`, door animator `open`,
  `onDoorOpen`), `Finished` 6 s later (CompleteStage -> GlobalDataSaver
  `<geohash>_0_completed`, which DelayedAwake replays on a load). The
  vault door's `onDoorOpen`: a light (`DoAfter.BeginDelay`),
  `PlayerInEndgameTester.DoPositionningTest`, **`LoadEndgame.SetCanLoad
  (true)`** and a sound. `SceneLoadTrigger.SetCanLoad` only sets the
  flag: the load is the **crossing** of `EndgameEntrance/LoadEndgame`
  (a box around (147, -405, 1290), forward = towards the door) on the
  way in, whose DelayedLoad runs and waits for the flag - so the
  endgame loads the moment the door opens, and a capture 3 s in had
  `endgame_animPrefabs` but not yet `endgame_streaming`. A teleport to
  the door skips the crossing: nothing loads (`ForceUnload` +
  `SetCanLoad false` + teleporting into the box and out towards the
  door reproduces a first visit). Replay: `doorOpen` false, the animator
  to `Base Layer.closed` (as Awake), player at `playerPos`, `BeginStage(0)`.
- The endgame `Sections/*` carry `TheForest.World.Areas.Area` +
  `AreaMembers` (renderers, lights, probes). `OnEnter` makes an area the
  static `Area.ActiveArea` and `Load()`s it and its `_neighbours`
  (`NeighbourTokens`); `OnLeave` unloads those whose tokens reach 0.
  `Area.Awake` re-enters the area in `LocalPlayer.ActiveAreaInfo` on a
  saved game (hence a Full load is right). The "invisible section" has
  **no** active area (the hallway's textures are off; colliders work). After the ride a
  Quick load kept `ControlRoom` active, so its neighbour `HellCorridor`
  stayed loaded (textured). `ControlRoom.OnLeave(null)` unloaded it (author
  confirmed). Kept by `Game/AreaKeeper` (v0.24.41).
- **The overlook area is entered by the car, and switches the sky on**
  (bridge, 2026-10-08, T-0222): `ControlRoom/ElevatorAll/Enter Overlook
  Area Event` (`PlayerPositionTester` Proximity 0.5 of the car
  `Elevator_01a` to `p2`, `EventEmitter` Player / `EnterOverlookArea`) -
  so it fires when the car arrives (~20-30 s after an Elevator Boost
  puts the player up there), not when the player does. Exit: `Exit
  Overlook Area Event` (Behind `Trigger_Door`), and the game publishes
  `ExitOverlookArea` itself in `PlayerStats.KillPlayer` / `PlayerRespawnMP`.
  Listeners: `player/ControllerObjects` (`SetInOverlookArea` true /
  false) and `TimeAndWeather/R10` (the sun, moon, Sunshine, sky mesh):
  `SetActive(false)` on EnterEndgame and ExitOverlookArea, `SetActive(true)`
  on ExitEndgame and EnterOverlookArea. R10 left on inside the endgame
  draws the overlook / shaft foggy-white (sunlit cliffs, haze) until a
  game restart; switching it off gave the first ride's look back.
  `Game/AreaReport.LeaveOverlook` sends ExitOverlookArea in the endgame.
- `LocalPlayer.IsInOverlookArea` is not the elevator's cause (cleared by a
  restore since v0.24.26), but it **hides the Sahara cave's outside**
  (its corridors show through the ControlRoom area instead). After the
  ride a Go to the vault door cave looked wrong and the rock outside the
  Sahara cave was invisible; clearing the flag brought the outside back,
  leaving ControlRoom removed the corridors (bridge screenshots, author
  confirmed). A Go landing outside every section's renderers clears both
  (`AreaKeeper.ForTeleport`, v0.24.42) - except the endgame flag in the
  vault entrance (on the `LoadEndgame` box's forward side, towards the
  door), which a run has set and the door's load needs: kept or set there
  since v0.24.112 - **only there**: a Go from the surface straight into a
  section (the lab) still does not set the flag (untested what breaks).
  The box's `EnterEndgame` (Player registry) reaches
  `LocalPlayer.SetInEndGame` through an `EventListener` on
  `player/ControllerObjects` (and a snow-cave artifact listener).
- **ExitEndgame unloads the endgame, 2 s later** (bridge, 2026-10-08,
  T-0151). `LoadEndgame`'s `_onCrossingBackwards` has one persistent call,
  `SendEvent` on its child emitter `ExitEndgame` (Player registry); an
  `EventListener` on `LoadEndgame` itself (event `ExitEndgame`) calls
  `DelayedUnload.BeginDelay` (`DoAfter`, `_delay` 2), whose callback is
  `SceneLoadTrigger.ForceUnload` -> `UnloadScene` (`endgame_streaming`
  unloaded, then `UnloadUnusedAssets` + `GC.Collect`). So sending it with
  the player still standing in the endgame drops them through the void
  (~55 m/s, y -4100 after 75 s, no death). IL: `ForceUnload`'s only code
  callers are `PlayerStats.KillPlayer` and `PlayerRespawnMP.Respawn`.
- **The red elevator's lower stop is outside every section's renderers
  once the car has gone up.** At the stop (-714.8, -433.3, 967) the only
  `AreaMembers` renderers containing the spot (bounds + 2 m) are the car's
  (`Sections/HellCorridor/Elevator_01a`, a child of the section); the ride
  moves the car to the overlook (-542.4, 704.8, -1967.5). Car down: inside;
  car up (`MoveToDownPosition`): outside. The floor there is
  `Sections/HellCorridor/Collision/Collision` (BoxCollider, not a trigger,
  layer 25 Blocker, renderer off, scene `endgame_streaming`) - a collider
  of the section, under `Sections/HellCorridor` (`Area` + `AreaMembers`).

**Held items after a Full load** (bridge + IL, 2026-09-24). After a Full
load the inventory had the axe and lighter equipped (`RightHand` /
`LeftHand`, held models active) but the animator's item flags were off
(`axeHeld`, `lighterHeld`): the axe hung at the side, the lighter clicked
without light. `playerAnimatorControl.Update` sets layer 1 (`upperBody`)
to 1 only in a `held`-tagged state and fades it to 0 towards `idle`, so
the arm layers stayed at 0. `StashEquipedWeapon(false)` +
`StashLeftHand()` then `Equip(id, false)` set the flags and the layers
came back; the Full load does that at its end (`SavestateBridge.
RefreshHeld`, v0.24.43, confirmed). Swinging through the restart,
the lighter's animated put-away (`StashLighterRoutine`, left hand
locked) outlasted RefreshHeld's fixed 0.5 s and `Equip` was refused -
the lighter gone (sxczurass; bridge with scripted swings, 1 in 3).
v0.24.46 waits until the hands are free (`HandsBusy`) and retries a
refused Equip for 2 s (0 of 20 after). What is worn (chest, feet) is in
the captured list too, but neither stash takes it off, and `Equip` refuses
a view that is in its slot (IL): until T-2520 a runner in snowshoes or a
warmsuit waited those 2 s on every Full load. Author's theory, unproven: the second
load after the scene load (here the endgame force-load, `EndgameLoader`)
freezes the arms.

**The left arm raising the lighter** (live, tester-3, 2026-12-23): after
`Equip` the lighter is held and lit at once (`LighterHeld`, renderers,
flame), but the player animator's layer `leftArm` first plays a raising
state, hash 425455377, and the hand is in view only when that ends into
574543410 (about 0.2 s of game time from 0.61). By the hash of their
names, matched offline: `leftArm.idleToLighterIdle` and
`leftArm.lighterIgnite`. A first-move wait that stopped time in between
showed no lighter (T-1418: `RefreshHeld` waits for the layer). From the
`Equip` to the raising's end: 0.9 to 1.0 s (live, `tasks/notes/
pc-2026-12-23-tester3q/lt0.txt`), 0.4 to 0.5 s more than the axe's wait.
The flame is chance (*Lights and fire in the hand*): first strike 0.5 s
after the `Equip`, 1 in 2. In that same trace it failed (`sparks 1`) and
the flame came with the next. A failed strike adds 1 to `_sparks`, then
lights if it is **equal** to `_maxSparksBeforeLight` (10; IL read on the PC,
session1.md of pc-2026-12-25-tester-1-c512 at 3560292e7; set to 10 it read 11 and stayed
unlit, 5 of 8). `LightAtFirstStrike` (T-2541) sets it to one less after a Full
load's `Equip`, so the first strike lights it (9 not yet played).

**A Full load drops the player before the endgame is there.** "In game"
comes before streaming ends, and `ForceLoad` on the endgame trigger goes
through its 0.5 s `_loadDelay`, so right after it nothing is loading yet.
The player is held at the captured spot until every scene loaded at
capture is loaded again (v0.24.28; confirmed by the runner).

## Placed pickups across a load (bridge, 2026-09-24, 2026-09-25)

Placed world pickups (`PickUps/Cash (n)`, `WorldStorySpots/.../Tape_Roll`)
are not in the save: every load re-creates them, so cash taken before a
capture came back after a Full load. So do pooled greebles: cave 5's
piles are `Pooling/Pool_Greebles/Cash(Clone)` and `Coins(Clone)` (items
38 and 91, two distinct items) spawned by `Greeble_CashUnderBody` under
the hanging bodies, and taken ones come back on the same seeded spots.
Positions are not exact across loads: a `BoozeSmir(Clone)` settled
0.27 m away, the modern axe (at -269, -68, 1008, not in cave 5) 1.2 m;
an item may also use another spawn point (author). The capture's pickup
list is a set of keys (item @ position to 0.1 m) without identifier
pickups; one object with two `PickUp` components (skulls, a Timmy
drawing, `PhotoCache9`) is one key. Since v0.24.54 a Full load
(`PickupKeeper.RemoveTakenAfterLoad`, `Data/PickupMatch`) dedupes the
live pickups by the same key, pairs each captured key with the nearest
live one of its item (within 2.5 m, then any distance) and removes the
unpaired: placed ones by `Destroy` in scenes loaded at capture, clones
within 50 m of the captured spot (a pool's berries, plants and mushrooms 8 m,
T-2264) through the game's `PickUp.ClearOut(false)` (back to the pool) unless the capture had any item on that spot (a
greeble re-rolled). `PickUp.Collect()` is the game's pick-up (the bridge
takes a pile with it). A Quick load puts pickups taken after the capture
back (`PickupKeeper.Restore`) and leaves ones taken before it gone
(bridge, v0.24.52: both directions, cave 5).

**Quick loads across a scene load, and our streaming reload (bridge,
T-0066, v0.24.346).** "Gone" holds only in the capture's own world: after
a title load, a Quick load of a file captured before it leaves the
re-created pickups in the world (Pot + Cash taken before `t66a`, back
after the title load: `not at capture (Rock x2, Pot x1, Cash x1,
TapeSticky x1)`; `phantom-a` from an older launch: `bone x8` =
`Sections/UpperWalkway` + `Sections/Crawlspace` `Bone_PickUp`, none in
its list). The file's `bushes` mark (`<launch>-<MassDestructionSaveManager
id>:<seq>`) tells the worlds apart: only the other-world restore logged
`bushes: 1 cut again`. And the savestates' streaming force-unload of
`MainSceneGreebles` + `MainSceneWorldStorySpots` (capture and Quick load)
is a reload: the game loads them again at once, re-creating their
pickups - a taken `WorldStorySpots/FilmCrewBase/Tape_Roll` was back with
a new instance right after the capture. The odd `Rock` / `Small Rock` not
at capture is the player's `GreebleLayer` (`Standard`: `SmallRock`,
`Rock`, `lb_groundTarget`; spawned as `Pooling/Pool_PickUps/
Rock_High(Clone)00N`): a 270 m trip and back moved one 4.6 m and dropped
another - random per spawn, below. Since T-0532 a Full load's pickups step
skips these `Pool_PickUps/Rock_*(Clone)` rocks: they re-roll between Rock and
Small Rock, so a live surplus is no sign one was taken (felled-tree
`Log(Clone)` are not skipped).

## The weapon across a cutscene (IL, v0.24.28)

Megan's transformation (`doGirlTransformRoutine`) calls
`PlayerInventory.HideAllEquiped` at its start - `MemorizeItem(slot)`
copies each held item into `_equipmentSlotsPrevious` and unequips - and
`ShowAllEquiped` at its end, which runs `EquipPreviousWeapon` /
`EquipPreviousUtility` from that memory. The memory is not in the save; a
savestate records it (`heldbefore`, "slot:itemId") and writes it back
during the replayed cutscene (confirmed: the spear comes back).

## A load's late step, armour, weapon pieces, clothes (IL, 2026-12-25, not proved live)

From `tasks/notes/replay-leave-il.md` (claude/project-thread-mwyu9h), T-2511.

- `PlayerInventory.OnDeserialized` waits 1.5 s of game time and a frame, then:
  item views, hands and slot 4 (`FullBody`, the warm suit), the weapon upgrade
  counters with damage and speed, every `UpgradeViewReceiver`, the quick slots.
- A receiver's `OnDeserialized` adds one piece per `_currentUpgrades` entry to
  itself, `_mirrorHeld` and `_mirrorInventory`. It never clears, and does nothing
  when the list is shorter than `_upgradeCount`.
- The counters: `CraftingCog.ApplyWeaponStatsUpgrades` **adds** to `weaponDamage`, `weaponSpeed`,
  `smashDamage`, `tiredSpeed`, `staminaDrain`, `soundDetectRange`, `weaponRange`,
  `blockStaminaDrain` of the view's `_heldWeaponInfo`, a bonus that falls with the live counter,
  then writes the counter. The base values (`base...` properties, none for the last) are taken in
  `weaponInfo.Awake`, when the held model is first switched on; `ResetStats` runs only when a
  weapon is taken apart. None of these are saved.
- `PlayerStats.OnDeserialized` switches the pieces of `CurrentArmorTypes` on
  (`ToggleArmorPiece`, both models of the `ArmorSet`), passes empty places by, and
  runs the sets' effects again. Nothing in the game takes all pieces off;
  `AddArmorVisible` puts pieces in the bag and resets their wear.
- Clothes: `PlayerClothing.OnDeserialized`, then `RefreshVisibleClothing` (with
  slot 4 filled only the hat shows).
- `Equip(id, pickedUp)` refuses every slot but the left hand while logs or a body
  are carried; taking off has no such check.

## The hands while the inventory is open (bridge + IL, 2026-12-22, T-1140)

Opening the inventory (`PlayerInventory.Open`, the game's `ToggleInventory`)
calls no `MemorizeItem` / `HideAllEquiped`: what the hands held stays in
`_equipmentSlots` the whole time it is open and is back in the hands after
it closes, and `_equipmentSlotsPrevious` keeps naming an older item (live:
`_equipmentSlots` [spear, lighter], `_equipmentSlotsPrevious` [axe, none]
before, open 1.5 s, closed and 2 s after; `_equipmentSlotsPreviousOverride`
empty). The book does memorize (`Create.OpenBookSequence` ->
`HideAllEquiped`), and so does a click on an item in the bag
(`InventoryItemView.Update`). Notes: `tasks/notes/pc-2026-12-22za-tester2/run.md`
(tester notes branch `claude/project-thread-6nehcn`).

## The player's animator (bridge `anim watch`, 2026-09-24)

`LocalPlayer.Animator`, 6 layers: `Base Layer`, `upperBody` (arms),
`fullBodyActions`, `leftArm`, `spineAddititve2`, `ClientPredictionLayer`.
`playerAnimatorControl.Start` hashes state **tags** `idling`, `held` (the
armed idle), `attacking`, `smash`, `block`. Plane axe: arms rest in
`stickIdle` (`held`, 1388274476); a swing is the arms layer
(`stickHeavyAttackWindup` / `stickHeavyAttack` / `swingLeftReturn` /
`swingRight`; bools `stickAttack`, `chargingBool`, `doAttackHeavyBool`,
int `hitDirection`); the downward smash is the full-body layer alone at
weight 1 (`axeAttackGround1`, tag hash -1474250830, bool `smashBool`) with
the arms still `held`; at rest the full-body layer sits in `stickIdle`
(-721604655) at weight 0. `playerAnimatorControl.resetAnimator` fires
`resetTrigger` (also used by `PlayerStats.WakeFromKnockOut`): it sends
the arms and full-body layers to their UNARMED idles with the full-body
layer still at weight 1 - a frame of the unarmed pose under the swing's
camera (you look into the neck) - and it stays set when nothing consumes
it (at rest), so it would cut the next swing. `Game/AnimReset` blends
back to the learned armed rest instead. A rest learned with the book open
or a blueprint out has `axeHeld` / `stickHeld` / `lighterHeld` off; cutting
to it after the axe came back left the axe lowered and unusable with the
item still in its slot (T-0487, proved live): the reset now leaves those
bools alone when the hands differ from the rest's (`Data/ResetPlan`).

The swing's windup (`stickHeavyAttackWindup`, arms 1979354121 / full body
2015270653) is tagged **`held`** like the idle - a tag check alone reads a
swing's first ~0.2 s as rest (a v0.24.32 reset 15 ms into a swing left it
running). The attacks run in the player's PlayMaker FSM
`playerScriptSetup.pmControl` (`controlFSM`; bridge: `get
static:TheForest.Utils.LocalPlayer ScriptSetup.pmControl.ActiveStateName`):
rest `waitForInput`; smash `checkAngle 2` -> `waitForCombo2` ->
`axeSmashAttack 2|3` -> `resetSpine 2` -> `waitForIdle2` / `waitForReset3 2`;
swing `doCharge` -> `resetDelayLyr2`. After a reset mid-smash it walks on to
`waitForInput` by itself and the next swing works (bridge, v0.24.32).
During a smash the `spineAddititve2` layer is at weight 0 (`resetSpine`
puts it back). `lookDownBlend` is not smash state: `playerAnimatorControl.
Update` lerps it to `clamp(normCamX * 12, 0, 10)` - the look pitch - every
frame; a smash needs you to look down, so after a cut you still do.

`stickAttack` (state 1 of 164) leaves on `goToStickCombo` (sent as the
swing's animation plays), `toSmash`, `toChargeAttack`, or a 3 s `Wait`
(its finish event is `goToStickCombo` too); it polls `Fire1`. A swing cut
in its windup never sends it, so clicks are eaten for 3 s. The FSM's
global event `toReset2` enters `resetDelayLyr2` - the end of every attack:
spine layer (4) weight 1, ~30 action bools off (`doAttackHeavyBool`,
`chargingBool`, `clampSpine`, ...), `FINISHED` -> `waitForInput`. Sent
after a cut it gives an immediate next swing (bridge, 3 of 3).
`toResetPlayer` -> `resetAnimator` calls the game's animator reset first,
then `toReset2`.

## A copy of the player's body, posed from recorded state (T-0387, 2026-10-16)

Bridge + a test build (`Game/ArmsReplica`). `LocalPlayer.Animator` sits on
`player/player_BASE` (local (0, -2.35, 0) under `player`, the recorded
position): controller `playerControllerOverride 1` (an
AnimatorOverrideController - `AnimationLoadManager` swaps the endgame
cutscene clips in and out of it), 186 parameters of which 35 floats,
`AlwaysAnimate`, no root motion. The camera is in the same hierarchy
(`player_BASE/LookObject/MainCamNew`); `camFollowHead.LateUpdate` puts
`LookObject` on `headJnt` (`camFollowGo`), the camera 0.05 m behind it
(`offsetZ`). **`player_BASE` itself is eased, not a plain child** (IL and
live, 2026-12-23, T-1355): `ForceLocalPosZero.LateUpdate` keeps its own world
`pos`, moves it to `target` (`followGo`) by `SmoothDamp` over 0.06 s and
writes it to the body, so after a teleport at `timeScale` 0 body, head and
camera stay at the old place. `ForcedUpdate()` (called by nothing in the
game) puts them right at once; it leaves `velRef`, which the game's own
`forcePositionUpdate` branch zeroes. So the drawn body and the camera trail the
player by about speed x 0.06 s (0.15 m walking, 0.8 m running, falls too);
not on a rope or under root motion (IL: there it is set, not eased), nor while
the component is off (a ride, a cutscene). A run holds where the body was drawn
since T-1626 (`bl`, `Data/BodyLagTrack`). A flown camera hangs on that body too: what moves the body
after our LateUpdate carries the view along for that picture (T-2325, from the code, not yet seen in
game), so `FreeCamBehaviour` writes its place again as a camera begins to cull. The recorded position is the capsule's middle (4.7 high), the
feet 2.35 under it. The view camera draws the full body without its head,
but the model has one (live, 2026-12-22, T-0979): `player_BASE/
clothingParent/char_head1_geo` is enabled on layer 27, which the camera's
mask (-134218019: layers 1, 5, 8 and 27 off, 1 drawn by ParticleCam) leaves out; `char_HairStyle1` and
`char_Beard` are `ShadowsOnly`, as are `char_head1_geoShadowOnly` (a second
head, for the shadow) and `Plane_Axe`. A copy with its masked renderers on
layer 18 and hair / beard cast mode `On` is the whole person; it wears what
the live player wears, unless the run holds the runner's own look (T-1184).

- **Speed floats:** `overallSpeed` = horizontal speed / 5.71 (6.4 m/s =
  1.12, 12.8 = 2.24), `vSpeed` / `hSpeed` = forward / sideways, smoothed,
  negative backwards. A fresh copy with nothing played idles, and walks or
  runs with those set (live, T-0979): enough for a run with no recorded
  animation. Jump, crouch and swings are not in them.
- **Materials on the copy:** the game's own with `_Color` are right
  everywhere (the skin's colour is in a property block, which wins until it
  is cleared) and dark in a cave; `Sprites/Default` lost what is above the
  horizon to the sky and what stands in water (live, 2026-12-22).

- **Copying it.** `Object.Instantiate(player_BASE, <inactive holder>)`:
  none of its scripts wake (no Awake / OnEnable), and destroying every
  component but Transform / Animator / Renderer / MeshFilter /
  ParticleSystem / Light (276) before the holder is switched on leaves a
  posable copy - 13-17 ms once, 334 renderers (every clothing variant and
  in-body held model, most inactive); `LocalPlayer`'s statics and the held
  models stayed the live player's. `DestroyImmediate` refuses a component
  another still needs and logs a Unity error per try ("Can't remove Camera
  because GUILayer depends on it", WaterViz / WaterBlurEffect,
  Interactable / InteractableHoverEvents): strip scripts first and skip one
  a mate's `[RequireComponent]` (or a camera's GUILayer / FlareLayer)
  still needs - 0 left, no errors. Never switch a copy on unstripped:
  `rightHandHeld`'s `FakeParentCleanup._fakeParents` (serialized) points at
  the LIVE held models, and its OnDestroy `Dispose`s (destroys) them.
- **Posing it.** `speed = 0`; per layer `SetLayerWeight` + `Play(fullPathHash,
  layer, normalizedTime)`, `SetFloat` for the 35 floats, `Update(0)`:
  0.19 ms a frame. Mirrored from the live animator 0.3-1 s late it
  repeated a plane-axe swing, a sprint and looking down / up; the copy's
  head joint matched the recorded one within 0.002 m, and a camera on it
  showed the arms and held items as the runner saw them. Reading the
  live state (6 layers + 35 floats) costs 2.4 us a frame and allocates
  nothing; layer states rarely change (2 in 1,551 frames running and
  looking around, 8 in 1,006 with a swing), floats in ~30 % of frames.
  Missing on the copy: `playerAnimatorControl.LateUpdate`'s bone tweaks
  (neck pitch, the torch arm, flintlock aim) and the lit lighter's flame.
- **What a replay must record** (measured 2026-10-16, T-0387: the live
  animator and the head / hand bones every frame for 55 s of swings,
  sprints, looks, jumps and item switches at 60 and 186 fps, replayed on
  the copy; tasks/notes/T-0387.md has the table):
  - `AnimatorStateInfo.length` already holds the state's speed: the
    normalized time advances `1 / length` a second (measured mean error
    0.0004 with the animator at speed 1; the state's `speed / length` was
    off by 0.02-0.05). It holds **the animator's speed too** (live
    2026-12-22 on a cannibal: at 1.2 it is 1.2 times shorter, at speed 0
    it reads infinite), so `animator.speed` is not multiplied in again.
  - **Crossfades**: a swing, its end, an equip go through 0.1-0.3 s
    transitions (1/5 of the frames with swings); `Play` shows one state, so
    the copy snapped halfway (hands 4-5 cm off on those frames, worst bone
    mean). Replayed as one - each layer `Play`ed `Step` (1 ms) before its
    time, `Update(0)`, a crossfade to the next, `Update(Step)`, `speed = 0` -
    the copy matched the live bones to 0.1-0.7 mm mean (60 fps). The
    fade must be in normalized time by the copy's own length (T-1080):
    `speed = 1; Update(0)`, read its `length`, `CrossFade(next, Step /
    progress / length, layer, nextTime - Step * nextRate)`. The first
    version made seconds from the recorded length
    (`CrossFadeInFixedTime`): right at speed 1, up to 43 cm off on a
    cannibal at speed 1.2 (the new one 0.0-0.5 cm mean over 15 states).
    Unity 5.6 has no transition duration to read (no
    `AnimatorTransitionInfo.duration`): the progress rate is measured
    between frames. No AnimationEvent errors from the 1 ms updates.
  - **The 35 floats matter**: held between changes of 0.01 they cost
    ~3 mm at the hands; interpolated between change points (a value that
    held, then moved, gets smeared over the hold) ~1 cm. Keyed with a rate
    (dead reckoning) at 0.003 they add < 0.1 mm.
  - Layer weights fade by script, continuously (layer 4 from 1 to 0 over
    ~0.8 s after a swing), and a layer can switch off for one frame.
  - The body's yaw (`player` transform) equalled the camera's yaw on all
    ~20,000 frames (on foot); kept anyway, it is 1 % of the track.
  - The head floor at 186 fps (~7 mm mean, the hands 0.2 mm) is
    `playerAnimatorControl`'s neck pitch, not the recording.
- **Blood and dirt** are per-renderer property blocks
  (`PlayerStats.MyBody`, `_Damage1-4`) a copy does not take: the copy's
  arms came out bloody until each renderer's block was copied over (same
  order in both hierarchies).
- **What the left hand holds** hangs under `playerScriptSetup.leftHandHeld`,
  which `playerAnimatorControl.Update` (IL 0000-00c2) switches off while
  layer 3's state, or the one it fades to, has the tag `idleHash` (not while
  skinning or in an endgame scene), else on. A copy must do it itself
  (T-0977, live in 89e244a2 `tasks/notes/pc-2026-12-22n-tester2/run.md`: the copy kept it off, so a run with a lighter showed an
  empty raised fist). It must go by the recorded states: the copy's own
  controller keeps starting a fade from `lighterIdle` to an idle state
  (seen live, 11634c05; that the run did not record that fade is inferred).
- **Lights and fire in the hand** (IL 2026-12-22, nothing proved live; the
  fuller read: `tasks/notes/pc-2026-12-22-il/lights.md`; T-1183):
  - Lighter: lit = `LighterControler._lighterFlame.activeSelf`, no flag.
    `SparkLighter` every 0.5 s while it is off: the strike sound
    (`PlayerSfx.LighterSparkEvent`), then 1 in 2 lights it, the 10th always
    (`_sparks` counts). `TurnLighterOff` 10 to 34 s later, and 1 hit in 4;
    it strikes again by itself. No rule for rain or water in the class.
  - A timed bomb's red `Point light` carries `FlickerRedLight` (`Assembly-UnityScript.dll`, no
    namespace; IL): `Start` = `InvokeRepeating("Flicker", 0, FlickerSpeed)`; `Flicker` writes only
    `Light.range = Random.Range(LightMinRange, LightMaxRange)`, the int one. Constructor: 0.1 s,
    0, 10. Live 2026-12-22: range 0 to 9, intensity 0.8 all the time. `enabled = false` does not
    stop it.
  - `LightFlicker` (which light has it is prefab data): intensity =
    `Lerp(_minIntensity, _maxIntensity, PerlinNoise(seed, time * _flickerSpeed))`.
  - Flashlight: `BatteryBasedLight._mainLight.enabled` and `.intensity`,
    `_fillLight` with it. Steady above a battery of 50, a new random value
    every frame between 5 and 20, fades to 0 when empty.
  - Burning weapon: `BurnableCloth.State` 5 or `BurnableItem._state` 2. The fire is
    instantiated from `_weaponFirePrefab` under `_weaponFireSpawn` (else the
    cloth), then `weaponFireParticleController` unparents its particles and
    follows the weapon: a copy of the hand has none. The loose object (`Fire`, at
    the scene's root) has a `Light` child of its own besides `_firelight`, which stays on the
    weapon; only its `weaponFollowTr` / `weaponFireGo` lead back to the body (live, 2026-12-31, axe).
    The mark for where a held bomb would land is `HudGui.RangedWeaponHitGroundTarget` (a `Cylinder` and a `Quad`; beside it
    `RangedWeaponHitTarget`, `RangedWeaponTrajectory`): aimed with the camera that draws, a replay's too; `SetActive false` on it
    is undone at once, its renderers stay off (live, same day). The fire's light: particle
    size 1.2 (x 0.75 swinging) x 3/7 (cloth, x 0.8 swinging) or 6/7 (item). It does not
    shrink with the fuel.
  - Molotov, flare: `LightableItemController.fire` / `LightableFlareController.fire`
    and `flareHeldAnimSetup._flareLight`, by `activeSelf`; `isLit` and
    `flareIsLit` turn true at the button, up to 2.35 s early.
  - Player on fire: `PlayerStats.PlayerFlames.activeSelf`. Logs on the
    shoulder: `LogControler._logsHeld[0]` and `[1]`, by `activeSelf`.
- **How the player looks** (IL 2026-12-22, nothing proved live; T-1184):
  - Clothes: `PlayerClothing.RefreshVisibleClothing` ends in
    `CoopPlayerVariations.SetVariation(variation, hair, worn ids)`, on the
    player's root (the parent of `player_BASE`): `sharedMesh`, `enabled` and
    `sharedMaterials` of the hat, top and pants, objects on or off for the
    T-shirt, arms, hands, shoes and hair. A full-body suit goes on the top's
    renderer. Only the top's `bones` change:
    `BoneGroups[ClothingItem._boneGroup].Bones`; its mesh is
    `ClothingItem._meshLods[0]`.
  - Blood, mud, red paint: materials of arms, hands, head and clothes
    (`UpdateSkinVariation`: red, then blood, then mud, then clean). Wounds:
    `_Damage1..4`, cold: `_Color`, both in the renderers' property blocks.
    The game fills `_Color` with `SetColor`: `GetVector` then reads it linear, but `SetVector`
    on that block turns the value linear once more (live 2026-12-22: 0.67 came back as 0.406;
    on an empty block 0.67). `FigureLook.SetShaderColour` reads it back and picks.
  - Armour: `PlayerStats.ToggleArmorPiece` switches the piece's object and sets
    its `sharedMaterial`; a broken piece is switched off, no debris found.
  - Weapon: `Bloodify` (`Bloody` / `Clean`) and `EquipmentPainting`, by
    `sharedMaterial`. None of these classes uses `.material`.
  - Upgrades on a weapon are every child of `CoopWeaponUpgrades._mirror` on the
    held model (`UpgradeViewReceiver._mirrorHeld`), from
    `LocalPlayer.Inventory._craftingCog._upgradeCog.SupportedItemsCache[id]._prefab`
    (filled in `PlayerInventory.Awake`). `SpawnMirrored`: a plain `Instantiate`, `parent`
    set keeping world size, local position and rotation from `_currentUpgrades`. Crafting
    adds pieces one by one; only taking the weapon apart removes them, all at once; the
    held model is never rebuilt. A load adds them 1.5 s later. All receivers:
    `PlayerInventory._upgradeViewReceivers` (public list); `_mirror`, `_mirrorHeld` and
    `_prefab` are public `Transform` fields.
  - Not among them: poison (`ActiveBonus` 28) puts random pieces on by
    `RandomWeaponUpgradeVisual`, from a pool; arrows pick a renderer by `ActiveBonus`
    (`BowController.UpdateArrowRenderer`); paint swaps materials (`EquipmentPainting`).
- **What is on the runner's screen** (IL 2026-12-22, nothing proved live; T-1185):
  - Blood: public static float `BleedBehavior.BloodAmount`, fades by itself; a hit has
    no other flash. Frost: public field `Frost.coverage` (`PlayerStats.FrostScript`).
    `ImageEffectOptimizer.Update` enables each effect while its value is above 0.
  - Low health: private `PlayerStats.DyingVision` (`Grayscale`), its `enabled` alone.
  - Under water: `LocalPlayer.WaterViz.InWater` and `WaterLevel` (public fields).
    `ImageEffectOptimizer.LateUpdate` copies `InWater` to `WaterBlurEffect.enabled`; that
    effect works from its own camera, writes `WaterViz.ScreenCoverage`, and draws **no
    picture at all** while enabled with `InWater` false or no `Buoyancy`.
  - A dive's lamp (with or without a rebreather, by the code): `WaterViz.LightGO` (on or
    off), `Light1`, `Light2`, full strength in private `intensityL1` / `intensityL2`. Out of the
    water it shines 2 s more, then fades over `LightsDimDuration` (5 s) in a coroutine on game
    time. Nobody writes `enabled`. It hangs on the view camera (live, 2026-12-22):
    `player_BASE/LookObject/MainCamNew/mouthpiece/Rebreather Point light`; `mouthpiece` is off
    without the rebreather, so then the lamp lights nothing. `WaterViz` is on the main camera.
  - The ocean's effect (Ceto) goes by its own camera, but the ocean is switched off
    while the live player is in a closed cave area.
  - `BleedBehavior.OnRenderImage` throws, and `WaterBlurEffect`'s draws nothing, before
    their `Start` (it makes the material); `Frost` and `Grayscale` make theirs on
    demand. All but `BleedBehavior` destroy the material in `OnDisable`, so one
    switched every frame costs a new material a frame.
  - Shake: animation clips on the camera's parent, so the camera's own place
    and turn hold all of it.
  - Field of view: the view camera's own goes from 95 (the player's setting) to 70 while
    the book is open (live 2026-12-22, T-1344); what sets it was not read.
  - These are gameplay too: `InWater` slows the swimmer, `ScreenCoverage` is what
    drowning reads, `coverage` goes on from its value. Between LateUpdate and the end
    of the frame only drawing reads them, plus `WaterEngine.OnRenderImage`, which
    moves the fog's start towards its value by `InWater` (it finds its way back).
- **See-through copies fail** (live 2026-12-22): against the day sky and
  water nothing of them is drawn, and `Transparent/Diffuse` multiplies a
  cutout's alpha (hair: `Lux/Human/Hair Deferred`, `_Cutoff` 0.239, mean
  alpha 0.26). A tint through the renderer's property block (`_Color`) keeps
  the game's own materials.
- **The body tilts**: `player_BASE`'s rotation under the player is 0 standing
  and swimming, but was (37.8, 16.8, 328.9) just after a cannibal's hit.
- **Finished buildings as copies** (live, forest-tester 2026-12-22, T-0980;
  the list per kind: tasks/notes/pc-2026-12-22i-tester2/blueprints.txt):
  `Prefabs.Instance.Constructions._blueprints` has 129 `BuildingBlueprint`s
  (`_type`, `_builtPrefab`; `Prefabs.Instance` is null at the title). Copied
  under an inactive holder and stripped, 106 have meshes: 0.2-3.4 ms each,
  nothing left on them, no LODGroup. Of the other 23, 10 have no
  `_builtPrefab` and 13 an empty one (`WallChunkArchitect`, `FloorArchitect`
  and the like build the mesh from points). The origin is the blueprint's.
- **Held models.** The item per slot (0 right hand, 1 left, ...) is the
  live `PlayerInventory._equipmentSlots[i]._itemId` (an
  `InventoryItemView`; `_noEquipedItem` = empty) - **not**
  `_equipmentSlotsIds`, which only `OnSerializing` writes (IL: one store),
  so it keeps the last save's ids: live, after equipping the spear it still
  read 80 while `RightHand` was `Spear_Inv` (2026-10-16).
  `InventoryItemView._held` = the model. Only ~16 models live in `player_BASE`; the rest carry a
  `FakeParent` and, while not held, sit **unparented at the scene root**
  (where the save loaded: `FlareHeld`, `spearHeld`), `ReParent` putting
  them under `target` (`rightHandHeld` / `leftHandHeld`) at
  `RealLocalPosition` / `RealLocalRotation` when equipped. A stripped copy
  placed the same way under the body copy's hand shows it (spear, flare).

## Savestates during an endgame cutscene (v0.24.3)

The endgame cutscenes are coroutines on the player's action scripts
(`PlayerGirlTransformAction.doGirlTransformRoutine` for Megan's
transformation: `Invoke`-free, yields on animator states of the player and
Megan, sets positions from its `mark`), and none of it is in the save.
Runner maks: a savestate taken during Megan's transformation restores
(either way) to the cutscene's **start**. `GameEvents` now keeps which
cutscene runs (`CutsceneRunning`, from the routine postfix that armed the
`endGameCutScene` rising edge), when it began (`Time.time`) and a start
counter; a capture during one writes `cutscene = <event>@<game s>`.
After a restore, the next start of the same cutscene (within 20 s) is run
at `timeScale` up to 6, easing to 1 as it reaches the captured time. It
replays the game's own script, so it lands in the same state every time
(within a frame). **Unconfirmed:** that the cutscene does start again
after a restore (the log says so if not), and that 6x keeps root-motion
positions identical.

**Megan needs ~7 s after a load (bridge + IL, v0.24.24).**
`activateGirlTransform.OnTriggerEnter` -> `DoActorAnimation` -> `InitAnim`
sends `setGirlAnimator` (its own `girlAnimator`, else
`Scene.SceneTracker.EndgameBoss`'s Animator) and `doGirlTransformRoutine`
to `LocalPlayer.SpecialActions`; the routine crossfades Megan to
`Base Layer.transform` when the player reaches
`fullBodyActions.girlTransformReaction`. `EndgameBoss` is set only by the
boss's `mutantAI.Start` (`creepy_boss`, object `girl_base`) - seen live
**null for 7.0 s after a load**, then set. A cutscene started before that
has no Megan: she keeps her pre-cutscene swing, the player plays it alone
and ends stuck (runner maks; why runners walk about the boss room first).
`Game/BossHold` skips the trigger's enter while it is null (for 60 s after
a savestate restore) and enters again once she is there. The cutscene ran
at 25x `timeScale` from its start (bridge) and Megan transformed with the
player (author).

**Megan after a Quick load (bridge + IL, v0.24.35, `Game/MeganKeeper`).**
Single player's boss Megan comes from `setupGirlMutant` on
`girlTransformPrefab1` (scene `endgame_animPrefabs`): within 350 m its
`Update` instantiates `realPrefab` (`girlMutant`) at `placedPrefab`,
destroys the placeholder, sets the trigger's `girlAnimator`, turns itself
off (the Bolt branch is multiplayer only). The trigger
(`girlTransformPrefab1/Trigger`, a 29 m sphere) sets `pickup` and turns its
collider off on enter; the `AnimationSequence` goes from stage -1 to 0. The
cutscene transforms **the same** `girlMutant(Clone)` into the boss
(`creepyAnimatorControl.activateGirlMutant`: `girlFullyTransformed`, a new
`girlSpawnGo` root at her seat, `girlStartPos`). None of it is in the save.
She spawns babies as `bossBabySpawner(Clone)` + `mutant_baby(Clone)NNNN`
roots (`girlMutantAiManager.spawnedBabies` = the spawners); they do
**not** die with her (2026-10-08: three alive 36 s after her death - the
earlier "a moment after her" was most likely their 300 s timer; *Megan's
boss AI* below). Her death leaves `girlMutant_RAGDOLL(Clone)` +
`girl_Pickup(Clone)` and destroys `girlMutant(Clone)`; destroying her
directly drops nothing (`creepyAnimEvents.OnDisable` stops the boss music).
Resetting the trigger / sequence and re-arming `setupGirlMutant` with a new
placeholder gave a seated Megan and a normal cutscene and fight (bridge).
The overworld Megan is a different path (`spawnMutants.spawnGirl` ->
`activateGirlMutantInWorld`).

**What switching her scripts off and on does (IL, 2026-12-31; tasks/notes/T-2835.md, not
seen live).** `creepyAnimEvents` off ends the boss music for good; the script moves
nothing by itself, and its short timers switch hit colliders off (and her head and leg
ones on). `EnemyHealth` off ends burning and poison, on wipes her blood and gives up to
1 health. `mutantDayCycle` on asks for a wake-up 5 s later. `mutantSearchFunctions` off
makes her unaware of the player. `creepyAnimatorControl.Update` pushes her along
itself when the Animator is off and `doMove` is on. `setAiParams` and `mutantAI`'s repeating
calls set values only. Only `mutantAI.Start` writes `EndgameBoss`; nothing clears it.
**Live, in the fight (2026-12-31):** `girlMutant(Clone)` (scale 1.25) moves and turns, `girl_base` stays at its
zero; every renderer and 53 of 54 colliders are under `girl_base`, her `CharacterController` is on the root.
Her hits: six `enemyWeaponMelee` and three `fatCreepyCharger` colliders, all named `weapon...`; solid: `playerCollision...`.

**Cutscene sounds under a fast-forward (IL + log, v0.24.36,
`Game/CutsceneAudio`).** FMOD plays in real time whatever `timeScale` is,
so every sound the skipped part starts begins at its own start.
`FMODCommon.CleanupOneshotEvents` stops a one-shot flagged `useMaximumAge`
once `Time.time - startTime > 10` (game time - consistent with a normal
run); `FMOD_AnimationEventHandler.playFMODEventNoTimeout` skips that. The
boss music (`event:/endgame/music_endgame/boss_fight_music`) is
`creepyAnimEvents.startBossFightMusic`, an animation event after the
transformation; the cutscene's own music is
`music_endgame/music_transformation` (starts ~8 s in). Megan's seated
sound is her `girlIdleEmitter` (`sfx_endgame/crying_girl`). A 50 s skip
starts ~15 sounds; 3 are still due at the captured moment.
Thrown spears are `SpearThrown_Dynamic(Clone)` roots with a `PickUp`
(item Spear) on `spear_High/Trigger`; picked back up they stay as
inactive copies.

## Cannibal AI: what runs, sight, noise (code + bridge, 2026-10-03)

Explained for runners in `knowledge/cards/cannibal-ai.md`; the facts:

- A live cannibal has 4 PlayMaker FSMs (brain, combat, encounter,
  sleeping). `global_motorFSM` / `global_visionFSM` / `action_searchFSM` /
  `action_inTreeFSM` are **not on the object** (`mutantScriptSetup.pmMotor`
  null) - events sent to them are lost. Their work is C#: sight in
  `mutantSearchFunctions` (`toLook` / `toTrack`), motor in `mutantAI`,
  search in `pmSearchReplace`. The combat FSM dispatches: 29 states start a
  `pmCombatReplace` coroutine. Combat FSM disabled while asleep, enabled
  awake (bridge).
- **Sight range lives on the player**: `visRangeSetup.updateVisParams`
  (0.65 s): `(100 - crouchOffset - bushOffset + movementPenalty) x
  clamp(1 - trees/12, 0.4, 0.8) x offsetFactor (1.05) x (1 - Stealth x
  StealthRatio / 75) x amountOfLight + litWeapon (70 x light) +
  lighterRange (50, 70 dark surface)`, clamped 4-100 -> `unscaledVisRange`.
  Light: 1 until TimeOfDay 50, linear to 0.5 at 90, 0.5 until 310, then a
  hard step back to 1 (no ramp); caves 0.65 at any hour (in game, T-0533:
  tasks/notes/T-0533.md). Crouch 40 x (1.5 - light); bush
  (`SmallTree` trigger) 50 crouched / 20 standing; movement +35 when
  `overallSpeed` > 0.5 (walking reads 0.34). Bridge, day, open: 84 standing,
  67.2 crouched.
- A cannibal's look (`toLook`, ~0.25 s): one ray from the head to the
  player's collider centre + 1.2 m, within 100 m and +-65 deg; valid when
  closer than `unscaledVisRange` and not `targetDown`; locks at once within
  30 m or when `playerAware`, else after 3 valid sightings (the counter is
  not reset by misses). Losing a target = `playerAware` for 30 s.
- Crouch: `enableCrouchLayers` -> close enemies `setVisionLayersOn` ->
  `visLayerMask` 104208384 (adds layer 12 `treeSmall`); standing 104204288;
  the spawn default 104212480 has layer 13 `ReflectBig` instead (bridge).
  The ranges the player sends (`setVisionRange` 12 crouched,
  `setLighterRange`, `setMudRange`, `setcrouchRange` - wrong case, never
  lands) are stored on `mutantSearchFunctions` and never read.
- Noise: `playerNoiseDetection` pulses every 0.5 s to cannibals within
  `soundRange`; `noiseDetectFSM` sets it from `overallSpeed` (walk > 0.9,
  run > 1.5; 0 crouched). Bridge: walking 0, running 58.8 (42 x 1.4;
  caves x 2.2 running, x 1.65 otherwise). `mutantSoundDetect`: 5 s
  cooldown, distraction 60 s, torch light 12 s.
- Mood: brain `chooseMood` - aggression >= 5 aggressive, else passive
  (stalk). `mutantDayCycle`: aggression 1 (days 0-1), 2, 3, 4 (day 4+);
  `setAggressive` sets 10. `maxAttackers = 3`. `doStalkRoutine`: < 8 m
  attack; < 24 m weighted roll (run away 1, attack 0.25 default / 0.1 day /
  0.15 skinny, ...); > 53 m close in.
- Spawns: `updateSpawns` starts at the 5th nearest spawn point
  (`spawnCounter = 4` after a distance sort); caps by day in
  `setDayConditions` (days 6-9 have no branch); families per day in
  `mutantSpawnManager.setAmountDay*` (`setAmountDay15` unreachable - the
  10-24 branch comes first); dawn despawns cannibals beyond 75 m.
- The player's 3 m/s cap (`hitByEnemy`) is set only by
  `PlayerClimbRopeAction.restorePlayerCollisions` (co-op players
  overlapping after a rope); the 5.5 m/s `doClampVelocity` has no caller in
  code (`ilscan strings` finds none).

## A cannibal as a replay sees it (probe DLL + bridge, 2026-12-22, T-1074 / T-1075)

The PC's reads for the replay plan (decisions.md *Replays: enemies,
animals, the boss and breakables*); the full notes with the numbers are
pc-2026-12-22k-tester2 (tester notes, not in the repo)
`claude/project-thread-tx728f` (8ae06012; on main once the tester notes
branches are merged). Seen on skinny and regular
cannibals only; pale, painted, leader and a moving female are not checked.

- **Where things sit.** The Animator is on the child `mutant_male_BASE` /
  `mutant_female_BASE` (local (0, 0, 0), never off the root). The **root
  carries the position, the animator's object the yaw** (the root's yaw
  stayed 0, up to 131 degrees apart).
- **Out of view the live bones stand still** (live, 2026-12-28, two armsies and three cannibals): `Animator.cullingMode` is
  `CullUpdateTransforms`, so the states run on and the bones don't once no renderer is visible. A live enemy's hand
  is a measure for a replay only while it is in view (T-2640.md, I-1614).
- **The animator.** One controller for all 14 seen, male and female
  (`maleMutantController`): 2 layers (Base Layer, ClientPredictionLayer),
  19 floats, 68 bools, 16 ints, 8 triggers, 445 clips with **no
  AnimationEvent**: events come from the `MecanimEventEmitter` script.
  **`Animator.speed` was 1.2** on the male read. Reading layers and floats
  costs about 0.002 ms a cannibal a frame (rough).
- **A copy with no AI.** `mutant_male` / `mutant_female` from the pool,
  under an inactive holder, stripped in `ArmsReplica.Strip`'s order: 186 of
  481 (male) and 144 of 305 components removed, 0 left, 7-18 ms. No error,
  no sound heard for. Outside a crossfade hips and legs match the live one
  to 0.0-0.2 cm; spine, head and arms differ by about 5 cm in idle and
  scream states (likely the scripted head-look).
- **A crossfade on a copy needs the animator's speed.** With
  `ArmsReplica.PoseLayers`' method the copy was up to 43 cm off: the
  recorded clip length has the live speed (1.2) in it and the copy runs at
  1. Proved in the same frame as the live one: `speed = 1` before the
  `Update(0)`, read the copy's own state `length`, then `CrossFade(next,
  Step / p / length, layer, NextTime - Step * NextRate)`: 0.0-0.5 cm mean,
  1 cm worst over 15 states. With speed 0 the length reads as infinite and
  the fade snaps. The player's copy has the same code and so the same
  fault whenever the player's animator speed is not 1 (read, not seen).
  Posing costs 0.32-0.36 ms a copy a frame (rough).
- **What tells kinds apart.** Skinny and regular are the same prefab and
  mesh: the material differs (`EnemySkin_MaleSkinny`,
  `EnemySkin_FemaleSkinny`), a property block, 28 blend shapes (values per
  cannibal), a held weapon, hair on females; scale 1.03 male, 1.05 female.
  **`mutantTypeSetup.storeSkinnyBool` was True on all 14, the regular ones
  too**: it does not tell the kind. A far cannibal has no renderer on at
  all (off at 421 m, on at 8 m).
- **Eight kinds compared with a copy of their prefab, renderer by
  renderer (PC 2026-12-22, on 19888d21: painted leader, leader, fireman,
  pale, skinny pale, skinny male, skinny female, painted female; also
  armsy, virginia, cowman, a baby).** All cannibals are `mutant_male` /
  `mutant_female` with `maleMutantController`, 2 layers; scale 1.03 to
  1.24. **A live body has one renderer fewer than its prefab** (52 / 53
  male, 19 / 20 female): `mutant_*_BASE/mutantWorldPosition (1)/Sphere` is
  not under a live one. The pale kinds are a tint in the property block,
  `_Color` (0.61, 0.73, 0.81), white on the others; the four `_Damage`
  values were 0 **in the block, which is what keeps a clean one clean: the
  skin material alone is bloody** (`EnemySkin_Male2` 0.4 / 0.6 / 1 / 0,
  the two female skins `_Damage1` 0.07 / 0.08; live 2026-12-22, a copy
  without them was red, T-1150's look now carries them). They were 0, and go to 1 / 0.5 / 0.5 / 1 with the skin
  `EnemySkin_Male_Burnt` / `EnemySkin_FemaleBurnt` on one set on fire. A
  skinny female's hair is `FemaleHair` (prefab `Female_Mutant_Hair`). One
  first seen far off has its far model on (`char_male_mutant_LOW`); armsy
  and cowman wear an LOD mesh live. **`Animator.layerCount` reads 0 while
  the object is under an inactive parent.**
- **Deaths, one per kind watched every frame (PC 2026-12-22).** Cannibal
  (a hit; fire): the same object plays `deathFallBack2` / `burnToDeath`,
  leaves `activeCannibals` 0.5 s after health 0, its limbs become loose
  physics bodies with the Animator still on, 4 s later
  `mutant_male_Dummy(Clone)` / `mutant_female_Dummy(Clone)` appears in its
  place and 0.08 s after that the old body is switched off. Armsy, cowman:
  out of the list at once, `deathBool`, `toDeath` / `deathStanding` for
  1.6-1.9 s, then off with `MaleCreepy_RAGDOLL(Clone)` /
  `fat_creepy_RAGDOLL(Clone)`. Virginia, a baby: off in the frame of the
  hit, `female_creepy_RAGDOLL(Clone)` / `mutant_baby_RAGDOLL(Clone)`.
  Blown up (`dieExplode`): off at once, `maleExploded2(Clone)`. A pooled
  despawn resets health in the frame the body is switched off. Not seen: a
  stealth kill, a trap death, a regular cannibal's death.
- **Instant-spawned cannibals** are in `activeCannibals` as well as in
  `activeInstantSpawnedCannibals`.
- **A hit while asleep.** `EnemyHealth.Hit(1)` on three sleeping cannibals
  left them at -57 / -57 / -62 health and out of `activeCannibals`.
- **A panel broken from outside.** `BreakWoodSimple.CutDown` by reflection
  with `PanelKeeper` holding a snapshot: three pieces fly,
  `event:/physics/wood/wood_small_break` plays, and the keeper's restore
  puts the panel back (5 of 5). **36 panels are not in
  `CoopWoodPlanks.Planks`** (`CIE_Props/CIE_LowerRoom/Plank2 ...`, around
  (-1297, -181, 1225)): the keeper only walked that list, so one of those
  stayed broken. Since T-1090 the keeper finds them by one scan of the
  loaded scene (at each capture, and at the first restore after a scene
  loaded or unloaded, the greebles and story spots scenes a quick load
  itself reloads aside) and keeps them like the others; not yet seen in
  game. Whether `CIE_Props` streams with its cave is inferred from its
  name. Other breakables loaded at that spot:
  `BreakCrate` (171), `BreakStoneSimple` (81, broken by `Explosion`).
- **A head on a stake** (`CutEffigy`, e.g. `C1_PROPS/C1_Entrance_Room/HeadOnStick_Camera`;
  IL, 2026-12-31, tasks/notes/T-2173.md; the object itself seen in game). One `Hit` or an
  `Explosion` calls the private `CutDown`: at once the sound, the child `Loot` on and at the
  scene's root with its pickups still under it, the rest destroyed. Nothing is saved or
  counted. `spawnTimeout` beside it acts only on those cannibals put up out of the pool
  `misc` (`mutantPropManager.spawnRandomArt`, 1000 s); whether those carry `CutEffigy` is
  not known.

- **The boss and her babies (step 7, relayed by the coordinator
  2026-12-22; the tester's own notes are on its branch).** She is one
  object, `girlMutant(Clone)`, from the seat to her death, and
  `girlController` stays one plain controller. A stripped copy of
  `setupGirlMutant.realPrefab` made while she sat played the 65 s
  transformation and the fight: 0.0 cm outside crossfades (18 states, 314
  bones), 0.0-0.8 cm mean in them with the corrected fade (up to 46 cm
  with the old one); 6-7 ms to build, 0 components left. Her animator
  speed is 1 until the cutscene ends, then 1.2. Her look changes: scale
  1.00 seated and 1.25 in the fight, the toy plane hidden 24 s into the
  cutscene, a blend shape. At death the animator goes off and 0.04 s later
  she is replaced by `girlMutant_RAGDOLL(Clone)` + `girl_Pickup(Clone)`;
  no death state plays. Babies are in `MutantControler.activeBabies` (not
  `activeCannibals`), prefab `mutant_baby`, speed 0.88 on the one read; a
  copy matched to 0.0 cm. Not checked: one fade around `idle1` 103 cm off
  for at least a frame, when the scale changes, sound.

### Switching a live enemy off and on (PC 2026-12-22, T-1152)

- `PlayMakerFSM.Fsm` is a property; `HutongGames.PlayMaker.Fsm.RestartOnEnable`
  is a public **field** (PlayMaker 1.6.0.0), true on all 28 of the
  game's enemy FSMs.
- `SetActive(false)` then true restarts an enemy's Animator and FSMs
  (crouched cannibals stand up and stay up); the controller's lists keep
  it meanwhile.
- Parts off instead (RestartOnEnable false, Rigidbodies kinematic,
  Renderers, Animators, FSMs, Colliders and every other MonoBehaviour
  off, reverse to undo): Animator and FSMs carry on from the same state
  and time. With only the movers off, `mutantMeshSwitcher` shows the
  body again and coroutines still carry it. The game switches a far
  sleeper's brain FSM back on after 0.1 to 4.4 s. Used by
  `Game/ReplayEnemies`; its freeze has not yet run in game from that
  code.

### Animals as a replay sees them (PC, read live 2026-12-22 on 19888d21, T-1151)

- **One list has them all:** `PoolManager.Pools["creatures"]._spawned`
  (Transforms). 9 kinds spawned = 9 entries, 0 after all were dead. The
  `sceneTracker` lists do not cover them: only `allDeer`, `allRabbits`,
  `allRaccoons`, `allBoar`, `allSquirrel`; `allAnimals` stays 0 always;
  lizard, turtle, tortoise and crocodile are in no list; `allBoar` and
  `allSquirrel` keep the despawned object. Fish (`Fish_medium` / `large` /
  `small`) and `shark_base` are in the same pool; birds (`lb_Bird`) are
  not.
- **The root does not turn and lags behind**: position and yaw are on the
  Animator's transform (deer: yaw 301 against the root's 0, 0.8 m off; boar
  0.65 m). `GetComponentInChildren<Animator>` is right for all nine;
  `animalAI.animatorTr` is the root for squirrel, lizard and turtle.
- prefab, the Animator's object, controller and layers, scale, health:
  `deerGo` `deer_ANIM_base` `deerController` 1, 1.20, 40;
  `boarGo` `boar_ANIM_base` `boarController` 1, 0.80, 18;
  `rabbitGo` (health 4; path and controller in the tester's notes);
  `raccoonGo` `raccoon_ANIM_base` `raccoonController` 1, 1.00, 8;
  `squirrelGo` `squirrel_BASE` `squirrelController` 1, 1.20, 3;
  `lizardGo` `lizard_ANIM_BASE` `lizardNewController` 1, 1.00, 4;
  `tortoiseGo` `tortoise_ANIM_base` `tortoiseController` 1, 1.00, 15;
  `turtleGo` the root itself, `turtleNewController` 2, 1.00, 5;
  `crocodileGo` `crocodile_ANIM_base` `crocodileController` 1, 2.50, 60.
- `Animator.speed` is not always 1 (raccoon 1.248, boar 1.15). One
  SkinnedMeshRenderer each, plus grass-displacement Trail / MeshRenderers.
  The game switches the Animator off on some (deer, lizard, rabbit; read
  as far or out of view, not proved).
- **Death by `Hit(500)`:** in that frame the animal is off, out of the
  pool list, its Animator off, and `<kind>_RAGDOLL(Clone)` (turtle
  `turtleRAGDOLL 1(Clone)`, lizard `lizard_ragdoll_BASE(Clone)`) is a new
  root. Health reads full again (only the turtle stayed at -495).
- **Worms:** `mutantControler.activeWorms` holds every single worm
  (`wormGo(Clone)`) and nothing else; they are not in `activeCannibals`.
  `wormHiveController` has `activeWormSingle` / `Trees` / `Walkers` /
  `Angels`. `wormGo`: Animator on the root, `wormController`, 1 layer,
  bools wiggle, attached, birth, jump; 1 body renderer + 2 connectors
  hidden while it is alone. The big forms are not bodies of their own:
  `wormTreeGo` and `wormWalkerGo` have their own mesh hidden, what shows is
  13+ `wormGo` parented to their joints. One hive had 15 to 34 worms.
- Not checked: fish and sharks alive, birds, the worm angel, a worm's
  death, animals the game spawned itself, a stripped animal copy, death by
  arrow, fire or trap.

### Fish and sharks as a replay sees them (PC tester-2, read live 2026-12-22; IL the same day; T-1255)

Raw reads: `tasks/notes/pc-2026-12-22zg-tester2/` (b1-fish.txt,
b1-speared.txt, b2-shark.txt) on branch claude/project-thread-2v7wed;
IL: `tasks/notes/pc-2026-12-22-il/animals.md` on claude/project-thread-ocnj0v
(neither folder is on main until its branch merges).

- In the creatures pool as `fish_large(Clone)005`, `fish_medium`,
  `fish_small`, `shark_base(Clone)001`. One type drives both: `Fish`.
  Spawned by `animalController` (pond "fishSpawner (78)": amount 10, spawn
  distance 30); no zone, no `AnimalDespawner`. 68 m away the pond is
  emptied; coming back makes new fish at new places.
- **The root moves** and holds the Animator (1 layer; `fishLargeController`
  / `fishController` / `sharkController`); a fish's height stays constant,
  root motion off; the shark's root motion is on and its root **pitches**
  (354 circling, 347 attacking) and rolls a little (up to 3).
  `Animator.speed` = `Fish.Speed` (fish 0.8; shark 0.5 circling, 1.0
  attacking). The shark's float `Direction` runs past 1 (-5 to 1.4). Off
  camera a fish's Animator is off.
- **Look:** one SkinnedMeshRenderer with no bones list. `Fish.setupFishType`
  picks `fishTypeInt` at random on every enable and puts
  `fishTypeMesh[i]` and `fishTypeMat[i]` on it (carp: `temp_carp_normal` +
  `Carp`, `temp_carp_big` + `CarpAlt`; cod: both entries the same). Scale
  by kind or fish: large 1.00, medium 1.08, small 1.30, shark 8.60.
- **A fish killed by `Hit(100)`:** the same object stays: gravity on, it
  sinks and rolls to 270 and lies on the bottom within 4.7 s; it stays in
  the pool list. Speared, it is reparented to the held spear, state
  `flopDying`.
- **A shark killed by `Hit(200)`:** state `sharkDeath`, and within 2.8 s
  the object is **destroyed** (not despawned) and `shark_RAGDOLL_base(Clone)`
  is a new root; the pool's list and the spawner's `allFish` keep a null
  entry. A copy of a shark with `Fish` left on it bites (`HitShark(55)`, IL).
- Not read: the shark's `swimBite` state, small fish beyond scale and
  place, cave fish.

### Birds, geese, turtles, traps as a replay sees them (PC tester-2, read live 2026-12-22; IL the same day; T-1258)

Raw reads: `tasks/notes/pc-2026-12-22zh-tester2/` on branch
claude/project-thread-gw71yh (b3*.txt birds, b4*.txt geese / turtle /
tortoise, b5*.txt traps); IL: `tasks/notes/pc-2026-12-22-il/animals.md` on
claude/project-thread-ocnj0v.

- **Birds** (`lb_Bird` on `lb_sparrow(Clone)`, `lb_seagull(Clone)`, ...; read
  live): the root moves, scale 1.30 (sparrow, bluebird) or 3.00 (seagull);
  Animator on the root, 1 layer (`birdAnimatorControllerMike` /
  `seagullAnimatorController`). Flying: root motion off, pitch 31 on the
  root; landed: root motion on, pitch 0, field `perched` with `onGround`
  (the animator's own `perched` stayed False). One SkinnedMeshRenderer; the
  mesh name does not name the bird (a bluebird: `charBird_redBird`,
  material `birdBlue`). Killed (`Hit(5)`): the same object goes to (0,0,0)
  and off; new roots `lb_blueBird_RAGDOLL(Clone)` and three `Feather_High`.
  **From IL only, not read live:** the list is
  `sceneTracker.birdController.myBirds` (a `GameObject[]` made once from
  `birdPrefabs`; alive = switched on); 6 wanted, 16 at most.
- **Geese** (`newGooseAi` on `gooseGo(Clone)2`; read live): the root moves
  and pitches (339, 328 climbing), a roll of 355 on the root; Animator on
  the child `goose_BASE` (`gooseAnimController`, 1 layer, root motion off)
  which stayed at local 0. Two renderers, one on at a time (by distance;
  the fields `lowMesh` / `highMesh` hold the other's name, go by which is
  on). 11 geese under two controllers; they swim and take off 366 m away.
  Killed (`Hit(100)`): destroyed, a new root `goose_RAGDOLL(Clone)`.
  **From IL only:** `gooseController.spawnedGeese` (a list), its prefab
  field `goose`; not pooled.
- **Sea turtle** (`turtleGo`, creatures pool; owner `animalController`
  "turtleSpawner (5)", `turtleAmount` 4): Animator on the root,
  `turtleNewController`, 2 layers, off when off camera. Killed: pooled,
  new root `turtleRAGDOLL 1(Clone)`. **Tortoise** (`tortoiseGo`): Animator
  on the child `tortoise_ANIM_base`.
- **Rabbit trap:** the animal that walked in is despawned and a **new
  object** of the same prefab is the trapped one (`trappedGo`, in the
  creatures pool, `animalHealth.trapped`, animator bool `trapped`); 290 m
  away it is gone and coming back makes another. **Fish trap:** the fish
  is parented to the trigger, `Dead`, clip `flopDying`. **Cage:** only a
  number (`Rabbits`); the rabbits shown are the cage's own `rabbitIdle1..7`.

## Megan's boss AI (FSM export + code + bridge, 2026-10-03, 2026-10-08)

The runner-facing version is `knowledge/cards/megan-boss.md`; FSMs in
`docs/fsm/megan-*.txt`. PlayMaker checks **global transitions before the
state's own** (`Fsm.ProcessEvent`, IL) - blank local transitions in an
export never apply. The loop: `randomIdle` -> `setToPlayer` ->
`worldCheck` -> `moveToPlayer`, whose every-frame check sends her to
attack (`checkTurns` -> `chanceToDodge` -> `chooseAttack`) **as soon as
the player is within 35 m**; only after 1-2 s still beyond 35 m does she
reach `chooseAction`, the weighted roll `girlMutantAiManager.setAiParams`
feeds (births 6, attack 0.5 + 5, walk forward 2 beyond 35 m). `chooseAttack`
picks by `targetDist` alone (8 / 13 / 27 / 38 / 50 m bands).
`chanceToDodge` checks `gettingHit` (1.3 s after a hit) first: 1 : 0.4
attack / walk back, no 15 s lock - in the code only: live it never comes
up, her next roll is at least 1.6 s after a hit (45 hits, 0 uses, T-0044); else dodge weight 0 for 15 s after
`activateGirlMutant`, then 0.25 : 1. A hit -> `gotHit` -> counter after
0.2 s (live). `SendRandomEvent` normalises its weights
(`ActionHelpers.GetRandomWeightedIndex`, IL): the spin roll (close / mid /
counter only) is 0.03 / 0.63 = 4.76%. Co-op health: `Health + Health/3 x n`,
n = every player within 350 m incl. you (616 / 739 / 800 cap). Thrown spear
(plain and upgraded) `ArrowDamage.damage` 40 (live), no head bonus. Explosion: flat 30 (live 370 -> 340), 25%
stagger for 10 s. 370 health on Normal (live). Melee 28 x
`creepyDamageRatio`.

**Checked live 2026-10-08 (T-0044, bridge, `ruben-megan`, Normal, v0.24.256).**
Method: PlayMaker's own transition log - `set static:HutongGames.PlayMaker.FsmLog
LoggingEnabled true`, then `PlayMakerFSM.Fsm.MyLog.Entries[i].TextWithTimecode`
(`ENTER:` / `EXIT:` / `EVENT:` lines; `.Time` is `FsmTime.RealtimeSinceStartup`).
**`Fsm.Init` sets `LoggingEnabled = false` outside the editor**
(PlayMaker.dll, decompiled), so every new FSM (a restore, a baby spawning)
turns it off - re-set it every few frames. Three fights, ~1100 s, the
player in god mode, polled 6x a second for her distance:
- Dodge roll: 0 of 6 in the first 15 s, 17 of 97 after (0.25 : 1 = 20%).
  The `gettingHit` branch never came up: 45 `HitReal 1` calls at 0.3-2.5 s
  gaps, 12 dodge rolls after them, `attackOrDodge` 0 times. By the FSM it
  cannot: every hit goes `gotHit` (0.2 s) -> `counterAttack` (1.2 s swing,
  or `toMainAttack` -> `chooseAttack` beyond 8 m, 38 of 45), and the next
  `chanceToDodge` is >= 1.6 s after the hit; `resetGettingHit` runs at 1.3 s.
- **A dodge carries her far**: `doDodge2` (animator `dodgePlayer`, root
  motion) moved her 28-55 m in 2.5 s (5 dodges), `doWalkback` up to 35 m;
  she ends 35-65 m from a still player -> leap / run / `chooseAction`.
- `chooseAttack`: 130 picks, all in their bands (stomp 2.4-7.7 m, close
  8.3-11.9, mid 13-23.7, long 32-35.7, leap 38.5-47.2, run 50.6+; a few
  outliers within the poll's 0.4 s timing). `runToPlayer 2` -> second run +
  arm smash 14 of 26. Spin: 10 of 161 close / mid / counter rolls (6.2%);
  `fsmSpinAttackWeight` 0.03 read.
- `chooseAction` (walk 1.0-2.0 s first, 50 timed): 27 birth / 32 attack /
  11 walk forward of 70, plus 5 with the player beyond 105 m ->
  `moveAroundWorld` -> `findWaypoint`.
- `setAiParams` runs **twice a second** (`InvokeRepeating` 1 s + its own
  `Update` timer 1 s): a weight set to 99 every 3 frames was reset at a
  fixed phase (x.65 s) and a drifting one (x.72 -> x.83 s).
- Births: one `tempBirth` drops **6** spawners (0 -> 2 -> 3 -> 4 -> 6 in
  1.4 s, twice; `birthLeft` / `birthRight` fire 3x each). A blocked roll
  (`fsmBlockBabySpawn`, > 2 spawners) -> `moveAwayFromPlayer 2` -> `return`
  -> `chooseAction` the same frame (24 times). **Spawners are destroyed
  when their baby dies** (`removeFromSpawn` -> `amount_baby--` ->
  `updateSpawnConditions` destroys an empty spawner; `setAiParams` drops
  nulls): `killThisEnemy` on one baby 6 -> 5 at once; the 300 s baby timer
  6 -> 0 exactly 300 s after a birth, then she gave birth again. First birth
  28.8 s into a fight with the player standing still (a dodge 12 -> 65 m).
  Three babies alive 36 s after Megan died in the boss room (health 5).
- Explosions: 13 calls at 0-60 m, each -30; two calls two frames apart
  40 -> 10 -> 10 (`explodeBlock`, reset by `Invoke(.., 0.1)`). Stagger 2
  of 9 rolls, lasted 10.00 s, explosions during it do not re-roll; the
  flinch (`hitExplode`) 1.0 s. On the seated (untransformed) Megan two
  explosions left 370 and the FSM in `init`.
- Leash: `girlStartPos` is (0, 0, 0) until `activateGirlMutant`, so
  `fsmGoHomeBool` is true then (read live) and every fight starts with
  `moveToPlayer` -> `goToHome` -> `findHomePoint` -> `runForward` (returns
  at once, home = her seat); first attack 2.16 s after `begin` (both logged
  starts). `girlStartPos` moved 305 m from the player: false; 315 m: true,
  next cycle `findHomePoint` -> `runForward` (7 s, or `targetDist` < 24).
- Megan's hits on the player, god mode off: 100 -> 72 -> 44 -> 16 -> 1
  (the last stand) -> dead 2.2 s later (`Death (BossWake, Automatic)`).
- `coolDown` lasted 0.37-0.81 s (85; its `Wait` is 0.8 s) - cut short by
  her stomps, below (T-0206).

**Checked live 2026-10-19 (T-0206, bridge, `ruben-megan` Full load, Normal,
v0.24.366, god mode, the player standing still).** Method as above, plus
the log entry's `Action` (`null` = an event from outside the FSM's own
actions) and `FrameCount`.
- **What cuts `coolDown` short: her stomp colliders.** Three
  `fatCreepyCharger` hit boxes (`weaponLeftLegStomper`,
  `weaponRightLegStomper`, `weaponHeadStomper` under `girl_base`) are
  switched on for 0.5 s by her Mecanim events `enableStompLeftLeg` /
  `enableStompRightLeg` / `enableStompHead` (`creepyAnimEvents`; 7 animator
  states of `girlController` carry them, read from
  `MecanimEventManager.eventDataSources[19]`). `fatCreepyCharger.OnTriggerEnter`
  on the player's `playerHitDetect` sends the player `Explosion 8` +
  `lookAtExplosion` and **`pmCombat.SendEvent("toWander")`** - the only
  `toWander` literal in Assembly-CSharp (`ilscan strings`). `toWander` is a
  global transition (-> `randomIdle`), so it ends whatever she is in. The
  attack states' `Wait` (1.2-2 s) is shorter than their clips (2-5 s), so a
  stomp often lands after the FSM has already moved on to `coolDown`.
  Evidence: 150 s with the stompers, 29 `coolDown`s, 3 short (0.077 /
  0.216 / 0.788 s), all ended by `toWander` with `Action` null, all after
  `doLongAttack` (3 of its 5); the same external `toWander` also ended
  `doCloseStomp` (2), `coolDown 3` (1) and `doLongAttack` (1). Then the
  three stomper objects destroyed: 249 s, 51 `coolDown`s (11 after
  `doLongAttack`), **0 short, 0 external `toWander`**. Positive check:
  `call <weaponLeftLegStomper> fatCreepyCharger.OnTriggerEnter
  <playerHitDetect>` logged `EVENT: toWander` (`Action` null) on that frame
  and she left `setToPlayer` for `randomIdle`. No `AnimationEvent` on any of
  her 54 clips. So after a stomp-type attack hits you, her next cycle starts
  at once (up to 0.8 s sooner).
- **The artifact never reaches the boss.** `artifactBallEffectSetup.sendEnemyState`
  (the placed artifact, every 5 s) messages only `MutantControler`'s
  `activeCannibals`, `activeInstantSpawnedCannibals`, `activeBabies`,
  `activeWorms` (attract: beyond 30 m; repel: within `repelRange`). In the
  fight `activeCannibals` / `activeInstantSpawnedCannibals` were empty (the
  boss is scene-placed, not spawned by a `spawnMutants`), and her
  `mutantTypeSetup.inCave` is true, which `onArtifactAttract` /
  `onArtifactRepel` return on: calling `onArtifactRepel` on her left
  `toRepelArtifact` false. Forced (`inCave` set false): `toRepelArtifact`
  true -> next `moveToPlayer` -> `repelArtifact` -> `findPointAwayFromArtifact`
  picked a surface point (-405, 163, 704) -> `isPathValid` `noValidPath` ->
  `findWaypoint` loop, 206 times in 8 s, standing still - not reachable in
  play. **The overworld Megan** (post-game: `setupCreepySpawn`, after
  `ExitedEndgame`, 15% per creepy spawn, at most every 3 days) is spawned by
  a `spawnMutants`, so the artifact does reach her [code, not live]: repel
  is taken at `moveToPlayer` / `moveAroundWorld` (a point 250-500 m away,
  more than 100 deg off the artifact's direction); attract (`findArtifact`
  -> `setToClosestArtifact`, walk to it) only at `moveAroundWorld`, i.e.
  when she is wandering (player beyond 90 m / 105 m).

## Enemies across an in-place restore (IL, v0.24.5, corrected v0.24.10)

Enemies are spawned and despawned by `mutantController` (static
`Scene.MutantControler`), not kept by the serializer: families
(`activeFamilies`, `allWorldSpawns`), cave spawners (`allCaveSpawns`, each a
`spawnMutants`), `activeCannibals`, day-based setup (`setDayConditions`,
`updateSpawns` / `updateCaveSpawns`). `startSetupFamilies` (returns in horde
mode) starts `setupFamilies`, which despawns every active cannibal
(`despawnGo`), destroys the world spawns, disables the cave spawners'
`spawnMutants`, sets the day's conditions and restarts `updateSpawns`. It
has **no guard against a second run** beside the first.

`restartEnemiesFromPauseMenu` (run by `RefreshMaxActiveMutants` when
Creative's enemy option changes) waits out the pause view, then
`startSetupFamilies()` when `currentMaxActiveMutants > 0`, **else
`removeAllEnemies()`**. `currentMaxActiveMutants` is `Cheats.NoEnemies ? 0 :
maxActiveMutants` (`setDayConditions`, `RefreshMaxActiveMutants`; every
`maxActiveMutants` branch is 15-20). `Cheats.NoEnemies` = the internal
cheat, or peaceful mode, or **in Creative `!PlayerPreferences
.AllowEnemiesCreative`** (registry `AllowEnemiesCreative_h...`; the author's
is 0). v0.24.5 ran that routine after every in-place restore, so in the
author's Creative game (enemies off, yet fighting cave enemies) every
restore removed them. Since v0.24.10 (`SavestateBridge.RespawnEnemies`):
enemies off -> nothing; else when the restore sent `NotInACave` (a surface
state) and `PlayerStats.delayedMutantSpawnCheck` is false, the game already
ran `startSetupFamilies` (`PlayerStats.NotInACave`: with the delayed check
set it only runs `removeCaveMutants`) -> nothing more; else
`startSetupFamilies()`. Not the captured positions - nothing records those.

**Bodies.** A dead cannibal is `Instantiate(clsragdollify.vargamragdoll)`
at the scene root (`clsragdollify.metgoragdoll`), with no save identifier,
so LoadNow and the delete step never touch it. v0.24.10 collects the
ragdoll prefabs' names from every loaded `clsragdollify`
(`Resources.FindObjectsOfTypeAll`, once a session) and destroys root objects
named `<prefab>(Clone)` without an identifier (`bodies: n removed`).
Severed limbs are cut from the ragdoll's mesh at runtime
(`clsurgutils.metdismemberpart`, not a prefab); whether they stay children
of the ragdoll root is unconfirmed - the restore logs world pickups not at
capture 0.5 s later (`n world pickup(s) not at capture (...)`).

### Seen live through the test bridge (2026-09-24, Hard, one kill)

- **The live cannibal** is a root `mutant_male(Clone)NNN` (tag
  `enemyRoot`, layer `enemy`): `mutantTypeSetup` (`spawner` = its
  `spawnMutants`, `dummyMutant` = the body prefab, `health`), `enemyType`
  (`Type = regularMale`), `mutantFamilyFunctions`; the AI and
  `EnemyHealth` (`Health` / `maxHealth` 130) on the `mutant_male_BASE`
  child. Each has root helpers `mutantWorldPosition`, `lastPlayerSighting`,
  `currentWaypoint`. **A kill deactivates the cannibal, it is not
  destroyed**; it leaves `activeCannibals` and the pool reuses the object
  on the next setup (renamed, e.g. `...0040` -> `...00400`).
- **The body** is `Instantiate(mutantTypeSetup.dummyMutant)`: a root
  `mutant_male_Dummy(Clone)` with `dummyTypeSetup` (`_type`), `destroyAfter`
  (`destroyTime 600`, `destroyDistance 35`), `setupFeeding`,
  `spawnEncounter`, `CoopMutantDummy` (present in single player too), no
  save identifier; a child `encounterFeedingGoFake(Clone)` (another
  cannibal family's feeding scene). v0.24.14 clears `*_Dummy(Clone)` roots
  without an identifier after an in-place restore.
- **A family** is a root `mutantSpawner(Clone)` (tag `mutantSpawn`) with
  `spawnMutants`: `amount_male` / `amount_female` / ..., `leader`, `pale`,
  `paintedTribe`, `skinnedTribe`, `sleepingSpawn`, `allMembers`,
  `leaderGo`. `mutantController` (on `_mutantSetup`, static
  `Scene.MutantControler`): `activeCannibals` (the live list),
  `allWorldSpawns` (the families), `allSpawnPoints` (23),
  `maxActiveMutants` 15. Families follow the player: a 1 km teleport
  moved one family's members ~150 m within a minute.
- **The families' setup dies inside an in-place restore.** The restore's
  `NotInACave` -> `startSetupFamilies` -> `setupFamilies` ran (setupBreak
  set, every cannibal despawned, every spawner destroyed within 1 s), but
  `updateSpawns` never ran - its first step removes destroyed entries from
  `allWorldSpawns`, and 7 destroyed entries stayed for minutes, with no
  cannibal anywhere. Calling `startSetupFamilies()` again a few seconds
  later (from the bridge) rebuilt 6 families / 12-17 cannibals within 5 s,
  twice. Which frame kills the coroutine is not known (both run on
  `Scene.ActiveMB` = `LoadSave`); v0.24.14 re-runs the setup 6 s after an
  in-place restore when nothing is alive, and logs the count 6 s later.
  In the v0.24.14 test the setup died after **one** family (of 5-6), twice;
  v0.24.15 re-runs it when fewer families are alive than just before the
  restore. A body's weapon prop carries a `StoreInformation` deep inside
  (`.../LeftHandWeapon/FireStick/StickFlame/Sparks`), so the bodies rule
  checks only the root's own identifier (v0.24.15).
  `setupBreak` clears itself after 1 s (`Invoke("resetSetupBreak", 1)`).
- `Cheats.GodMode` is what `PlayerStats.Hit` / `CheckDeath` read;
  `DebugConsole._godmode on` also runs `_setstat full`, `_survival off`,
  `_energyhack on`. The `DebugConsole` component only exists with the
  title screen's `developermodeon` (author) - set the static directly.

### Putting cannibals back where they stood (v0.24.16)

The game's rebuilt families spawn at spawn points of its choosing. Seen
live: `spawnMutants.fixMutantPosition(Transform m, Vector3 newPos)` (a
coroutine: sets the position every frame for ~1 s and sends
`updateWorldTransformPosition`) moved a sleeping family leader 745 m to
the player; he stood asleep (`global_brainFSM` `setSleeping`,
`action_sleepingFSM` `sleeping`), woke when approached (`aggressive`,
`action_combatFSM` attacks), stalked, climbed a tree and came back - a
normal cannibal. The AI state lives in PlayMaker FSMs on `_BASE`
(`action_combatFSM`, `global_brainFSM`, `action_sleepingFSM`,
`action_encounterFSM`; `PlayMakerFSM.ActiveStateName`). v0.24.16 records
each live cannibal at capture (`Data/EnemyRecord`: family, `enemyType.Type`,
position, yaw, `EnemyHealth.Health`) and after an in-place restore moves
the game's cannibals there - whole families matched by make-up first so
leaders keep followers (`Game/EnemyKeeper`). The AI state is not set.

### Cannibal kinds and families (bridge + IL, 2026-09-24)

`enemyType.Type` is **not** a cannibal's kind: a skinny one read
`regularMale` (a pooled leftover), and a "regularMale"'s body said
`skinnyMale`. All males are the pooled `mutant_male` prefab (females
`mutant_female`, pool `"enemies"`); the family's spawner makes each its
kind by message (`spawnMaleSkinny` -> `setMaleSkinny`,
`setSkinnyLeader`, ...), which leaves `mutantTypeSetup.storeSkinnyBool`,
`storePaleMutantBool`, `storeMutantType`. The family kind is the
spawner's settings, rolled at random by `mutantController.setup<Kind>Spawn`
(`setupRegularSpawn`: `amount_male` 1-3, `amount_female` 0-2 (0-3 in one
branch), firemen in Hard, `leader` by chance; then
`numActiveRegularSpawns++`, `numActiveSpawns++`; the spawner goes into the
kind list, e.g. `allRegularSpawns`). `updateSpawns` builds a family:
`Instantiate(spawnGo, pos, rot)`, `setup<Kind>Spawn(spawn)`, list add,
`enabled = true`, `invokeSpawn()` (`InvokeRepeating("checkSpawn", 0, 3)`),
`addToWorldSpawns()`. `checkSpawn`: a **cave** family (`spawnInCave`)
spawns with a player in the caves within 130 m and `!alreadySpawned`, a
sinkhole family within 200 m; a **surface** family spawns at once, on the
first call, whatever `alreadySpawned` says, then cancels its invoke
(v0.24.17 also started `doSpawn` and got every member twice). `doSpawn` clears
`allMembers`, sets `doLeader` and starts one routine per kind, each
spawning from the pool at the spawner within `range` and placing with
`fixMutantPosition`. Teardown: `mutantController.despawnGo(go)` (pool
despawn + `activeCannibals.Remove`); `setupFamilies` just `Destroy`s world
spawners (`spawnMutants.OnDestroy` only cancels its invokes).
v0.24.17 rebuilds captured families this way (`Game/EnemyKeeper`).

**Sleep.** A family rebuilt 20 m from the player spawns awake. Asleep
= `action_sleepingFSM` in `sleeping` (`global_brainFSM` `setSleeping` on the
way). `mutantFollowerFunctions.switchToSleep()` sends `toSetSleep`
(`sendSleepEvent` does a whole family): the cannibal goes `gotoCave` /
`runToCave` to the sleeping FSM's `sleepPos` (Vector3 variable; the
spawner's area by default; also `sleepAngle`) and sleeps. Set `sleepPos`
to where it stands first and it sleeps on the spot (bridge, 2026-09-24).
`mutantTypeSetup.setSleeping` sets the FSM bool `sleepOnAwake` at spawn
(creepies only).

**Who decides sleep (IL + bridge, v0.24.21-22).** `mutantDayCycle.OnEnable`
does `Invoke("initWakeUp", 5)` (from `Start` too). `initWakeUp`, for a
non-creepy: family `spawnMutants.sleepingSpawn` -> `fsmSleep = true`,
brain `toActivateFSM` (asleep, stays asleep); otherwise on **day 0**, in
daylight, no horde, not `instantSpawn` -> `sendWakeUp(250)` (asleep, wakes
after 250 s - why a fresh game's families all sleep); any other day or
dark -> `sendWakeUp(0)`; and **`sleepBlocker` set -> `sendWakeUp(0)`**.
`sleepBlocker` is set by `pmSearchReplace`'s search routines /
`enableSleepBlocker` and **never cleared** - a pooled cannibal that once
searched wakes on every later spawn (read `True` on all three of a rebuilt
family). `invokeSpawn` -> `updateSpawnConditions` re-rolls `sleepingSpawn`
(about half the world families, not in the dark), and the periodic
`updateSpawns` SendMessages it again. For the first 5 s a spawned member
is awake, sees a player 20 m away and runs about. `switchToSleep` on one
already `sleeping` does nothing; **setting `Transform.position` on an
asleep one keeps it asleep there** (bridge, 10 s watched).

Each cave spawner carries a `SpawnMutantGlobalDataBinding` with a number of
its own (`_dataKey`); its `Start` writes the amounts kept under it into the
spawner (live, 2027-01-01, T-2284): a copy with the number gets the other's.

**Cave families (IL + bridge, v0.24.49-50).** Cave spawners
(`allCaveSpawns`, e.g. `mutantCaveSpawnerCave6 (11)`) are scene objects
that stay. Not for good: the game destroys one with its last member's death (IL; PC 2027-01-01). `PlayerStats.InACave` starts `mutantController.updateCaveSpawns`
(enables the spawners, nearest first, `invokeSpawn`; `checkSpawn` spawns
a family within 130 m unless `alreadySpawned`) and invokes
`doRemoveWorldMutants` 30 s later. `doSpawn` clears `allMembers` and
spawns anew. `setupFamilies` despawns `activeCannibals` but **never
`activeBabies`**, so a setup run in a cave orphaned the babies (7 -> 14
per Quick load); `removeAllEnemies` despawns both with `despawnGo`. The
armsy is `male_creepy(Clone)` from its own cave spawner; it can appear
first when a restore sends `InACave` (a teleport into a cave skipped the
entry). `Game/EnemyKeeper.RestoreCave`: a Quick load keeps the live cave
cannibals (no setup run), moves each captured family's members back or
spawns the family anew when some are missing, and despawns orphans; a
Full load runs it 6 s after in game (the game's setup ~5 s in despawns
everything first). Confirmed in cave 6: 3 of 3 placed after both, the
babies stay at 7.

**The setup waits for an empty list (IL, 2026-12-22, T-1046).**
`setupFamilies` starts `despawnGo` for each active cannibal and then yields
every frame while `activeCannibals.Count > 0`; only after that does it
destroy `allWorldSpawns`, zero the counters and start `updateSpawns`.
`despawnGo` waits 1 s first, then despawns at once (its `test` flag is always
true, so the 70 m and off-camera branches never run). A cannibal spawned
within that second keeps the setup waiting until every one is gone.
`updateSpawns` removes destroyed entries from the lists once, at its start,
and ends when `allWorldSpawns` reaches the wanted count: it is no permanent
loop, so destroyed families still listed prove nothing about it. Cost (profiler,
18 cannibals): the spawns 16-19 ms in one frame.

**A setup in the frame the lock ends can take the next family with it
(PC probe, 2026-12-22, tester-1o; T-1175).** `setupBreak` ends and the
cannibals of that setup despawn in the same second-old moment, in no
fixed order. A second setup run right as the lock clears still found
the old cannibals in `activeCannibals` and started a second `despawnGo`
for each; the first one put them in the pool a moment later, the new
families took those same pool objects, and a second after the second
setup the pending despawns took them: active 36 to 1, the pool's spawned
44 to 9, in the frame `setupBreak` went false (a good case: 36 to 18,
52 to 34). Seen with a RESTART 0.8 to 0.95 s after a restore, 3 of 3 on
66e82cc4 and never on main in 6: the order is the launch's luck, not
the replay's doing (lost with `ReplayActors` off too). `EnemyKeeper.
Rebuild` now waits, after the lock, until the cannibals its last setup
sent away are out of the list (`StillLeaving`), and logs when it had
to. The same race in part (tester-2, c8de7b84, before the fix): a quick
load 0.07 to 0.36 s after a restore kept 13 of 18 and 7 of 8, with and
without a replay (a restart, then a quick load 0.3 s on: 17 of 18, 7 of
8); only the new members the pool made from the old cannibals' objects
go. Two restarts 0.1 s apart kept 18: the first rebuild had not run its
setup yet. The fix is not seen in game yet.

**A rebuilt family's babies (PC, 2026-12-22, tester-1p; T-1177).** A
family built by `EnemyKeeper.Rebuild` spawns its babies too
(`activeBabies`, in the spawner's `allMembers`). A capture lists
`activeCannibals` only, so the placing step despawns them as members the
capture did not have, and the game's setup never despawns babies. A
rebuild cut short by the next restore (a RESTART 0.6 s into a replay)
would therefore leave its babies alive at their family's place. That is
the reading of what the PC counted (inferred from the code and the IL,
the babies' spawner was not read on the PC): 4 more near (1050, 60,
430), 1.5 km from the spot, each time: `activeBabies` 20 after five such restarts, while plain
restarts added none. The next rebuild now despawns the live members of
the rebuild before it that are not in `activeCannibals`, before its own
setup. The T-1175 wait itself PASSED on the PC at 6124d84a (18 of 18 in
every early restart and quick load, waits of 15 to 91 ms, no wait on a
plain restart). Both faults are older than the replay work: main
7c61619f, fresh launch, 3 RESTARTs about 0.9 s into a replay gave
babies 4, 8, 8 and cannibals 1, 18, 1 (at about 4 s: 18 and 0). The
babies' fix is not seen in game yet.

**The game's setup after a load (IL + bridge, v0.24.45).**
`mutantController.Start` -> `Invoke("doStart", 2)`; `doStart` fills the
spawn lists and calls `startSetupFamilies` (day > 0, or day 0 with
`skipInitialDelay`, which is `true` in the scene; else
`disableStartDelay` 100 / 270 s later; never with `Clock.planecrash`).
`setupFamilies` (on `Scene.ActiveMB`; in a cave
it waits 3 s first) returns without doing anything while `setupBreak`
(cleared 1 s after each run) or `startDelay` / `NoEnemies` holds, else
despawns, destroys the world spawners and starts `updateSpawns`, which
waits 3 x 1 s before rolling a family. Seen live after a Full load: the
game's call 0.7 s after "in game", its first family 3.8 s after, one
call only. `Game/SetupHold` skips it for 10 s after a Full load's "in
game" and the rebuild runs the setup itself; a family's members all
spawn in the spawn routine's first frame (`spawnRegularMale` yields only
after its loop): 0.08 s.

**The setup's cave wait, and the surface while in a cave (IL, 2026-12-22,
read for T-2518).** `setupFamilies` in a cave waits 3 s as its very first step,
before every check (`setupBreak`, `startDelay`, `NoEnemies`): stopped there it
has changed nothing. It then despawns everyone, destroys `allWorldSpawns`,
switches every cave spawner off, sets the day's conditions and starts
`updateSpawns`, which in a cave switches the cave spawners on again one by one
and makes no surface family. `updateCaveSpawns` only touches spawners that are
off, and its count stays at one that is on already, so `updatingCaves` can
stay true with nothing left to do. `removeWorldMutants` despawns
`activeWorldCannibals`, then destroys `allWorldSpawns` and zeroes the counters;
no babies. A surface family's `checkSpawn` does nothing while the player is in
a cave and spawns on the way out. Live, 2026-12-25 (v0.24.516's gate): 11
surface cannibals of a replay's start stood in the player's cave game for 31 s,
and still after the way out 12 s in.
**Never switch a cave spawner on by hand** (IL, 2026-12-26, T-2602): both
rounds (`updateSpawns` in a cave, `updateCaveSpawns`) take the nearest
spawner first and move on only from one that is off, so at one that is on
they stand still for good and the rest of the cave gets nobody (likely
v0.24.518's gate, 0 cannibals in 4 of 4; not proved live). `doSpawn` runs on one that is off. A setup does
not clear `alreadySpawned`: a cave family it sent away does not come back.

**A cave's cannibals are moved as they fall asleep** (2026-12-26, T-2603).
Seen: two of three of a cave stood about 27 m over their places after a
restore. Read in the sleeping FSM's dump: a pale one of a cave
spawner with `paleOnCeiling` goes through `setGravity` (gravity and controller
off, `mutantSearchFunctions.setCeilingPos`) on its way to `sleeping`; and
`invokeSpawn` sends every member `initWakeUp` again (IL), so it can come
seconds after the spawn. Read on the PC (v0.24.520's gate, c005b3375): `setCeilingPos`
looks up to 90 m up, puts the cannibal 1.2 m under what it hits, writes that into the
sleeping FSM's `sleepPos` and holds it there for 1 s. Live: the two lifted ones are of such a family and `sleeping`, with
`sleepPos` above; their Transform's position set once from outside, 9 s in or later, stays.

## A new game: the plane crash site, the opening skip and the start values (IL + bridge, 2026-12-09, T-0547)

**The flow** (IL). `TitleScreen.OnNewGame(DifficultyModes)` (the
`OnNewPeacefulGame` / `Normal` / `Hard` / `HardSurvival` / `Creative`
buttons) loads ForestMain; `LoadSave.Awake` sets
`UnityEngine.Random.seed` to the UTC Unix second.
`PlaneCrashController.InitPlaneCrashSequence` yields each frame while
`Scene.LoadSave` exists, then (not `Crashed`, `ShowCrash`,
`Scene.PlaneCrashAnimGO` active) starts `TriggerCutScene.beginPlaneCrash`.
Its first frame sets `Clock.planecrash = true` and `TimeOfDay = 302`,
locks the player and calls `planeCrashHeight.beginPlaneCrash` ->
`setPlanePosition` + `startOnPlane`.

**The site pick** (`planeCrashHeight.setPlanePosition`, IL). It sets
`Random.seed` to the UTC Unix second again, then `crashSite =
overrideCrashSite ? setCrashSite : Random.Range(0, markers.Length)`, the
global `UnityEngine.Random` stream and the only draw in the method.
`PlaneCrashLocations.markers` = the objects tagged `crashMarker` that
are active, ordered by name as strings, so `planecrashPos10` sorts
before `planecrashPos2`. `crashMarker = markers[crashSite]` is where the
flight comes in: the plane root goes 500 m up there, turned to the
marker's yaw. Where the wreck ends up is `finalPositions[crashSite]`, the
marker's child 0 (`HullRef`): `TriggerCutScene.FinalizePlanePosition`
(from `CleanUp`) puts the plane there and moves `Scene.PlaneGreebles`
with it. `setPlanePosition` logs `setPlanePosition site=<n>` through
`Debug.Log`, which does not reach LogOutput.log.

**12 sites** (bridge, 2026-12-09). `_crashMarkers` holds 16 markers;
`planecrashPos0`, `6`, `13` and `15` are inactive and never drawn.

| index | marker | wreck (`HullRef`) position | wreck yaw | runners' name (wiki no.) |
|---|---|---|---|---|
| 0 | planecrashPos1 | (-577.19, 127.62, 1437.10) | 333.3 | Main Village South (11) |
| 1 | planecrashPos10 | (-117.11, 90.21, 1496.41) | 317.9 | Cave 4 (7) |
| 2 | planecrashPos11 | (-928.96, 130.51, 998.02) | 31.4 | Main Village North (12) |
| 3 | planecrashPos12 | (-211.94, 171.54, 563.20) | 281.3 | Center Village (8) |
| 4 | planecrashPos14 | (893.66, 97.24, 349.33) | 290.6 | Geese Lake (1) |
| 5 | planecrashPos2 | (239.32, 69.85, 849.33) | 20.3 | Camping Site (6) |
| 6 | planecrashPos3 | (443.30, 69.98, 645.09) | 240.9 | Pond Camp (4) |
| 7 | planecrashPos4 | (816.57, 88.10, 621.10) | 121.5 | Film Crew Camp (2) |
| 8 | planecrashPos5 | (-246.74, 167.24, 417.52) | 174.8 | Cave 2 (9) |
| 9 | planecrashPos7 | (447.31, 81.60, 246.90) | 97.0 | Sinkhole (3) |
| 10 | planecrashPos8 | (355.70, 66.27, 1055.42) | 10.6 | Yacht (5) |
| 11 | planecrashPos9 | (-437.69, 128.03, 1416.01) | 296.1 | Main Village Southwest (10) |

**Runners' names** (T-0596, 2026-12-09; `PlaneSites.Site.Name`): the
Forest wiki's plane page ("The Plane", its *Spawns* table) numbers the
sites 1-12 and links each to theforestmap.com at `#x,z` - game x and z,
within 2 m of the wrecks above, so the numbering is pinned. It names
eight (Geese Lake, Film Crew Camp, Sinkhole, Pond Camp, Yacht, Center
Village, Main Village twice); the other four and the second Main Village
are ours: theforestmap.com's *Camping Site* label (120 m from wiki 6),
the Cave 2 mouth on the plateau (159 m, its *Cave 2 (3)*) and the Cave 4
mouth (304 m), and the main-village sites by where they lie from the
village (`Locations/cannibalvillage` (-710, 133, 1192)). **Map axes**: +z
is south and +x west (theforestmap.com's drawing: Geese Lake up-left of
the camping site, the yacht below it).

Index 7 is the `axe-held` state's wreck, index 10 is Slot 1's, and index
4 is the T-0469 "Normal Any%" preset's (`tests/e2e/states/normal.fosave`,
player at (895.3, 100.3, 348.9)).

**The game's own override pins the site** (bridge, 2026-12-09).
`planeCrashHeight.overrideCrashSite` (bool) and `setCrashSite` (int) are
serialized fields, false / 0 in the shipped scene. A vanilla Normal game
got `crashSite` 9, and at control the player stood at (449.0, 84.7,
247.0), beside index 9's `HullRef`. Four more Normal games had both fields
set over the bridge on `planecrash_ANIM_crash/HullTop/Hull` while
`Scene.LoadSave` still existed:

- 5: `crashSite` 5, player (239.7, 72.8, 851.2), shot `t0547-site5`.
- 0: `crashSite` 0, player (-578.3, 130.6, 1438.6).
- 7: `crashSite` 7, player (817.9, 91.3, 620.6), shot `t0547-site7-ff10`.
- 4: `crashSite` 4, player (891.74, 100.12, 349.77), shot
  `t0547-site4-ff10`.

The window is short: `LoadSave` was there for about 0.6 s (3 bridge
frames). A tool should patch `setPlanePosition` rather than time a set.
With the override the method skips its one `Random.Range` draw, so the
stream is one draw behind vanilla for that second's seed. The stream is
not reproducible in vanilla anyway: it is seeded from the wall clock
twice, and every greeble spawn seeds it again (`GreebleZone.SpawnIndex`:
`set_seed(GetRandomSeed() + i)`, then `set_seed(GetRandomSeed())`, IL).
One `Random.Range(0, markers.Length)` in a postfix puts the stream back
to exactly vanilla's state.

**The skip** (IL, then a bridge `press Jump`). `TriggerCutScene.Update`
runs the skip while `!skipOpening`, `Clock.planecrash` holds and the pause
menu is closed. It fires on `Jump` or `Skip` button down, or on the static
`FastStart` (the console's `faststart on`). The skip turns `SpaceTut` and
`LightsFlight` off, sends `toSkipOpening` to `pmTrigger` and sets
`skipOpening = true`. A press on the first polled frame with
`planecrash` true was taken. `FastStart` also skips `startPlayerInPlane`'s
`introStandBool` stand-up, so it is not the same as a press.

**The cost** (bridge, 2026-12-09, bridge clicks):

| Step | Measured |
|---|---|
| Click to the plane, fresh process | ~5 s: `Load ForestMain_v08` 2.08 s + `Activation` 2.97 s |
| Click to the plane, later new games in the same process | 3.1-3.4 s |
| Skip to `Clock.planecrash` false (`disablePlaneCrash`) | ~4 s |
| Skip to control | 14.4-15.5 s (three runs) |

The skip-to-control sequence (crash, Timmy, wake-up, stand-up) cannot be
skipped.

**Fast-forward through control.** With `Time.timeScale` 10 from the
skip, control came about 2.3 s of real time later. At site 4 the player
then stood at (891.74, 100.12, 349.77), yaw 290.18. A vanilla site-4 game
at 1x stood at (891.73, 100.12, 349.77), yaw 290.18. Health and energy
were the same, Inventory was in World view, and the view matched the 1x
runs. `doStart`'s `Invoke` and the coroutines' waits run on scaled time,
but the game clock at control is the same as at 1x only when
`Time.maximumDeltaTime` goes down with the time scale (*The clock at
control* below: without that a long frame at x10 is up to 3.33 s of game
time; ForestOverlay caps it since T-0623). FMOD audio still plays
in real time (*Cutscene sounds under a fast-forward*).

**Above x10 the end state moves** (bridge, 2026-12-09, T-0595). At
`timeScale` 20 the player stood at (891.73, 100.12, 349.70) instead of
349.76-349.77, and fewer sounds started (no `suitcase_drag`): 20 x 1/60 s
reaches `Time.maximumDeltaTime` (0.3333), so frames get capped steps. It
saved 0.4 s of 2.5. x10 stays.

**In a co-op game the exit needs the menu open** (live + IL, 2026-12-30,
T-2806, tasks/notes/pc-2026-12-30-tester-1-coop-run/run.md). With Bolt
running `MenuMain.OnExitMenu` starts `WaitForBoltShutdown` as a coroutine on
`Panel - Main`, which Unity refuses while that object is inactive ("Coroutine
couldn't be started"): the game goes on, half left (`exitingToMenu` and
`selected` set, `UniqueIdentifier.AllIdentifiers` and `WorkScheduler`
cleared). `selected` is reset by `OnEnable`. On the co-op lobby screens
(`SteamStartSceneNGUI`) `Scene.FinishGameLoad` is false with no
`LevelLoadingOperation`, as at the title.

**The plane is reached the same way from in game** (bridge, 2026-12-09,
T-0595). `MenuMain.OnExitMenu` (the pause menu's exit, on
`HudGui/PauseMenu/Panel - Main`, reached through `Scene.HudGui.PauseMenu`)
sets `timeScale` 1, clears the identifiers, sets GameSetup Init / Game
type 0 and loads `TitleSceneLoader`; `TitleScreen.Instance` was set again
within 0.65 s, and `OnSinglePlayer` + `OnNewGame(Normal)` 0.5 s later gave
the same plane. Run by Game/NewGameStart: from the title the plane came
3.1-3.6 s after the click, from in game 4.7-5.6 s; with the skip at the
first plane frame and x10, control at 5.6-6.0 s / 7.3-7.5 s, Health 28,
Energy 10, `crashSite` the override's, the player at the same place to
0.01 m on every start at a site (planecrashPos14: (891.74, 100.12,
349.76), yaw 290.18; planecrashPos2: (239.74, 72.78, 851.18)).
`FpCharacter.enabled` is false from the plane until control and
`Inventory.CurrentView` goes PlaneCrash -> WakingUp (at the skip) -> World
(at control).
**The opening's rate changes the world at control (live, PR 60 tester,
2026-12-17, run file alone, Dev build).** At site 4 (planecrashPos14) a
start fast-forwarded at x10 has 113 spawned trees (`TreeHealth`) and 398
`CullingGridRenderer` at control; x1 and x3 have 127 and 433, vanilla's
New Game 127 (T-0533 round 5); x6 122 / 420. Site 5: x10 65 trees, x1 79.
Holding x1 after the skip until `MainSceneGreebles` and
`MainSceneWorldStorySpots` were loaded (4.1 s), then x10, still gave 113:
the scene order is not the cause, the frames are. The player's place at
control at x10 is 0.8 cm (site 4) and 3.5 cm (site 6) off vanilla's, with
`prevVelocity` 0.001 against 3.15 at site 6; at x1 within 1 mm and 3.14
at both sites. x3 (one start, site 4, no `prevVelocity` read): 127 / 433
and the place within 2 mm (891.7284 against 891.730). So Game/NewGameStart runs x3 since T-0790 (control ~9.5 s from the
title instead of ~6.5, EXPO off).
**What it is: how far the opening's long frames move the game** (live,
PR 60 tester round 4, 2026-12-17). The scene-load frames are long
(0.7-1.0 s real); vanilla moves the game min(real, 0.3333) on each. A
forward whose frame cap is 0.1667 / k (the old step) gives 113 trees at
site 8 at x1.1, x2 and x3 (vanilla 178, 174-182), and so does x0.9 with
no cap (each frame moves 0.9 of its length) and every
`Time.captureFramerate` (1/N a frame); plain x1 matches. With the cap at
the game's own `maximumDeltaTime` (0.3333 in a fresh process) over k, x3
gives 176 / 176 and x1.1 179 / 179 (CullingGridRenderer 412-415 against
416, greeble slots 512 = vanilla), site 5 79 / 80, site 4 127 in 10 of 10
starts. Faster still loses trees: x4 174, x5 172, x10 156-159. After a
save load (cap 9) the start at x3 gave 176 / 176 against vanilla's 185 /
180 (n 2; T-0832). Site 5's greeble slot sum stays 498 against vanilla's
1198-1242 at x3 with either cap, 1198 with a capture rate (T-0831).
**The way in spawns what the camera passes** (live + IL, PR 60 tester,
2026-12-17, T-0831). At site 5 FastForward 1 gives vanilla's 1198 slots
and x3 498: at x3 21 zones (`Greeble_ferns` x11, `Greeble_BushesSmall`
x7, `Greeble_CliffRocks 31` / `32`, `Greeble_LakePlants`; 265-492 m from
the start, along the way in) never get an instances array. IL:
`GreebleZone.instances` is written only in `Spawn` (newarr of
`InstanceCount`), `SpawnAll` and `OnDestroy`, never cleared by `Despawn`;
`Spawn` runs from `MainThreadRefresh` when `nextVisible !=
currentlyVisible`, and `nextVisible` is set by `ThreadedRefresh` on a
background thread from `GreeblePlugin.GetCameraPosition()` against the
zone's `Radius` / `Size` and `ToggleDistance x TheForestQualitySettings.
DrawDistanceGreebleRatio`. So a zone the camera passed keeps its array,
and a forward that moves the camera further per look of that thread
would skip one (the reading, not seen live: x1 gives vanilla's 1198). At control the visible zones (27) and drawn instances (320)
were vanilla's. After a save load x3 gave 176 trees at site 8 (5 of 5)
against vanilla's 179-185 (n 5; T-0832). ForestOverlay runs x1 until the
plane is down since (`NewGameStart.FlightRate`): trees after a load 179-180
(PR 64 round 6), but site 5's slots stayed 498. Those zones spawn just
after the plane is down: x1 for 0.1 s more gave 498, 0.25 s 1192, 0.5 s
and more 1198 (round 8, n 1 each), so x1 runs 0.5 s past it
(`FlightExtra`, T-0838).

**The in-game loading screen has readers** (IL, 2026-12-09).
`HudGui.Loading._cam` is `HudGui/HUD_Ngui/LoadCam` (a camera that covers
the screen black with the logo; `LoadSave.Activation` turns it on and
off). `lb_BirdController.Update` returns while it is active, and
`StartBirdsRoutine`, `mutantController.restartEnemiesFromPauseMenu` and
`CaveTriggers.CaveDoorRoutine` read it too: holding it up past a load
changes the game. The title's own loading screen is
`TitleSceneMain/Loading` (LoadAsync).

**The two loading screens of a new game** (IL + bridge, 2026-12-19, T-0949;
trees, rects and shots: tasks/notes/T-0949-loading-research.md). Title:
`TitleSceneMain/Loading` (`LoadAsync`, inactive until New Game; its `Start`
destroys the title menu and it lives on through the scene load). In game:
`HudGui/HUD_Ngui/LoadCam`. Both hold the same logo block under
`LoadingProgress`: a black `Hud` / `FlatWhite` sprite as backdrop, and a
`UIPanel` "Panel - Mask" with `Clipping.TextureMask`, clip texture
`Loading_Logo_Full white` (369x160), holding a grey backing sprite and the
UITexture "Sprite - Progress" (`Loading_Progress`, 409x169, yellow). The
logo is 386 x 163 px in the middle of a 1920x1080 screen. The reveal is
`TheForest.UI.LoadingProgress.Update` sliding that texture's local x from
-520 to 0 by the static `LoadingProgress.Progress`, eased over ~17 Updates:
no fill amount, shader value or animation. `Progress` is `async.progress x
0.5` on the title screen (it stops at 0.45: "FOR" lit) and 0.6 + step / 5
x 0.4 in `LoadSave.Activation` (0.68, 0.92, 1). At Progress 0 only the F's
stem is lit. The title screen adds LOADING (Montserrat-Medium, pulsing
`TweenAlpha`) and a hint (`HintText`: one of the first 10 of 11 texts, on
the `Hint_Splash` texture); LoadCam's `LoadingHolder` (LOADING) is off in a
new game, so it shows the logo alone. Both cameras are perspective (fov
60) on UI roots that fit the height. `Loading_Progress` and
`Loading_Logo_Full white` stay loaded in game (the same objects, found by
`Resources.FindObjectsOfTypeAll`); `Hint_Splash` unloads with the title.
A vanilla new game here: title screen from the first frame (never black,
mean brightness 2.6-3.5 of 255) to 2.8 s, with one ~1.7 s frame at the
end; LoadCam 2.8-3.7 s; black to 4.4 s; then the plane fades in.

**The opening's black is an IMGUI fade** (IL + bridge, 2026-12-19, T-0949;
tasks/notes/T-0949-gap.md). `planecrash_ANIM_crash/CutSceneController` has a
second PlayMaker FSM, `cameraFadeFSM` (`wait`, `camOn`, `camOff`): `camOff`
is `CameraFadeOut` (black, alpha 1, time 0) and `camOn` `CameraFadeIn` over
the FSM's `time` (game time). Their `OnGUI` draws a full-screen texture in
`GUI.color`, called by the scene's `PlayMakerGUI` (`TriggerCutScene.PMGui`,
off after the opening; `useGUILayout = enableGUILayout`, False; never sets
`GUI.depth`). It is black from the plane's first frame for ~4.7 s at the
start's x3, over everything a camera draws (the game's loading camera too:
vanilla's black 3.75-4.4 s). It covers another script's IMGUI only while
that script's `useGUILayout` is off (gotcha 134).

**No input state is held while loading** (IL + bridge, 2026-12-19, T-0949).
`Input.SetState(Locked, true)` has one caller, the Timmy pickup; the
loading screens, the plane and the wake-up run with `World` on (the
Default Rewired map). Input is stopped by components: in the plane and the
wake-up `LocalPlayer.Inventory.enabled` and `FpCharacter.enabled` are
false (Esc, the inventory key, W, crouch, run do nothing; Jump / Skip
skips the plane, `TriggerCutScene.Update`). During the in-game loading
screen the inventory component is enabled (`CurrentView` Loading), so
**Esc opens the pause menu behind the loading screen and the load hangs at
timeScale 0** - in vanilla too, where more Esc presses did not close it
(`HudGui.TogglePauseMenu(false)` does). `Locked` makes `ForceRefreshState`
turn every Rewired map category off: live it blocks W, Run, Esc, the
inventory key, Jump and Crouch, and it outranks Menu and World.
`Input.GetKeyDown(KeyCode)` and `GetMouseButtonDown` read `UnityEngine.Input`
and are outside it.

**FMOD's master channel group is free** (live members, 2026-12-09).
`FMOD_StudioSystem.instance.LowLevelSystem.getMasterChannelGroup` ->
`ChannelGroup.setMute(bool)` mutes everything; the game never mutes it
(Assembly-CSharp only fades buses: `PlayerPreferences.Update`
`setFaderLevel`), so a mute is not fought.

**The shine on pickups runs on real time** (IL and live, tester-1, 2026-12-30, T-2808):
`SheenTimeManager.Update`, one object in the world and the only writer, sets the global shader
float `_SheenTime` = `Time.unscaledTime / 20`. Also on real time in the world, by the IL, not seen
moving: `UnscaledTimeParticle`, `MaterialTween`, `AutoMoveAndRotate` with `ignoreTimescale`, the fade of `WallChunkLods`.

**The control frame** (IL). It is the end of
`TriggerCutScene.startPlayerInPlane`, which `CleanUp` starts. The routine
yields while animator layer 2's state is tagged `getup`. Then it turns
`weaponRight` on, calls `UnLockView`, sets `FpCharacter.enabled = true`,
`allowFallDamage`, `useRootMotion = false` and `CanJump = true`, turns
`Inventory` on with `CurrentView = World`, and turns `bodyCollisionGo` on.

**The start values** (IL). `PlayerStats.setupFirstDayConditions` is
called only by `startPlayerInPlane`: on its first frame and again about
1.5 s later. It sets:

- `Health` = `HealthTarget` = 28
- `Energy` 11
- `Fullness` 0, `Starvation` 0
- `StarvationCurrentDuration` = 2 x `StarvationSettings.Duration`
- `Thirst` 0.35
- `IsBloody`, and the bloody skin variation

It does not set `Stamina`. `startPlayerInPlane` sets `TimeOfDay` to 302
again in single player and holds `PlayerPreferences.Fov` at 76 while the
player stands up; `resetFov` puts it back.

**Read at and after control** (bridge): Health 28, Energy 10, Stamina 10,
Fullness 0.19, Thirst 0.35-0.38, Starvation rising from 0,
`StarvationCurrentDuration` 4, `Clock.Day` 0, Fov back at the preference
(95), and TimeOfDay 304.2 at control + 5 s.

**What a loaded save at the same moment does differently** (IL; from
T-0468 for the second point):

- **Cannibal families** (corrected 2026-12-19, T-0792: there is no 270 s
  wait). `mutantController.skipInitialDelay` is `true` in the scene (no
  code writes it; read `True` in 80 of 80 parity samples and over the
  bridge), so `doStart` (`Start` + 2 s) never arms
  `Invoke("disableStartDelay", 270 / 100)`: on day 0 it calls
  `startSetupFamilies` unless `Clock.planecrash` is true. A save loaded
  on day 0 gets its families from that call, 2 s after its load. A new
  game is still in the plane then, and gets them from
  `TriggerCutScene.disablePlaneCrash` (the plane down) - *What moves once
  a rendered frame in the opening* below.
- **New-game-only code.** `GameSetup.IsNewGame` decides
  `GreebleZonesManager.InitProxy` (fresh instance states, or the saved
  ones through `OnDeserializedProxy`), the survival book's todo list and
  bestiary, and the coop lobby.
- **The plane axe.** A new game at control has no axe (the runner takes
  it in the plane); a save without one is given it by the load
  (`PlayerInventory.OnDeserialized`, bridge 2026-12-11; *Editing a
  running game and saving it*). The plugin's new-game start makes that
  call itself at control since T-1061 (decisions.md *Answers
  2026-12-21*; in game: owed, the task's `qa` line).

**The site is a function of the wall clock** (IL + bridge, 2026-12-11,
T-0616). `setPlanePosition`'s seed is `DateEx.ToUnixTimestamp(UtcNow)` =
`Convert.ToInt64((UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, 0,
Utc).ToLocalTime()).TotalSeconds)`: the Unix time **rounded to the
nearest second**, less the machine's UTC offset of January 1970 (0 on the
author's machine), and `Random.Range(0, 12)` right after it is the
stream's first draw. Unity 5.6's stream (live: `Random.state` two draws
after `seed = 1765000000` and `seed = 1`, and the float `Range`): seed
`x = s`, `y = 1812433253 * x + 1`, `z = 1812433253 * y + 1`, `w =
1812433253 * z + 1` (uint32); a draw is `t = x ^ (x << 11); x = y; y = z;
z = w; w = w ^ (w >> 19) ^ t ^ (t >> 8)`; the int `Range(0, n)` is
`w % n` (the float one `max - (w & 0x7FFFFF) / 8388607 * (max - min)`).
Six vanilla Normal games in a row drew sites 7, 10, 9, 8, 6, 4 - each the
formula's site for the second the plane began (`UtcNow.Ticks` read within
0.4 s after it; chance 1 in 12^6). So a vanilla site is fixed by the
second of the New Game's first plane frame: every site comes up
(7,048-7,301 seconds each in a day's 86,400), consecutive seconds give
unrelated sites, and a driver that knows the click-to-plane time can aim
for one.

**`Scene.FinishGameLoad` in a new game** (bridge, 2026-12-11). False on
the plane's first frames (`timeSinceLevelLoad` 0.95-1.03, `Clock.
planecrash` already true), true by 1.69: `LoadSave.Activation` ends about
half a second into the plane, long before control.

**The clock at control** (IL + bridge, 2026-12-11, T-0616; `tsl` =
`Time.timeSinceLevelLoad`, frame-dense bridge reads). In vanilla at 1x
with the skip pressed 0.4 s after the plane began (three games):
`planecrash` false at tsl 4.3-4.6, TimeOfDay back to 302 at 5.9-6.5 (the
wake-up's reset: `startPlayerInPlane` waits 0.5 s, calls
`disablePlaneCrash`, waits 1 s, then sets 302), control at tsl
16.45-16.46 with **TimeOfDay 303.37-303.40** (0.13 a second for the 10.6 s
from the reset: waits of 0.5 s and 1.3 s, then the `getup` animation).
With the skip 3 s later control came at tsl 19.48 - the game clock moves
with the skip - but TimeOfDay was 303.39 again: the reset makes it
independent of when the skip is pressed. The first-day stats after
control were the same in every game, fast-forwarded or not (Health 28,
Energy 10, Fullness 0.19, Stamina 10, Thirst 0.35 rising 0.00036 a
second), and so was the place (site 4: (891.74, 100.12, 349.76), yaw
290.18; site 7: (817.92, 91.26, 620.59), yaw 121.14).

**At `timeScale` 10 a long frame is up to 3.33 s of game time.** Unity
caps the frame's real length at `Time.maximumDeltaTime` (0.3333) and then
scales it, so the cap in game time is 0.3333 x timeScale. The frames
around `disablePlaneCrash` and the wake-up's reset are long (0.7-1.0 s
real seen), and every pending wait overshoots by what is left of such a
frame. Measured: ForestOverlay's start (x10 from the skip, v0.24.455,
five starts, from the title and from in game) reached control at tsl
24.0-25.8 with TimeOfDay 304.31-304.40; a vanilla game with only
`Time.timeScale = 10` set over the bridge after the skip: tsl 27.4,
TimeOfDay 304.47. That is 7.5-11 s more on every clock that runs from the
level load (timers stamped with `Time.time`) and 0.9-1.1 degrees of
TimeOfDay (7-8.5 s of
day) that no vanilla skip timing gives. With x10 switched on only after
the reset: tsl 14.3-16.7, TimeOfDay 303.13-303.45 (one x10 frame apart).
With x10 from the skip and `Time.maximumDeltaTime` 0.03333 (a tenth) for
as long: control at tsl 16.6-16.9, TimeOfDay 303.45-303.49, in the same
2.4 s of real time - the long frames are not sped up either way.

**`Time.maximumDeltaTime` is not one value in this game** (IL + bridge,
2026-12-12, T-0623). It reads 0.3333 at the title and in a new game of a
process that has not loaded a save. `LevelLoader.Load` and
`JSONLevelLoader.Load` set `Time.fixedDeltaTime = 9` for the load and put
the old value back (IL); Unity raises `maximumDeltaTime` to at least
`fixedDeltaTime` and never lowers it again, so from the first save load on
it reads **9** - back at the title and in every later new game too (read
after Slot 1's load and after four new games started from it). No managed
code writes `maximumDeltaTime` itself (no `set_maximumDeltaTime` caller in
any game assembly). Unity also refuses a value below `fixedDeltaTime`:
`set ... maximumDeltaTime 0.005` read back 0.0167 (`fixedDeltaTime` is
1/60; `PlayerPreferences.SetLowQualityPhysics` makes it 1/30). So at
`timeScale` 10 a frame cannot be held under 0.167 s of game time.

**Vanilla with the skip on the plane's first frame** (bridge, 2026-12-12;
the 16.45 above had the skip 0.4 s after the plane began). A New Game
through the title's own calls at 1x with only the Skip button-down fed
from the plane's first frame (frame-dense reads, two games): control at
tsl 16.06 and 16.11, TimeOfDay 303.380 and 303.384. ForestOverlay's start
at `FastForward` 1 (the same skip, the cover and the mute, no
fast-forward; the control line's own read, one frame after): tsl 16.14,
16.16, 16.10 with TimeOfDay 303.39, 303.38, 303.38 where
`maximumDeltaTime` was 0.3333, and 16.05, 16.11 / 303.38, 303.38 where it
was 9 - the cap makes no visible difference at 1x.

**The fast-forward with the frame cap** (bridge, 2026-12-12, T-0623: x10
from the skip, `maximumDeltaTime` = step / 10 until control, then back to
what it was; sites 4 and 7, from the title and from in game):

| Most game time a frame moves | tsl at control | TimeOfDay at control | Skip to control, real |
|---|---|---|---|
| 0.3333 s (cap 0.0333), 10 starts | 16.32-16.70 | 303.44-303.47 | 2.5-2.6 s |
| 0.1667 s (cap 0.0167, Unity's floor), 26 starts | 16.23-16.55 | 303.41-303.43 | 2.6-3.0 s |
| 1x, the same skip (above) | 16.05-16.16 | 303.38-303.39 | 15.2 s |

What is left over vanilla (0.1-0.5 s of clock, 0.03-0.04 degrees = 0.25 s
of day) is the x10 frame step itself: a per-frame read of one start showed
most frames moving the game 0.05 s (5 ms real), 26 of 239 over 0.10 s and
12 at the cap, where a 1x frame moves 0.004 s; every wait and animator
transition ends up to one such step late. Seeing control in the frame the
game gives it (LateUpdate instead of the next Update) changed nothing
measurable (5 starts each way: 16.31 / 303.416 against 16.34 / 303.412 on
average). Place, Health 28 and Energy 10 are the same on every start.
Esc during the fast-forward does not open the pause menu (`timeScale`
stayed 10, the start went on to control); the pause menu forced open
(`HudGui.TogglePauseMenu(true)`) sets `timeScale` 0.

**What moves once a rendered frame in the opening** (IL + bridge,
2026-12-19, T-0792 / T-0791; `tasks/notes/T-0533.md` Round 6). Two
results of the opening depend on the game time one frame covers, so in
vanilla on the frame rate and under a fast-forward on the frame rate
divided by the time scale:

- **The sizes of the first cannibal families.** `disablePlaneCrash`
  calls `startSetupFamilies`; `updateSpawns` waits 3 x 1 s and makes six
  skinny spawners (`allSkinnySpawns.Count` 0 -> 6 at tsl 7.9-8.4, the
  plane down at 4.4-5.0), all asleep at control. Each family's size is
  `mutantController.setupSkinnySpawn` (day < 6): `amount_female_skinny =
  Random.Range(0, 2)`; when 0 `amount_male_skinny = 2`, else
  `Random.Range(1, 3)`; `leader = Random.value > 0.1 && male > 0` - 2
  members (p 0.75) or 3 (p 0.25), 12-18 over the six. Proved live:
  `Random.seed` set to 12 seeds, the method called the next frame, the
  fields read - all 12 what the stream above gives 6 draws in. The
  global stream at that moment is not clock-random: greeble zones
  reseed it as they spawn (`GreebleZone.Spawn` / `SpawnIndex`,
  `GreebleLayer.InstantiateGreeble`: `Random.seed` = the zone's position
  sum + `RandomSeed`, a small int), the zones around the wake-up place
  spawn at tsl 5.7-6.6 with a reseed every frame, and nothing reseeds
  from the last of them to control; the stream then moves 2 draws a
  rendered frame (87-95 % of frames; 14-46 in a frame that makes a
  spawner). Site 4, the last seed 1325 in every start; the stream
  position over the six setups: vanilla at 243 fps 908-1209 and
  910-1189, capped to 144 fps 433-661, to 60 fps 153-334; ForestOverlay's
  x3 at 234 fps 277-482 and 285-467; x1 held through the setup, then x3,
  905-1291 and 902-1224. Counts inside one window still differ start to
  start (12-16 seen).
- **The player's place at control.** `startPlayerInPlane` puts the body
  on the plane's `standUpId`, sets `playerAnimatorControl.useRootMotion`
  and plays the get-up (layer 2, tag `getup`); control is the frame that
  state ends. The animation carries the body about 0.7 m in the last 3 s
  of game time (site 6: x 442.05 -> 441.31, still from 0.4 s before
  control), and where it stops depends on the frame length. Site 6, x at
  control, vanilla: 441.2925-441.3004 uncapped (243 fps and up, 5
  starts), 441.3057 capped to 144 fps, 441.3166 at 85, 441.3325 and
  441.3340 at 60 - 3.9 cm from frame rate alone. ForestOverlay's x3 at
  234 fps: 441.3032-441.3134 (5 starts); capped to 60 fps 441.3325 and
  441.3344. Site 8 the same way: z 414.9890-414.9995 uncapped,
  415.0083 at 144 fps, 415.0373 and 415.0382 at 60; x3 415.0161-415.0258.
  These are the two sites where the body is still sliding at control
  (`FirstPersonCharacter.prevVelocity` 2.4-3.1 there, 0.01 at the other
  ten); elsewhere the place does not move with the frame rate (site 10:
  z 1056.321-1056.327 on every start, capped or not; x3 within 0.2-3.3
  mm of vanilla at the ten other sites).
  `Application.targetFrameRate` set at the title did not hold through
  the level load (as many frames from the plane to control as without
  it); set after the load it holds (-1 as found).

### A Creative new game (IL + bridge, 2026-12-13, T-0695)

**What the menu's button does** (IL; the button's wiring read live).
New Game's difficulty panel (`TitleSceneMain/TitleScreen/Menu/Panel - SP
NewGame Difficulty/SubTween`) holds `Button - New Game - Creative`; its
one `UIButton.onClick` is `TitleScreen.OnNewCreativeGame` (live). That
method is two calls: `GameSetup.SetGameType(GameTypes.Creative)` (2), then
`OnNewGame(DifficultyModes.Peaceful)` (0). The Peaceful / Normal / Hard /
Hard Survival buttons call `OnNewGame(0 / 1 / 2 / 3)` alone and write no
game type: they rely on `TitleScreen.Awake`, which sets `Init` New, `Game`
Standard and `Difficulty` Normal each time the title loads
(`MenuMain.OnExitMenu` writes Init New and Standard too, before it loads
`TitleSceneLoader`). `OnNewGame(d)` is `SetDifficulty(d)`,
`SetInitType(New)` and, in single player, `PlaneCrashAudioState.Spawn()`,
`LoadSave.ShouldLoad = false`, `MyLoader.SetActive(true)` (the load of
`ForestMain_v08`) and the menu root off. So a Creative new game differs
from a Peaceful one by one static, `GameSetup.Game`: the same scene, the
same loader, the same plane. `SetGameType` is `Game = value` plus a
`TfEvent.GameTypeSet` publish that nothing in Assembly-CSharp subscribes
to.

**The unlock is in the menu only** (IL + live). The Creative button's
child `StoryCompletedTester` (`PlayerCompletedStoryTester`, run on enable
by an `OnEnableProxy`) invokes `_notCompletedCallback` when
`TheForest.Player.AccountInfo.StoryCompleted` is false: two persistent
`GameObject.SetActive` calls, on the Peaceful and the Creative button
(their arguments were not read); `_completedCallback` is empty.
`OnNewCreativeGame` checks nothing itself. On the author's account
`StoryCompleted` read True and both buttons `activeSelf`. Not seen: an
account that has not finished the story.

**Where the mode is applied** (IL + live). `LoadSave.Activation` step 4
("Initalize Game Mode", not on a client): when
`Prefabs.Instance.GameModePrefabs[(int)GameSetup.Game]` or
`GameModeStarter.Prefab` exists it instantiates that, else it waits 0.5 s.
Live the array is `[0]` null, `[1]` `GameMode_Mod`, `[2]`
`GameMode_Creative`, and `GameModeStarter.Prefab` null.
`GameMode_Creative.Awake` -> `RestoreSettings` sets `Cheats.NoSurvival`,
`Creative`, `GodMode` and `InfiniteEnergy`; its `OnDestroy` clears the
four. Live: `GodMode` False 2.3 s after the click (still loading), True at
the first read with `Clock.planecrash` true (3.3 s), and
`GameMode_Creative(Clone)` in the scene. The plugin's activation timing
had the `0.5 s wait` step (524 ms) in the Normal start and not in the
Creative ones (`Activation` 2.43 / 2.57 s against 2.76 s): a Creative new
game reaches the plane about half a second sooner (so its
`timeSinceLevelLoad` at control should be that much lower than a Standard
game's: inferred, not measured).

**Where the mode is read back** (IL). `GameSetup.IsCreativeGame` is `Game
== 2`; ForestOverlay's report reads that property
(`Game/RunIntegrity.IsCreative`; `Describe` gave "Peaceful, Creative"
live), and in Creative `PlayerPreferences.AllowEnemiesCreative`
(`RunIntegrity.AllowEnemiesCreative`, T-0708; read False over the bridge
below - whether it is a field or a property was not noted, so the plugin
takes either). Its readers: `Cheats.NoEnemies` (`NoEnemiesInternal`, or Peaceful
outside Creative, or Creative with `PlayerPreferences.AllowEnemiesCreative`
off), `mutantController.RefreshMaxActiveMutants`, `MenuOptions` (`OnEnable`,
`OnChangePreset`, `CopySettingsFromGUI`: the enemies option),
`SaveSlotUtils.SaveGameDifficulty` and `LevelSerializer.Checkpoint` (the
save's name "Creative"). `GameSetup.Game` itself is read by
`LoadSave.Activation` (the prefab above), the debug console and the
dedicated server; `IsStandardGame` by nothing. `Cheats.Creative` is read
by `Craft_Structure.Update` / `AddIngredient` / `AddIngrendient_Actual`
(building takes no items), `Cheats.NoSurvival` by `PlayerStats.Update`.
None of these readers is inventory, plane-crash or opening code.

**Proved live** (v0.24.460 Dev, one process, bridge calls; three Creative
new games and a Normal one between them):

1. Title, `TitleScreen.OnSinglePlayer` then `OnNewCreativeGame`: at once
   `Game` Creative, `Difficulty` Peaceful, `Init` New, `LoadSave.ShouldLoad`
   False; then `ForestMain_v08`, the player in the plane with PRESS SPACE
   TO SKIP (shot `tasks/notes/shots/2026-12-13-T-0695-creative-plane.jpg`),
   `IsNewGame` True, the four cheats True, `Cheats.NoEnemies` True
   (`AllowEnemiesCreative` False here). Jump skipped the opening; control
   at site 7, (817.92, 91.26, 620.59), yaw 121.14 - where a Normal game
   stands at that site.
2. `MenuMain.OnExitMenu` from that game: `Game` Standard and `GodMode`
   False on the next frame; at the title Standard / Normal / New, the four
   cheats False, no `GameMode_Creative`. Then the three calls a tool would
   make - `GameSetup.SetGameType(Creative)`, `OnSinglePlayer`,
   `OnNewGame(Peaceful)`: the plane between 2.3 and 3.3 s later, the same
   Creative state, control at site 6, (441.29, 71.94, 643.14), yaw
   240.64.
3. Exit again, `OnSinglePlayer` + `OnNewGame(Normal)` with no game type
   write: Standard, Normal, the cheats False, no mode object, `Describe`
   "Normal".
4. Exit again, the three calls of 2, Jump at the plane and
   `Time.timeScale` 10: control within 3 s, the same Creative state (site
   2, (-928.33, 133.5, 999.7), yaw 31.05).

| At control | Creative (3 games) | Normal (1 game) |
|---|---|---|
| `GameSetup.Game` / `Difficulty` / `Init` | Creative / Peaceful / New | Standard / Normal / New |
| `Cheats` GodMode, InfiniteEnergy, NoSurvival, Creative | True | False |
| `Cheats.NoEnemies` | True | False |
| Health / Energy / Stamina / Fullness | 100 / 100 / 100 / 1 | 28 / 10 / 10 / 0.19 |
| `Stats.IsBloody`, `Clock.Day` | True, 0 | True, 0 |
| `Inventory._possessedItems` | 4: ids 48, 74, 122, 302 | the same 4 |
| `mutantController.currentMaxActiveMutants` | 0 | 15 |
| `mutantAI` objects | 0 | not read |

So Creative changes nothing in the opening, the site pick, the inventory
or where the player stands; the first-day stats (`setupFirstDayConditions`:
Health 28 and so on) do not show because the mode's cheats hold the stats
full, and no enemy is active while `AllowEnemiesCreative` is off.

**The minimal start from code.** At the title, after its `Awake` (a game
type written earlier is overwritten: `Awake` and `OnExitMenu` both write
Standard): `GameSetup.SetGameType(Creative)`, `TitleScreen.OnSinglePlayer()`,
`TitleScreen.OnNewGame(Peaceful)` - or `OnNewCreativeGame()` for the first
and third. Nothing else has to be set: the mode object, its cheats, the
enemies and the free building all follow from that static at Activation
step 4. What a start must not do is clear the mode's cheats after step 4
(clearing them before the click is harmless), or skip the title's own exit
on the way out of a Creative game (`GameMode_Creative.OnDestroy` is what
puts them back).

Not tested: Creative over another difficulty (`SetGameType(Creative)` +
`OnNewGame(Normal)` - the menu cannot make one, and a save of it would be
named "Creative" and load back Peaceful), `AllowEnemiesCreative` on,
multiplayer (`Button - New Game - Creative` exists under `Panel - MP
NewGame Difficulty` too).

**A vanilla New Game by real input, 68 games** (the parity sampler,
2026-12-16 / 17, T-0533 round 5; `scripts/parity-drive.py` P12; PC with the
RAM's EXPO profile off since its boot of 2026-12-16 02:52 UTC - the real
times below are that setup's). The title's rows in a 1920x1080 frame:
SINGLE PLAYER (300, 487), then NEW GAME (240, 487) above CONTINUE, then
the difficulty list NORMAL / HARD / HARD SURVIVAL / PEACEFUL / CREATIVE at
y 492 / 533 / 574 / 615 / 657 (x 93 up; each checked by its hover
highlight). From the difficulty click `Clock.planecrash` turns true
4.6-4.8 s later on a fresh launch and 4.4-4.5 s later in a later game of
the process (the click's own 0.75 s of hover and press included), steady
enough to choose the second: all 68 planes began on the aimed second and
every one drew `site_for_second`'s site (40 fresh starts over the 12
sites, 28 more on sites 0 and 4, Hard and Hard Survival, and second games
after a reset or a death). With Space tapped every 50 ms from the click,
control came 15.3-15.5 s after the plane at `Time.timeSinceLevelLoad`
16.45-16.57 and TimeOfDay 303.369-303.396 (40 Normal starts; the same
after a reset, a first death or a game over).

**The first seconds of a vanilla new game are not at the site** (the
sampler's 1 s records and scene events before control, 40 of 40 vanilla
P12a samples of round 5; real time on that PC). From the frame the main
scene is in, the player is at (326.36, 44.67, 1230.52) - whatever the
site - in every record up to 2.0-3.2 s; the first record in the wreck at
the crash site is at 3.2-4.0 s. The two additive scenes load at 3.4-3.7 s
(`scene_loaded MainSceneGreebles`, then `MainSceneWorldStorySpots`): in
39 samples before the first record at the site, in 1 just after it. The
`planecrash` event comes about 0.1 s after the scene, so the plane has
begun while the player is still at that first place.

## The plane wreck across an in-place restore (bridge + IL, 2026-09-24)

`PlaneCrashController.OnDeserialized` does `Invoke("setupCrashedPlane",
0.3)`; `loadCrashPlane` instantiates `savedHullPrefab` at `savePos` into
`spawnedHullPrefab` - it never destroys the previous one. A load starts
from none; every in-place restore added one more root `Hull(Clone)` (three
after two restores), each with its own copy of every wreck pickup - the
growing `Axe Plane xN` in the "not at capture" line. The roots have no
save identifier. v0.24.14 destroys every root named like the current
`spawnedHullPrefab` except that one, 1.5 s after an in-place restore.

Until then (bridge, 2026-09-25, Slot 1, plane axe taken): both wrecks'
`Axe_Plane_High` are **active**; both go inactive about 1 s later (what
hides a taken wreck pickup is unchecked), then the old wreck is
destroyed. Nothing is left, but a pickup listing in that window reads
`Axe Plane x2` - since v0.24.63 the "not at capture" listing waits for
the wreck clear.

**The new wreck clears its crash path again** (bridge + IL, 2026-10-07,
v0.24.251, T-0148): `Hull(Clone)/PlaneReal/Hull` carries `CrashClearing`
(Radius 15, Length 70, PreferBurning false); its `Start` calls `OnCrash`:
`FindObjectsOfType<LOD_Base>()` over the world, `Destroy` of every
`LOD_Base` within Radius of 5 steps along the path (or `Burn()` with
PreferBurning), and `NeoGrassCutter.Cut` per step (firstpass: one
`TerrainData.SetDetailLayer` per grass cell per detail prototype).
`OnCrash` is otherwise called only by `TriggerCutScene` (the opening).
Cost: `call ... CrashClearing.OnCrash` on the live wreck 191-195 ms every
time; the game profiler (`*::Start` hooked) showed `CrashClearing.Start`
max 195 ms, once per restore - the second of the two hitches after a spot
restart. A repeat finds nothing of the scene's own trees (`LOD_Base`
within 100 m stayed 407 across a repeat); what it does find is pooled
greeble plants spawned near the player since (`Pooling/Pool_Greebles/
Chicory(Clone)004`: 415 -> 407 on the first repeat after a teleport
there) - their `LOD_Base` destroyed on a pooled object.
- **Signatures** (ilscan `type CrashClearing`, 2026-10-08): `void Start()`,
  `void OnCrash()`, private `int GetStepCount()`, private `Vector3
  GetPosition(float progress)`; fields `Radius`, `Length`, `PreferBurning`.
  `LOD_Base.Burn()` returns `bool`.
- **Where the time goes** (bridge, 2026-10-08, Slot 1 at the wreck):
  `OnCrash` 161-167 ms; `call static:NeoGrassCutter Cut <step> 15 false`
  at each of the 5 steps 27-30 ms (~140 ms); so the `LOD_Base` search and
  removal ~25 ms (`LOD_Base` 30825 objects).
- **The grass only ever goes down:** in Assembly-CSharp-firstpass
  (decompiled) the only `SetDetailLayer` calls are `NeoGrassCutter.Edit`'s;
  in Assembly-CSharp only the `GrassCut*` / `GrassCutter` debug scripts
  (Space key) call it, and `NeoGrassCutter.Grow` only
  `DebugConsole._growgrass`. A cut repeated at the same place writes 0
  over 0.

## The frames of an in-place restore (bridge, 2026-10-07, v0.24.251, T-0148)

Measured with one `get static:UnityEngine.Time realtimeSinceStartup` a
frame after `call ..._modules[practice].BridgeRestart <id>` (maks's Labskip
Jumping Section, Slot 1, 1366x768 and 2560x1440 alike): the start frame
~70 ms, ~22 short frames (the restore's waits before LoadNow), LoadNow's frames
150 + 170 ms, 33 ms (streaming back), **216 ms** (the continuation: every
keeper), 7 short frames, **209 ms** (the new wreck's `Start`s: the crash
clearing and its nav cut). The two bold frames are the two `Load timing:
hitch` lines (205 / 204 ms in the log; the author's longer session:
~380 / ~255).
- Each `FindObjectOfType` / `FindObjectsOfType` walks the scene: 20-25 ms
  in ForestMain whatever the type (`type <T>` timings; `CoopTreeId` 8628
  objects 37-41 ms, `LOD_Trees` 12570 55 ms); in a large base 16-18 ms for a
  type with few (PC, 2026-12-27). A script's `Awake` comes before any search
  gives it, so `Game/WakeNotes` lists them without one (T-2616). In the continuation:
  NatureKeeper 93 ms (the tree manager twice, `TreeLodGrid`, every
  `CoopTreeId`), Megan's `setupGirlMutant` 25, the `ElevatorSystem`s 24,
  the nature guide's `TickOffSystem` 26 - 168 of the 216 ms; in the start
  frame the to-do list's `SurvivalBookTodo` 24 and Megan again 25.
- Between two in-place restores in the lab every one of those objects is
  the same instance (handles unchanged: both `ElevatorSystem`s,
  `girlTransformPrefab1`, `MassDestructionSaveManager`, the player's
  `TickOff` / `TodoList`, both `TreeLodGrid`s - `AiMaster` and `LOD
  Manager`); a restart from the surface reloads the endgame scenes and the
  elevators are new objects. All 8628 `CoopTreeId` are active, in a cave
  too (`type ... all` = the active count); no game code instantiates one
  or adds the component (ilscan `refs CoopTreeId`), and the game keeps the
  list once itself (`CoopPlayerCallbacks.AllTrees`: `FindObjectsOfType
  <CoopTreeId>` ordered by Id, cached in `_allTrees`;
  `MassDestructionSaveManager` builds an Id dictionary the same way).
- `TheForest.Utils.Scene.GreebleZonesManager` is the
  `MassDestructionSaveManager` GameObject (same handle).

## Blood on the player (bridge + IL, 2026-09-24)

`PlayerStats.IsBloody` (a plain auto-property) set by `GotBloody()`,
which repaints the skin (`CoopPlayerVariations.UpdateSkinVariation(bloody,
mud, red, cold)`) and the weapon (`PlayerInventory.BloodyWeapon()`). The
save does not restore it. The wash is `GotCleanReal()`: `resetSkinDamage`,
`CleanWeapon`, `StopBurning`, `CloseBloodyTut`, `coveredInMud = false`,
`IsBloody = false` - it does nothing while `BuildingWarmth != 0`.
Confirmed in game through the bridge: body and axe clean (author).
v0.24.14 washes after every in-place restore (mud too).

## Greebles (IL, 2026-09-24)

Small world pickups (sticks, rocks) come from `GreebleZone`s. Positions are
**seeded**, not random per spawn: `SpawnIndex(i)` sets `Random.seed =
GetRandomSeed() + i`, where the zone seed is `GreebleZonesManager.GZData
._seed` (set once from the zone's position + `RandomSeed`; the manager is
in the save), then draws the position with `Random.Range`
(`GreebleUtility.ProceduralValue`). What can differ between spawns: the
type pick `ProceduralGreebleType(defs, AllowRegrowth && Destroyed,
Clock.ElapsedGameTime - CreationTime)` (a regrowing instance can draw a
different number of randoms), the per-instance `Destroyed` flags, and the
ground raycast. Unconfirmed which one moves a stick in game.

Live (bridge, 2026-09-25): a zone's objects come from the `Greebles`
`SpawnPool` (`GreeblePlugin.Instantiate` / `Destroy` = `Spawn` /
`Despawn`), so one object shows up at different spots over time - a
handle is not an identity, the seeded spot is. A greeble stick's
`PickUp` has `_poolManagerDespawnCreature = false`, so a normal pick-up
**destroys** it (`ClearOut`); `GreebleZone.Despawn` (zone out of range)
marks a missing or inactive instance `Destroyed` and hands the object to
`GreeblePlugin.Destroy`. Taken sticks came back after leaving and
returning (regrowth), and a teleport into a cave reset the zones.
`PickUp.OnSpawned` resets `Used` but not `_disableInsteadOfDestroy`.
So an object we once hid at a taking and the pool gave out again still has it
on; `PickupKeeper` passed such a one over until T-2634. Live (v0.24.531,
2026-12-30): a pooled mushroom hidden at its taking stays given out
(`IsSpawned` true, `_despawned` empty) while the player is away, and the game
puts up another at the place (T-2263).

**What fades out blocks its own place for a second (IL + live, 2026-12-31,
T-2274).** The pool (`PathologicalGames.SpawnPool`) tells a thing it takes
back `OnDespawned`, then reads `SpawnPool.DelayNextDisable`: set, the thing is
switched off 1 s later (a fixed wait), else at once. Only `OnDespawned` of
`TimedStippling` and `TimedStippling_Pool` (the fade-out) sets it. A
suitcase (layer 28, `TimedStippling_Pool` on its `Base`) lies on, solid, for
that second. `GreebleUtility.Spawn` casts down on `SurfaceMask | KillMask`
and gives up when the first hit is on `KillMask`; a suitcase zone's is layer
28 alone, and `ScheduledSpawn` never tries a place twice. The seed is the
same, so a zone filled again within the second meets its own old things: 0 of
8 put up. A Quick load leaves some 0.55 s. A marigold's trigger (layer 28)
can block a place too, once the flower is up. As it is switched off, a
suitcase or crate writes its mark, shuts its lid, hides the inside and shows
the trigger (`CustomActiveValueGreebleCrate.OnDisable`, IL, session 1u; the
suitcase's own class: not read). Switched on, it replays the mark; whether
that shuts a lid somebody left open meanwhile is not read (T-2275).

**The ground sticks and small rocks are random per spawn (IL + bridge,
2026-10-01).** Most loose sticks (`Stick_Greeble_0N`) and small rocks
(`Rock`, `SmallRock`) on open ground do not come from a `GreebleZone` but from
the player's own `GreebleLayer`s (`player/ControllerObjects/GreeblesRoot/
Standard`, two: 100 x 100 m in 8 x 8 cells, 30 x 30 m in 3 x 3; `Snow` / `Mud`
siblings by season). `InstantiateGreeble` calls `ProceduralSeed(worldX, worldY,
worldZ)` - **an empty method in this build** (`ret`) - then draws the type,
the offset in the cell and the rotation from whatever `Random` holds, and
casts down from 5 km. So they land somewhere new on every spawn (two launches
at the same spot gave different sticks); a map cannot place them. The zone
greebles are deterministic: `WorldDump.Greebles` (v0.24.174-176) replays
`SpawnIndex` + `GreebleUtility.Spawn` and matched the live objects to 1 cm
(plane debris, lavender, Cave 6's body piles, sticks, stalactites, spikes).
A greeble prefab can itself be an LOD placeholder (`Cave_SpikesSmall` ->
`Pool_Caves/CaveSpikesCluster1_High`, `Fern2_Loader`, `Bush07_loader`).

**Why sticks move (bridge + IL, 2026-09-25, fix list 3).** Many zones sit
on **pooled trees** (`Pooling/Pool_Trees/PineTreeMoss_High(Clone)00N/Greeb`),
not in `GreebleZonesManager`'s arrays. (Nor are at least 45 scene zones of
suitcases, mostly clothing and cave ones: their `Data.GZMid` reads 0, which is
another zone's number, so `GZData.GZ` names a wrong zone; live, 2026-12-31.
One in sight has not written what was taken: `_instancesState` read the same
before and 5 s after a take, and a new object after a capture had those same
bytes with all things standing; live, 2027-01-01.) Such a zone has no manager `GZData`:
`OnEnable` makes its own (`_seed = -1`) once, and the first `GetRandomSeed`
fixes `_seed` from the position the pool object stood at **then**
(`(int)x + (int)y + (int)z + RandomSeed`). It is never reset, so the pool
object carries its first tree's seed to every tree it later serves - and
its `_instancesState` / `InstanceData.Destroyed` too (`OnDisable` ->
`Despawn` marks missing or inactive instances destroyed, 255). Which pool
object serves a tree depends on the order trees spawn, so leaving and
coming back re-rolls the sticks / rocks around it: the same tree at
(501.23, 76.37, 90.3) had seed 11525 on `(Clone)002` and 11680 on
`(Clone)001`, three different stick layouts in three visits, the captured
sticks inactive. With `AllowRegrowth = false` a taken stick's `Destroyed`
index follows the pool object to another tree. Vanilla behaviour, not the
restore's; a restore only makes it visible. Positions: `SpawnIndex(i)`,
`Random.seed = seed + i`, sphere point (x, z) within `Radius`, ray down
from `TransformPoint`.

## Cave wooden panels (IL, v0.24.2)

A panel is `BreakWoodSimple`: `int Health`; `Hit(damage)` subtracts and at
`<= 0` calls `CutDown` (in multiplayer it sends `BreakPlank` with the
panel's index instead). `CutDown` plays `breakEvent` once, activates the
three pieces `Cut1..3`, unparents them, pushes each with a random force of
30-100 per axis, and **Destroys the panel**. `Explosion()` is
`Hit(Health)`. Every panel but 36 (T-1090, *A cannibal as a replay sees
it*) is in the scene-authored array
`CoopWoodPlanks.Instance.Planks` (`Awake` only sets `Instance`; multiplayer
syncs broken ones through `CoopWeatherProxy.BreakableWallsChanged`, a
`CutDown` per index). An in-place restore leaves `Health` alone (runner
maks: axe clips wore a panel down over restores until it broke), and a
destroyed scene object cannot come back through the serializer.
`Game/PanelKeeper`: the capture writes every live panel's health by
position (`panels` header; the 36 panels the list leaves out too, T-1090,
*A cannibal as a replay sees it*); while armed a prefix on `CutDown` copies the
intact panel under an inactive holder (so the copy does not wake) before
the game breaks it; an in-place restore sets the health back and moves a
kept copy into place (and into `Planks`), deleting the flying pieces. A
load restore only sets health. Whether panels carry a `UniqueIdentifier`
is unknown. Health restore seen acting in maks's v0.24.13 log (`7 healed`,
`7 rebuilt`), but the panels still **looked** damaged: `LocalizedHit`
(throttled to one per 0.5 s real time) turns every `Renderer` transform
under the panel within 4 m of the hit by `Euler(Random.Range(-1,1) x3)`
(ints: -1 or 0 degrees per axis) and nothing turns them back - the look is
not state, `Health` alone decides the break. v0.24.23 records the boards'
rotations at a panel's first hit and straightens them on restore.

**CutDown runs twice per break (bridge, v0.24.123; runner Tom "the panel
would not break").** A panel has two `BoxCollider`s (solid + trigger), and
`weaponInfo.OnTriggerEnter` hits each in the same physics step, so `Hit`
and `CutDown` run twice before the `Destroy` lands (Tom's log: every break
logged in pairs). The second call finds the pieces already unparented: a
copy taken then has none of its own (`Chunks` empty, `Cut1..3` on the
flying ones). Rebuilt, with those pieces deleted, its next `CutDown` threw
on `Cut1.SetActive` before its `Destroy` - a panel that stayed up and
"broke" on every hit (222 copies in one session). `PanelKeeper` copies a
panel once per instance and never rebuilds a copy without its pieces.
A smash does ~50 (one break), a swing ~10.

## The dial at the lower right (IL, 2026-12-22, not proved live)

Read for T-1219 (used by `Game/DialReader`, `Game/DialShow`). The full notes:
tasks/notes/pc-2026-12-22-il/health-dial.md.

- The crouch eye (`EyeIcon_new`) is not under the dial's camera but under
  `HudGui.ActionIconCams` (`AlwaysOnHud/ActionIconCamera`), the key prompts'
  camera (seen live 2026-12-22): SHOW HUD does not switch it off.

- `PlayerStats.Update` writes every piece itself, each frame, also at
  timeScale 0: public `HudGui` fields, `UISprite.fillAmount`, or `SetActive`
  on the low marks (`...Outline`) and the timers. Only the armour marks
  (`ArmorNibbles`) are written on change, by `UpdateArmorNibbles`.
- Fills: health, stamina, energy and the armour rings are the private
  `...Result` fields (0.5 empty, 1 full); `Stomach` 0.21 to 0.81 as `Fullness`
  goes 0.2 to 1, `StomachStarvation` the same for `Starvation`; `Hydration`
  1 - `Thirst`.
- Mark `i` of N shows `CurrentArmorTypes[(N - 1 - i + ArmorVis) mod N]`; with
  the warm suit (16 in slot 0) all are on. Colour: `GetArmorSetColor(kind)`.
- **Two are read back.** `AirReserve` found on out of water plays the gasp and
  refills the lungs, each frame; `StomachStarvation` found on or off resets
  the hunger's timers. So never switch the game's own.
- The low marks blink by themselves, in real time (author's look, 2027-01-02:
  a low stomach flashed on under a replay that stood): likely by NGUI tweens
  of their own (inferred, prefab data); the log line `Replay dial: N pieces` names them (T-2286).
- `Cold` on `PlayerStats` is dead: nothing reads or writes it. `IsCold` is real.
- **Its place on the screen** (T-1609, built on in `Game/DialShow.Box`; seen
  working in the author's picture of v0.24.528, 2026-12-30: the bar ended before the dial): the corners of the ring sprites (`HealthBar`, `StaminaBar`,
  `EnergyBar`, `ColdArmorBar`, `ArmorBar`, `Stomach`, `Hydration`; `UIWidget.worldCorners`,
  used live on the option menus' sprites) through `GuiCamC`. From a tester's
  picture at 1400 x 787 (2026-12-23): about x 1200 to 1330, y 612 to 742. A
  box not at the lower right is not built on.
- **Moving it** (T-2652, `Game/DialShow.Lift`; not proved live): the object
  all the ring sprites hang in is found by walking up from them, and its
  `localPosition.y` is set each frame. Not known: its name, whether the game
  anchors it (the code takes a place the game sets meanwhile as the new own
  place; placed again three frames running, the dial is left alone until the
  next HUD and the bar ends before it), and whether the crouch eye, which hangs under the prompts' camera,
  sits on the dial. It is left alone when the dial's camera, `HudGui.Grid` or
  the HUD itself hang in the same object.
- The dial is off while `HudGui.GuiCamC` is (`CheckHudState`, only when called:
  pause menu, book, sleep, cutscenes, death) or `ToggleableHud` (SHOW HUD).

## What a night's picture goes by (2026-12-22)

IL; read live by tester-3 on a88d7165 at clock 153.456, replay (`TimeOfDay`
held at 87.5, only the light override at the run's time) against live.

- **The moon's direction** follows `TimeOfDay`, not the light override
  (`TheForestAtmosphere.Update`): live (0.447, -0.895, 0), in the replay flat,
  (0.999, 0.044, 0). Grass 38.9 against 16.2.
- **Exposure:** `ImageEffectOptimizer.Update` eases `postExposure` (3 s) to
  `PlayerPreferences.GammaCavesAndNight` when `Clock.Dark` or in a cave, else
  to `GammaWorldAndDay`: 2.5 and 2.3 on that PC.
- **The moon's strength:** every 10 s `ChangeMoonLight` rolls the private
  `MoonBrightness` (0.65 to 1), and `MoonLightIntensity` goes there by 0.01 a
  second. Small: 38.9 against 36.9.
- **Proved by a switch** (2026-12-22, a88d7165, a replay paused at night): the
  moon turned to live's direction lifts the grass from 13.5 to 21.0, let go it
  is 13.6. The sun goes by the light override, the moon by `TimeOfDay`
  (`TheForestAtmosphere.Update`, IL_114f to IL_118a). The exposure is **not**
  proved: `GammaWorldAndDay` set to 2.5 did not change the picture.
- **The light fades to a cave's in game time** (live, 2026-12-30, tasks/notes/T-2268.md): cave flag on and time
  stopped about 1.5 s later, the picture stands at 16 of 255 (38 without the flag); 5 s on it is at 6, as live. Which
  part fades (ambient light, exposure) was not read.
- `Clock.GoDark` / `GoLight` switch `NightTimeSfx` / `DayTimeSfx`; a cave
  entered sets `Clock.Dark`, and the next `Clock.Update` goes by the time again.

## What moves, burns and breaks (IL, 2026-12-22, not proved live)

Read for the replays (T-1211 to T-1215; used by `Game/PartTable`). The full
notes: tasks/notes/pc-2026-12-22-il/ (`world-2` to `world-6`).

- **Items that share one held model** (live 2026-12-22, pc-2026-12-22zu-tester2 on claude/project-thread-xku605):
  `CaveMapHeld` 169 and 196 (under `rightHandHeld`), `GenericMeatHeld` 123 and
  181, `CodHeld` 7 ids; `CamTape_held` and `AmmoPos` too, without a
  `FakeParent`. Going by the item, one switches off what the other needs.
- **What a held thing shows** (T-1218; used by `Game/HeldView`):
  - Timmy's drawings are one model; the picture is its own renderer's
    `sharedMaterial`, `Prefabs.Instance.TimmyDrawingsMats[last of
    DrawingsInventoryItemView._ids]`.
  - The map: `CaveMapDrawer` (an object of its own under the player) colours
    the corners of `_targetMeshFilter`'s mesh (`_colors`; walked by =
    `_toColor`) and moves `_playerPositionPin`: x 0.5 to -0.5 over `_mapXmin`
    to `_mapXmax`, y -0.5 to 0.5 over `_mapZmin` to `_mapZmax`; `_mapZmin` is
    -1178.557 in caves, -1708 outside. Pieces: `MapInventoryItemView`, which
    also moves the held model.
  - The camcorder: `TheForest.Items.Special.CamCorderControler` (private static
    `_instance`), `_videoPlayer` puts a `MovieTexture` from `Resources`
    (`_tapesInfo[_loadedTapeIndex]._path`) in `_targetMaterial`'s
    `_EmissionMap`; the sound is an FMOD event apart. A `MovieTexture` has
    play, pause and stop, no time.
- **A clothing pickup** is `TheForest.Player.Clothing.ClothingPickup` (its full
  name; `Game/WorldWatch` finds it by that); it ends by its own `DoDestroy`,
  not `PickUp`'s.

- **Sliding door** `AutomatedDoorSystem`: `StartOpening` / `StartClosing` switch
  the component on, `Update` moves `_alpha` 0 to 1 over `_duration`, private
  `UpdateDoors()` only places the leaves from it. A card reader shuts its
  door by writing `_state` and `enabled`, without `StartClosing`. `_locked`
  keeps the triggers from starting it.
- **Elevator** `ElevatorSystem.GotoRemotePoint`: the car `_rb` jumps once, the
  rest is a wait; `_movingGos` / `_idleGos` switched. **Keypad door**
  `activateKeypadDoor.doorAnimator`. **Built gate** `WallDefensiveGate`: leaves
  `_target1/2` turned in 1 s by `ToggleDoorStatusAction`; the script is on
  `ExLog_WallDefensiveGateTrigger(Clone)`, which draws only its icons, the leaves
  (`GateChunk1`) hang beside it under `WallChunk`, `_target2` is null on a gate
  with one leaf, and calling the method alone turns nothing (live 2026-12-23,
  pc-2026-12-23b-tester2 on claude/project-thread-pzj9tw); one just built opens
  itself once, without a `ToggleDoorStatusAction` our hook hears (live 2026-12-23,
  pc-2026-12-23-tester-1bt on claude/project-thread-v44hlz); **built door**
  `WallDoor._targetRb` (`CabinDoor`) is pushed open by the body and calls nothing;
  it draws nothing: the planks and the bar hang under
  `ExLog_WallDoorBuilt(Clone)/rendersConstraint/Renderers` (live 2026-12-23,
  pc-2026-12-23-tester-1bw on claude/project-thread-et3d2t).
- **Racks and gardens hold copies made in that moment:** `WeaponRackSlot._storedItemGO`
  (a stripped copy of the held or inventory item, with a random jitter),
  `Garden.SpawnDirtPile` puts a pooled `GardenDirtPile` under one of `GrowSpots[]`
  (IL, tasks/notes/pc-2026-12-22-il/world-1-trees-pickups.md). A hung bow is a
  `SkinnedMeshRenderer` whose own transform is about 1 km off: its bones say
  where it is. `MultiItemRack` (`ArmorMannequinBuilt`, `FoodHolderLarge_Built new`,
  script on `Trigger`): `_slots` (`SlotInfo[]`), each with `_slotTr`, and by IL
  `_items[]._renderers` (`RendererInfo[]`, a plain class with `_renderer`, whose own
  object `UpdateRenderers` switches on, and `_mat`; all armour a slot can wear is
  there, switched off (Unity's `GetComponentsInChildren(false)` returned them all the same:
  it takes the very object it is called on, by Unity's manual and a bad recording); live and IL 2026-12-23,
  pc-2026-12-23e-tester2 on claude/project-thread-hea888); `DryingRack` (on `DryingRackLiteBuilt(Clone)/Trigger`)
  gets `Cook` objects by IL (the rest live 2026-12-23,
  tasks/notes/pc-2026-12-23-tester-1ca; read on empty racks).
  `_currentAddItem` of `WeaponRackSlot` and of `MultiThrowerItemHolder` is the item's place in
  the item list (`ItemDatabase.ItemIndexById`), not its id; the plane axe (80) hung on no
  weapon rack, the crafted axe (87) did (live 2026-12-30, pc-2026-12-30-tester-2-n531).
- **Breaks, one call each:** `SuitCase.Open_Perform`, `BreakCrate.ExplosionReal`
  (`Broken`), `BreakStoneSimple.DoExplode` (children `Cut1..5`),
  `BreakWood` / `CutStalactite` / `CutPlant.CutDown` (`MyCut`),
  `glassShatterEvents.enableGlass`. All pushes are random. `SuitCase`,
  `BreakWood`, `CutStalactite`, `CutPlant` are in `Assembly-UnityScript`,
  which `GameBridge.FindGameType` does not search.
- **Fire** `Fire2.On` / `Off`: `ModelUnlit`, `ModelLit` in `MaterialAlight` or
  `MaterialBurnt`, `FlamesAll`; destroyed after going out twice. **Effigy**
  `enableEffigy.receiveLightFire`, `fires[]`. **Trap** `trapTrigger`, one type for
  all: `TriggerRabbitTrap` / `TriggerLargeTrap`, `anim`, the ropes; the swinging
  rock is physics. A deadfall also drops by `SprungTrap` alone (live over the
  bridge, pc-2026-12-23-tester-1bj). A spike trap set up plays `trapSet` backwards.
- **Damage** turns the drawn pieces near a hit at random
  (`LocalizedHitReal`, `LocalizedTierHit`); **collapse**
  (`BuildingHealth.Collapse`) lets them go as bodies for 5 s.
- **A piece put into a blueprint:** `Craft_Structure.AddIngrendient_Actual`;
  `_requiredIngredients[]._subIngredients[]._renderers[]` get the sub
  ingredient's `_material` in order, and layer 21 (IL). **Rabbit cage** `RabbitCage`: the first
  n of `RabbitRender[]` are on (`AddRabbit`, `TakeRabbit`).
- **Rides:** the raft moves by `RaftPush._rb` (`onRaft` as he takes the oar);
  the sled's root hangs on the player while pushed; the glider in the hands
  is `PlayerHangGliderAction.gliderHeld`, one put down is
  `gliderSpawnPickup`; the crane's `_platformTr`.
- **Cutscene props** follow the runner's own animation time and have no clock;
  most are made from `Resources` `CutScene/...`. `AnimationSequence` stages and
  `DoLateCompletion` write story progress: never call them for a picture.
- **The black screen** is one of `Scene.Cams`' `SleepCam`, `DeadCam`,
  `CaveDeadCam` being on.

## Trees, bushes and saplings (IL + bridge, 2026-09-25)

**Trees.** A scene tree is `Nature_Spawned/<Kind>_<n>` with `LOD_Trees`,
`CoopTreeId` (`Id`, disabled component) and a `BoltEntity`; its view is a
pooled `Pool_Trees/<Kind>_High(Clone)` carrying `TreeHealth`. Chopping is
two stages: the first `Hit` (`DamageTree`, `Health` 1 on the standing
view) calls `CutDown`, which swaps in the **chopped model**
(`<Kind>Cut(Clone)`, `TreeHealth.Health` 4, chunks `TreeDmg1..4`, `Lower`,
`Upper`) and disables `LOD_Trees`; four more hits call its `CutDown` ->
`DoFallTree` (returns the falling `TrunkUpperSpawn`, sets `CurrentView`,
fires `TreeHealth.OnTreeCutDown`) -> `DestroyTrunk`, which moves the
`ExplodeTreeStump` child (`Lower`, the stump) **under the `LOD_Trees`
object**. The fallen top breaks into `Pool_PickUps/Log(Clone)` pickups
(item 78) over the next seconds. Bridge: `call <view> TreeHealth.Hit`
chops like a player.

**The models** (IL, 2026-12-22, not proved live): the standing view's
`TreeHealth.Trunk` is the chopped model's prefab, made at the view's place
with the view's `localScale` (unless `dontScaleTrunk`) by `DoSpawnCutTree`;
the chopped one's `TrunkUpperSpawn` is the falling piece's prefab until
`DoFallTree` writes the live piece over it. `TreeCutChunk.damage` 0 to 3
shows `Fake1` to `Fake4`, 4 takes the chunk out. The fall is physics from a
push along the player's forward (`nudgeTree`).

**The save** (`MassDestructionSaveManager`, `mass_v016`): `OnSerializing`
lists every `LOD_Trees` that is disabled with `CurrentView == null` as
`CutDownTreeIds` (negative id = its `LOD_Base` destroyed); `OnDeserialized`
only enables the manager, whose next `Update` **cuts** each listed tree
(destroys `CurrentLodTransform`'s object, a `StumpPrefab` only for scale >= 1, fires
`OnTreeCutDown`, disables `LOD_Trees`) and logs `Turning off N trees`
(Unity's log only). Nothing ever stands a tree up, so an in-place LoadNow
left every tree cut since the capture down; the list itself does come
back (bridge: 37 -> 36 entries). A half-chopped tree is not on the list:
a Full load stands it up. That `Update` (IL and live, tester-1, 2026-12-30,
T-2801) switches the manager off, then goes once over the list. It does not
look at whether `LOD_Trees` is on, at `CurrentView` or for a stump: it destroys
`CurrentLodTransform`'s object only, so a half-cut model (`CurrentView` alone)
goes on standing after a load in place, and it hangs one more stump under a tree
felled already (1, 2, 3 after each). The stump's condition is the tree's
`localScale.x`: a thin pine (0.45) that stood whole had none after either load. Loose logs are **not** saved: a Full load had
none of the ten lying at capture.

**Regrowth** is the game's own (`ShelterTrigger.CheckRegrowTrees`, the
sleep option): per cut tree `DontSpawn = false`, `enabled = true`,
`RefreshLODs()`, `TreeLodGrid.RegisterTreeRegrowth(pos)`, and every child
of the tree object destroyed (a `LOD_Stump` child despawned first; the
game's `SpawnStumpLod` also clears all children, so they are only ever
stumps). Enabling `LOD_Trees` alone brought the tree back and it chopped
and fell normally again (bridge). `Game/NatureKeeper` (v0.24.61) runs
that for every disabled tree not on the restored list after a Quick load,
destroying its chopped model or falling trunk (a postfix on `DoFallTree`
remembers the trunk) first.

**A building's list of points** (counted live and IL by tester-2's reading,
2026-12-30, T-2648): the `*Architect` of a building keeps its corners in
`_multiPointsPositions`. As the game saves it notes the length in
`_multiPointsPositionsCount`; after a load it cuts the list back to that, but
not where `_initialized` is already true. A load in place, where the building
still stands, gives the list back twice as long as the state holds it: a
`WallDefensiveGateArchitect` had 2 points after the save's own load, 4 after
each of ten RESTARTs (the same state each time), then 8, 16, 32 ... 256 after
leaving six WATCHes, each of which saves and loads the watcher's own game.
Without a gate the state kept its size. Coaster, dock, foundation and stairs
(both kinds) have the same pair of fields and skip the cut the same way; floor,
roof and raft too, with a second pair, `_holes` / `_holesCount` (IL; their
growth was not counted). `Game/PointLists` cuts them all.

**What a load in place does to racks** (IL and live by tester-2, 2026-12-30,
T-2802): `WeaponRackSlot.OnDeserialized` is a coroutine, some frames
long (no game time): with `_storedItemId` above 0 it hangs a new copy under the
slot and writes it over `_storedItemGO`; it takes nothing away, and with an empty
slot it does nothing. So each load in place added a copy (1, 2, 3, 4) that Take
does not reach, and one hung after the state stayed. An unused slot has no
children. The explosives holder is six such slots. `MultiItemRack` calls `UpdateRenderers()` (all slots) at once: a slot
with a child gets no other, an empty one loses its first; a slot that held another
thing keeps its old look. `MultiThrowerItemHolder` puts a copy under each
`_renderSlots` entry up to the first empty `_items`, counts `_nextItemIndex` up
from where it was (it is not in the save), and puts one into each loaded basket (`rockAmmo` of its
`_anim`); it takes nothing away either; an empty place has no
children, one never used is switched on, one a rock was taken from is off until a copy is
put there. It runs at once, inside the load (IL). The caves' door weights
(`TriggerDoorWeight`: 16 rocks, 1 skull) are `WeaponRackSlot`s too; a load in place hung nothing
new on these (live, all filled, tester-1, 2026-12-30); one emptied or filled after the state was not looked at. `_upsideDownBaseOffset` of a
`WeaponRackSlot` is the slot's own transform on the plain rack; an upside-down one
was not read. `Garden`, `DryingRack` and
`CookStew` make nothing at a load; `GardenDirtPile` queues its `Growth` once more.

**A lake that is not drawn after a jump** (IL and live, tester-2, 2026-12-30,
T-2649): while the player's `Buoyancy.InWater` is true, `IsOcean` false and
`WaterCollider` set, `WaterViz.Update` writes the bounds of the
`MeshFilter.sharedMesh` of the collider's parent (the lake): the centre 2 m
ahead of `WaterViz` (it is on the main camera), the size kept. It goes by the
body and never puts them back. After a teleport out of a lake one more Update
can run with `InWater` still true and the body far off: the bounds stay there
and Unity culls the whole lake, seen from above or below (2 of 4 tries). The
centre set back round the eye by hand, in a paused replay, brought it back.
Not checked: what the bounds are before anyone swims, other lakes, the plain
player after a teleport. In the paused replay `WaterEngine.currentWater` was
that lake and `currentUnderWater` true; what sets them was not read.
`Game/LakeBounds` puts them back (practice file).

**A tree with no model** (live and IL, tester-1, 2026-12-30, T-2647): a tree on
at `currentLOD` 1 with `isSpawned` off and `CurrentLodTransform` null is not to
be seen, and stays so: `SetLOD` writes the step whether or not the pool gave a
model, `isSpawned` only if it did, and a refresh does nothing while the step is
the same. `OnDisable` gives the model to the pool and sets the step to -1.
Seen on two or three of three felled trees that were stood up again, after a new
start, a load that felled them by the save's list and a load from before. In the
same world (felled by a bomb) never. As that list fells a tree, the manager's
`Update` destroys the model, makes the stump, then switches `LOD_Trees` off. So
the pool probably keeps a destroyed model and hands it on: not read live.
A negative id destroys the tree's `LOD_Base`; an explosion within 3.5 m (flat)
of a stump takes stump and `LOD_Trees` away, whatever its strength.

**Bushes and saplings.** `GreenBush_*` (`LOD_Bush`; view `BushDamage`,
`Health` 5, its `MyCut` is flying debris only), ferns (`LOD_Bush`, view
`CutBush2`) and saplings (`Sapling1_*`, `LOD_Sapling : LOD_Trees`, no
`CoopTreeId`; view `CutBush2`, `sapling`, `Health` 8) - the sapling is the
bush that drops two sticks: its `MyCut` `Sapling1_Cut(Clone)` holds two
`Stick_High` pickups (item 57, `destroyAfter`). Cutting despawns the view
and nulls `LodBase.CurrentLodTransform`; the LOD's next `RefreshLODs`
sees it spawned with no view (`lodWasDestroyed`) and, as these answer
`DestroyInsteadOfDisable = true`, **destroys the scene object**. None of
them is in the save: a bush cut **before** a capture was back after its
Full load. (A copy taken by a restore that cut a sapling again did not stand
after the next restore, bridge 2026-12-23, cause not found; since T-1563 such a
restore lays the scene object itself aside, inactive, and puts it back.) A copy of the scene object (under its parent with local values
- `Instantiate` copies the local transform) spawns its own view and cuts
like the original (bridge). `NatureKeeper` keeps such a copy under an
inactive holder at each cut (prefixes on `BushDamage.CutDownReal` /
`DespawnBush`, `CutBush2.CutDown` / `DespawnBush`; greeble-owned bushes
under `Pooling` skipped). A Quick load puts back the ones cut after the
capture (v0.24.62: the file's `bushes` mark is this world - launch and the
tree save manager's instance id - and the last cut's number; one cut
before stays cut, its sticks kept); a file from another world puts every
copy back, as a load would. The logs and sapling sticks not at capture
are removed (`PickupKeeper.RemoveExtra`, sticks only under a cut).

**A Full load and cut bushes** (v0.24.65-66, bridge): every cut this scene
is recorded by scene path and place (`Nature_Spawned/GreenBush_40@x,y,z` -
names repeat, so the nearest within 0.5 m); capture writes the ones still
cut (`cutbushes`). After a Full load - and a Quick load from another
world - each is cut again: `DespawnCurrent` if its view is up, then the
LOD object laid aside, inactive (destroyed, as the game's cut does, when no
restore is armed). Scene bush
objects are there as soon as the load ends (`Nature_Spawned` is in
`ForestMain_v08`). A sapling cut at capture drops its two sticks again after the re-cut (T-0067: `MyCut` instantiated at the burst pose; the ones taken before the capture are removed 3.5 s later, or at once where the capture lists that place's sticks, T-2609).

**Half-chopped trees and sapling sticks, rebuilt by hand** (bridge,
2026-10-18, T-0067). The cut model's children `1`..`4` each hold a
`TreeDmg<n>` (`TreeCutChunk`: public `damage`, `Fake1..Fake4`,
`mapleTree`; `Fake1` is its own `Chunk1` child) and `Fake2..4`.
`TreeCutChunk.Hit(amount)` adds to `damage` (x2 on a maple) and shows
Fake2 / Fake3 / Fake4 from 1 / 2 / 3; at 4 it sends `Hit` to the tree
(`Health` - 1) and destroys the chunk's parent. `TreeHealth.DoSpawnCutTree`
(public) on a standing view is the game's first hit: a fresh cut model,
`LOD_Trees` disabled, `CurrentView` = it. A chop rebuilt from fields
(chunk parents destroyed, `damage` and Fakes set, `Health` set) chopped
on and fell normally and went on `CutDownTreeIds`. A sapling's cut:
`LOD_Base.High` is the view prefab, its `CutBush2.MyCut` (`Sapling1_Cut`)
spawns at `MyBurstPos` (~3.4 m up); a view sits at its LOD's position and
rotation at scale 1 (the LOD's own scale, e.g. 0.8, is not applied), so
the burst pose is `lod.position + lod.rotation * localPos`. `Instantiate`
of `MyCut` at a captured burst pose dropped both sticks on exactly their
captured spots. The sticks (`Stick_High`, item 57) carry `destroyAfter`
60 s / 20 m: after a minute they go whenever the player is 20 m away.

### What the drawn shape and the collider are (bridge, 2026-10-15, T-0296)

**Pool rocks.** A scene rock `Nature_Spawned/Rock05_<n>` is drawn by a
pooled view, `Pool_Rocks/Rock05_NoMoss<High|Mid>(Clone)` (`jumpObject`,
child `collision` with a `SphereCollider` + `Rigidbody`, child `jumpPos`).
The **High** view (seen at ~6 m) has the sphere solid (`isTrigger`
false, radius 0.96 x scale 2.7 = ~2.6 m, plus `UnderfootSurface`); the
**Mid** view (at ~30 m) has the same sphere as a **trigger**, so a rock
that far has no solid collider at all - a raycast through its middle hit
the ground 15 m behind it. The sphere is not the rock's shape either:
paint on it floated off the rock and sank into it. The `collision` child
is layer 0 `Default`, tag **`jumpObject`** (bridge 2026-10-19, T-0352:
radius 0.98 x lossy scale 2.67; `GameObject.FindGameObjectsWithTag
jumpObject` near (436, 78, 0) gave only the rocks' `collision` / `jumpPos`
children; the game's own code also tags fences `jumpObject`).
`Physics.OverlapSphere(<drawn rock point>, 1.2, ..., Collide)` finds the
trigger where `Ignore` finds nothing.

**Bushes.** `Pool_Bushes/GreenBush_High(Clone)` (layer 12 `treeSmall`, tag
`SmallTree`, `BushDamage`, `touchBendingCollisionGS`) carries a trigger
`SphereCollider` on its root (tag `SmallTree`, not `jumpObject`); the
Mid view had none within 1.2 m. It bends for a collider with an enabled
`touchBendingPlayerListener` on its own object, taking `Player_Speed` (1 = 8 m/s)
and `Player_Direction` once, at the entry, and lets go only on its exit; one tagged
`Target`, `Multisled`, `SLTier1` to `3` or `structure` cuts it down (IL,
2026-12-24, tasks/notes/T-2153-answers.md). It keeps two places, known by the
COLLIDER's instance id: the player's capsule and head ball sit on one object with the
listener and by the code fill both; a player does bend a bush twice (live, 2027-01-01: `doubletouched`
True, about 0.3 m after `touched`; tasks/notes/T-2859.md). Layer 1 `TransparentFX` meets only
layers 3, 6, 7 and 11 to 13.

**Cave walls far off.** Arriving in Cave 6 from the surface, its back
wall seen from 29 m is a coarser mesh: +-17 cm off the full mesh along
the same rays (both sides). After one visit near the wall the full mesh
shows from 29 m too (within 0-8 cm of the collider). The wall's
`MeshCollider` is close to the full mesh but not on it: -10 to +3 cm along
the view ray at 3 m.

## Time of day and the sun (IL + bridge, 2026-09-25)

`TheForestAtmosphere.Instance.TimeOfDay` (degrees, 0-360; ~12 in the
morning of the test save) is the clock; the sun's rotation follows
`DelayedTimeOfDay`. `Update`: when the player's inventory is missing or
disabled (and a few `CurrentView` cases), when `ForceSunRotationUpdate`
is set (sleeping sets it each frame) or `Clock.Dark`, it **snaps**
(`DelayedTimeOfDay = TimeOfDay`, catch-up off). Otherwise it eases: while
the camera turns or the player stands still, a 5 s `LerpToTimeOfDay`
(EaseInQuad); more than 5 degrees behind otherwise sets
`CatchUpTimeOfDay` (EaseInOutQuad, 5 s) - which is the sweep round
through the night after a jump back. Bridge: a Quick load and a Full
load from `TimeOfDay` 250 back to 12 both snapped (in step 1 s later),
and a `set ... TimeOfDay 120` in play snapped within 0.5 s; the sweep was
not reproduced. `Game/SunSync` (v0.24.67) sets `ForceSunRotationUpdate`
0.5 s after a restore if the sun is still > 5 degrees off or catching
up, and logs `sun: ... snapped` only then.

**The clock's rate depends on the frame rate (IL + T-0533 round 4,
2026-12-10).** `Update` adds a per-frame step to the float32 `TimeOfDay`
(`TimeOfDay += step` at ~317, where a float's step is 3.05e-5), so each
add rounds by an amount that depends on the frame time. Measured over
10 + 10 loads of Slot 3 (light samples 10-120 s after the load): 0.13000
degrees a real second at 3.90 ms frames (vanilla) vs 0.12990 at 3.36 ms
(the run file's perf patches) - 0.08%, about 3 s of game clock an hour -
while `PlayerStats` drains (DaySurvived 3.6111e-4 / s) match exactly.
Whether it is the frame rate alone is T-0613's equal-cap pair.

## The ESC menu and the player lock

**A menu stops a restore (bridge, v0.24.123, runner Tom).** The pause
menu and the inventory both set `timeScale` 0; a Quick load runs over
game time (hands put away, keepers waiting), so F7 with either open sat
"busy" for 120 s+ and finished within a second of the menu closing. The
options screens (graphics, audio...) are children of `HudGui.PauseMenu`
(`LeftScreenAnchor/Panel - Options`), so one close covers them.
`PlayerInventory.TogglePauseMenu` from the `Pause` view = the ESC key's
close (view World, input state back, timeScale 1, `UnLockView`);
`PlayerInventory.Close` for the inventory. `Game/MenuClose` runs both
first on Restart and Go. `PlayerViews`: Pause = 6, World = 2, Inventory = 3.

`HudGui.TogglePauseMenu` (IL) opens with `FpCharacter.LockView(true)` and
closes with `UnLockView()`. A panel opened over it found the player already
locked; releasing "our" lock on close called `UnLockView` under the menu,
whose `Input.LockMouse()` hid the cursor (author). `ModuleHost` now leaves a
lock the game already held to the game. The pause menu opened *after* the
window (F2, Esc, F2) is the same case: the window's snapshot said "ours",
its `UnLockView` freed the camera under the menu and hid the cursor; since
T-0024 (ui-redesign) the release also leaves the lock while
`MenuClose.PauseMenuOpen()` (author confirmed 2026-10-08).

## Esc at the title screen (IL + bridge + SendInput, 2026-12-12, T-0633)

**The title screen has no Esc of its own.** `TitleScreen.Update` only sets
the input state (`Input.SetState(Menu, true)`) and the frame cap (IL); the five
callers of `TheForest.Utils.Input.GetButtonDown("Esc")` (every `"Esc"`
literal in the assembly but `NGUITools.KeyToCaption`'s) are all in-game
types (`PlayerInventory.Update`, `Create.Update`, `activateEndCrash`,
`ShelterTrigger`, `TriggerCutScene`), NGUI's `UICamera.cancelKey0 / 1` are
read by `UIPopupList.OnKey` and `UIInput.OnKey` alone, and the title scene
holds no `UIKeyBinding` (bridge: `type UIKeyBinding all` -> 0). Live: a
real Esc in SINGLE PLAYER's sub-menu (NEW GAME / CONTINUE) leaves it as it
is - only the BACK button goes back. So a patch on `GetButtonDown` never
sees Esc there, and nothing of the game's has to be kept from acting on an
Esc the overlay takes.

**IMGUI hands a key event to a `GUI.Window`'s function only while that
window has IMGUI's focus** (Unity 5.6; a click inside gives it, opening it
does not). Live, the fullscreen menu at the title with the Esc read inside
its window function (e4e668ba): F2 then Esc - nothing, twice; F2, one
click on an empty part of the menu, Esc - closed, with the read's log
line. The same `KeyDown` reaches the `OnGUI` that declares the window
whether or not the window has focus (the fix reads it in both places and
uses the event: F2, Esc with no click closes; with a dropdown list open or
a text box focused the first Esc only closes the list / leaves the box).
In a game the pause menu's Esc goes through the `GetButtonDown` patch
(below) and is untouched; with the menu opened over the inventory (F2
cannot pause there) one Esc closes the menu and the inventory stays open.

## The title screen's build number (IL + bridge, 2026-12-12, T-0604)

**What draws it**: two NGUI labels under the title's always-on panel
`TitleSceneMain/TitleScreen/Early Access Blurb` (a `UIPanel`; it also
holds the language flag, the logo textures and the inactive version /
32-bit / Steam-not-initialised labels):

- `Label - Build ID`: `UILabel` "BUILD ID:" (+ `UiTranslationLabel`, so
  the caption is translated), pivot **BottomRight**, widget 181 x 38;
  anchored to the `TitleScreen` root (`UIRoot`): left / right relative 1,
  absolute -276 / -95; bottom / top relative 0, absolute 3 / 41;
  `updateAnchors` OnUpdate.
- its child `Label - Build ID`: `UILabel` "20229486" +
  `TheForest.UI.SteamBuildIdLabel` (field `_label`), pivot **BottomLeft**,
  widget 200 x 38, 18 units right of the caption (anchored to it, OnEnable).
  IL, `SteamBuildIdLabel.Start` (a coroutine): unless
  `CoopPeerStarter.DedicatedHost`, waits a frame at a time until
  `SteamManager.Initialized` and `SteamManager.BuildId != 0`, then
  `_label.text = SteamManager.BuildId.ToString()`. Nothing else references
  the type.

Both: `Montserrat-Regular` (dynamic), `fontSize` 10, colour grey 0.502,
alignment Automatic (the text sits at the pivot), overflow ShrinkContent,
depth 1, layer 23. `printedSize` (48.15, 10) and (51.11, 10) in English.

**Where it is on screen.** The title's UI camera
(`TitleSceneMain/TitleScreen/Camera`, `UICamera`, depth 10) is a
**perspective** camera: fov 60, 790 units in front of the root. So
2 * 790 * tan 30 = **912 units are visible top to bottom at every
resolution** (`UIRoot` says Constrained, `manualHeight` 800,
`activeHeight` 800, `pixelSizeAdjustment` 0.74 at 1080p - not what the
screen shows): one unit is `Screen.height / 912` pixels, and anchors to
the root take the camera's sides at that depth. Measured through
`transform.TransformPoint(pivot * printedSize)` ->
`Camera.WorldToScreenPoint`:

| window | the printed build line (GUI pixels) | its height |
|---|---|---|
| 1920x1080 | x 1750.69-1889.52, y 1064.48-1076.32 | 11.84 px |
| 1024x768 | x 902.68-1002.08, y 756.97-765.39 | 8.42 px |

Pixel rows of its capitals (screenshots): 1066-1074 at 1080p, 758-764 at
768p - the base line is about **0.09 of the text height above the box's
bottom** (0.095 / 0.08). An IMGUI label in the same font draws its base
line one font size under its box top (12.06 px at 12, 11.07 px at 11),
and at an equal pixel size its capitals land on the same rows with the
same peak brightness (128 vs 127) - **but it does not look the same**:
the NGUI text goes through the perspective camera and comes out soft,
its strokes wider (the final `6` at 1080p: 43 pixels at half the peak or
more, the IMGUI one 36; the two glyphs correlate 0.92). The author saw
the difference at once; synthetic bold did not match either. Text that
has to look like the menu's is drawn by the menu (below).

**A copy of the caption draws like the caption** (bridge, 2026-12-12).
`Object.Instantiate(caption GameObject, its parent, false)` gives a
second label in the same panel, material and draw call. With the copy's
text set to "BUILD ID:" and its side anchors moved 76 units left (90 px
at 1080p, 64 px at 768p - whole pixels), every pixel of the copy equals
the caption's that far to the right, but for the title background under
it (differences 0-4 of 255 over the text at 768p, 0-10 at 1080p, the
same on the empty pixels around it). With "FOREST OVERLAY V0.24.456" its
final `6` correlates 0.995 with the build number's `6` at 1080p (42 vs
43 pixels at half the peak). What the copy needs:

- The clone brings the number (child, with `SteamBuildIdLabel`: its
  `Start` would write the build id again) and `UiTranslationLabel`.
  `SetActive(false)` + `Destroy` on the child in the same call, so the
  panel never draws it; `Destroy` the translation component.
  `UiTranslationLabel` itself is passive (`ApplyTranslation(text)` is
  called by `UiTranslationNode`, which holds its own label list - a clone
  is not in it; key `BUILD_ID`). Nothing in the game sets a label's font
  (`UILabel.set_trueTypeFont`: only `UIPopupList`; `set_ambigiousFont`:
  no caller), so a language change leaves the font.
- The anchors are cloned with their target (the `TitleScreen` root):
  write `leftAnchor.absolute` / `rightAnchor.absolute` (`AnchorPoint`,
  int fields), then `ResetAnchors()` + `UpdateAnchors()` (`UIRect`). The
  label then follows the window by itself, as the caption does
  (`updateAnchors` OnUpdate): local (638, -453) at 1080p, (435, -453) at
  1024x768 for right -173, the caption at (716 / 513, -453).
- `printedSize` of "FOREST OVERLAY V0.24.456": 144.44 units at 1080p,
  146.88 at 1024x768; the caption's 48.15 / **48.96** - a dynamic font's
  printed width changes a little with the window's size, so a gap
  measured from the caption's text is placed again when it changes.
  Overflow stays ShrinkContent (`mScale` 1 while the text fits the
  widget's width).
- The copy goes with the menu: `find` shows none 3 s after
  `OnSlotSelection`, a new one is needed after `LoadScene("TitleScene")`.
  The return to the title logs Unity's "GameObjects can not be made
  active when they are being destroyed" once - the game's own (the same
  line in a log from before the copy existed).

**When it is there.** Both labels are active and `isVisible` on the main
list and after `TitleScreen.OnSinglePlayer` (a call - the panels move by
the buttons' tweens, not this method). They are **destroyed within 2.5 s
of `OnSlotSelection`** (the title's menu goes, the loader stays), so the
title's loading screen has no build number; a return to the title
(`SceneManager.LoadScene("TitleScene")`) makes new ones. `Screen
.SetResolution` moves them the next frame. The launcher's Play! puts the
window back to its own size (a 1024x768 set over the bridge did not
outlive the launch).

## The game's menus read the mouse under an overlay window (IL + bridge + SendInput, 2026-12-12, T-0634)

**NGUI reads the mouse itself; an IMGUI window over it stops nothing.**
`UICamera.Update` (only the one `UICamera.eventHandler`: `handlesEvents`)
runs `ProcessTouches`, `ProcessMouse`, `onCustomInput`, `ProcessOthers`
(keys / pad), the scroll wheel and the tooltips. `ProcessMouse` calls
`UnityEngine.Input.GetMouseButtonDown / GetMouseButton / GetMouseButtonUp`
directly (not the game's `Input`, no delegate to swap; this NGUI has no
`ignoreAllEvents`), takes the position from
`TheForest.Utils.Input.mousePosition`, raycasts its own colliders and, on
a release over the object the press began on, sends `OnClick`. It runs in
`Update`, before the frame's IMGUI events, so the game's button has
already fired when the overlay's own button sees the `MouseUp`.

Live, the fullscreen menu open at the title (v0.24.456 Dev, 754db9e0):
- one real click inside the menu, the menu staying open, at the spot of a
  title button (300, 486) - the title acted on it under the black menu (a
  new game loaded: `Load 1 finished (from the title screen)`);
- forest-tester, twice: a click on the menu's BACK quit the game - `Button
  - Exit` (EXIT TO WINDOWS) sits under the same spot.
- the path is `UICamera.Update` alone: with the title camera's
  `UICamera.useMouse` set false over the bridge a real click on SINGLE
  PLAYER did nothing; set true again, the same click opened its sub-menu.

**In a game nothing was under the menu**: with the overlay open over the
pause menu (F2, or the FOREST OVERLAY entry) `Panel - Main` is slid out
and no active `UIButton` exists (`type UIButton` -> 0; NGUI's hover under
BACK is the root `HUD_Ngui`). The list comes back a frame after BACK's
release, with `Button - Exit To Windows` under the cursor - hovered, not
clicked, because NGUI never saw the press. In play (view World) no
`UICamera` runs at all (`UICamera.list.size` 0; the pause menu's camera is
inactive).

**The fix** (`Game/MenuShield`, `Data/ClickShield`): a Harmony prefix
skips `UICamera.Update` while any overlay window is open and, after it
closes, until every mouse button is up and the frame of the release is
over. Live with it: title F2 -> a click over SINGLE PLAYER's spot and two
clicks on BACK leave the title's list as it was and the game running; the
title's and the pause menu's own buttons work on the next click; a button
held while Esc closes the menu and released over NEW GAME clicks nothing.

## How the pause menu is built (IL + the game's scene files, 2026-12-09, T-0482)

The layout below is the scene as saved; what the bridge checked live
(Slot 1, 1920x1080, v0.24.443 Dev) is in *Live* at the end of the
section.

- **NGUI, not uGUI.** `HudGui.PauseMenu` (in `level2`) is its own
  `UIRoot` (Constrained, `manualHeight` 800, `fitHeight`, min 320 / max
  1080: 1 unit = Screen.height / 800 px - the HUD's root is 720) with a
  `UIPanel`, a `Camera` + `UICamera`, and children `LeftScreenAnchor/
  Panel - Options`, `Panel - Main`, `Panel - Save Slot Selection Screen`,
  `Panel - Confirm`, `Audio` (`PauseMenuAudio`), `Panel - Cursor`, the
  tween anchors (`Tweencenter`, `Tween_Back`, `TweenBack_Options`,
  `TweenCenter_Options`) and VR pieces. `HudGui.TogglePauseMenu(bool)`
  (IL) sets the view (Pause 6 / World 2), `Input.SetState(1, on)`,
  `PauseMenu.SetActive`, the HUD off, `timeScale` 0 (not in multiplayer),
  `LockView`, the `PauseMenuBlur` image effects on, and
  `PauseMenuCoordsLabel` = the player's position. The blur seen while
  paused (bridge, PC tester 2026-12-17, PR 61 check): a
  `UnityStandardAssets.ImageEffects.Blur` on
  `player/player_BASE/LookObject/MainCamNew` (iterations 3, blurSpread 0.5;
  its child `ParticleCam` has its own); `enabled = false` removes it live,
  and the unpause turns it off. Edit HUD switches it off while it shows
  (`Game/PauseBlur`, T-0818). Live, 2026-12-23: `TogglePauseMenu` switches the two
  statics `LocalPlayer.PauseMenuBlur` and `PauseMenuBlurPsCam`; the cursor is the
  system's with `VirtualCursor._mouseIcon` (`NewHUD_pointhand`, points at 45, 24).
- **`Panel - Main`** (`UIPanel` depth 3, `MenuMain`, `TweenTransform` +
  `TweenAlpha`): `Title_Classic` (a `UITexture`, `TheForest_oldie2`, 440
  x 220), `BackingContainer/Title_Backing` (texture `cover` tinted
  black), and the entries - each a `UIButton` + `BoxCollider` +
  `UIPlaySound` + `UIKeyNavigation` (+ `UIWidget`) with a child
  `UILabel` + `UiTranslationLabel` (`_key`):

  | GameObject | Text (`_key`) | Size | Saved local y | `MenuMain` field / click |
  |---|---|---|---|---|
  | `Button - Continue` | CONTINUE | 44 | -21 | `PlayButton` -> `OnPlay` (`TogglePauseMenu(false)`) |
  | `Button - Options` | OPTIONS | 44 | -73 | `OptionsButton` - no code; two `UIPlayTween`s slide `Panel - Main` out and `Panel - Options` in (0.25 s, `ignoreTimeScale`) |
  | `Button - Exit To Main Menu` | EXIT TO MAIN MENU (`EXIT_TO_MAIN_MENU`) | 33 | -145 | `ExitButtonMainMenu` -> `OnExitMenu` |
  | `Button - Exit To Windows` | EXIT TO WINDOWS | 18 | -456 | `ExitButton` -> `OnExit` (`DestroyForPlatform`) |
  | `Button - Load` (inactive) | Continue | 28 x0.7 | -144.5 | `LoadButton` -> `OnLoad` |

  All at x -272 (-271), pivot Left; `UIKeyNavigation` chains Continue ->
  Options -> Exit To Main Menu -> Exit To Windows (Continue
  `startsSelected`). The label is **Montserrat-Regular** (`trueTypeFont`,
  dynamic; `mFont` null), white, `effectStyle` None, `keepCrispWhenShrunk`.
  `UIButton` (tween target = the label): hover (227, 195, 0) a 0.86,
  pressed (128, 128, 128) a 0.86, disabled grey, `duration` 0.2;
  `onClick` saved empty.
- **The clicks are wired in code** (IL): `MenuMain.OnEnable` adds
  `OnPlay` / `OnExit` / `OnExitMenu` / `OnLoad` to the four buttons'
  `onClick` with `EventDelegate.Add(list, Callback)`, `OnDisable` removes
  them. `EventDelegate.Set(Callback)` (IL) stores the callback's target
  as `mTarget` (a MonoBehaviour) and `mMethodName` - serialized fields -
  so **a copy of an entry made while the menu is open would carry
  `MenuMain.OnExitMenu`**: a cloned entry must clear its `onClick`
  first. `MenuMain.selected` blocks a second click until `OnEnable`.
- **NGUI sends the click as a message** (IL): `UICamera.Notify(go,
  "OnClick", null)` = `go.SendMessage(name, arg,
  DontRequireReceiver)` (+ the generic handler), so any MonoBehaviour
  with `OnClick()` on the entry's GameObject receives it; `UIButton` also
  runs its `onClick` list (NGUI's `UIEventListener.Get(go).onClick`, a
  `VoidDelegate(GameObject)`, is the no-subclass way in). **Proved live
  (below), but for the plugin's own receiver**: a ForestOverlay
  entry = `Object.Instantiate(Button - Options or Exit To Main Menu,
  same parent)`, `onClick.Clear()`, the `UIPlayTween`s removed, the
  `UiTranslationLabel` destroyed (else a language change rewrites the
  text; `UiTranslationNode.ImportTranslationData` calls
  `ApplyTranslation` on the labels it lists), the label's text set, the
  neighbours moved and the `UIKeyNavigation` links (`onUp` / `onDown`)
  re-chained, and a plugin component with `OnClick()`; all by
  reflection.
- **Options screen** (`OptionMenuLoader._optionMenuPrefab`, a prefab in
  `sharedassets1`, `Option Panel_Graphics`): tabs DISPLAY / GRAPHICS /
  GAMEPLAY / CONTROLS / KEY BINDING (/ VR) in **Montserrat-Medium** 30
  (white a 0.86, the chosen one (227, 195, 0)); section headings
  (GRAPHIC SETTINGS, RULES, INTERFACE, INPUT...) Montserrat-Medium 20
  yellow; option rows `Option - <name>`: a Montserrat-Regular 12
  uppercase label on the left, a `UIPopupList` value between `Bwd` /
  `Fwd` arrow textures (`Menu_Arrow`), or a `UISlider`, about 44 units
  apart; dark sprites (24, 24, 24) / (15, 15, 15); BACK 18, SAVE /
  RESTORE DEFAULTS 23.
- **Fonts the game ships** (strings in `globalgamemanagers.assets`, the
  always-loaded set): Montserrat Regular / Medium / Light / Bold,
  Remnant Regular, Reenie Beanie, HelveticaNeueLT-Medium (in
  `resources.assets`), plus NGUI bitmap fonts. **Theory to prove live**:
  `Resources.FindObjectsOfTypeAll<Font>()` finds `Montserrat-Regular` /
  `-Medium` by name at the title screen, or read `UILabel.trueTypeFont`
  off a pause-menu label; IMGUI can draw with it through
  `GUIStyle.font` (a dynamic font - gotcha 107 applies).
- **Esc in the menu** (IL, `PlayerInventory.Update`): Esc with the view
  Pause (6) calls `TogglePauseMenu()` and closes the whole menu - the
  Options sub-panel included (confirmed live, below).
- **Live (bridge, 2026-12-09, T-0482)**:
  - The entries' **local y as saved holds** (Continue -21, Options -73,
    Exit To Main Menu -145, Exit To Windows -456; 52 apart, the gap
    before EXIT TO MAIN MENU 72). Each entry is `leftAnchor`ed to
    `Tweencenter` (absolute -136, `updateAnchors` OnUpdate) **only
    horizontally**: x is rewritten every frame, a `localPosition.y` set
    by hand stays (through a close and reopen of the menu, same scene).
    `UIWidget` 156 x 50, pivot Left; the `BoxCollider` is a fixed **300 x
    50, centre (150, 0)** (`autoResizeBoxCollider` off) - an entry as
    long as FOREST OVERLAY (printed 392 units at size 44) is not
    clickable past 300 until its collider is widened (a raycast at the
    Y missed, hit after `size` 400 / `center` 200).
  - `Button - Continue` also carries `FirstSelectControl` and
    **`ActionTriggerEvent` (`_action` Back, `_event` "OnClick")**: the
    Back action clicks CONTINUE. A copy of Continue would carry both;
    copy **Options** (only `UIPlaySound`, two `UIPlayTween`s, `UIButton`,
    `UIKeyNavigation`, `UIWidget`; label `Montserrat-Regular` 44).
  - `Object.Instantiate(entry, Panel - Main)` makes a working entry: a
    copy of Continue made while the menu was open **carried
    `MenuMain.OnPlay`** in `onClick` (`mTarget` = MenuMain) and
    `UICamera.Notify(copy, "OnClick", null)` closed the menu (view
    Pause -> World) - so `onClick.Clear()` is needed, and Notify does
    reach the copy's components. `UICamera.Raycast(screenPos)` +
    `UICamera.lastHit.collider` found the copy at its new place.
    `UIButton.SetState(Hover)` turns its label yellow like the game's.
    A copy of Options relabelled `FOREST OVERLAY` at y -125, EXIT TO
    MAIN MENU moved to -197 and `UIKeyNavigation` re-chained (Options
    `onDown` -> entry -> Exit To Main Menu) looks like the game's own
    list (screenshot `entry1`). The copy's `UIPlayTween`s, both
    re-targeted to its label, did nothing on a click.
  - **Sliding the list out like OPTIONS**: Options' first `UIPlayTween`
    targets `Panel - Main` (Forward, `DisableAfterForward`), the second
    `Panel - Options`. The copy's first tween kept on `Panel - Main`
    with `ifDisabledOnPlay` EnableThenPlay: a click slid the list out
    and disabled it (view stays Pause; the blurred world, no black
    backing or logo - Options brings its own black screen), and
    `UIPlayTween.Play(false)` brought it back (active, alpha 1).
    Options' BACK (`Icons/Button - Back`) does the same in reverse
    (both tweens `Reverse`, `EnableThenPlay`) and carries
    `ActionTriggerEvent` Back.
  - **Timing and the reopen** (bridge, run 22, 2026-12-13, T-0744): on
    OPTIONS' click `Panel - Options` is active on the next frame while
    `Panel - Main` stays active until its slide ends (about 1 s later it
    is off); after Options' BACK `Panel - Options` is off again and
    `Panel - Main` on. An Esc out of OPTIONS closes the menu, and the next
    pause reopens on the Options page with `Panel - Main` already off.
  - **Esc on Options, read live** (2026-12-17, T-0894): at the title Esc on
    Options does nothing (vanilla). In a game Esc on OPTIONS closes the whole pause
    menu (`Panel - Options` and `Panel - Main` both inactive); the next Esc reopens on
    Options (`Panel - Options` active, `Panel - Main` inactive). BACK is
    `HudGui/PauseMenu/LeftScreenAnchor/Panel - Options/Option Panel_Graphics(Clone)/
    Icons/Button - Back` (the tab's clone name varies; clicking it returns to the
    list); OPTIONS is `HudGui/PauseMenu/Panel - Main/Button - Options`. The overlay
    sends `OnClick` to the BACK object (NGUI's own click message) - not yet proved.
  - **Esc and Back**: the injected `Esc` in OPTIONS closed the **whole**
    menu (view World, both panels off; `PlayerInventory.Update`: Esc
    with view Pause -> `TogglePauseMenu`), and the next Esc reopened it
    **still in OPTIONS** (`Panel - Main` inactive). The injected `Back`
    went back one level (Options -> the list). Rewired, menu open
    (`Input.States` World + Menu): the keyboard maps **Esc** (enabled)
    and **no Back** (keyboard, mouse; no gamepad was connected) - so on
    a keyboard Esc in OPTIONS closes the menu rather than backing out;
    Back is the gamepad's.
  - **Fonts at runtime**: the title screen's own labels
    (`TitleSceneMain/TitleScreen/Menu/Panel - Main/Button - */UILabel`)
    hold `Montserrat-Regular` (dynamic, `fontNames` ["Montserrat"],
    size 33, grey 0.574); in a game, the Options prefab copy's tabs and
    headings hold `Montserrat-Medium` (`Button - Display/DISPLAY` 30,
    `Display/BasicSettings/Display` 20 yellow (0.89, 0.765, 0)). Read
    `UILabel.trueTypeFont` off them. IMGUI drawing with them is not
    proved (the bridge cannot hand an asset to a `set`).
  - **Pausing from code (bridge, 2026-12-12, T-0622)**: the Esc path
    `PlayerInventory.TogglePauseMenu()` (IL: clears
    `BlockTogglingInventory`, then `HudGui.TogglePauseMenu(CurrentView !=
    Pause)`; the other callers are `MenuMain.OnPlay` and
    `TriggerCutScene.Update`) called on `LocalPlayer.Inventory` from the
    World view: `timeScale` 0, `CurrentView` Pause, `HudGui.PauseMenu`
    active with the FOREST OVERLAY entry; called again: `timeScale` 1,
    World, the menu inactive (Slot 1, v0.24.456 Dev, 1920x1080).
    Multiplayer (`BoltNetwork.isRunning`) skips the `timeScale` write (IL).
- How this was read: UnityPy over `level2` / `sharedassets1.assets`
  with type trees generated from the game's `Managed` DLLs
  (TypeTreeGeneratorAPI); the generator gives `m_Enabled` no 4-byte
  align for Unity 5.6, so set its `m_MetaFlag` to 0x4000 or every
  MonoBehaviour reads shifted.

## The bottom-left HUD messages (IL + bridge, 2026-10-15, T-0325)

The bottom-left lines ("3x Stick collected", task ticks, "can't carry
any more", tutorials) are all children of one NGUI `UIGrid`,
`HudGui.Grid` = `HudGui/HUD_Ngui/Camera_HUD/ToggleableHud/Tutorials/Grid
(MUST BE OFF BY DEFAULT)` (vertical, pivot Bottom, cellHeight 28,
`hideInactive`), reached as `Scene.HudGui.Grid`. Each kind is an
inactive template child of the grid: `_gotItemView` = `05 Got Item`,
`_todoListMessageView` = `07 TodoList Message` (`UIPanel` > `Tut
ShowContainer` {`UIWidget`, `TweenAlpha`, `TweenPosition`} > `Name`
{`UILabel`, `UiTranslationLabel` `_caps` `_translate`} + `Texture tut`
{`UISprite`, a tick}). The label: Montserrat-Regular 15, colour
(0.897, 0.798, 0), left, `ResizeFreely`.

- **`HudGui.ShowTodoListMessage(string)`** takes any text (callers: the
  survival book's todo / bestiary `LogMessage`, `TickOffSystem`). It
  spawns the template from pool `misc` (`PoolManager.Pools["misc"]`),
  parents it to the grid, sets the `UILabel` text after `SetActive`,
  `Grid.Reposition()`, and files a `TimedGameObject` in
  `_todoListMessagesGOs` ending at `Time.time + 16`. It does nothing on a
  dedicated host, with `HudGui` / the grid inactive, `GuiCamC` disabled,
  `PlayerPreferences.ShowHud` off, the same text already showing, or 5
  todo messages up. Bridge: two calls showed two stacked lines (newest
  lowest) bottom-left, both gone within 16 s (count 2 -> 0).
- **`ToggleGotItemHud(itemId, amount)`** is the pickup line: the same
  spawn with `_gotItemView`, `GotItemText` ("<n> <name> collected" /
  "added to backpack", translated), the item icon, 2 s, a repeat adds to
  the amount.
- **Expiry**: `HudGui.Update` -> `CheckTimedGOs` on the cant-carry,
  got-item, found-passenger and todo dictionaries: past `_endTime` it
  despawns (or destroys) the GO and sets `Grid.repositionNow`. A GO in
  the grid that is in no dictionary is never expired by the game.
- **Signatures** (live read 2026-12-20, T-1020): `PlayerInventory.Open(IItemStorage)`
  (one parameter; a lookup with no parameters misses it), `Close()`. Open turns
  `LocalPlayer.MainCam` off (only `enabled`, and with it `Camera.main` is null until `Close`, but for our opt-in camera hold:
  what reads the player's camera meanwhile takes `DrawTarget.PlayerCamera`, I-1205); Unity drops the grass patches once no camera has
  drawn the terrain (layer 26) for ~100 frames and rebuilds them on the next
  draw (~128 ms). The inventory is drawn by `INVENTORY/BackPackVisuals/Camera/Camera`
  (depth 20, clears with a colour, layer 23 only).
- **Hidden**: `PlayerInventory.Open` sets the grid inactive, `Close`
  active again; the grid sits under `ToggleableHud`, which
  `HudGui.CheckHudState` sets active = `PlayerPreferences.ShowHud` (the
  game's HUD-off option); the same method also gates the HUD camera on
  `TheForestAtmosphere.Sleeping`, `_hudCameraOffCounter` and
  `playerAnimatorControl.upsideDown` (IL; not checked live).
  `PlayerTuts` (hunger, thirst, low health, step tutorials) and
  `BuildMissionWidget` share the grid.
- **A line's pieces** (widget dump over the bridge, 2026-12-23, T-1419):
  `30 BuildMissionWidget(Clone)001/BM Show Container/BM Hide Container/BM
  Crossoff 2 Container/BM Crossoff 1 Container/{BM_Gather, BM_Number, BM_Name}`
  and `220 Tutorial_OpenBook/Tut ShowContainer/{Name, Name 2, Sprite tut,
  Tutorial ActionIconSprite}`. Every container is a bare `UIWidget`; the
  tutorial's key is a pooled icon under `ActionIconCamera` that stands on
  `Tutorial ActionIconSprite`. What the crossing off moves: not read.
- **How a line's text is drawn** (bridge + IL, 2026-10-16, T-0335): the
  game's template label has `effectStyle` None (plain yellow, no
  outline, shadow or backing plate - the container is a bare
  `UIWidget`). The plugin's own lines set `Outline8`, `effectColor`
  black alpha 1, `effectDistance` (1, 1) left at NGUI's default.
  `UILabel.OnFill` (IL): any effect first copies the glyphs at (+d.x,
  -d.y); Outline (2) and Outline8 (3) add (-d.x, +d.y), (+d.x, +d.y),
  (-d.x, -d.y); Outline8 then (-d.x, 0), (+d.x, 0), (0, +d.y), (0,
  -d.y) - 8 copies under the text. `ApplyShadow` colours them
  `effectColor` with alpha x the label's `finalAlpha` (x the glyph's own
  alpha). d is in NGUI units: the HUD's `UIRoot` (`HudGui/HUD_Ngui`) is
  Constrained, `activeHeight` 720, so 1 unit = Screen.height / 720
  pixels (1.07 px at 1366x768, `pixelSizeAdjustment` 0.9375). Font:
  Montserrat-Regular 15 (dynamic, `trueTypeFont`), `fontStyle` Normal.

## Caves

Entering a cave on foot, `CaveTriggers` / `CaveDoor` send
**`SendMessage("InACave")`** (leaving: `"NotInACave"`) to
`LocalPlayer.GameObject`. Receivers: `PlayerStats.InACave` —
`Clock.IsCave()` (cave lighting), `SetInCave(true)`, cave audio, and
**`IgnoreCollisionWithTerrain(true)`** (caves are under the terrain) — and
`playerAiInfo.InACave`. `IgnoreCollisionWithTerrain` acts at once, on the
active terrain, for the body's capsule and the head's ball, each only if it is
switched on just then (IL, 2027-01-01, T-2855). A player who sank in while it
was open can stay 3.4 m down, not `Grounded`, and closing the ground then does not
bring them up (live; by the numbers they most likely hang by the head). A save made in a cave restores the same way: `Clock`
and `ActiveAreaInfo.OnDeserialized` send `InACave`.

**The black walls in the cave mouths (IL + bridge, v0.24.123; runners
Tom and Cheesecake).** Each entrance has a `caveEntranceManager`:
`blackBackingGo` (`BlockCaveInsideView`), `blackBackingFadeGo`,
`fadeToDarkGo` (`FadeIntoDark`) - the black that hides a cave's inside
from the surface. All 22 register in `Scene.SceneTracker.caveEntrances`
(`Start`, which also sets them from `IsInCaves` / `IsInEndgame`). Walking
through a mouth, `CaveTriggers.Update` (and `activateCave` for climb /
rope entrances) starts `disableCaveBlackRoutine` / `enableCaveBlackRoutine`,
which switch **every** entrance (`disableAllCaveEntrances`). `InACave` /
`GotoCave` never touch them, so a teleport in from the surface kept the
wall up (bridge: `BlockCaveInsideView` active after `tp` into the Cave 6
mouth), and one out left the caves see-through. `LoadSave.Activation` and
`WakeInCave` call `disableCaveBlack`. `PlayerTeleport.CaveBlack` does the
walk's switch from `SyncCaveState` / `ForceCaveState`.

**The black boxes around the caves (bridge + IL, 2026-12-22, T-1072;
`tasks/notes/pc-2026-12-22f`).** Not the cave-mouth walls above: large
light-blocking meshes with no collider, `MeshFilter` + `MeshRenderer` under a
bare `Transform`, in two groups. `Cave_Blockers/*` (root of scene
`CaveProps_Streaming`, comes with `StreamCaveIn`): 12, one per cave
(`Cave1..7_Blocking`, `Cave_HC_`, `CaveSnow_`, `CaveJunk_Blocking`,
`CaveWest_`, `CaveEast_Blocker`), layer 17, material `black` (Legacy
Shaders/Diffuse, colour 0,0,0), shadows `TwoSided`, always on, 67-1520 m. A
second, inactive `Caves/Cave_Blockers` sits in `ForestMain_v08`.
`Sections/EndGame_Blocking/*` (scene `endgame_streaming`): 6 around the lab
(`EndGameCave Entrance / Artifact / BabyRoom / Office / Boss Cosy_01`,
`EndGameCaveCrawlspaceCosy`), layer 17, not all black (Office:
`CaveGroundAltWet`, shadows `On`). Only `Cave5_Blocking` carries a class:
`CaveBlockingMask.Update` sets its renderer's `enabled` to
`LocalPlayer.IsInCaves` every frame, so `enabled = false` does not hold
there; `shadowCastingMode = ShadowsOnly` hides all of them and keeps the
shadow (each mesh's own mode differs and is put back). From outside, at the
lab and at Cave 6, the black slabs go; the light inside Cave 6 from the
player's view did not change (one place, Ultra Low, daylight; other caves
and higher shadow quality not checked). Not proved to be the exact boxes the
author saw: they are the only large black meshes at both places.

**Collision objects share one name (bridge, 2026-12-22, T-1072).** Within
60 m of the Labskip spot 63 colliders are drawn, 21 over 20 m: the cave rock
is 35 `MeshCollider`s on `Sections/EndgameCaves/Cave_Final_Collision/Collision`
(layers 13 and 17, mesh `default`, not convex), the lab's invisible part 13
`BoxCollider`s on `Sections/HellCorridor/Collision/Collision` (also
`Collision (1)`, `(2)`; layer 25 Blocker), the ground
`.../Cave_Final_Streaming/CaveFinal_Ground/CF_Ground` (481 m), all in
`endgame_streaming`. `EndCollision` (main scene; 12 room children) has
nothing within 60 m there. A filter by the name "Collision" takes rock and
lab together (63 -> 13); the path fragment `Cave_Final_Collision/` the rock
alone (63 -> 28).

State: static `LocalPlayer.IsInCaves` (→ `ActiveAreaInfo.IsInCaves`).

**The flag and the effects can disagree after a restore.**
`ActiveAreaInfo.OnDeserialized` sends `InACave` when the saved
`_isInCaves` is set (and the player is below the terrain) and **never sends
`NotInACave`**. `GotoCave` acts only when the flag differs. So an in-place
restore of a surface save while in a cave left the cave effects on — no
terrain collision, cave streaming — with nothing to switch (author,
v0.22.0). `PlayerStats.NotInACave` has no flag check of its own
(`Clock.IsNotCave`, ocean on, `SetInCave(false)`, MP bookkeeping), so the
plugin sends the message the save's flag calls for outright
(`PlayerTeleport.ForceCaveState`). Senders of `NotInACave` (`ilscan strings`):
`CaveDoor.OnTriggerExit`, `CaveTriggers`, `playerEnterCaveAction`,
`PlayerRespawnMP.Respawn`, `DebugConsole.GotoCave`, `LocalPlayer.GotoCave`.

**The game's own teleport**, `LocalPlayer.Goto(Vector3)` (instance method;
`LocalPlayer` is a component, no static instance): a target where
`Terrain.activeTerrain.SampleHeight(pos) - pos.y > (IsInCaves ? 3 : 6)` is in
a cave → `GotoCave(inCave)`, which sends `InACave` / `NotInACave` only when the
state changes → velocity zeroed → position set. The plugin's practice
teleport does the same (`PlayerTeleport.SyncCaveState`), before moving.

`StreamCaveIn.LoadIn` additively loads `CaveProps_Streaming`; nothing in IL
calls it.

### Rope climb entrances (IL + bridge, v0.24.104-105)

A rope entrance (cave 4: `Caves/CaveRopeClimbDowns/Cave4Rope`, top trigger
`ropeTriggerTop` = `activateClimbTop`, hole `Caves/Cave4ClimbEntrance_Altexit/CaveHole`
with `CaveTriggers` + `caveEntranceManager`, tag `CaveDoor`). *Take* at the
top: `activateClimbTop.Update` sends `enterClimbRopeTop(<its transform>)` to
`LocalPlayer.SpecialActions` (`TheForest.Player.Actions.PlayerClimbRopeAction`):
FSM `climbBool`, `lockGravity`, the body **kinematic, no gravity**,
`_currentRopeRoot` = the rope's parent, the yaw set to the rope's (7.72 for
cave 4 - how a capture on the rope was recognised). State: `LocalPlayer.AnimControl.onRope`.
The whole exit is `playerAnimatorControl.exitClimbMode()` (body back to
physics, FSM bools, `toExitClimb`, then `SendMessage("resetClimbRope")`);
`PlayerClimbRopeAction.resetClimbRope` alone leaves `onRope` set. Going down
the rope crosses the hole's `CaveTriggers`, which sends `InACave` - the cave
state comes from the game, not from a teleport.

**Not in the save.** On the rope the body sits inside the rock around the
hole; a restore after leaving the rope put a free body there and physics
threw it out at ~48 m/s upwards (maks's "shoots me up", cave 4); from inside
the cave it hung, then fell 43 m/s. A plain `tp` to the spot shoves the
player ~3 m sideways out of the rock. A restore made **while on the rope**
keeps the player on it at the captured spot. A `MoveTo` does not end a climb
(`onRope` stayed set after `tp`). The plugin: `Game/RopeTools` (`rope`
header; before a Quick load, leave the current climb and enter the captured
rope; after a Full load, after the hold - its per-frame pin undid a climb
entered before it; Go / `tp` leave a climb).

**The built Climbing Rope and the entry's height (bridge, 2026-10-18,
T-0065).** The player's Climbing Rope (`BuildingTypes.ClimbingRope`,
blueprint 49, `_builtPrefab` `RopeBuilt`, hung from a wall / platform
anchor by `SingleAnchorStructure`) is a plain rope climb: `TriggerBottom`
(`activateClimb`), `TriggerTop` (`activateClimbTop`), `ExitTriggerTop`
(`exitClimb`), all `ropeClimb`, `_itemId` 0; `ropeSetGroundHeight` puts the
bottom trigger 3.5 m above the ground 0.5 s after `Start`. Every built rope
is `RopeBuilt(Clone)` at the scene root - one path for all (`GameObject.Find`
returns the oldest). **`PlayerClimbWallAction` is unreachable**: only a
`wallClimb` trigger sends `enterClimbWall`, and none exists (22
`activateClimb` with inactive ones, all `ropeClimb`). **`enterClimbRopeTop`
does not keep a height**: its climb-over-the-edge animation moves the body
down several metres by root motion, and `stickToRope` then sets y to
`exitTop - 4` for its first climbing frames (`_enteredTop`) - a restore
entered from the top landed at the top (Cave10RopeSection: captured at y 35,
held at 51.12), or, within ~7 m of the bottom trigger, slid past `bottom - 3`
before `doingClimb` was set (an Invoke, 2.6 s): `stickToRope` breaks, its
`exitClimbRopeGround` does nothing, and the player stays in the climb pose in
the ground (`onRope`, kinematic). **`enterClimbRope(<activateClimb>)`** (the
bottom entry) keeps the player's y every frame (`_onRopeAttachPos.y` = the
body's); its grab animation lifts the body ~0.78 m over ~1.2 s, after which a
position set holds; the climb then works (`Vertical` input climbs both ways,
in a cave too).

### Rides: zipline, sled, hang glider, cliff climb (IL + bridge, v0.24.201-202)

All four built in Slot 1 (Creative) over the bridge and ridden by calls
(no input). None is in the save; the plugin: `Game/RideTools` (`ride`
header, `Data/RideState`).

- **Building over the bridge** (Creative): `call
  static:TheForest.Utils.LocalPlayer Create.CreateBuilding <BuildingTypes>`
  (`Zipline`, `LogSled`, `HangGlider`, ...), `Create.PlaceGhost false`, then
  `call <ghost> <Architect>._craftStructure.Build` (or `type
  Craft_Structure` -> `Craft_Structure.Build`) builds it at once. A zipline
  ghost (`ZiplineArchitect`) places its gates by Fire1 - instead `set
  <ghost> ZiplineArchitect._gate1.transform.parent null` where gate 1
  goes (the far end), walk / `tp` to the start, the same for `_gate2`,
  then PlaceGhost + Build. The rider grabs at gate 2's `EnterTrigger`
  (`activateZipLine`) and slides toward gate 1; up to 470 m.
- **Zipline** (`playerZipLineAction` on SpecialActions): `activateZipLine.
  GrabZiplineUpdate` sends `EnterZipLine(<trigger transform>)` on Take.
  It sets `_onZipLine`, stows the weapon, puts the body at the trigger's
  box centre and starts `StickToZipLine`: velocity held at zero until the
  animator's layer-0 state is `_zipIdleHash` (`idleToZip` past 0.39), then
  once `_fixPlayerPosition`: body to `_onRopeAttachPos`; every
  FixedUpdate the body is projected onto the trigger's local z (x 0, y
  -2.5), pushed along its forward (10, Acceleration), capped at 50 m/s.
  It lets go after 1.3 s at low speed, near the ground, or on Take /
  Jump. `ExitZipLine` over 10 m/s starts `PreserveExitVelocity` (a push
  for 1 s, `FpCharacter._doingExitVelocity`). Line paths repeat
  (`Ex_ZiplineBuilt(Clone)/EnterTrigger` for every line): find a line by
  its trigger's position.
- **Sled** (`PlayerPushSledAction`): `activateSledPush.enableSled`
  (needs a Rigidbody on the sled's root) sends `enterPushSled(trigger)`;
  1 s later `connectRigidBody` **destroys the sled's Rigidbody and
  parents its root under the player** (`lookAtTerrain`, local (-1.32,
  -1.3, 3.155)). `exitPushSled` unparents it and adds a Rigidbody (mass
  110, layer 28). A save while pushing therefore holds the local offset:
  a restore put the sled at about (-1.3, -1.3, 3.2) in the world with no
  Rigidbody (bridge, v0.24.200; fixed v0.24.201).
- **Hang glider** (`PlayerHangGliderAction`, disabled until held): a
  built glider's `activateHangGlider.SendPickupGlider` -> `pickupGlider`
  (`holdingGlider`, weapon stowed, the world copy destroyed). Flying
  starts by itself after 0.9 s in the air (`FlyWithGlider`,
  `flyingGlider`, `wasFlying`) and stops on landing. `DropGlider`
  (Drop / AltFire, a rope, raft, sled, sitting, outside +-2200, ...)
  spawns a world glider at the hands. **The game's save drops it first**
  (held gliders are not saved); the capture did the same and so ended a
  flight - since v0.24.201 it drops on the serialization frame only and
  takes it back (the dropped copy is in the save: a same-frame
  instantiate registers in time).
- **Cliff climb** (`PlayerClimbCliffAction`; the climbing axe, item 138,
  carries `activateCliffClimb`): any layer-13 rock (`Collision` meshes,
  2264 of them) within 5 m of the camera, Take with the axe held ->
  `setEnterClimbPos(hit)` + `enterClimbCliff(axe)`, and
  `AnimControl.cliffEnterNormal` / `cliffEnterPos`. It also sets
  `onRope` (enterClimbMode), so `RopeTools.Leave` ends it too.
  `playerAnimatorControl.updateCliffClimb` moves the body by root motion
  along five rays; **after 2 s it ends the climb itself** when the
  averaged normal is under 30 degrees from up or the forward ray misses
  (12 m) - the sloped rock at (465, 62.5, -60) near the Slot 1 spot ends
  every climb that way; a steep wall is needed for a long one (Cave 10's
  climb entrance is near, ~(480, 48, -80), not tried).

- **The oar** (IL + live, tester-2, 2027-01-02, T-2889): `RaftPush.onRaft` makes
  the player a child of `_raft`; while `stickToRaft` its `Update` sets the body
  kinematic, `FpCharacter` off and place and turn to `_driverPos` every frame.
  Take calls `offRaft()` (single player; in co-op by `RaftGrab`): oar hidden,
  `AnimControl.currRaft` null, `EquipPreviousWeaponDelayed` (IL alone: no reading shows the weapon back), then `ShutDown()`:
  `FpCharacter.OffRaft()`, `_state` Idle, parent null, gravity on, kinematic off.
  No timer or network role stops it; called at no oar it skips `ShutDown` only.
- **Bench and chair** (IL; live `UpFromBench` left the player standing at the entry place): `PlayerSitAction.lockPlayerToBench` sets
  `lockGravity`, kinematic and place every frame while `Sitting`, no parent.
  `UpFromBench()` ends it and puts the player at `entryPosition`, where they
  stood before; it does nothing unless the FSM's `seatedBool` is true.
  `forceDisableBench()` (from `disconnectFromObject`) does not ask and does not
  move them (IL; a load that deleted the chair left the body kinematic, one reading). `GoToSleep` sets no parent and no hold (IL, its own code).
  The chair's trigger (`activateBench`) has its own `Sitting`, written by its `Update` alone; `UpFromBench` from outside leaves it True
  and E then only clears it. After an ordinary E to get up the script is off, and E does nothing until the player steps away and
  back: the game's own way (live, tester-2, 2027-01-02). `PlayerSitAction.currentChair` is that trigger, never cleared.
- **The crane** (IL + live, the same; `_triggerTr` IL alone): held while `playerCraneClimbAction._onCrane`; `StickToCrane` sets x, z and the turn every frame, no parent, not
  kinematic. `ForceCraneReset()` asks only for `_triggerTr` (null when nobody is on) and has `CraneTrigger.UnlockPlayer` let go:
  `ExitCraneClimb`, `_state` Idle, `Grabber.Filter` null.
- **The rock thrower** (the same): held while `AnimControl.onRockThrower`. `exitThrower()` has no check; it undoes the hold, `doThrower` then ends
  by itself, the trigger is back after 1 s. `currentTriggerGo` is never cleared.

## Saving and loading

The game uses **UnitySerializer** (`LevelSerializer`, `LevelLoader`,
`UniqueIdentifier` / `PrefabIdentifier` / `EmptyObjectIdentifier`). A
`JSONLevelSerializer` twin exists; the game uses the binary one. All IL.

**A text dump of any moment (bridge, 2026-10-01).**
`JSONLevelSerializer.SerializeLevelToFile("<name>")` (static, ~0.2 s)
writes what a save would hold, as JSON, to
`%USERPROFILE%\AppData\LocalLow\SKS\TheForest\<name>` (a full path is
taken as relative to that folder). `StoredItems` lists every saved
component (`Type`, `Name` = its UniqueIdentifier, `Data` = its fields as
JSON; `None` for a null). It runs the components' `OnSerializing` hooks,
which **write live fields**: with the book open, `PlayerInventory`'s
`_equipmentSlotsIds` becomes `[0, 0]` (the hands stowed) - a dump or a
capture taken with the book open records nothing held. The Quick load
audit diffs two of these (docs/savestates.md).

**Where a save lives.** `PlayerPrefsFile.SetString(PlayerName + "__RESUME__",
base64, useSlots: true)` writes `SaveSlotUtils.GetLocalSlotPath()` +
`__RESUME__` — the path is built from `GameSetup.Mode` and `GameSetup.Slot`
(`Slots`: `Slot1`..`Slot5` only, in `TheForest.Commons.dll`). The previous
file is kept as `…prev`; with Steam Cloud on it is also uploaded
(`CoopSteamCloud.CloudSave`). `CanResume` = that file exists (or the cloud
copy).

**The slot's `info` file** (IL + bridge, 2026-10-10, T-0214). `GameStats.OnSerializing` sets `_stats._day = Clock.Day`, then writes the BinaryFormatter bytes of `GameStats.Stats` to `GetLocalSlotPath() + "info"` and `CoopSteamCloud.CloudSave(GetCloudSlotPath() + "info")`. It runs on **every** `LevelSerializer.SerializeLevel` (the serializer SendMessages `OnSerializing`), not only on a real save. The bytes are read back only by `LoadSaveSlotInfo.LoadStats` (the load screen) and the debug console's `_showgamestats`. A savestate capture skips it (`Game/SlotInfoGuard`).

**Saving** — `PlayerStats.OnSaveSlotSelectedRoutine` (from `JustSave` /
`OnSaveSlotSelected`), in order: drop the glider, close the inventory/pause
view, hide HUD and cams, **force-unload streamed content**
(`GreebleZonesManager.ForcedUnload(true)`, every
`Scene.SceneLoaders[i].ForcedUnload(true)` — `SceneUnloadInCave`),
`ResourcesHelper.UnloadUnusedAssets` + `GCCollect`, `FakeParent.ReParent`
on held item slots, `SaveSlotUtils.CreateThumbnail`, **`LevelSerializer
.Checkpoint()`**, `SaveGameDifficulty`, (MP: `SaveHostGameGUID`), then undo
the force-unload and the reparent. Refused in the overlook area.

`Checkpoint` → `SaveGame(<difficulty or "Creative">, false,
PerformSaveCheckPoint)` → `CreateSaveEntry(name, urgent)` (a `SaveEntry`:
`Name`, `When`, `Level` = loaded scene, `Data` = `SerializeLevel(urgent)`)
→ `SerializeLevelToBytes` → base64 → the slot file. `GC.Collect()` four
times on the way.

**What a serialize costs, by part** (source + bridge, 2026-10-11, T-0072,
Slot 5 on the surface, 167 identifiers, 173 stored components, 251 KB).
`SerializeLevel(bool urgent)` (the string) is a wrapper: `Resources.
UnloadUnusedAssets()`, `GC.Collect()`, **`SerializeLevel(false, null)`**
(`byte[]`, the level itself), `GC.Collect()`, `"NOCOMPRESSION" +
Convert.ToBase64String(bytes)`, and a third `GC.Collect()` when
`ShouldCollect`. The bytes overload alone: 39-47 ms warm (78 ms the first
time) - the object listing with every `OnSerializing` ~27 ms, the 173
components ~8 ms (largest ~6), packing the `LevelData` ~4 ms - split by
`LevelSerializer.Progress` (a static `Action<string, float>` event,
raised `("Storing", n / count)` after each component). The wrapper took
252 ms inside the call (3 collections) but the frames around it were 570
and 327 ms: `UnloadUnusedAssets` is asynchronous, its walk (here merged
with the streaming unload's sweep by `PerfPatches` 5) runs after the call
returns - a stopwatch around the call misses it. Alone, the call
`UnloadUnusedAssets` was one 355 ms frame and `GC.Collect` 83 ms. The data line is
the same either way (`NOCOMPRESSION` + base64 of a `SerV10` stream). Not
thread-safe: `UnitySerializer` keeps its scope in statics (`_seenObjects`,
`_nextId`, `SerializationScope._counter`), so a serialize stays on the main
thread; `OnlyInRangeManager` / `SaveAndLoad` (the other SerializeLevel
callers) have no instance in ForestMain. The savestates' streaming
force-unload of `MainSceneGreebles` + `MainSceneWorldStorySpots` costs ~9
ms, its queued `DelayedCleanUp` sweep ~320 ms over 2 frames (cancelled by
the plugin, *Performance*), the reload a ~35 ms frame.

**Loading** — the title screen sets `LoadSave.ShouldLoad` and loads the game
scene. In it, `LoadSave.Awake`: `ShouldLoad && CanResume` →
`ShouldLoad = false`, `LevelSerializer.Resume()` → reads the slot file, sets
difficulty from `SaveEntry.Name` → `SaveEntry.Load()` →
`LoadSavedLevel(Data)`: a `DontDestroyOnLoad` `LevelLoader` holding the
data, then **`SceneManager.LoadSceneAsync(Data.Name)` — the same scene
again**. `LevelLoader.OnLevelWasLoaded` runs the restore; the second
scene's `LoadSave.Awake` finds `ShouldLoad` false and starts
`Activation(true)` ("Game Activation Sequence"). So **a save load loads
the game scene twice.**

**In-place restore exists:** `LevelSerializer.LoadNow(data,
dontDeleteExistingItems, showLoadingGUI, complete)` builds a `LevelLoader`
in the current scene and runs its `Load` coroutine — no scene load. The
game itself uses `SerializeLevel` / `LoadNow` for `OnlyInRangeManager`
(hide/show item streaming). With `DontDelete` false the loader:

- **only when `LevelData.rootObject` is set** (a partial "object tree"
  save), destroys every live `UniqueIdentifier` whose id is not in the
  save's `StoredObjectNames` (unless `LevelLoader.OnDestroyObject` vetoes —
  nothing in the game subscribes). **A full-level save has no
  `rootObject`, so nothing is deleted** — walls built after a capture
  survived an in-place restore (author's test, v0.20.0: identifiers
  172 -> 172). The plugin does this delete itself;
- recreates stored objects missing from the scene by `ClassId` from
  `LevelSerializer.AllPrefabs` (`Instantiate`), finds the rest by
  `UniqueIdentifier.GetByName` ("Could not find …" if a scene object is
  gone);
- restores components, strips components not in the save, sends
  `OnDeserialized` to each object, and sets `IsDeserializing` around it.
  `Resources.UnloadUnusedAssets` + `GC.Collect` run only when the load's
  time scale argument is 0.

**World pickups are not in the save.** The keycard
(`C6_Props/C6_secretRoom02/Keycard`) has no `UniqueIdentifier` on itself,
its parents or its `_destroyTarget` (logged in game). Taking a pickup runs
`PickUp.ClearOut(fakeDrop)`: fake drop / multiplayer destroy aside,
`_disableInsteadOfDestroy` → `Used = true`, `GrabExit`,
`target.SetActive(false)`; otherwise unparent, `TryPool()` or
`Destroy(_destroyTarget)` (never for `_infinite`). So a taken pickup is
gone until a scene load re-creates it — which is why every menu load
respawns pickups, and why `LoadNow` cannot.

**A pickup taken with the inventory full (bridge, 2026-10-18, T-0053).**
`PickUp.Collect` -> `MainEffect` -> `AddItem` returns false at the item's
max (sticks 10; `HudGui` "can't carry any more") -> `ClearOut(true)` ->
`DoFakeDrop`: when the pickup's own Rigidbody is missing or a trigger (a
greeble stick: `Trigger`'s collider is a trigger) it says false and calls
`PlayerInventory.FakeDrop(itemId, null)`, which instantiates the item's
pickup prefab 1.2 m ahead (`Stick_Dynamic(Clone)`), and the pickup is
cleared like a taken one (unparent, pool); with a solid Rigidbody it says
true and the pickup itself stays as the dropped item. (Not
`_spawnAfterPickupPrefab`: null on `Pool_Greebles/Stick_High(Clone)`,
bridge 2026-10-18, T-0411.) Seen live with a real `Take` press and with
`PickUp.Collect`. The count stays 10; this is what looks like "the stick
vanished" (the old `Pickup gone, inventory unchanged` line).

**Dropped copies and instance ids (bridge, 2026-10-18, T-0411).**
`PlayerInventory.FakeDrop <id> null` makes `Stick_Dynamic(Clone)`,
`Rock_Dynamic(Clone)`, `spear_Dynamic(Clone)`: scene-root objects in
`ForestMain_v08` (layer 28 PickUp), no `UniqueIdentifier`, a `Trigger`
child whose `PickUp._destroyTarget` is the root
(`_poolManagerDespawnCreature` false). Stick / Rock carry `destroyAfter`
(60 s, then every 10 s if the player is over 20 m away); the spear has
none (`BoltEntity`, `CoopDynamicPickUp`) and stays. A Quick load leaves
them (`not at capture (Rock x1, Stick x1)`; only the spear goes, by the
spear rule); a Full load clears them (the scene reloads). **Unity's
instance ids order creation**: scene / asset objects positive, every
runtime-made object negative and lower than all made before it - pool
greebles -4.81 M, a drop after them -4.82 M, the plane wreck a restore
re-created -4.82 M+, the player after a Full load -4.84 M (the counter
runs on across scene loads), an `Object.Instantiate` -4936210 then the
next drop -4936214. The bridge's `#handle` is the instance id. In a
fresh world (after a Full load) the only runtime-made pickups at a scene
root were those drops; the wreck's (`Hull(Clone)/...`) are children.

**A dropped copy's despawn timer, and making one again (bridge,
2026-10-18, T-0418).** `destroyAfter` (decompiled): with a positive
`destroyDistance`, `Start` runs `InvokeRepeating("destroyMe", destroyTime, 10)`, and
`destroyMe` destroys the root only while the player is over
`destroyDistance` away. `Stick_Dynamic` / `Rock_Dynamic` have 60 / 20,
`useUnscaledTime` false. **`OnDisable` cancels the invoke and `Start`
never runs again**, so a copy that was hidden (taken, kept by
`PickupKeeper`) and shown again never despawns: live, `IsInvoking
destroyMe` True before a `PickUp.Collect`, False after it, and still False
once a Quick load had put the rock back. Live despawn: two copies dropped
at (428, 78, -4), the player 28 m off; still there 34-46 s after the
drop, gone within the next 25 s. **`PlayerInventory.FakeDrop(id, null)`** is
`Object.Instantiate(Item._pickupPrefab ?? view._worldPrefab, held position
+ forward * 1.2, identity)` plus `PlayItemCustomSfx` at the player. The
inventory drop (`InventoryItemView`, `OnItemDropped`) and `VendingMachine`
instantiate the same `_pickupPrefab`. **`Object.Instantiate(ItemDatabase.
ItemById(57)._pickupPrefab)`** (`Items[35]`, a `Transform` named
`Stick_Dynamic`; Rock `Items[32]`, `Rock_Dynamic`) makes a copy just like a
drop: the same 8 / 7 components, children, scale, tag and layer, and
`PickUp` fields (`_itemId` 57, `_amount` 1, `_destroyTarget` the new root).
Its `destroyAfter` is invoking (a fresh 60 s). `PickUp.Collect` took it
(stick count 0 -> 1). Made at the prefab's own origin it falls (-38 m/s)
and keeps that velocity when only `Transform.position` is set (it went
through the ground). Position plus zeroed `velocity` / `angularVelocity`
put it to rest within 0.02 m of the captured pose. A Quick load of the
capture then removed both re-made copies (`removed 2 item(s) made since
the capture (Stick x1, Rock x1)`): their ids are below the capture's mark.
**Re-arming the timer works.** No game field keeps the timer's start or
time left (ILScan: every `destroyTime` write is on other objects), and
Unity's invoke API cannot read the time left. Live, with the player 30 m
off, `CancelInvoke destroyMe` + `InvokeRepeating destroyMe 5 10` on a
5 s old copy, and on a put-back copy with no timer, made each go 3-7 s
later; the untouched control stayed. Invoke counts scaled time:
re-armed at 4 s under `timeScale` 0.25, a rock was still there 9 s
(real) later and gone by 21 s. A copy made by `Instantiate` was already
invoking when it was next listed (its `Start` had run).

**Dropped copies across a Full load (bridge, 2026-10-21, T-0422,
v0.24.392).** The `Stick_Dynamic` / `Rock_Dynamic` prefabs carry no
`UniqueIdentifier` or `StoreInformation` (Stick: `MeshFilter`,
`MeshRenderer`, `BoxCollider`, `Rigidbody`, `destroyAfter`, `rockSound`,
`FixRackPosition`; Rock the same less the renderer and rack fix, plus
`PhysicsSfx`), so the game's save never holds them: a stick and a rock
dropped at (428, 78, -4) and captured (`dropped` line `...@p,t4.06`) were
gone after `restore t422a load` (`find _Dynamic` 0). `Object.Instantiate(
prefab, captured pos, captured rot)` on the frame after the restore's done
callback (the end of the Full load's hold, ~1 s after "in game") made both
at their captured positions (to the 0.01 m listed); they still lay there
12 s later (past `RemoveLatePickups`' 10 s), `IsInvoking destroyMe` True a
few frames on; `CancelInvoke` + `InvokeRepeating destroyMe 8 10` with the
player 30 m off: there at +5 s, gone by +11 s. **The world key changes with
a Full load** (`NatureKeeper.WorldKey` `18ff7ac5-2026110` at the capture,
`18ff7ac5-2543666` after), so a later Quick load of the same capture is
"another world" (threshold 0): it removed two hand-made copies at the
captured poses (`removed 2 item(s) made since the capture (Stick x1, Rock
x1)`) and made none again (mended in T-0450: docs/savestates.md).

**Live animals sit at the scene root too (bridge, 2026-10-18, T-0415).**
`AnimalSpawnController` spawns from `PoolManager.Pools["creatures"]`
(`Pooling/Pool_Creatures`, `dontReparent` true), so `rabbitGo(Clone)00n`
and `lizardGo(Clone)00n` are roots with negative instance ids and no
`UniqueIdentifier` (`animalAI`, `animalHealth`, `CoopAnimal`, an
`AnimalDespawner` added by `SetupAnimal`). `rabbitGo` carries
`rabbit_ANIM_base/Trigger` (inactive while the rabbit runs; `rabbitEvents`
turns it on when trapped, in multiplayer): a `PickUp` of item 77 `Rabbit
Alive`, `_destroyTarget` the root, `_poolManagerDespawnCreature` false. A
trap's rabbit comes from the same pool (`trapTrigger.SpawnTrappedAnimal`).
`AnimalSpawnZone.SpawnedAnimals` loses an entry only through
`AnimalDespawner.UpdateSpawnState` (or the zone's `OnDisable`), and the
pool counts its instances in `_spawned`: an `Object.Destroy` from outside
leaves a dead entry in both (zone 6 with one `null`, pool `Count` 6 after
the v0.24.350 restore destroyed a rabbit). Birds (`lb_*(Clone)`,
`Object.Instantiate`) and lizards carry `CoopAnimal` as well; a goose root
(`gooseGo(Clone)n`) has `newGooseAi`. Test recipe: `call
Pooling/Pool_Creatures SpawnPool.Spawn <rabbitGo prefab: a zone's
Spawns[0].Prefab>`, set its `Transform.position`, then `call
CoopAnimalSpawner AnimalSpawnController.OnSpawnedFromAssetBundle <h>
<zone>` (`SpawnOneAnimalForZone` found no spawn spot at (428, 78, -4)).

**An animal's health, hurt skin and poison (bridge, 2026-10-18, T-0425,
v0.24.358).** `animalHealth` sits on the animal's root (`rabbitGo(Clone)00n`).
Its state is not in the save, and a Quick load leaves all of it as it is:
- `Health` (public int; a rabbit's `startHealth` is 4). It is written only by
  `Hit`, `HitFire` and `resetHealth` (ILScan). A rabbit set to 1 and 2 after a
  capture still had 1 and 2 after `restore`, with the same handles.
  A `set` back holds: `Health` 4, `Hit 3`, then `Alive` with 1 left.
- Skin damage: `ApplyAnimalSkinDamage(dir)` (sent by `weaponInfo` and
  `ArrowDamage`) adds 0.5 (clamped to 1) to `_Damage1`-`_Damage4` (dir 0-3)
  in `mySkin`'s `MaterialPropertyBlock` (rabbit: `char2_rabbitOld`). The
  live values are read by `mySkin.GetPropertyBlock` into a block. Damage
  1 / 0.5 on `_Damage1` / `_Damage3`, made after a capture, was still there
  after `restore`. `ResetSkinDamage()` (private) zeroes all four.
- Poison: `Poison()` hits for 2, then `InvokeRepeating("HitPoison", 0.5,
  5-6 s)` (2-3 damage each) and `Invoke("disablePoison", 40-60 s)`. The
  durations are random and not stored. A rabbit poisoned after a capture
  was still `IsInvoking HitPoison` after `restore` and lost 3 more health
  in 7 s. `CancelInvoke("HitPoison")` + `("disablePoison")` stopped it,
  with no loss over the next 7 s.
- A death (`Hit` to below 1): `Die()` -> `ai.goRagdoll()` + `resetHealth()`.
  The root goes inactive at once (despawned to the pool) with `Health` back
  at `startHealth` and the skin cleared. A Quick load does not bring it back
  (still inactive after `restore`).

**An animal's death, spawn and pool, and what a Quick load leaves (bridge +
decompiled code, 2026-10-18, T-0428, v0.24.360, Slot 1 at (428, 78, -4)).**
- `Die()` also lowers its zone's cap: `SpawnedFromZone.MaxAnimalsTotal--`
  and `AddSpawnBackTimes.Enqueue(Time.time + DelayAfterKillTime x
  RespawnDelayRatio)` (180 s in a rabbit zone); `MainThreadRefresh` gives
  the cap back as each time passes. The old `sceneTracker` counters drop
  too: `maxRabbitAmount -= 2` (12 -> 10), and `animalSpawnFunctions.
  despawn()` does `currRabbitAmount--` (0 -> -2 after two zone rabbits died;
  only `animalController.SpawnAnimal` raises it). The dead root stays in
  `zone.SpawnedAnimals` (only `AnimalDespawner.UpdateSpawnState` or the
  zone's `OnDisable` removes an entry) and keeps its `AnimalDespawner`. A
  Quick load leaves all of it (cap 7 and one back time after the restore).
- The corpse is a root `<animal>_RAGDOLL(Clone)` (`clsragdollify.
  metgoragdoll`: `Object.Instantiate`, with `destroyAfter`); rabbit, deer and
  raccoon ones were removed by the T-0411 restore as items made since
  (`Rabbit Dead x1, GenericMeat x2`).
- The pool reuses roots: `SpawnPool.Spawn(prefab)` takes
  `PrefabPool._despawned[0]` (despawns append at the end). Moving a root to
  index 0 first (`_despawned.Remove` + `Insert 0`) got that exact root (same
  instance id) back. Rabbits' `PrefabPool`: `cullDespawned` true,
  `cullAbove` 6, `cullDelay` 30, `limitAmount` 14 - with more than 6 a
  despawned root can be destroyed, and the next spawn is a new id.
  `SpawnPool.GetPrefab(instance)` gives the prefab (`rabbitGo`);
  `prefabPools` is keyed by prefab name.
- A respawn the game's way: `SpawnPool.Spawn` + the root's position, then
  `AnimalSpawnController.OnSpawnedFromAssetBundle(go, zone)` (=
  `SetupAnimal`: random yaw on `GetChild(0)`, `startUpdateSpawn`,
  `setSnowType`, `zone.SpawnedAnimals.Add`, the `AnimalDespawner` set to the
  zone, 70 m, every 1 s). The dead root's old entry makes it listed twice
  (zone count 5 -> 6), so remove it first. Two rabbits brought back this
  way walked off within 3 s, `homeState`, skin renderer visible, zone count
  unchanged. A respawned root that keeps its old `AnimalDespawner` and sits
  70 m+ away behind the player (the prefab's spot, (0, 70, 0)) is despawned
  again within 1 s - position it in the same frame as the spawn.
- `AnimalDespawner.UpdateSpawnState(false)` despawns the game's way: the
  entry leaves the zone list (6 -> 5), the root goes to the
  pool (`IsSpawned` false), the despawner component is destroyed.
- Setting a live animal's root `Transform.position` holds (it settles onto
  the ground, then stays; `homeState` after 3 s). Root rotation stays
  (0, 0, 0): the facing is on `animalAI.animatorTr` (the `*_ANIM_base`
  child; a deer's `GetChild(0)` is `currentWaypoint`, not the animator), and
  a yaw set there held.
- Zones: `CoopAnimalSpawner`'s `AnimalSpawnController.Zones` (131, from
  `GetComponentsInChildren`); rabbit / lizard zones spawn `rabbitGo` /
  `lizardGo`, deer zones `deerGo` / `raccoonGo` / `squirrelGo`, all with
  `animalHealth` and `CoopAnimal`. `animalController` (161, `_creatureSetup`)
  spawns fish and turtles, with no zone and no `AnimalDespawner`.

**Thrown things are scene roots too (bridge, 2026-10-18, T-0416).**
`PlayerInventory.ThrowProjectile` (private; lit = `UseAltWorldPrefab`
false) instantiates the held view's world prefab, and `FireRangedWeapon`
instantiates the ammo prefab. Both come out at a root in `ForestMain_v08`,
with a negative instance id and no `UniqueIdentifier`:
- a lit flare: `FlareSpawn(Clone)`, layer PickUp but no `PickUp`, with
  `destroyAfter` 60 s;
- a flare-gun flare: `Flare(Clone)`, with `FlareWeapon` (destroys itself
  after `Amount` s);
- a molotov: `Molotov(Clone)`, with `Molotov`. Its `SmirBroken`
  `MasterFireSpread` spawns the fire as `Pooling/Pool_Particles/Fire(Clone)`
  and despawns it in `OnDestroy`. The break adds `destroyAfter` 4 s;
- a timed bomb or dynamite: `Bomb_Timed(Clone)`, with `Bomb` (`WaitTime`
  3). `Bomb.Explode` unparents its `Explosion` (`Explode`: blast at +0.1 s,
  `CleanUp` at 7 s) and `explodeReactTrigger` (`effigyRangeDetect`) to the
  root. A rabbit it kills leaves `rabbitExploded(Clone)` gibs
  (`destroyAfter`).

A Quick load leaves them all: a bomb thrown 0.2 s before `restore` blew up
3 s after it. `Object.Destroy` on the bomb root before its fuse runs out
cancels the blast (no `Explosion` 4 s later). Other roots appear on their
own in play and are not thrown things: `QuickSelectViewPool` (a UI pool,
made lazily at the first equip), pooled animals with a `currentWaypoint`
root each, and unequipped held items (`MolotovHeld`, ... carry
`HeldItemIdentifier` (`TheForest.Items.Inventory.HeldItemIdentifier`,
ILScan) + `FakeParent`, inactive, at the root; equipped, they
sit under `rightHandHeld`). Pool membership:
`PathologicalGames.SpawnPool.IsSpawned(Transform)` (`PoolManager.Pools`,
11 pools). A root `Rock_Dynamic(Clone)` keeps its instance id through a
Quick load, which leaves it where it rolled. Setting its `Transform.position`
back and zeroing the `Rigidbody` velocities holds it there.

**Fire, and what a Quick load leaves of it (bridge + decompiled code,
2026-10-18, v0.24.357, T-0419).** Thrown fire (molotov, flare) reaches
things by `MasterFireSpread.SpreadFire`: `SendMessage("Burn")` to every
collider within `FireSpread` m. Who answers:
- **Bushes, saplings, trees** - their pooled views carry `FireDamage`
  (`Pool_Bushes/GreenBush_High(Clone)`: `DestroyWhenComplete`, `MyBurnt`
  `GreenBushCut`, `FuelSeconds` 8) or `FireDamageTree : FireDamage`
  (`Pool_Trees/*_High(Clone)`, `FuelSeconds` 15, no `MyBurnt`). Every
  `FireDamage` in the scene is such a view (a census of the type, active or
  not: only `Pool_Bushes` / `Pool_Trees` clones). `Burn()` nulls
  `LodBase.CurrentLodTransform` and `LodBase`, then calls `Ignite(pos, 0)`.
  The spread (`Spread`, every ~2-3 s) calls `Ignite(pos, gen + 1)` on a
  neighbour's `FireDamage` (its LodBase left alone), else
  `SendMessage("Burn")`. `Ignite` sets `isBurning`, spawns
  `Pool_Particles/Fire(Clone)` per fire point (`FireParticle`, `Parent` =
  the FireDamage) and swaps in `BurnMaterial`. `Update` burns
  `usedFuelSeconds` up to `FuelSeconds` (smoke from
  `Prefabs.SpawnBurntDustAndSmokePS` at 85 %), then calls
  `FinishedBurning`: a bush instantiates `MyBurnt` (a root
  `GreenBushCut(Clone)`, three falling pieces, gone ~3 s later by itself)
  and destroys its view; a tree (single player) only stops, with no
  lasting mark. **A bush lit by `Burn` loses its scene object at once**:
  the LOD with no view destroys itself (`DestroyInsteadOfDisable`, as after
  a cut). `Nature_Spawned/GreenBush_49` was destroyed 0.3 s after `Burn`;
  its view burned on as an orphan (still `IsSpawned` in `Pool_Bushes`).
  `LodBase` is a private field declared on `FireDamage`: read it through
  that type, not a subclass.
- **Built fires and cave fires** - `Fire2` (`_lit`, `_fuel` are
  `[SerializeThis]`; `Burn()` lights an unlit one; `On()` / `Off()` are
  private). `Off()` hides `FlamesAll` and the `FireDamage` child and leaves
  `ModelLit` with the burnt material. The cave fires
  (`Cave_FiresAll/C<n>_Fires/Cave_FireBuilt(Clone)`, 19) have **no
  `StoreInformation`: they are not in the save**.
- **Effigies** - `enableEffigy` (`lightBool` and a `SerializableTimer` are
  saved). `lightEffigyReal` turns on `fires` and `effigyRange` (scares
  cannibals) and hides `BirdMarkers`. `receiveLightFire` also calls
  `Invoke("ShutdownFire", duration - 3)` and `Invoke("die", duration)`
  (`duration` 600 on the small one); `die` destroys the effigy and drops
  bones / skulls / rocks. `OnDeserialized` with `lightBool` lights it again
  and invokes both from the timer, which runs from the effigy's `Awake` (its
  build), not from the lighting.
- **Cannibals** - `EnemyHealth.Burn` (`singeBurn` unless doused): `Fire[]`
  on, `onFire`, the burnt skin material, `InvokeRepeating("HitFire", 2,
  1)`, `Invoke("disableBurn", 4 / 7-14 s)`. `defaultMat` is null on
  `mutant_male`, so nothing ever puts the skin back (a pool re-use
  neither). `disableBurn` is the game's own end (fire off, `HitFire`
  cancelled, `toBurnRecover`). `OnDisable` / `OnEnable` reset all of it.
- **Animals** - `animalHealth.Burn`: `Fire` (`AnimalFireGo`) on,
  `InvokeRepeating("HitFire", 3, 3)`, `Invoke("cancelFire", 15)`;
  `cancelFire` is the end.
- **The player** - `PlayerStats.Burn`: `IsLit`, `PlayerFlames`,
  `InvokeRepeating("HitFire", 0, 3)`, `Invoke("StopBurning", 10)`.

**Burning plants, flame by flame** (IL, tasks/notes/T-2292-answers.md on claude/project-thread-zj7gso, 2026-12-24):
`Ignite` lights the one of `FirePoints` nearest to the fire; a pass every `SpreadInterval` + 0 to 1 s lets each lit
point light its nearest unlit one (`BurnPoint`: the pool's flame at the point's `Position`, upright, no parent, no size).
Each `FireParticle` has fuel of its own and goes back to the pool at once, without a fade. `BurnMaterial`
replaces the shared material of the `Renderer` beside the `FireDamage` (not if `Structure`), `AdditionalBurnMaterials`
are more such pairs; `_BurnAmount` is written to their property blocks, used seconds / `FuelSeconds`, up to 0.99.
`FinishedBurning` is virtual and `FireDamageTree`'s own does not call the base. Lit by a neighbour, a plant keeps its
scene object, so distance can send its view back half burnt (the fire stops, the used seconds stay on the view).

**After a Quick load** (live: each one captured, lit, restored):

| Lit since the capture | Left by the Quick load |
|---|---|
| A tree (`FireDamageTree.Burn`) | still burning: `isBurning` True, 3 `Fire(Clone)` around it, `usedFuelSeconds` 3.6 |
| A bush, burnt out | gone for good: the scene object went at the light, and nothing keeps it |
| A bush, mid-burn | gone, its orphan view still burning |
| A built fire (`FireBuilt`, in the save) | `Lit` False from the save, but its flames, light, `ModelLit` and fire-damage child still on |
| A cave fire (not in the save) | lit, its fuel still draining (117 of 120) |
| A small effigy (in the save) | `lightBool` False, but its fire and `effigy_range` on and `die` still invoked |
| A cave cannibal (family kept by the restore) | `onFire`, `HitFire` running: health 35 -> 31 -> 27 after the restore |
| A surface cannibal | out: the families' re-setup despawns it (`OnDisable`) |
| A rabbit (kept, T-0415) | `AnimalFireGo` on, `HitFire` invoking, health not back (1 of 4) |
| The player | out: the restore's wash (`GotCleanReal` -> `StopBurning`); only a stale `Invoke("StopBurning")` is left |

**What puts each out (live):**
- A `FireDamage`: `enabled = false` then `true` (its `OnDisable` is
  `StopBurningEvent` + `StopBurning`: particles despawned, sound stopped,
  material back), then `usedFuelSeconds = 0`. Result: `isBurning` False,
  no `Fire(Clone)` left.
- An orphan bush view: `SpawnPool.Despawn` on `Pool_Bushes` (its
  `OnDisable` puts the fire out too).
- A `Fire2`: `Off()`, then `ModelLit` inactive for the never-lit look.
  `Burn()` lit it again afterwards.
- An effigy: `CancelInvoke("die")` and `("ShutdownFire")`, `fires` and
  `effigyRange` inactive, `BirdMarkers` active. Lighting it again worked.
- A cannibal: `disableBurn()` (health stayed 30 over 6 s; a pending
  `disableBurn` invoke is left to cancel).
- An animal: `cancelFire()` + `CancelInvoke("cancelFire")`.

**A creature's burn length, and lighting one again (bridge + IL,
2026-10-22, v0.24.401, T-0424).** `EnemyHealth.Burn` picks the length as a
local (`Random.Range(7, 14)`; 10 creepy_fat; 5 fireman / creepy_boss;
`singeBurn` 4) and hands it only to `Invoke("disableBurn", num)` (`call
MonoBehaviour::Invoke(string, float)`; `Burn` calls `singeBurn` unless
`douseMult > 1`); both guard `HitFire` (2 s, then every 1 s) and
`disableBurn` with `!IsInvoking`, so the end is fixed at the first light.
Every lighter (molotov, flare, spread, weapons) reaches it by
`SendMessage("Burn")`. Its copy in `spawnParticleController.burnDuration`
(`num + 7`) is unreliable: `SendMessage` is not delivered while the
cannibal's skeleton is inactive (far, or just rebuilt), and it read 0 / a
stale value there. A sleeping cannibal hit by `Burn` dies (`HitReal` takes
100 while `sleepBOOL`: 43 -> -56). An animal's burn is fixed: `HitFire` 3 s
/ 3 s (5 + 1 a tick), `cancelFire` at 15 s; its `AnimalFireGo`
`spawnParticleController` has `animal` True (the spawned fire is destroyed
on disable; a cannibal's is left to its own timer). Lit again by hand,
without `Hit` (live): a regular cannibal = each `Fire[i]` on +
`setFireDuration(left + 7)`, `onFire`, `pmCombat` `onFireBool` true,
`pmCombat.enabled = true`, `SendEvent("goToOnFire")` (a global transition
to `burning`), `InvokeRepeating("HitFire", first, 1)`,
`Invoke("disableBurn", left)` - state `burning`, damage ticking, out on
time, also on a member the families' rebuild had just made; a creepy the
same with `Animator.SetBool("onFireBool", true)` and `StartOnFireEvent()`
instead of enabling the FSM; an animal = `Fire` on, `InvokeRepeating
("HitFire", first, 3)`, `Invoke("cancelFire", left)`. Before T-0424 a
Quick load put out a cannibal and a lizard burning at the capture
(`fire: 1 put out (cannibal x1)` / `(animal x1)`; the rebuilt member not
burning).

**Flames at a death (IL, tester-1, 2026-12-24; tasks/notes/T-2271-questions.md; not seen live yet).**
`mutantTransferFire.transferFireToTarget` runs at the body SWAP, not at
the death: for a cannibal in its `spawnDummy` routine (the death
animation to its end, then 2 s and 0.5 s), for a creepy or an animal in
`clsragdollify.metgoragdoll` (an animal at once in `Die`, `creepy_fat` /
`creepy_male` at the latest 6 s after the death). Only markers active at
that moment are moved. Each flame is told `disableFollowTarget` and
becomes a transform child of a bone of the new body (the bone at the
marker's parent's index in `allBones`), with the marker's local place
and turn. Its time is not changed: burn length + 7 s from lighting
(`destroyTimer`). Nothing clears `spawnedPrefab`. If the burn length
ended before the swap the markers are off and the flames stay
parentless until their timer. A marker with its `animal` flag set
destroys its flame when disabled, and an animal's `AnimalFireGo` has
it True (live, T-0424, above): by the code its flame does not live
through the swap (B3 looks). Birds and bats do not
transfer: their body gets `enableFire` (`setupCreepyFire`: the body's own
`fire` objects on, each off after 7 to 12 s). No sound is started or
stopped in the flame code; `onFireEventInstance` is a creepy's and the
boss's (started in `Burn`, stopped by `disableBurn`, `OnDisable`, and in
`Die` for the boss only), an animal's only for a deer.

**A flame object, live (bridge, tester-2, 2026-12-24; tasks/notes/pc-2026-12-24i-tester2/run.md on claude/project-thread-49tq62).**
`EnemyFireBody(Clone)`: Transform, ParticleSystem, ParticleSystemRenderer,
`enemyParticleFireController`, `destroyTimer`; no children, no Light, no
FMOD emitter, no AudioSource. Its ParticleSystem: `startLifetime` 4,
`simulationSpeed` 2, so a particle lives 2 real seconds (live, 2026-12-24).
A regular cannibal has 3 fire markers. A
flame is visibly out (0 live particles) well before its object goes: a
4 s singe shows for 7.4 s, a doused burn for about 11.6 s, the object
lives 14 to 21 s. While alive the flame has no parent; at the swap
(about 6 s after the kill) it is a child of the dummy's `char_Spine2`,
`char_LeftArm`, `char_RightUpLeg` with its own size kept (1.10 on a bone
of 1.10; a creepy's 1.45 on 1.10, on `char_bnd_Spine1_jnt`,
`_Spine5_jnt`, `_R_Front_Feeler_1_jnt`, `_L_Hip_Split_jnt`). A singed
one's swap comes after its burn: its flames stay parentless. A lizard's
flame goes with the live animal, none on its body. The crackle is
`event:/fire/burn_flesh`, one that runs.

**An animal that is not seen stops animating (IL + live, tester-2, 2026-12-24; tasks/notes/pc-2026-12-24s-tester2/run.md on claude/project-thread-lbkwvk).**
`animalAI.Update` switches the animator off when the animal's renderer
is not visible, it is over 10 m away and more than 90 degrees off the
player's facing; crocodiles are exempt. Live: with every renderer off at
each camera's cull, raccoon, squirrel, deer and boar stood still (boars'
animator off in 44 of 48 samples, 0 of 53 in the control) and moved again
at once when the renderers were left alone; none vanished. The geese's
`newGooseAi` reads "visible" too (IL, not tested live).

**Streaming comes back by itself.** `ForcedUnload(bool)` on
`GreebleZonesManager` and `SceneUnloadInCave` only sets `_forcedUnload`;
`SceneUnloadInCave.Awake` registers `CheckInCave` with
`WorkScheduler.RegisterGlobal`, which re-evaluates it (in caves or forced →
`Unload()`, else `Load()`). Despite its name, `SceneUnloadInCave` unloads
**surface** scenes while you are in a cave.

**In game (author, v0.20.0, Creative, capture 252 KB in 312 ms):**
restore in place took 130 ms and put the inventory back, but left new
walls and did not bring taken pickups back; restore with load (4.7 s,
"notably very fast") put everything back. Reloading the slot save in place
teleported to the save's spot and reset the inventory; loading the slot
without the menu (5.2 s) put everything back. Held items survive an
in-place inventory restore.

**v0.20.1 in game (author):** in place (122 ms) deleted exactly the 5 new
objects (`Ghost_Ex_WallChunk(Clone)` x2 and their `Trigger`s,
`Ex_WallChunkBuilt(Clone)`), put back 3 kept pickups, emptied the hands and
the inventory - but left the HUD's "GATHER LOGS 0/4". Restore with load:
5.0 s to `FinishGameLoad`; a menu load of the same save, click to in game
by stopwatch, 6.95-7.45 s.

**Build missions** (that HUD line): `BuildMission` keeps a static
`ActiveMissions` tally per item. `Craft_Structure.Initialize` /
`SwapToNextGhost` / `AddIngrendient_Actual` add to it through static
`AddNeededToBuildMission(itemId, amount, isCancelling)`; cancelling a ghost
runs `SpawnBackIngredients`, which for each ingredient calls
`AddNeededToBuildMission(required._itemID, -(required._amount -
present._amount), true)` and then spawns the committed items back as
pickups. Destroying a ghost directly skips it, so the plugin makes the same
call (without the spawn) before deleting one. The tally is floored at 0
(`Mathf.Max`), so it can drift below the real sum and never recover;
`BuildMission.ActiveMissions` is static and a Full load gives exactly the
sum over the blueprints' `Initialize` (bridge, v0.24.203).

**A blueprint across a Quick load** (IL + bridge, v0.24.203):
`Craft_Structure.OnDeserialized` sets `enabled = false` (normal - it is
enabled while grabbed) and calls `Initialize`, which returns at once when
`_initialized` - so a blueprint kept through LoadNow gets its saved
`_presentIngredients` but neither its pieces redrawn nor its HUD share
changed. `BuildIngredients.SetBuilt(n)` only switches pieces ON (layer
21, the built material); there is no reverse. A blueprint LoadNow creates
from its prefab is set up properly - hence `Game/BlueprintKeeper` deletes a
changed one first. The building's own script on the blueprint (live and IL,
tester-2, 2027-01-02) has an `_initialized` as well, set only in its
`OnDeserialized`, not by placing it by hand. For
`WallDefensiveChunkReinforcement` that runs `OnPlaced` again, which ADDS the
cost to `_requiredIngredients` (10 + 15 became 20 + 30) and overwrites
`_wallRoot`, the outline's root; `OnDestroy` removes only the root the field
holds then. Once true the load does not take it back. Bridge, crane, dock,
floor, foundation, garden, raft, roof, stairs (both), wall chunk and zipline
set it in the same place; what a second setup does there was not read (the
wall's cost stays, the bridge threw in `NewLog`, most likely from it). `BlueprintKeeper.BeforeLoad`
sets it on the unfinished ones. A blueprint lives on `Ghost_<X>(Clone)` (a
`PrefabIdentifier`) with the `Craft_Structure` on its `Trigger` child (a
`StoreInformation` of its own). The crafting cog (`CraftingCog`,
`_ingredients`) is not in the save; closing the inventory returns its
items (`IngredientCleanUp`), and the game's save routine never runs with
the inventory open (it saves from the pause menu and closes that first).

**A savestate from another save duplicates the player.** Restoring in
place a Hard save's state inside a Creative game produced a second player
beside the first, mirroring input, with its own inventory — Tab closed one
inventory and opened the other (author, v0.22.0). The player's
`UniqueIdentifier` id differs between saves (a GUID, e.g. `9164e836-…`,
logged in v0.22.1), so `LoadNow` does not find the saved player and
instantiates it from its prefab, while the live one is never deleted.
v0.22.1 refused such restores; **v0.22.2 adopts the saved player
instead**: before `LoadNow`, every identifier under the player that the
save lacks gets the id of the saved object with the same
`GameObjectName`, `ClassId` (prefabs) and `ParentName`, shallowest first,
on a unique match only (`SavestateBridge.AdoptPlayer`). The `Id` setter
re-registers the object with `SaveGameManager.SetId`.

`LevelSerializer.StoredItem` (IL, `SerializeLevel` lambda): `Name` = the
object's `UniqueIdentifier.Id`, `GameObjectName` = its name, `ParentName`
= the **direct parent's** identifier id (none when the parent has no
identifier), `ClassId` = the `PrefabIdentifier`'s class, prefabs only.

**Not only the player has per-game ids.** The inventory's item views
(`Spear_Upgraded_Inv`, `CraftedBomb1`...`5`, ...) are identifiers
**outside** the `player` hierarchy (the delete step, which skips the
player, deleted 140 of them in a Normal game restoring a Hard state), and
the save rebuilt its own set: a second inventory with the saved items
(author, v0.22.2). So once the player is foreign, the plugin adopts ids for
every live identifier the save lacks, not just the player's (v0.22.3).

Creative is chosen before the game loads and is not in the save data:
`LoadSave.Activation` instantiates `Prefabs.GameModePrefabs[GameSetup.Game]`
(`GameMode_Creative` for Creative), and the menu sets `Game` from the
slot's `difficulty` pref (`Resume`; `SaveSlotUtils.SaveGameDifficulty`
writes "Creative" or the difficulty on every save). So a Full load after
`GameSetup.SetGameType` comes up in that mode; leaving Creative, its
`OnDestroy` / `RestoreSettings` puts the three cheats back (v0.24.211,
bridge: both ways clean).

**The prefab list is empty after a new game** (bridge, 2026-10-05).
`LevelSerializer._allPrefabs` (ClassId -> prefab; `AllPrefabs` drops
destroyed entries each frame) is what `LevelLoader` makes a saved object
from when the scene lacks it - with no entry it makes an empty
`CreatedObject` at (0, 2000, 2000). Only two places fill it:
`LoadAsync` (the title screen's load of a save: instantiate Resources
`PreloadingPrefabs`, whose `SaveGameManager.requiredObjects` holds 352
prefabs, then `InitPrefabList`) and `PlayerSpawn.LoadMpCharacterDelayed`
(a client). A new game does neither and the game scene's own
`SaveGameManager` has no `requiredObjects`, so in a launch whose first
game was New the list stays at 0 (read live) - and stays filled once
filled (it survives the title screen). Then `LoadSavedLevel` in game made
the player an empty object: `Activation` waited for
`LocalPlayer.Rigidbody` and the screen stayed on LOADING (three captures,
same mode and across, in the plane and outside). Instantiating
`PreloadingPrefabs` in game would replace the scene's `SaveGameManager`
(its `Awake` destroys the one with fewer `requiredObjects` - and its id
table), so the plugin reads the asset's list without instantiating it
(`Game/PrefabList`); over the bridge, pointing `SaveGameManager.instance`
at the asset for one `InitPrefabList` call gave 352 and the load worked.

**Game mode and difficulty are set up as the game loads** (decompiled +
bridge, 2026-10-05). `GameSetup.SetDifficulty` publishes `DifficultySet`;
`GameSettings` refreshes `Survival`, `Animals` and `Ai` from it (Hard vs
Normal, live: cannibal damage x2 / health x1.5-2.25, attack chance 2.5,
health regen 0.5 / s vs 2, frost x3, polluted water 20, animals 0.4 vs
0.6). `mutantSpawnManager` sets its caps by `IsHardMode` (Hard 4 skinny +
2 regular; Normal 6 skinny; Peaceful 8 + 2 with no sleeping spawns), and
`Cheats.NoEnemies` is `Peaceful && !Creative` or `Creative && !Allow
enemies` - Peaceful starts no spawners. `PlayerInventory` does not pause
time in the inventory on Hard / Hard Survival. None of this is in the save:
`LevelSerializer.Resume` sets the difficulty from the save's name
(`Creative` -> Peaceful + `SetGameType(Creative)`; it never sets Standard),
`TitleScreen.Awake` resets Standard / Normal, `OnNewCreativeGame` is
Peaceful too - so a Creative game is always Peaceful underneath. The
`Cheats` statics outlive every load; only `GameMode_Creative` (its
`Awake` / `OnDestroy`) and the console write the mode's four.

**Loading from the title screen needs the menu's loader** (v0.24.211-212).
`LoadSavedLevel` called at the title screen loads the game scene and hangs
on LOADING: `Activation` waits for `LocalPlayer.Rigidbody` and the player
is never built. The menu's loader (`TitleSceneMain/Loading`, `LoadAsync`;
`TitleScreen.OnSlotSelection` activates it) first instantiates Resources
`PreloadingPrefabs` and calls `LevelSerializer.InitPrefabList` - the
prefabs a save's objects are made from - then `Resume()` when `CanResume`
(the slot has a `__RESUME__` key) and `IsSavedGame` (Init Continue). In
game they already exist. `Game/TitleLoad` presses the title screen's own
`OnSinglePlayer` + `OnSlotSelection(slot)` and prefixes `Resume` /
`CanResume` while a load is pending (11 s to in game). The load uses
`GameSetup.Slot` (0 on a fresh launch -> Slot 1); once in game it is set
back to 0 ("none", v0.24.215). **The in-game save always opens the slot
picker** (`PlayerStats.JustSave` -> `HudGui.SaveSlotSelectionScreen`,
single player) and saves to the slot picked (`OnSlotConfirmed` ->
`SetSlot`); `OnSlotSelection` skips its "overwrite?" panel for the
current slot (same slot + `SaveUserId`, Init not New). `SetSlot` clamps
to 1-5 - 0 only through the property's setter (bridge: with 0, Slot 1
asks).

**Weapon-upgrade receivers are never deleted.** A cross-save restore in
the author's v0.22.5 log adopted 107 ids and deleted the 51 it could not
match, mostly `ToothReceiver`, `FeatherReceiver` and `glassReceiver`. These
are `TheForest.Items.Craft.UpgradeViewReceiver`: scene objects on the
inventory's weapon views that keep each weapon's implanted upgrades
(`_currentUpgrades`, `UpgradeViewData` = item id + local position and
rotation). `UpgradeCog.NextIngredient` looks through `_receivers` for one
that accepts the ingredient ("No upgrade receiver for ..."), so with them
gone the upgrade cog has nowhere to implant until a real load.
`PlayerInventory.OnDeserialized` calls each receiver's `OnDeserialized`,
which **destroys its own GameObject when it carries an
`EmptyObjectIdentifier`**. That is the game cleaning up a stand-in the
loader built for a saved object it could not find. So a receiver is never
meant to be removed by a load. The plugin exempts them from its delete
step (v0.22.7): unmatched receivers keep this game's upgrades, and the
save's copies come back as stand-ins that destroy themselves. Why they did
not adopt is still open. The adoption line now names a few unmatched
non-player objects with their parent path and candidate count
(`other misses:`).

Killed enemies do **not** come back with an in-place restore (author,
v0.22.0). A load restore is the reference for what should.

### Bodies as a replay sees them (IL from a listing, 2026-12-22, T-1191; not proved live unless said elsewhere)

- `clsragdollify.metgoragdoll(Vector3)` instantiates `vargamragdoll` at the
  root of the scene, copies the pose bone by bone by name, dresses it and
  returns it: animals, creepies, babies, the boss. Geese: `gooseRagdollify`.
- Skinning: `SkinAnimal.SetSkinned()` 1.25 s after the hold swaps
  `MyBody.material` for `SkinnedMat` (no mesh change); at 3 s the item is
  given and the `SkinAnimal` object destroyed. The body stays until
  `destroyAfter` takes it.
- A cannibal plays its death; about 2.5 s after that `spawnDummy` makes
  `dummyMutant` (`getAnimatorParams`) with its renderers off and swaps it in
  after 5 fixed updates. Pose = the root's place and its joints' local turns.
- Cutting: one `DamageCorpse` per part; `CutDown()` switches the part off and
  a loose piece on, or instantiates one (`instantiateCutPrefab`).
- An explosion makes `RagDollExploded` / `explodedGo` instead, a burnt animal
  `BurntRagdoll`: no pose is copied.

### What the HUD shows at a building (live and IL, 2026-12-23, T-1520)

tasks/notes/pc-2026-12-23-T-1419 on claude/project-thread-k08in9; `~` = `HudGui.GuiCamC`'s object.

- The count: `HudGui.BuildingIngredientsFollow` = `~/AlwaysOnHud/Buildings/Ingredients`,
  always there, switched by `Craft_Structure`; one object per kind of item in
  `Grid Ingredients` (border, icon, label `1/93`), red (0.721, 0.138, 0.138) when
  the player carries none. A trap's: `TrapReArmIngredientsFollow` beside it (off when read).
- Its `UiFollowTarget` stands on `<blueprint>/Trigger/UiFollowTarget`, which
  `SetUpIcons` puts by where the player stands and looks; depth 1 to 3. Behind the
  player it stays on and is behind the camera.
- `ActionIconCams` (perspective) draws it and all icons below
  `~/AlwaysOnHud/ActionIconCamera/ActionIcons/IconHolder/IconsAndText` (`PlaceIcon`,
  `RotateIcon`, `RepairMissingToolIcon` ...), not `GuiCamC` (orthographic).
- Their keys are pooled `ActionIcon`s with `_inHud` true, standing on a piece of
  them; C (take the blueprint away) has a hold bar, E (one log in) has none.
- Holders: `HudGui.HolderWidgets[]` (`ItemDualActionWidget`, one for each kind; [2]
  = `~/AlwaysOnHud/Buildings/LogHolderWidget`), each a `UiFollowTarget` on the
  holder's `TakeIcon`; `LogHolder.Update` calls `Show(take, add, place)`.
  `ItemHolder`, `MultiHolder` and `RabbitCage` use others (IL).
- The ring of a repair: `IconsAndText/Held/RepairIcon` is a
  `RoundStepProgressBarWidget`; `Show(step, max, canAdd)` makes its parts
  (`Sprite(Clone)`, `white_circle`, filled, turned) at the first use, from `Prefabs/Sprite`.
- The disk and the bed at a shelter are not the HUD's: `ShelterTrigger/BillBoardSave`
  and `BillBoardSleep`, a MeshRenderer with `SheenBillboard` and a nameless mesh, on
  the object their key stands on; they come and go with it. Live lists:
  tasks/notes/pc-2026-12-23-tester-1bk on claude/project-thread-72bvwl.
- A `SheenBillboard` sets no size, turn or material of its own: all corners of its quad lie at one
  point and the shader sizes it from the global vector `_SheenGlobals`, which
  `SheenBillboardSettings.Update` sets every frame. What else the shader uses is not known.
- The white skull at a set trap is `BillBoardDangerZone`, another `SheenBillboard`
  in the building, with no key at it (seen in game 2026-12-23).
- A drying rack's meat, arrow, count and keys: `HudGui.DryingRackWidget`
  (`ItemListWidget`; seen live 2026-12-23, its object not read). `HudGui` has more of
  the kind (`RackWidgets`, `GardenWidgets`, `StewWidget`, `FireWidget`, `Multi*Widget`).
- The tally bottom left is made when needed:
  `HudGui.Grid/30 BuildMissionWidget(Clone)001`, carried / still needed.

### Key prompts as a replay sees them (IL from a listing, 2026-12-22, T-1192; not proved live)

- Every key icon comes from `TheForest.UI.ActionIconSystem.RegisterIcon` and
  goes with `UnregisterIcon(Transform target, bool alt, bool big)`, both
  public static; the `ActionIcon` they hand out is pooled.
- `ActionIcon._follow` (`UiFollowTarget`) puts it on the screen: `_target` +
  `_worldOffset` - camera up x `_verticalOffsetRatio`, through
  `LocalPlayer.MainCam`'s viewport, depth held between `_minDepth` (1.45) and
  `_maxDepth`, into `HudGui.ActionIconCams`' world (a perspective camera).
  Before the clamp `_viewportOffsetWorld` is added; `_target2`, when set, is
  a second place it changes to when that is nearer or the first off screen.
- With `_scaleDepthByMonitorHeight` on, that depth is then multiplied by `Screen.height /
  _baseMonitorHeight` (IL and live, 2026-12-24, I-1197). On for two of the 47: `~/AlwaysOnHud/Buildings/HomeWidget
  Horizontal` (the house for a building's icon) and `FlagWidget`, both 800 and both limits 2.75.
- One hold at a time: `TheForest.Utils.Input.DelayedActionAlpha` (0 to 1, back
  to 0 in the frame it completes); `ActionIcon._fillSprite.fillAmount` shows it.
- `InputMappingIcons.UsesText(action)`: a key is text (`GetMappingFor`) over
  `GetBackingFor`; mouse and pad buttons are a sprite named `GetMappingFor`.
- `HudGui.CheckHudState()` sets `ActionIconCams.enabled` for the view shown.

### The book and the inventory as a replay sees them (IL from a listing, 2026-12-22, T-1193 / T-1194; not proved live)

- `survivalBookController.survivalBookReal` (the open book) is a root of the
  scene, held at `localBookPosTr`; `survivalBookAnimated` shows while it opens
  and closes. Real on = the frame layer 1 is in `upperBody.bookIdle`
  (`realBookOpen`).
- Seen live on 2026-12-22: the script is on `book_ANIM_base2` under
  `rightHandHeld` (part of player_BASE), with an Animator of its own (one layer,
  `toBookIdle` 1.05 s, `bookIdleToIdle` 1.25 s); the book in the hand is
  `book_geo2` below it (`LocalPlayer.AnimatedBook`), two lights below that. Opening, from the
  frame the view is Book: both on at 0.33 s, `book_geo2` off and `SurvivalBook`
  on in one frame at 0.95 s. Closing: swapped at once, the view World at about
  0.64 s, both off at about 1.0 s. Closed by opening the bag, it is on for
  0.16 s and never seen.
- Ticks are objects switched on, stats are `TextMesh`es and one tiled bar per
  value, the map a mesh coloured per cell; all by scripts.
- There is no "item under the cursor": `InventoryItemView.OnMouseEnterCollider`
  sets `enabled`, `OnMouseExitCollider` clears it (`_hovered` stays on).
- The mat is `PlayerInventory._craftingCog.Ingredients` (a set of
  `ReceipeIngredient` `_itemID`, `_amount`); a made item becomes one of them.
  A stash or tray opens as view `Inventory` too: `CurrentStorage` tells.
- The inventory screen is models under `PlayerInventory._inventoryGO` (height 300
  while open) seen by `LocalPlayer.InventoryCam`; looks are `sharedMaterial`s, a
  second one of an item on the mat is a `(Clone)` at a random place. Its scripts
  craft and equip from key presses, so a copy must be bare before it wakes.
- The hovered item's card is `HudGui._inventoryItemInfoView._root` (clothes:
  `_clothingItemInfoView._root`; on the mat `ClickToRemoveInfo`,
  `ClickToEquipInfo`): shown 0.2 s after the cursor came, placed once beside the
  item, never following the cursor. Its amount label reads `AmountOf` each frame.
- The cursor of any menu: `TheForest.Utils.Input.mousePosition`; in the bag and
  the book what is drawn is the sprite `HudGui.MouseSprite`.
- Seen live on 2026-12-22 (T-1281): the mat's hints and backing are
  `Camera_HUD/ToggleableHud/Inventory/CraftingMatIcons`, its grey cog
  `.../Inventory/CraftingReceipeBacking` (child `Progress`), both drawn by
  `Camera_HUD` (`HudGui.GuiCamC`); a key beside them is a pooled icon under
  `.../Inventory/IconHolderInventory`. The house over a shelter
  (`LeafHutBuilt(Clone)/LastBuiltLocation`, `OverlayIcon`) is a `GUITexture`,
  drawn by that camera's `GUILayer` and switched on again every frame.
- `Time.timeScale` is 0 in the bag except on Hard, Hard Survival and online; a
  run's clock is unscaled and goes on.

### The icons over buildings (IL and live, PC tester, 2026-12-23, T-1551)

- `HomeIcon` on `<building>/HomeIconTrigger`; its `_iconGo` =
  `<building>/LastBuiltLocation`: a `GUITexture` `Home_Outer` (white, alpha
  0.196) with an `OverlayIcon`; its child of the same name is `Home_Inner`
  (`HomeIcon._guiTex`), z +0.02. `pixelInset` (-29, -29, 58, 58) at every
  distance (read at 1920x1080 only); no fade.
- The inner colour is `HomeIcon.CurrentColor` with alpha 0.4 (a new hut: 1,
  0.815, 0.164). `_color` 0 = no icon; the player turns it at the building.
- Place: `TheForest.Buildings.World.OverlayIconManager.LateUpdate` ->
  `OverlayIconType.Update` -> `OverlayIcon.DoUpdate`: the target in
  `LocalPlayer.MainCam`'s own frame, z not under 0.1, back to the world, then
  `WorldToViewportPoint` into `transform.position`. The target is the
  trigger's place, taken when the icon registers.
- Off: inside the building's own trigger (`GrabEnter` / `GrabExit`), with
  `PlayerPreferences.ShowOverlayIcons` off, when the view is not World, and
  when the icon's `IsInCaves` is not the player's.
- Grouping (`PlayerPreferences.OverlayIconsGrouping`): those of one `Type`
  within 70 m become one at the mean place, on the ground + 5 m; a second
  level at 400 m. A group opens nearer than 25 m (75 m) + its reach, sliding
  for 0.25 s. Not read live.
- `OverlayIconTypes`: Home, Flag, Hammer (blueprints,
  `Ghost_*/LastBuiltLocation`, never grouped).

### Bombs as a replay sees them (IL, 2026-12-22, T-1190; nothing here proved live yet)

- `Bomb.Start` starts the fuse (`Invoke("Explode", WaitTime)`), for every
  bomb: thrown, from the multi-thrower, a barrel's, a trip wire's (its
  `Bomb` component is off until tripped). The time left is stored nowhere.
- `Bomb.Explode` unparents its `Explosion` object (already in the bomb, not
  instantiated), switches it on, and destroys `DestroyTarget` or itself.
- All of a blast's harm is in the `Explode` component's `Start`
  (`RunExplode` at +0.1 s, `CleanUp` at 7 s). A copy without it is a picture.
  The worm's blasts have an `Explode` and no `Bomb`.
- Fuse and blast sounds are `FMOD_StudioEventEmitter` components: the event
  is their `path` field, they start on enable and stop on disable.
- The prefab without a bomb in the bag:
  `PlayerInventory._inventoryItemViewsCache[id][0]._worldPrefab` (or
  `_altWorldPrefab`); the multi-thrower's `Item._throwerProjectilePrefab`.
  A sticky bomb is the same prefab with a `StickyBomb` added at the throw.
- The blast's shake: `playerHitReactions.enableExplodeShake(distance)`, full
  under 20 m, `20 / distance` to 100 m, `explodeShake` on the camera's
  animation for 1.2 s.
- **Loose things as a replay sees them** (T-1195). The methods that make one:
  `PlayerInventory.ThrowProjectile`, `FireRangedWeapon`, `FakeDrop`,
  `LogControler.PutDown`; `InventoryItemView.OnItemDropped(GameObject)` gets
  the dropped one; a felled tree's log gets `logChecker.enableSpawnedfromTree`
  (IL). None but the last two hand the object out, so the recorder makes an
  empty object before the call and takes the scene roots with a lower instance
  id after it (the ids and the roots are live, *Dropped copies and instance
  ids*; proved live for a flare gun's flare, PC 2027-01-01).
- **Two shots do not go by the bag** (PC 2027-01-01): `slingShotController.fireProjectile` makes the slingshot's stone with
  `Instantiate` (IL); a multi-thrower's is `TheForest.Items.World.MultiThrowerProjectile`,
  `InitProjectile(Int32 itemId, Transform rendererTr)` (bridge).
- **A broken weapon rack's weapon** is a new pickup at the scene's root: a flare gun came as `FlareGunEmpty(Clone)`
  with a `BillBoardFlareGunSheen` on it (live, PC 2026-12-26, two plays); which method makes it is not known (T-2607).
- A multi-thrower's shot is `MultiThrowerProjectile(Clone)/MTP_BombTimed(Clone)/Bomb_Timed`
  (dynamite `MTP_Dynamite(Clone)/Dynamite`): the shell has the Rigidbody, the
  `MTP_*` prefab is what is seen (live, PC 2026-12-22).
- Every FMOD sound in C# starts in `FMOD.Studio.EventInstance.start()`; its
  body is one native call, yet a patch on it sees them all (live, PC
  2026-12-22: footsteps, landings, voices, swings, hits, bag, book, pickups,
  a bomb's emitters, cannibals). 220 starts a minute in play, 1,800 in a
  fight; reading path and place 0.016 to 0.031 ms. Not one-shots, so
  something has to stop them: `bombs/tick`, `bombs/explosion`,
  `mutant_running`, `mutant_sleeping`, `breathe_exert`, wind, water.

### What the game's own load keeps and what it rolls again (bridge, 2026-12-02, T-0468)

Two preset saves (Slot 3 "Normal Any%", Slot 5 "Cave6 spawn Normal",
both in the plane) loaded three times each from the title screen
(`OnSinglePlayer` + `OnLoad` + `OnSlotSelection n`), dumped with
`JSONLevelSerializer.SerializeLevelToFile` and diffed (`scripts/save-diff.py`):
- **Every saved component comes back the same** on every load: the
  diffs between two loads hold only `PlayerStats` drift (thirst,
  starvation, battery - the seconds between the dumps). Position,
  facing, health 28 / stamina 10 / energy 10, inventory, the built leaf
  hut, the time of day as saved, weather `Idle`, difficulty.
- **The cannibal families are rolled again on every load** - the same
  spawners, other members: Slot 5 gave 13 cannibals in 7 families, then
  15 in 6 (a female in another family, `mutantController.activeCannibals`
  / `allWorldSpawns`).
- **Greebles are rolled again on every load**: loose sticks and rocks
  (`Pool_Greebles/Stick_Greeble_*`, `Rock(Clone)` + `Pool_PickUps/Rock_Low`)
  at other places, the plane's debris pieces of other kinds at the same
  spots (`Debris_TorchChunk_Large` vs `Debris_MetalInnerChunk`). The save
  keeps only each zone's instance states (`GZData._instancesState`: 255 =
  taken, 253 / 252 = shown, 254 = unused slot), not what was drawn. A
  streaming reload (a capture's force-unload) rolls them too.
- **The mode comes from the save itself.** None of the preset slots has a
  `difficulty` file (`SaveSlotUtils.SaveGameDifficulty` writes it; only
  `LoadSaveSlotInfo.LoadStats` reads it, for the load screen):
  `LevelSerializer.Resume` sets difficulty and Creative from
  `SaveEntry.Name`. Slot 2 (a Creative preset) came up Creative /
  Peaceful with God mode and infinite energy from the mode.
- **Cheat statics survive the menu's load**: `Cheats.GodMode` set true in
  a Normal game was still true after title -> Continue of a Normal save.
- **An old save's greeble data is thrown away.** Slot 3 and Slot 2 are
  version 3 (`GreebleZonesManager._savedVersion` 3, the scene's
  `_proxy._currentVersion` 4): `OnDeserializedProxy` logs "Clearing up
  deprecated saved greeble data" and `RefreshGreebleZones` rebuilds the
  proxy's zone list from the scene (1787 zones, `_zoneCount` 1790) with
  every state 254. A version 4 save (Slot 5, or any save / capture made
  after that) keeps the scene's own list (1583 zones, `_zoneCount` 1688)
  and maps the saved states onto it by index - so a v4 save written in a
  game that started from a v3 one is read against another zone list.
- `PlayerStats.PhysicalStrength.LastStrengthUpdateDay` is set only by
  `PhysicalStrengthData.Initialize` (`floor(DaySurvived * 100)`, at load)
  and read by nothing (ILScan).

### Resume's one input: a save that is in no slot (IL + bridge, 2026-12-02, T-0469)

`LevelSerializer.Resume` (IL) reads exactly one thing:
`PlayerPrefsFile.GetString(PlayerName + "__RESUME__", "", true)` - itself
only `File.Exists` + `File.ReadAllText` of `GetLocalSlotPath() + key`,
no other effect. Then `Convert.FromBase64String`,
`UnitySerializer.Deserialize<SaveEntry>`, the difficulty from
`SaveEntry.Name` (`Peaceful` -> 0, `Hard` -> 2, `HardSurvival` -> 3,
`Creative` -> `SetDifficulty(0)` + `SetGameType(2)` Creative, anything
else -> 1 Normal; it never sets Standard) and `SaveEntry.Load` =
`LoadSavedLevel(Data)`. In single player no other load-time code reads a
slot file (`PlayerPrefsFile` readers: `Resume`, `CanResume` ->
`KeyExist`; `LoadHostGameGUID` and `CoopKick` are multiplayer). So a
prefix on `GetString` that answers that key with a save's text makes the
game's own Resume load a save that is in no slot - as if the slot held
it. `TitleScreen.OnLoad` is only `SetInitType(Continue)` + a breadcrumb;
`OnSinglePlayer` only `SetPlayerMode(0)`.

**Proved live** (the T-0469 build, 2026-12-02): Slot 3 ("Normal Any%")
and Slot 2 (a Creative preset) handed to Resume this way, from the title
screen (the menu's loader, `OnSinglePlayer` + `OnSlotSelection 1`) and in
game (Resume called from the running game, T-0531's path), Normal ->
Creative and Creative -> Normal in game: each read once, in game 4-11 s;
the player at the save's spot and facing (895.22, 100.31, 348.61, yaw
289.4 - the same as a plain title -> Continue of Slot 3), health 28 /
stamina 10 / energy 10 / fullness 0.19 as saved (after 60 / 100 / 0.9
were set before the load), Normal / Standard or Peaceful / Creative from
the save's name, `GodMode` / `InfiniteEnergy` set before and reset before
the load came back off (Creative's own on again with its mode), the
rain bonus 3 -> 0. Every slot's `__RESUME__` and `info` byte-identical
and unmodified afterwards. A slot's `__RESUME__` is one line of base64
(no newline); its SHA-256 is the file's.

### The game's own save, as at a shelter (IL + bridge, 2026-12-02 / 03, T-0469)

The player's save (IL): `ShelterTrigger.Update` calls
`LocalPlayer.Stats.JustSave()` when `PlayerCanSave()` (not in the
endgame unless on its start area's ground, not sailing a raft) and the
Save button is held 0.5 s; the debug console's `save` calls the same.
`JustSave` (single player or host): adds `PlayerStats.OnSaveSlotSelected`
/ `OnSaveSlotSelectionCanceled` to `SaveSlotSelectionScreen.
OnSlotSelected` / `OnSlotCanceled`, `TogglePauseMenu()`, the inventory
disabled, `HudGui.SaveSlotSelectionScreen` active (`HudGui/PauseMenu/
Panel - Save Slot Selection Screen`), `Input.SetState(1, true)`; a
multiplayer client saves only its character (`PlayerSpawn.
SaveMpCharacter`). A slot button calls `SaveSlotSelectionScreen.
OnSlotSelection(Slots)`: the game's current slot (same user id, InitType
not New) confirms at once (`OnSlotConfirmed`: `SetInitType(Continue)`,
`SetSlot`, `OnSlotSelected.Invoke()`); any other slot holding a
`__RESUME__` shows the overwrite panel first (its yes is
`OnSlotConfirmed`). `OnSaveSlotSelected` does nothing for a dead player
(`Stats.Dead`); else `OnSaveSlotSelectedRoutine`: drops a held glider,
closes the pause menu, the save camera on; in the overlook area
(`LocalPlayer.IsInOverlookArea`) it only `Debug.Log`s "It is not possible
to save the game while in the overlook area" and saves nothing;
`MemorySafeSaveMode` unloads greebles / cave scenes around the save;
`SaveSlotUtils.CreateThumbnail()`, a frame, `LevelSerializer.Checkpoint()`
(`SaveGame(name = "Creative" or the difficulty, ...)` ->
`PerformSaveCheckPoint`: `SerializeLevelToBytes`, base64,
`PlayerPrefsFile.SetString(PlayerName + "__RESUME__", ..., true)` - the
old file moved to `__RESUME__prev`, `File.WriteAllText`, and
`CoopSteamCloud.CloudSave` when Steam Cloud is on), `SaveSlotUtils.
SaveGameDifficulty()`; last the save camera off, the listeners removed,
the inventory enabled again. The game logs nothing for it at info level.

**Proved live**: Slot 3 continued from the title, then from the bridge
`call static:TheForest.Utils.LocalPlayer Stats.JustSave` (the slot
screen showed, as at a shelter) and `call <screen> SaveSlotSelectionScreen.
OnSlotSelection Slot3`: within ~1 s the slot held a new `__RESUME__`
(383 124 bytes, same base64 SaveEntry header as the preset's), the old one
as `__RESUME__prev`, a new `thumb.png`, `info` and a `difficulty` file;
the inventory enabled, the view World, the save camera off, input
working. T-0469's *Save game here* (`Game/GameSave`) does exactly those
two calls; the spot's start-state hash equalled `sha256sum` of the new
`__RESUME__`.

**Steam Cloud** (IL, `PlayerPrefsFile.SyncWithCloud`, at launch from
`SetSaveGame`): a cloud file newer than the local file's *creation* time
overwrites the local one; else the local one is uploaded. So a slot put
back from a backup after a test save must get a fresh creation time
(delete, wait past Windows' 15 s file-name tunnelling, copy - or set it),
or the test save comes back from the cloud on the next launch.

### Editing a running game and saving it: what the save keeps (IL + bridge, 2026-12-11, T-0546)

Three new Normal games at Geese Lake (`Game/NewGameStart`, the slot none
at control), edited with bridge calls, saved by the game and loaded from
the title; `JSONLevelSerializer.SerializeLevelToFile` dumps diffed with
`scripts/save-diff.py`. The plan built on it: docs/save-editor.md.

**What a new game's save holds.** 170 stored components of 37 types,
670 KB as JSON: `GreebleZonesManager` 320 KB, `GlobalDataSaver` 17 KB
(858 keyed ints, keys like `sm_male_skinny_30`), `SurvivalBookTodo` 6 KB,
`PlayerStats` 2 KB (Stamina, Health, HealthTarget, Energy, Armor, the
armour arrays, ColdArmor, BatteryCharge, DaySurvived, NextSleepTime,
Fullness, Thirst, Starvation, StarvationCurrentDuration, AirBreathing,
Fuel, hairSprayFuel, Skills, Sanity, PhysicalStrength, Calories, the two
infections, PedometerSteps, the PlayerVariation* numbers),
`PlayerInventory` (`_possessedItems`: `_itemId`, `_amount`, `_maxAmount`,
`_maxAmountBonus`; `_equipmentSlotsIds` x5; `_quickSelectItemIds` x4;
`_upgradeCounters`), 58 `InventoryItemView` + 17 decaying + the map /
robot / drawings / water skin views, 35 `UpgradeViewReceiver`, 23
`weaponInfo`, two `Transform`s (the player, the plane), `Clock` (Day,
InCave, ElapsedGameTime, NextSleepTime), `TheForestAtmosphere`
(TimeOfDay), `WeatherSystem` (LastRainTime only), `PlaneCrashController`
(Crashed, planePosition, planeRotation), `MassDestructionSaveManager`
(CutDownTreeIds), `PlayerTuts`, `PlayerClothing`, `PassengerManifest`,
`SurvivalBookBestiary`, `TickOffSystem`, `CaveMapDrawer`,
`AchievementsManager`, `GameStats`, `ActiveAreaInfo`, `HeldItemsData`,
`ItemStorage`, `ReceipeBook`, `ActiveBonusMassSaver`, the walkman /
camcorder / log controllers, `Digger`, two `BoolData`. No camera
transform: the pitch is not saved.

**The start inventory** at control: Lighter 48, SurvivalBook 74, the
multiplayer radio 122 and the dev item 302, one each; nothing in the
hands (`_equipmentSlotsIds` all -1; the field is null live and filled
only by `OnSerializing`), quick-select all 0. No plane axe (80).

**The debug console's own edits are plain writes** (IL,
`TheForest.DebugConsole`): `_additem` = `LocalPlayer.Inventory.AddItem(id,
100000, false, false, null)`; `_removeitem` = `RemoveItem(id,
AmountOfNF(id, false), true, true)`; `_setstat <field> <n>` = a reflection
`SetValue` on the `PlayerStats` field (`full` writes Health / Energy /
Stamina / Fullness 100 and Thirst 0; `sanity` goes through
`SanityChange`); `_setCurrentDay` = `Clock.Day = n`; `_advanceday` writes
`TheForestAtmosphere.TimeOfDay`; `GotoPosition` = `Rigidbody.velocity =
zero` + `Transform.position = p`; `_setSkill` writes `Skills.TotalRun
Duration` / `TotalLungBreathingDuration` + `CalcSkills()`;
`_setPlayerVariation` writes `PlayerStats.PlayerVariation` +
`PlayerClothing.RefreshVisibleClothing()`; `_save` = `Stats.JustSave()`.

**Edits made live, read back at once**: `AddItem 71 3 true false null`
(molotovs 3; it also put 71 into quick-select slot 1), `AddItem 54 2`,
`RemoveItem 74 1 false false`, `Stats.Health` 80 (it stayed 80 with
HealthTarget 28), `Energy` / `Stamina` 60, `Fullness` 0.8, `Clock.Day` 2,
`TimeOfDay` 60, a teleport of 13 m and a yaw. Beyond those, the dump
showed Starvation 0.0019 -> 0 with StarvationCurrentDuration 4 -> 2, the
lighter in the left-hand slot (`_equipmentSlotsIds[1]` 48, its `_amount`
0 - an equipped item leaves the count), and `GameStats._stats._day` 2.
`WeatherSystem.ForceRain(4)` gave no rain within 4 s.

**The game's own save works from a game with no slot.** `Stats.JustSave`
opened the slot screen (`GameSetup.Slot` 0); `OnSlotSelection Slot4`
hid the screen and raised the overwrite question (`_confirmPanel`
active, `_pendingConfirmationSlot` Slot4; the inventory stays disabled
while it waits); `OnSlotConfirmed` wrote the slot within 4 s
(`__RESUME__` 367,408 bytes, `__RESUME__prev`, `thumb.png`, `info`,
`difficulty` = `Normal`) and set `GameSetup.Slot` Slot4, InitType
Continue. `TitleScreen.OnSlotSelection` takes an int (4), the save
screen's a `Slots` name (Slot4).

**What came back from the load** (title -> Continue): position (904.12,
100.61, 345.24) against (904.12, 100.53, 345.23) saved, yaw 45, **pitch
0** (saved at 25); Health 80, Energy / Stamina 58.3 and Fullness 0.78
half a minute later, Day 2, TimeOfDay 64.9, molotovs 3, ropes 2, the
book 0, Normal.

**The load's item failsafes** (`PlayerInventory.OnDeserialized`, IL):
after `FixMaxAmountBonuses`, when `_possessedItemCache` has no entry for
`DefaultLight._itemId` and `_equipmentSlotsIds` does not hold it:
`AddItem(id, 1, true, false, null)`; the same test and call for
`_defaultWeaponItemId`; a third for Timmy's photo. Then for every
possessed item `_maxAmount` is set from the item database's (`0` =
int.MaxValue). **Live**: the save above (never had the axe) loaded with
item 80 x1, in quick-select slot 2; Slot 3's "Normal Any%" preset loads
with it too. An entry at amount 0 counts as possessed: a save made after
`RemoveItem 48` and `AddItem 80` + `RemoveItem 80` (entries 48 and 80 at
`_amount` 0) loaded with no lighter and no axe, and its dumps before the
save and after the load differed only in time and serializer artefacts.
The removed survival book stayed away the same way.

**What differs between two dumps with nothing done** (5 s apart):
`Clock.ElapsedGameTime`, `PlayerStats.DaySurvived` / `Thirst` /
`Starvation`, `TimeOfDay` - and, between a game's first serialize and
any later one, `GlobalDataSaver._intDataCount` 0 -> 858 and
`ActiveBonusMassSaver._itemsData.count`. Across a save and load, also:
`BatteryCharge`, `PhysicalStrength.LastStrengthUpdateDay`, the player's
height (+0.08 m), 35 `UpgradeViewReceiver._currentUpgrades.Capacity`,
`CaveMapDrawer`'s two grids (null -> 21 x 21 of False), one
`SurvivalBookTodo` condition stored inline instead of by reference, the
rotation quaternion's sign, and once one greeble zone's `_seed`.

**A serialize in a game with no slot writes `SinglePlayer/0/info`**
(`GameStats.OnSerializing` -> `GetLocalSlotPath()` with `Slot` 0): each
bridge dump after a run start left that folder. `Game/SlotInfoGuard`
skips the write for the plugin's own captures. `JSONLevelSerializer.
SerializeLevel()` (static, no argument) returns the same JSON as a
string, no file (IL).

### A save slot's data, and restoring it in place (bridge + files, 2026-10-04)

**The file.** `__RESUME__` is the base64 of a UnitySerializer `SaveEntry`
(binary, starts `SerV10`); its `Data` string is the level data in the
same form a savestate's `data` line holds: `NOCOMPRESSION` + base64 of the
binary `LevelData`. So the slot's save can be fed to `LoadNow` like a
`.fosave` - `SavestateBridge.ReadSlotData` reads it the way `Resume` does
(`PlayerPrefsFile.GetString(PlayerName + "__RESUME__", "", true)`, then
`UnitySerializer.Deserialize<SaveEntry>`). Slot 1 (the lab) and Slot 2 (a
Normal game on the surface) both restored in place from it.

**Where the save's player was, without deserializing.** Each component's
data is UnitySerializer binary: the type's name (length byte), an int32
field count, the field names, then per field `<index uint16> FF FF
<value>` - a bool is `Y` / `N`. `TheForest.Player.ActiveAreaInfo` has 5
fields (`_activeAreaHash` long, `_isInEndgame`, `_isInCaves`,
`_currentCave` int, `IsLeavingCaves`); its two bools agreed with the
`cave` / `areas` header of all 28 savestates and with Slot 1's live
values (`Data/SlotSaveFlags`). `_activeAreaHash` was `long.MinValue`
(no area) everywhere except the two Megan-room captures.

**The endgame across an in-place restore.** `LoadNow` puts
`ActiveAreaInfo._isInEndgame` back but not `LocalPlayer.IsInEndgame`, and
loads no scenes: after a `tp` out of the lab (which unloads
`endgame_streaming` and sends ExitEndgame), Slot 1's save restored in
place put the player at the lab's spot with the lab unloaded and
`IsInEndgame` false. Restored with the lab loaded and the player in it,
everything matched a load. Hence the death reload's rule
(`DeathPlan.InPlaceRefusal`): in place only when the save and the player
are on the same side of the vault door, with the lab loaded when inside.

**The mode is not in the save.** A bridge-driven title-screen load of
Slot 2 (`OnLoad` + `OnSlotSelection`, no `OnSinglePlayer`) left the game
Creative, though the slot is Normal; `Resume` and an in-place restore both
keep the running game's mode, so a death reload in place cannot differ
from the game's own reload there.

**Timings (2026-10-04, v0.24.236 + the bridge, 7800X3D).** Reload save on
death with the game's load (`Resume`, no menu), death to
`Scene.FinishGameLoad`: Slot 1 (lab) ~6-10.5 s, Slot 2 (surface, Normal)
~10 s. The same save in place (`restore` of a `.fosave` holding the slot's
data): 0.68-0.92 s in the lab (0.45 s of it putting the held lighter
away), 0.12-0.17 s on the surface, LoadNow itself 0.14-0.19 s. Health came
back as saved (28 in Slot 2, as the load gave - with GodMode on the game
holds it at 100); the families restarted (0 -> 14 active, 6 families).

### Reload from in game (`Resume`) vs through the menu (T-0464, IL + bridge, 2026-12-01/02)

The three ways to reload a slot differ only in how the old game ends:

- **Manual** (pause menu -> exit -> Continue): `MenuMain.OnExitMenu` -
  `exitingToMenu`, `timeScale = 1`, `WorkScheduler.ClearInstance`,
  `UniqueIdentifier.AllIdentifiers.Clear`, `RecastMeshObj.Clear`,
  `CoopTreeGrid.Clear`, `SetInitType(0)` / `SetGameType(Standard)`,
  `GeoHash.ClearAll`, then `TitleSceneLoader`.
- **The game's death** (the plugin's menu path calls it at once):
  `PlayerStats.GameOver` - dead cams off, `LoadScene("TitleScene")`.
- Both then pass the title scene (`ClearStaticVars`, title-only list
  under *The load leak*), the menu's loader (`PreloadingPrefabs`,
  `InitPrefabList`) and the game scene's `LoadSave.Awake`
  (`ShouldLoad` -> `LevelSerializer.Collect()` + `Resume()`).
- **In game** (`QuickLoadSkipMenu`): the death is skipped (health back
  to full), `SetInitType(Continue)`, `Resume()` from the old game scene
  (difficulty from the save's name, `LoadSavedLevel` -> the game scene
  again); its `LoadSave.Awake` takes the `LevelLoader.Current` branch.
  No title scene, so the title-only clears do not run.

**Measured** (Slot 1: Hard, day 15, surface; before each load the same
changes - god mode off, `TimeOfDay` 30, `RainEffigy.RainAdd` 3,
`Fullness` 0.2, tp into Cave 6; death by `Stats.Fell`; a snapshot 5 s
after `Scene.FinishGameLoad`: player, `PlayerStats` (every field),
`ActiveAreaInfo`, the inventory (169 items, id + amount), `GameSetup`,
`TheForestAtmosphere`, `WeatherSystem`, `mutantController`, loaded
scenes, object counts, and **every static field** of Assembly-CSharp
(548 types), -firstpass, UnityScript, PlayMaker (globals included) and
bolt - the other assemblies on 1 manual and 2 in-game loads). Full
snapshots of 3 manual, 3 death-menu and 5 in-game loads; enemy counts
of 11 more death-menu and 10 more in-game loads:

- **Equal in every path**: player position, `PlayerStats` (to the
  time drift of the 5 s), the inventory, `ActiveAreaInfo` / caves (died
  in a cave, loaded on the surface: `NotInCaves`), `GameSetup`, `Cheats`,
  `Clock.Day`, `TimeOfDay` (282.2-282.35 in all), loaded scenes,
  `UniqueIdentifier.AllIdentifiers` (238), `InsideCheck._grid` (4),
  pickups (157), the pools, a screenshot at the same spot (lighting,
  icons, HUD).
- **Random in every path**: the cannibals. The family mix
  (`spawnManager.desired*`, 1-5 of a type) and sizes are drawn per load
  (`LoadSave.Awake` seeds `Random` from the clock): 4-7 families
  either way; 6 alternating pairs gave 35 families / 89 cannibals in
  game and 34 / 90 through the menu. Over every load, 10-16 cannibals
  in game (mean 14.1, n 14) and 13-17 through the menu (15.5, n 17):
  the two lows (10, 11) are in-game loads, so a small bias is not ruled
  out, but no static that `mutantController.setupFamilies` reads
  (`LocalPlayer.IsInCaves`, `Cheats.NoEnemies`, `Clock.planecrash`)
  differed between the paths.
- **The one difference: `RainEffigy.RainAdd`** survives the in-game
  reload (3 -> 3; 0 through the menu). It is written only by the title
  scene's clear and the debug console's `_setrainbonus` (IL; the rain
  effigy does not touch it), read by `WeatherSystem.RainChance` - so it
  differs only after a console cheat. The plugin resets it to 0 before
  its in-game reload (`SavestateBridge.ResetTitleOnlyClears`, T-0531), so
  the two paths match even then.
- **A second difference: the event registry (T-0533 round 3, ParitySampler
  + bridge, v0.24.433, 2026-12-03).** `EventRegistry.Clear()` runs only in
  `TitleScreen.Awake` (*The event bus*), so an in-game reload keeps the
  old game's subscriptions. The plugin's prune drops only callbacks on
  destroyed Unity objects; the task system's conditions are plain C#
  objects and stay: after one in-game run reset (F7 on a run spot, the
  in-game `Resume`) `Enemy`'s `EnemyContact` holds 30 callbacks (targets
  `EnemyContactCondition.OnEnemyContact`) where a fresh load or the menu
  path holds 15, and `Player` 96 live callbacks instead of 89 (`AddedItem`
  6 / 5, `BuiltStructure` 5 / 3, `StoryProgress` 8 / 4) - every in-game
  sample (P2 x2, a death then F7 x2, Reload save on death from in game
  x1) against every menu one (P1, P3, P5's reload through the title,
  vanilla P2 / P4 / P5).
  `call static:TheForest.Tools.EventRegistry Clear` before the in-game F7
  gave 15 again. An old condition's callback ends in `SetDone` -> the old
  task's `OnStatusChange` (IL). T-0551 fix: `RunReset.TitleOnlyClears`
  calls the static `EventRegistry.Clear()` (ILScan: `static void Clear()`)
  by reflection just before the in-game `Resume` of a run start, the death
  reload and the slot load, never on the menu path or during play; it logs
  `<Quick-load|Run start>: event registry cleared before the in-game load`
  (live check still to do). T-0464's snapshot counted the
  registries but not their callbacks per event.
  **What the title adds back after its clear (T-0533 round 4, IL + 16
  samples, v0.24.449 run file, 2026-12-10):** `TheForest.Player.
  Achievements.Reset` subscribes the achievements' `AchievementData`
  callbacks on `EventRegistry.Player` (`SurvivedDay`, `WalkedSteps`,
  `FoundPassenger`, `BuiltStructure`, `CutTree`, `Slept`, `UsedBomb`),
  `Enemy` (`KilledEnemy`, `CutLimb`), `Animal`, `Endgame` (`Completed`,
  `FireDetected`) and `Achievements` (one per achievement event); its
  only caller is `AccountInfo.Load`, run by the coroutine
  `SetSaveGame.Start` in the title scene. So the menu path clears and
  then re-subscribes them; T-0551's clear before the in-game `Resume`
  leaves them out: after the in-game reload `Achievements` 1 live vs 9,
  `Endgame` 0 vs 1, `Game` 2 vs 3 (`DifficultySet`), `Player` 85 vs 89
  (8 of 8 samples each side; `EnemyContact` 15 = vanilla). T-0611.
  **The title's three re-subscribers (IL + bridge, v0.24.449 Dev,
  2026-12-10, T-0611):** `TitleScreen.Start` calls the static
  `GameSettings.Init` (past its `InitDone` guard it only subscribes
  `Game.DifficultySet` -> `OnDifficultySet`); `SetSaveGame.Start` calls
  `AccountInfo.Init` (`SteamAccountInfo.Init`: `Endgame.Completed` ->
  `AccountInfo.SetStoryCompleted`, plus a Steam stats request) and, once
  it answers true and `InitDone`, `AccountInfo.Load` -> `Achievements.Reset`.
  The Endgame 1 is the account's, not an achievement's. After its clear
  `RunReset` calls the same three in the same order (log `<prefix>: title
  listeners subscribed again`); live, an in-game death reload of Slot 1
  then gives the menu load's counts slot by slot (Achievements 9, Endgame
  1, Game 3, Player 22 events / 49 callbacks).
- Static counters that only count (`LevelLoader.loadingCount`,
  `InsideCheck._nextGridToken`) grow by one load either way.
- **Enemies, more samples (T-0531, bridge v0.24.428, 2026-12-02)**: 45
  more death reloads of Slot 1 (tp Cave 6, `Stats.Fell`, alternating
  paths ABBA), read 35 s after the death (the count is final by then: a
  time series read 15-60 s after showed it never changes once spawned):
  in game 17.4 cannibals (n 22, 10-23), through the menu 17.7 (n 22,
  11-22); difference -0.3, 95% CI -2.3..+1.7, permutation p 0.79. The
  draws (`mutantSpawnManager.desiredRegular / Pale / Creepy`) match the
  IL's ranges on both paths. T-0464's gap (14.1 vs 15.5) was noise; the
  low counts (10-11) are the `1,1,1` draw (3 families) on either path.
  The draw (IL): `mutantController.setupFamilies` ->
  `setDayConditions` -> `mutantSpawnManager.setMutantSpawnAmounts`, by
  `Clock.Day` (day 10-24: `setAmountDay10`) - `Random.Range` x
  `GameSettings.Ai.*SpawnAmountRatio` (Hard: skinny 0.5, regular 1,
  large pale 1.5, creepy 1.5, so skinny is always 0 and pale / creepy
  are 1 or 3); the cap `maxActiveMutants` from `Clock.Day` / `Clock.Dark`
  (18 from day 10). Every input is equal on both paths.
- **Vanilla: sometimes no families at all.** `updateSpawns` walks
  `allSpawnPoints` from `spawnCounter` 4 looking for one in the nav
  graph's `mostCommonArea`; when it runs off the end it sets
  `spawnCounter = Count` and then reads `allSpawnPoints[Count]` ->
  `ArgumentOutOfRangeException` (`List<GameObject>.get_Item`), which
  ends the coroutine: 0 cannibals, 0 spawners (seen once on the first
  Continue from the title after a launch, once on an in-game reload, in
  47 loads; the log's only `ArgumentOutOfRangeException`).

Load time, death to `FinishGameLoad`: in game ~10 s, through the menu
12-14 s (this PC, polled every ~0.5 s).

### One random stream, advanced every frame (T-0533, IL + bridge, 2026-12-02)

`UnityEngine.Random` is a single global xorshift stream (`Random.state`
= `s0..s3`; one draw shifts it by one word). Standing still in the
plane (Slot 3, v0.24.429), `Random.state` read on consecutive frames
moved by a varying number of draws a frame (2 and more). Its readers
(ILScan, `Random::get_value`, 99 methods) include rendering and ambient
code - `PostProcessing.DitheringComponent / GrainComponent.Prepare`,
`ScionEngine.CombinationPass.UploadVariables`, `FirePoint.Update` (each
frame once its `spreadTime` has passed: a 5% roll for a colour change -
its `spreadFire()` enumerator is created and dropped, never started),
`ChangeColor.Update`, the birds (`lb_Bird*`) - beside the
gameplay draws (`mutantController.setup*Spawn`, `pmCombatReplace`
routines, `AnimalSpawnController.SpawnOneAnimalForZone`,
`spawnItem.doPickupSpawn`). So which draw a cannibal roll gets depends
on the frame count and the cameras drawn, in vanilla too; with
`LoadSave.Awake` seeding from the clock, two loads of one save can only
be compared in distribution, never replayed draw for draw. A roll made
every frame (`FirePoint.Update`'s, cosmetic) happens more often per
second at a higher frame rate; whether any gameplay roll is per frame
is not yet checked.

The title menu answers real OS input (`scripts/sendinput.py`): Single
Player -> Continue -> a slot loaded Slot 3 with no bridge call; each
button needs a `hover` first (a bare click did nothing).

---

## The load leak

Runner logs (2026-09-23): every reload of the game scene keeps ~100 MB of
Mono heap (20 load restores: 340 -> 2293 MB, 6.4 -> 15.2 s each); two loads
through the title screen gave most of it back (~600 MB). The author: it
predates the tool and hits every load, cave streaming included.

**`Scene.FinishGameLoad`** (`TheForest.Utils.Scene`, static bool) is the
load signal: cleared by `LoadSave.Awake` (game scene starting) and by
`ClearStaticVars.Awake` in the title scene, set when `LoadSave`'s
activation sequence ends. The plugin's `LoadWatcher` watches it.

**Where `FinishGameLoad` sits on the level's clock, and when the first
cannibal families come in** (ParitySampler 0.3.0 spawn trace, 96 Continue
loads of an Any% preset save on Normal, 2026-12-19, v0.24.480 Release run
file alone against vanilla, EXPO off; T-0614, notes T-0533.md Round 7).
The flag is a moment of the load, not of the world: it turns true at
`Time.timeSinceLevelLoad` 1.295 on vanilla's first load of a launch
(1.289-1.301), 1.335 on its second (after a title trip; 1.252-1.351),
and 1.242 / 1.250 with the tool, whose load does less work (game time
runs at `timeScale` 0.1 through most of the load, so a shorter load is a
smaller number). The families do not wait for the flag:
`mutantController.Start` is `Invoke("doStart", 2f)`, and `updateSpawns`
then waits on game time only (`sceneTracker.waitForLoadSequence`, set by
`LoadSave.Activation`; a global nav update; three
`YieldPresets.WaitOneSecond`), then starts one spawner every four
`WaitForFixedUpdate`. On both sides the first spawner starts at 5.10-5.11
s since the level load, the sixth at 5.42-5.45, the last member is in by
5.45-5.52 (12-17 cannibals), and `allWorldSpawns` goes 6 -> 7 at 5.49-
5.52. A sleeping member's hit parts (`mutantHitReceiver`,
`mutantCollisionDetect`, `mutantSoundDetect`, `mutantTargetSwitching`,
`headShotObject`, `enemyWeaponMelee`; about 79 GameObjects a member) are
on when it spawns and go off about a second later (half of them still on
at 6.25 s, a third at 6.33, none at +35 s). So anything counted "N
seconds after `FinishGameLoad`" between seconds 3.7 and 5.2 depends on
where the flag fell: a 0.05-0.10 s earlier flag reads 2-3 fewer cannibals
at +4 s and 2 more live hit parts (+175 GameObjects) at +5 s, in vanilla
alone as much as against the tool.

**`ClearStaticVars.Awake`** (IL) - a component in both scenes, told apart
by its `MainScene` field:

| Always | Title scene only (`MainScene` false) |
|---|---|
| `BuildMission.ActiveMissions.Clear()`, `Clock.Day = 0`, `AssetBundleManager.Initialize()`, `Time.timeScale = 1` | `RainEffigy.RainAdd = 0`, `Scene.FinishGameLoad = false`, `LoadingProgress.Progress = 0`, **`InsideCheck.ClearStaticVars()`** (clears the static `_grid`), `SteamClientDSConfig.Clear()`, `CoopLobby.HostGuid = null`, `OverlayIconManager.Clear()`, `Cheats.SetAllowed(true)` |

So a same-scene reload (`LoadSavedLevel` / `Resume`, a quick-load, a load
restore) never clears `InsideCheck._grid`: a
`Dictionary<GridPosition, GridCell>` of wall chunks
(`AddWallChunk(start, end, height)` -> token, `RemoveWallChunk(token)`) and
`IRoof`s (`AddRoof` / `RemoveRoof`) - building pieces. A lead, not a
verdict: whether pieces unregister on scene unload is not checked, and the
magnitude is unknown. **The census cleared it** (below): the grid does not
grow.

**The census (author, v0.23.0, 21 load restores of a Creative save):** heap
+122 MB per load, flat (261 -> 2741 MB; 4.8 -> 14.8 s per load), while what
statics reach grew by ~90 objects a load, destroyed-but-referenced Unity
objects by ~8, and Unity objects stayed at ~443k. So the scene itself is
released and no walked static holds the old world: the root is something a
static walk cannot see - a live object's fields, or a **thread**. 21
in-place restores after that: heap +0, but 841 -> 1157 ms each (a bigger
heap makes every GC slower).

**The culprit: `AstarPath.OnDestroy`** (A* Pathfinding Project, IL):

```
if (!Application.isPlaying) return;
if (AstarPath.active != this) return;      // <- skips ALL of the below
BlockUntilPathQueueBlocked(); FlushWorkItemsInternal(false);
pathProcessor.queue.TerminateReceivers(); graphUpdates.DisableMultithreading();
pathProcessor.JoinThreads(); pathReturnQueue.ReturnPaths(false);
astarData.OnDestroy();                      // the graphs
OnAwakeSettings = OnGraphPreScan = ... = OnThreadSafeCallback = null; active = null;
```

A reload of the game scene over itself loads the new world before the old
one is destroyed; the new `AstarPath.Awake` -> `SetUpReferences` has already
set `active`, so the old instance returns at once: its path threads keep
running and its navigation graph stays alive, every load. Through the title
screen there is no new instance, so the cleanup runs - which is exactly why
a menu trip gave the memory back. `PathPool.pool` jumping to the census cap
(150k objects) on the first reload was the graph showing through pooled
paths. `GraphNode.Destroy` returns node indices through `AstarPath.active`,
so the old instance must be `active` while it cleans up.

The plugin's fix (`Game/PathfindingCleanup`, v0.23.1-0.23.2, removed in v0.23.3, switch
`Fixes.PathfindingCleanupOnReload`, on): a prefix makes the dying instance
`active` when it is not, and a finalizer restores `active` and every static
callback the cleanup nulled (the new world registered them already). Log:
`Pathfinding: the previous world's AstarPath was destroyed while the new
one was active - running the cleanup the game skips (n this session).`

**It did not act on a reload (author, v0.23.1, 2026-09-23).** 21 load
restores of a Creative save: `pathfinding cleanups 0` after every one, heap
262 -> 2746 MB (+122 a load, same as v0.23.0; 5.3 -> 14.0 s a load). So
on a same-scene reload the old `AstarPath` was `active` when its
`OnDestroy` ran (the game's own cleanup ran) or it never ran - **the
ordering theory is unconfirmed, and pathfinding is probably not the
leak.** The fix logged once, at quit: `OnApplicationQuit` (IL) calls
`OnDestroy()` then `pathProcessor.AbortThreads()`, which nulls `active`,
then Unity calls `OnDestroy` again - a false positive, ignored since
v0.23.2. v0.23.2 logs every `AstarPath` `Awake` / `OnDestroy` with which
instance was active, to settle the order.

**Settled (author, v0.23.2, 22 load restores):** every reload logs
`AstarPath #old destroyed, active: this one` and then `#new awake` - the old
world is destroyed **before** the new one wakes, and the game's own
pathfinding cleanup runs. The v0.23.1 fix was removed in v0.23.3.

**Threads (v0.23.2 census):** OS threads **+2 a load** (151 -> 189 over 21),
heap still +123 MB a load, while statics (~36 MB, +0.2 a load) and
DontDestroyOnLoad objects (+1 a load, tiny) stayed small. `ilscan refs
"System.Threading.Thread::.ctor"` gives the game's thread starters; two
leak per load:

- **`WorkScheduler`** (world task scheduler, one per scene). `OnEnable`
  starts `ThreadedUpdate`: `while (secondaryThreadState < 3) {
  mutex.WaitOne(); if (state == 1 && ...) ProcessArea(...); mutex.Reset(); }`.
  Only `LateUpdate` calls `mutex.Set()`. `OnDisable` sets state 2,
  `OnDestroy` sets 3 and `Clear()`s the batches (`WorkSchedulerBatch.Clear`:
  `tasks`, `tfTasks`, `tfTasksChanged` lists). The thread is parked in
  `WaitOne` and a destroyed object gets no more `LateUpdate`: it never
  wakes, and its stack keeps the old scheduler alive for good.
- **`FocusLostAudio`** (the "Focus Lost" FMOD snapshot). `OnEnable` starts a
  worker (`Monitor.Wait` on `commandQueue`), unparents itself and calls
  `DontDestroyOnLoad`; `OnDisable` issues `Shutdown`, which ends the
  worker. `OnLevelWasLoaded` destroys it only when `TitleScene` loads (and
  only a copy that has seen a game load). Every game scene has one, so
  every reload adds a DDOL copy and a thread; the census saw
  `[DDOL] FocusLostAudio` and `DontDestroyOnLoad: n objects` +1 a load.

Fix (`Game/LeakedThreads`, v0.23.3, switch `Fixes.StopLeakedThreadsOnLoad`,
on): a postfix on `WorkScheduler.OnDestroy` sets `mutex` once more (the
loop wakes, skips its work as state is not 1, and exits); a postfix on
`FocusLostAudio.OnEnable` (from the second load of a game start on, T-2212)
destroys the older copies' GameObjects, as the
game does at the title. Logs `Threads: woke the destroyed WorkScheduler's
thread ...` and `Threads: removed 1 older FocusLostAudio copy ...`; the
census label says `leaked threads stopped: scheduler n (k still running),
focus audio n` - `still running` means a woken thread did not exit.
**Unconfirmed that the threads are what holds the ~120 MB**: after
`Clear()` the old scheduler's own fields look small, so a thread may pin
more through its stack (Mono's Boehm GC scans stacks conservatively) or
may not. Only the heap line after the fix will say.

**Threads fixed, heap not (author, v0.23.3, 21 load restores):** every load
logs both `Threads:` lines, OS threads stay flat (151 -> 146), DDOL objects
flat (16), no `still running` - and the heap still +122 MB a load
(262 -> 2726 MB, 4.7 -> 12.6 s). The threads were a side leak.

### The Steam client changes a load (T-0533 round 3, 2026-12-03)

The same vanilla load (BepInEx + the ParitySampler only, TheForest.exe
started directly, Slot 3) differed between two days with nothing changed
in the install: `Steamworks.SteamAPI._initialized` False on 2026-12-02
(5 loads) and True on 2026-12-03 (all loads), and with it the
`Achievements` registry 0 -> 9 subscriptions, `Endgame` 0 -> 1, `Player`
20 -> 22 events (84 -> 89 live callbacks; `FoundPassenger`,
`SurvivedDay`, `WalkedSteps` ...). So whether Steam's API comes up
changes which game objects subscribe (why it did not on 12-02 - the
Steam client's state, presumably - is not proved), and any comparison of
loads must hold it equal (`parity-compare.py` warns when samples differ
in it).

### The event bus

**IL, v0.23.4.** `TheForest.Tools.EventRegistry` has static
registries `System`, `Game`, `Player`, `Enemy`, `Animal`, `Endgame`,
`Achievements`; each holds `_eventSubscriptions`
(`IDictionary<object, EventSubscription>`), each subscription
`_callbacks` (`IList<SubscriberCallback>`) and `_publishingEventIndex`
(`Publish` walks the list backwards by it; -1 when idle). `Subscribe` adds
if not already contained. **`EventRegistry.Clear()` (empties every
registry's lists) is called only from `TitleScreen.Awake`** - so a title
trip frees the memory and a same-scene reload never does. Objects
unsubscribe their named handlers in `OnDestroy` (`GameStats`,
`AchievementsManager`, ...), but `GameStats.Awake` also subscribes
lambdas (`<Awake>m__0..6`, instance methods) that nothing removes. Every
reload leaves callbacks targeting destroyed objects; through their C#
fields they hold the old world's managed side. The census saw it as
`Achievements.Data` (`AchievementData.Registry` is one of these
registries) holding one dead `GameStats`, `AchievementsManager`,
`PlayerInventory`, `StoryCluesFolder` per load, and its depth limit (7)
hid the rest. (`Achievements.Reset`, called by `AccountInfo.Load` from
`SetSaveGame`, clears `AchievementData` - also a menu path.) Side effect in
the unpatched game: dead subscribers still run on every publish.

Fix (`Game/StaleSubscribers`, v0.23.4, switch
`Fixes.PruneDeadSubscribersOnLoad`, on): when `LoadWatcher` sees a load
finish (before the census), drop every registry callback whose target is
a destroyed Unity object or a compiler closure holding one, skipping a
subscription mid-publish; also dead listeners of the static
`TreeHealth.OnTreeCutDown` (+2 dead `TreeLodGrid` a load). Log:
`Events: removed n event-registry subscription(s) and m tree-cut
listener(s) left by destroyed objects (k this session).`

**It works (author, v0.23.4, 21 load restores; built, chopped a tree and
killed an animal every 5):** heap 262 -> 396 -> ... -> 890 MB over loads
1-6 (+120 a load, prune removing 3-4 a load), then after the author's
actions **779, 531, 604, 605, 606, 413, 487 ... 414 MB** - bounded at
~410-610 MB; loads 4.6-5.4 s all session (v0.23.3: 4.7 -> 12.6 s). OS
threads flat (143-147). `Achievements.Data`'s dead `GameStats` /
`AchievementsManager` / `PlayerInventory` dropped -11 at load 7, when the
prune removed 17.

Why loads 2-6 still grew (first theory - corrected below): v0.23.4 skipped any subscription whose
`_publishingEventIndex` was not -1. `Publish` (IL above) resets it to -1
only after its loop ends, so a subscriber that throws (a dead one, most
likely - Unity's own log is not written by this game, so unconfirmed)
leaves the index stuck and the skip kept that list's dead callbacks -
until the author's kill / build / chop published those events again,
reset the index, and the next prune dropped them. v0.23.5 prunes
regardless (it runs from a Tick, never inside a `Publish`), resets a stuck
index and logs `n event list(s) were stuck mid-publish (a subscriber
threw)`. Also: `TreeHealth.OnTreeCutDown` is a `UnityEvent<Vector3>`
(`TreeHealth/TreeCutDownEvent`), not a delegate - v0.23.4 removed 0 of its
+2 dead `TreeLodGrid` a load; v0.23.5 reads `UnityEventBase.m_Calls` ->
`InvokableCallList.m_RuntimeCalls` -> `InvokableCall\`1.Delegate` and calls
the protected `UnityEventBase.RemoveListener(object, MethodInfo)` (Unity
5.6 names, from `UnityEngine.dll`). And the plugin's own
`PickupKeeper.TakenList` (196 dead after 21 loads) is pruned on every load.

**Correction (v0.23.5 log + IL):** the "stuck" lists were not a throw.
`EventSubscription`'s constructor never sets `_publishingEventIndex`, so it
starts at **0** and is -1 only after the first `Publish` finishes; the
first load of v0.23.5 found 43 such lists, before any reload. v0.23.4's
skip therefore kept the dead callbacks of every event not yet published
since the load - until the author's kill / build / chop published them.
`Unsubscribe` adjusts the index only when it is above -1, so setting a
never-published list to -1 (the idle value) is safe.

**Fixed (author, v0.23.5, 20 load restores with nothing in between):**
heap 262 (first load into the save) -> 394 -> 475 MB, then **475 -> 483 MB
over the next 18 loads** (421 MB after *Memory census now*); every load
5.0-5.1 s; OS threads 145-151; `Events: removed 6-9 event-registry
subscription(s) and 2 tree-cut listener(s)` each reload; no destroyed
object left growing in the census. The +131 / +80 MB of the first two
reloads is a one-time warm-up (pools and caches that fill on the first
reloads over the same scene - `PathPool.pool` jumps 150k objects on the
first one), not a leak.

**The menu route (author, v0.23.7, 10 trips exit to title -> Continue):**
heap 262 -> 276 -> 277 -> 351 MB (one-time +74 at trip 3), then **351-352
MB for the other 7**; threads 145-150. It never had the big leak (the title
clears `EventRegistry`, and `FocusLostAudio.OnLevelWasLoaded` destroys the
copies there), but it shared two small ones, both now caught every trip:
the old `WorkScheduler`'s thread (`Threads: woke ...` once per trip - its
thread strands on any destroy) and 2 dead `TreeLodGrid` listeners on
`TreeHealth.OnTreeCutDown` (a UnityEvent the title does not clear:
`removed 0 event-registry subscription(s) and 2 tree-cut listener(s)`).
The plugin also logs 2 `FocusLostAudio` copies removed per trip (the title
scene's own, then the game scene's) - harmless either way.

Still growing by a little on both routes, left alone (objects, not MB):
`DepthBufferGrabCommand.m_data` (+1 destroyed `Camera`, +4 objects a load)
and `MecanimEventManager.globalLastStates` (+13 objects a load). Worth a
look only if a census ever shows them in `Grown in size`.

**In-place restores (no load) are a different path.** They never leaked
(v0.23.1: +12 MB over 20), but they allocate a lot, and every garbage
collection walks the whole heap - so on a heap bloated by earlier load
restores they slowed down (841 -> 1157 ms over 21 in v0.23.0). The leak fix
removes that cause. A separate step on a fresh heap (~150 ms for 12
restores, then ~330 ms from the 13th, v0.23.1) is unexplained - re-test on
v0.23.6+.

**The load leak, in one paragraph:** a reload of the game scene over
itself (quick-load, load restore) kept the whole previous world's managed
side alive, ~120 MB a load, because the game's `EventRegistry` is only
cleared by `TitleScreen.Awake` and objects leave lambda subscriptions
behind; two worker threads (`WorkScheduler`, `FocusLostAudio`) also leaked
per load. Fixed by `Game/StaleSubscribers` and `Game/LeakedThreads` in the
plugin (v0.23.3-0.23.5). Not pathfinding (v0.23.1's fix, removed).
**Back from v0.24.488 on, by us (T-2540):** `Game/LoadStep` listed every
load's `PlayerInventory.OnDeserialized` step and only a Quick load emptied
the list, so Full loads one after another kept every world: "Load N
finished" 911 MB at load 4, 1426 at 7, 2005 at 13 (2026-12-22), a restart
9 to 17 s over 18 loads (2026-12-24). A step is dropped as it ends now.
Proved live (2026-12-24, runC.md in pc-2026-12-24-tester-1-c511): 19
entries after 18 loads, clearing them took the live heap from 2634 to
377 MB (1478 to 362 after 9 loads on v0.24.510) and the next load back to
6.4 s. So no other hold keeps whole worlds; at most 2 MB a load remain.

The census itself costs ~0.6-1.0 s about 1.5 s after each load, growing
with the heap (`GC.GetTotalMemory(true)` is a full collection) - the hitch
the author noticed after loading.

What the census cannot see yet (v0.23.0-0.23.1): it counted **objects,
not bytes** (a 100 MB array is one node), stopped at every live Unity
object (a `DontDestroyOnLoad` object's fields were never walked), read
only `Assembly-CSharp(-firstpass)`, and had no thread count. v0.23.2 adds
an estimated size per root, `DontDestroyOnLoad` objects as roots, the
UnityScript / PlayMaker / `TheForest.Commons` statics, and the OS thread
count. Small real holders it did see growing every load:
`Achievements.Data` (+~55 objects, +4-5 destroyed), `TreeHealth.OnTreeCutDown`
(+12, +2 destroyed), `MecanimEventManager.globalLastStates` (+13),
`DepthBufferGrabCommand.m_data` (+4, +1 destroyed).

The in-place restores in the same session: heap +12 MB over 20, but the
restore time went from ~150 ms to ~330 ms partway through (restore 13) and
stayed there.

Every other `OnDestroy` in the game with a singleton guard (18 of them:
`Sunshine`, `InsideCheck`, `OverlayIconManager`, `VirtualCursor`, `Mood`,
`Prefabs`, `GrassModeManager`, ...) only does
`if (Instance == this) Instance = null` - nothing skipped that matters.

## Performance: garbage, allocations and loads (bridge + IL + mono.dll, 2026-09-26)

**The GC.** Mono's Boehm collector, non-generational, stop-the-world.
The pause follows the live heap: ~0.3 ms per MB (36 MB at the title,
7 ms; ~265-280 MB in game, 80-90 ms). It runs when enough has been
allocated since the last one, so **less garbage = fewer pauses**; the
pause length only drops with a smaller live heap. `mono.dll` exports no
`GC_*` tuning (no free-space divisor, no incremental mode).

**What the live heap is** (scene census, v0.24.89): ~820k objects reached
from `PathPool.pool` - really the A* navmesh (205k `TriangleMeshNode`,
each with a `PathNode`, a `GraphNode[]` and a `uint[]` of costs). The
game needs it; not a leak, nothing to free. Then PlayMaker FSMs, LOD
components' `Dictionary<..., LOD_Stats>`s, `MecanimEventManager`.

**Allocation profiling** (`Game/AllocationTracker`): `mono.dll` exports
the profiler API (`mono_profiler_install` prepends to a list - safe to
add one). Two traps, read from the machine code: (1) the allocators report
only while the static `profile_allocs` (RVA 0x262300 in this build) is
set, and `mono_class_get_allocation_ftn` clears it for good the first
time the JIT compiles an allocation with the event off - long before any
plugin loads; the tracker finds it from the `cmp [rip+X], 0` in
`mono_object_new_alloc_specific` / `mono_array_new_specific` and sets it.
(2) a plain `new T()` JIT-compiled before the event was on takes the fast
path and never reports - install at startup for full coverage.
Under the Game profiler's Harmony hooks, `foreach` enumerators of hooked
methods show up boxed (`List.Enumerator<...>`, `Dictionary.Enumerator<...>`)
- an artifact of the hooks, absent without them.

**Idle allocation** (Slot 1 surface, ~200 fps): ~420 KB/s, ~11k objects/s,
all on the main thread. Unity's IMGUI layout pass for every enabled
`OnGUI` behaviour with `useGUILayout` on (a `GUILayoutGroup` + list +
`RectOffset` each frame, even for an empty `OnGUI` - `VRSwitcher`'s is
just `ret`); `Ceto.ProjectedGrid.m_grids` (`Dictionary<MESH_RESOLUTION,
Grid>`, default comparer boxes the enum, ~21/frame); two `Vector3[4]` per
camera per frame in `TheForestAtmosphere.UpdateShaderParameters`. All
patched (`Game/PerfPatches`, v0.24.92-94): ~216 KB/s left. Not patched
(behaviour): `MaterialTween.Output.SendMessage` boxes a float for
`Component.SendMessage` each frame; Unity's own `Collision` /
`ContactPoint[]` per physics callback; strings (~1100/s, source not yet
found). "~2 MB/s during play" (maks, v0.24.8x) was his restart loop and
that version's overlay (+750 KB/s) - see *Garbage in play* below.

**Garbage in play** (bridge, v0.24.255, 2026-10-08, Slot 2 Normal,
`AllocationTrackerAtStartup` + a fresh launch, 30 s windows, tracker
alone - the game profiler only for attribution, then a restart, gotcha
42). The game's own: plane idle 54-58 KB/s (~950 objects/s), book open
59, cannibal camp idle 104, running into a tree ~85, Cave 6 pushing a
wall 121, inventory open (time stopped) 16; GC x0 in every 30 s window.
At ~100 KB/s a collection from volume alone (~200 MB, above) comes every
~30 min - **in play, garbage is not what makes the pauses**; the
restart loop is (below). Per source:
- **Unity's physics-callback objects, 30-60% of it, not patchable**:
  `UnityEngine.ControllerColliderHit` 30-50 KB/s (390-650/s, one per
  `CharacterController.Move` hit: the player and every awake cannibal -
  `mutantAnimatorControl.OnAnimatorMove` -> `controller.Move` was charged
  30 KB/s), and `Collision` + `ContactPoint[]` 12-21 KB/s (60-120/s). Unity
  5.6 builds them natively before calling any script that has the message
  (`PlayMakerFSM` itself defines `OnControllerColliderHit`, so every
  CharacterController with an FSM gets one); there is no
  `Physics.reuseCollisionCallbacks` before Unity 2018.3.
- Strings 4-16 KB/s (75-380/s): source not found (not in any hooked
  Update / LateUpdate / FixedUpdate / OnGUI / render / stay message).
- `Byte[]` ~7 KB/s, also at the title screen: not the world's.
- Ocean: `Ceto.WaveSpectrum.CreateConditions` -> `NewSpectrumConditionKey`
  makes a `UnifiedSpectrumConditionKey` every Update it runs (every
  second frame on land) only to compare it by value - 3.8 KB/s (~97/s).
- `TerrainHelper.GetProminantTextureIndex` (firstpass), from
  `FirstPersonCharacter.HandleHeightAdjustments` every fixed step:
  `terrainData.GetAlphamaps(x, z, 1, 1)` returns a new `float[1,1,L]` -
  3.8 KB/s (60/s). Unity 5.6 has no non-allocating read.
- `animalController` (144 of them) `InvokeRepeating` `callSpawnCreatures`
  every 4 s -> `StartCoroutine("spawnFish")`: iterator + `Coroutine`
  3.2 KB/s (36/s).
- In caves `mutantController.sortCaveSpawnsByDistance`: a closure + a
  `Comparison<GameObject>` each call, 7.5 KB/s (60/s).
- **What makes the four removable without changing the game** (T-0203,
  IL + bridge, 2026-10-19, v0.24.365, Slot 1 surface). Ocean: the key
  from `NewSpectrumConditionKey` (one caller, `CreateConditions`) is only
  looked up / compared (`m_conditionCache.ContainsKey` / `Remove`, `!=
  m_conditions[0].Key`), never stored - a condition makes its own `Key`;
  keys are immutable (private setters) and `==` is by value after a
  `ReferenceEquals` shortcut. Live: `spectrumType` UNIFIED, `windSpeed`
  15, `waveAge` 0.64, `m_ocean.windDir` 290, `numberOfGrids` 4, size 64
  (`MEDIUM_64_GPU`); `windSpeed` is written only by the ctor, `Update`
  and Ceto's `GUIDisplay`, `windDir` only by `GUIDisplay`. Cave sort: the
  `RemoveAll` predicate is already cached in a static
  (`<>f__am$cache0`); only the `c__AnonStoreyB` closure (holding
  `target`) and the `Comparison` are new each call. Terrain:
  `TerrainHelper` (firstpass) reads one alphamap cell (`terrainData.
  GetAlphamaps(x, z, 1, 1)`) and returns the heaviest layer;
  `MainTerrain` is the only terrain, 3500 x 3500 m, alphamap 512 x 512 x
  8 layers (a cell is 6.84 m); `TerrainData.SetAlphamaps` is called only
  by firstpass `CraterMaker` and UnityScript `terraincomposer_save`, and
  neither is in the scene (nothing references `alphamapTextures`).
  Callers: the player's `getTerrainSurface` (every fixed step), the
  footstep / land sounds of the player and enemies, `Digger`. Fish:
  `doSpawnCreatures` (only from `callSpawnCreatures`) is the one
  `StartCoroutine("spawnFish")`; nothing stops it by name (only
  `OnDisable`'s `StopAllCoroutines`). Its first segment ends in its
  final `yield return null` (nothing after it) unless it spawns (player
  within `fishSpawnDist` 30 m and not `fishSpawned`) or despawns; the
  far case writes `fishPlayerDist`, `fishSpawned = false`,
  `allFish.Clear()`, `totalFish = 0`; `getClosestPlayer` writes only
  `closestDist` / `closestPlayer` (the same values on a second call).
  Live, the nearest spawner (`pondFishSpawner`, 221 m): `fishAmount` 8,
  every other amount 0, not spawned, `allFish` empty.
- Ours: the 100% tab's book reader threw 21 `InvalidCastException`s a
  second (3.4 KB/s with their stack traces; fixed T-0033, gotcha 101);
  the bridge's input injection 5 KB/s while it holds a key (fixed).
**The restart loop** (a Quick load of the same state every ~6.6 s): 6.1
MB/s (4.7 on the main thread) - `Vector3[]` 1.7 MB/s (~280 KB arrays,
~1.5 a restore), strings 1 MB/s, `Int32[]` 0.9, `Object[]` 0.6,
`Serialization.Entry`, `GreebleDefinition`: the game's deserializer and
the streamed scenes reloading, ~40 MB a restore; GC x4-9 per 30 s, i.e.
1-2 a restore, mostly the forced ones after the asset clean-ups. The
author's lab restarts (2026-10-06 report): heap +1.3-2.4 MB/s, GC x1-3
per 30 s, overlay `practicerun` ~280 KB/s (the restore runs inside that
module's tick).
**A Quick load's garbage, step by step** (bridge, T-0202, 2026-10-10,
v0.24.269 + branch builds, Slot 1, 10-restore loops of the `tent` start
state and of a named savestate every 6.6 s, tracker at startup, fresh
launches). Per restore, before: **35.9 MB** allocated (27.2 on the main
thread; the named one 37.8 / 28.6), and **one collection, forced**. Main
thread, by step (`Game/RestoreGarbage`'s marks): the plugin reading the
state file 3.6 MB (`ReadAllText` + the line split + the data line's
copies of a 0.3 MB file), the plugin decompressing and deserializing
the level data for its ids 3.6, `LevelSerializer.LoadNow` 8.3 (its own
decompress, `UnitySerializer.Deserialize<LevelData>` of the **207 KB**
level data, and the loader's first step - a deserializer's ~35x),
the loader's later frames 0.7, the cave panels' keys 0.9 (490 panels,
three number formats each). After the restore line ~13 MB more: the
navmesh's `RecastMeshGatherer.CollectRecastMeshObjs` ~7.7 MB (it copies
`sharedMesh.vertices` / `.triangles` of every `RecastMeshObj` in the
update's box, per graph update - the plane wreck's cutters, 1-2 graph
updates a Quick load at the wreck, see below), the enemy setup, the
greeble scene's reload. Off the main thread ~9 MB (not attributed).
- **The forced collection is `LevelLoader.Load`'s**: `LoadNow` runs
  `Load(0, Time.timeScale)`, whose coroutine calls `GC.Collect()`
  unconditionally once every component is deserialized (also every 3000
  objects; its other two calls need `timeScale` 0, a menu load) - IL
  `LevelLoader/<Load>c__Iterator1::MoveNext`. Proved live: with that call
  routed through a budget check (a test build) the restore line read
  `GC x0` and "done in" fell from ~130 to ~49 ms; with it, `GC x1` every
  restore, 10 in 10 with no collection from volume.
- **The collector's own trigger is only ~2 restores away**: skipping the
  forced one, a collection from volume came at **~63-70 MB** of garbage
  since the last (once 78 MB passed without one) - Boehm's
  `min_bytes_allocd`, about a third of the pointer-bearing live heap
  (~200 MB here). (The earlier "218 MB = one collection" was 40 big
  `byte[]`s - pointer-free memory counts differently.) So with ~28 MB a
  restore, skipping the restore's collection moves it into play (one
  landed 4 s after a restore in the test) - T-0202's question.
- `UnloadUnusedAssets` still runs no managed collection (`CollectionCount`
  unchanged, heap unchanged, re-checked 2026-10-10).
- `LoadNow(object data, ...)` takes the level's bytes as well as the text
  (`byte[]` or a "NOCOMPRESSION" / `CompressionHelper` string, IL) and
  only reads them (`UnitySerializer.Deserialize`: a `MemoryStream` over
  the array; bridge: the plugin's kept bytes equal a fresh decompress
  after 5 restores).
- **Every Quick load re-creates the plane wreck** (`PlaneCrashController.
  OnDeserialized` -> `loadCrashPlane` instantiates a new `Hull(Clone)`;
  the plugin removes the old one 1.5 s on): the new wreck's nav cut
  (`sceneTracker.doGlobalStructureBoundsNavRemove`) and, on every second
  restore here, the old one's removal (`navRemoveRoot.startRemove`) each
  run a graph update over the same 73 x 44 x 66 m box - ~180-190 ms on
  the main thread (`AstarPath.PerformBlockingActions`) and the mesh
  copies above. Its `collision_hull` is a mesh collider, so its
  `gridObjectBlocker.doNavCut` instantiates `navCubeCutter(Clone)` at the
  scene root, not under the wreck: it outlived each old wreck (12 after
  12 restores, only the live wreck's `cutGo` referenced). The navmesh is
  the same with or without the extra cutters (`PathfindingWatch.NodeHash`
  over the box: 215 nodes, `12fc3c4f` with 1 or 4 cutters; a 6 m cutter
  moved into the box changed it to 216 / `7e5f61f8`).
- **Both wreck updates recompute the navmesh already there** (IL + bridge,
  2026-10-10, T-0278). The new wreck's cut: `gridObjectBlocker.doNavCut`
  makes its `navCubeCutter` first, then starts `sceneTracker.
  doGlobalStructureBoundsNavRemove(root, bounds)` (the load route; outside a
  load `doStructureBoundsNavRemove`) - it adds the root to
  `globalNavStructures`, waits 0.5 s and `waitForLoadSequence`, updates each
  100 m group, `TileHandlerHelper.ForceUpdate` + `FlushWorkItems`, clears
  the list, then `mutantController.calculateMainNavArea` (reads the
  navmesh's areas only). The old one's removal: `setupNavRemoveRoot.
  OnDestroy` -> `startDummyNavRemove(gameObject, position, combinedBounds)`
  (no flag; skipped only when `MenuMain.exitingToMenu`). Skipping both
  while a wreck at the same pose stands (PerfPatches 20,
  `RestoreSkipSameWreckNav`): `axe-held`, 9 warm Quick loads 0 graph
  updates (off: 5 in 3), main-thread garbage 22.0 / 16.1 MB -> 10.2 MB a
  restore; NodeHash over the box 215 / `12fc3c4f` and a 200 m box 1849 /
  `1a107e66` on, off and after a fresh Full load alike.
- **The crash site is per save**: Slot 1's wreck stands at (360, 75,
  1050), `axe-held`'s at (817, 88, 621). After the slot load Slot 1's
  wreck cut through `doStructureBoundsNavRemove`, a Full load of
  `axe-held` through `doGlobalStructureBoundsNavRemove`; a Quick load
  from another save removes the old site's wreck with the game's update.
- The restore's own streaming unload (`ForceUnloadStreaming`) makes the
  game sweep unused assets 0.1 s later (`SceneUnloadInCave` /
  `GreebleZonesManager.DelayedCleanUp`, merged): **320-490 ms** a surface
  Quick load, the restore's longest frame - though the scenes load again
  a moment later. Both `Unload`s queue it with `Invoke("DelayedCleanUp",
  0.1f)` (IL; `CheckInCave` calls `Unload` at once, `Load` queues none),
  so `CancelInvoke` right after the forced unload drops it (T-0279,
  PerfPatches 19): bridge, 10 warm Quick loads of `axe-held`, hitch
  459-488 ms -> none, restore 0.83 -> 0.48 s, the two scenes back each
  time, native memory flat over 10 more (940.8 -> 940.1 MB); a cave's
  own sweeps still run.
  **The cancel misses a load in flight** (T-0504, IL + bridge
  2026-11-30): `Unload()` acts only when `_loadedSceneRoot` (greebles:
  `_proxy`) is set, and `LoadRoutine` sets it only when its
  `LoadLevelAdditiveAsync` finishes; `CheckInCave` runs on every
  `WorkScheduler` pass (`RegisterGlobal` in `Awake`). A forced unload
  while a load is in flight (`_loader` set, e.g. ~0.4-0.6 s after leaving
  a cave) queues nothing; the load then finishes, the scheduler sees
  `_forcedUnload` still true and calls `Unload()` - an uncancelled sweep
  (live: 984 ms / hitch 412 ms by `SceneUnloadInCave`, 427 ms / hitch
  526 ms by `GreebleZonesManager`), and the scene loads and unloads once
  for nothing. With the loads settled, 16 of 16 restores skipped it.
  The fix (T-0504, PerfPatches 19): the restore opens a window
  (`Data/SweepWindow`) at the forced unload, with the ids already
  sweeping (a cave's own, left to run); a prefix on both loaders'
  `DelayedCleanUp` refuses any other while it is open (at most 10 s), and
  the release cancels what queued in it. The done line's
  `(its asset clean-up skipped, N)` counts cancelled + refused.
**The game profiler's hooks stay after it is switched off**: the methods
it hooked keep running Harmony's copy, whose `foreach` enumerators box
(`List.Enumerator<CullingGrid.Cell>` 390/s, three `Dictionary.Enumerator`s
in `AssetBundleManager.Update` 193/s each, ...) - ~60 KB/s until a restart.

**Asset clean-ups.** `TheForest.Utils.ResourcesHelper.UnloadUnusedAssets`
(`Debug.Log` + `Resources.UnloadUnusedAssets`) walks every loaded object;
it does **not** run a managed GC here (`GC.CollectionCount` unchanged), so
the `GCCollect` many callers do after it is a real second pause. Callers:
`SceneUnloadInCave.DelayedCleanUp` and `GreebleZonesManager.DelayedCleanUp`
(both 0.1 s after entering a cave - two sweeps at once before v0.24.94),
`CaveOptimizer.CleanUp`, `SceneLoadTrigger.UnloadScene` (+ `GCCollect`),
`TriggerCutScene.CleanUp` / `ShowEnemies`, `animClipMemoryManager.Start ->
UnloadEndGameAnimation` (every load: 3 animation unloads + a sweep, ~1 s,
a 550-730 ms frame), `LoadAsync` / `PlayerStats.OnSaveSlotSelectedRoutine`.
**The endgame-animation sweep frees nothing** (IL + A/B, v0.24.109):
`UnloadEndGameAnimation` starts three `AnimationLoadManager.
UnloadAnimation(clip, refreshAssets: false)` coroutines, each of which
first waits on `Resources.LoadAsync("CutScene/<clip> Empty")` and only
then swaps the override controller's clip; the sweep is called in the
same frame, before any swap. Unity objects after a Full load with and
without it: 497431 / 497451 vs 497250 / 497458; time to "in game" 5.4 /
5.7 vs 5.0 / 5.2 s. The 750-900 ms frame at that point is the scene's
own start-up either way. Skipped by `SkipEndgameAnimSweepAtLoad` (on).

**`PostProcessingBehaviour.OnGUI` is game logic**, not a debug view: on
Repaint it calls `EnableScionEyeAdaption` / `CheckScionEyeAdaptation`
from the user's post-effects setting, then draws debug textures only when
a debug view is on. So its `OnGUI` must keep running; only its layout
pass (`useGUILayout`) is waste. Empty or draw-only `OnGUI`s are the safe
ones to switch off; `PerfPatches.UsesLayout` refuses any that call
`GUILayout` / `GUI.Window`.

**Reading `mono.dll`'s machine code** (how the profiler facts above were
found): `python -m pip install --target <scratchpad>/pylib capstone`,
`sys.path.insert(0, ...)`, parse the PE export table for a function's RVA
and disassemble from there (x64). Do not name the script `dis.py` - it
shadows the standard module `inspect` imports and capstone fails with a
circular import. Rip-relative `cmp [rip+X], 0` resolves a static's
address (instruction end + X).

**Entering a cave** loads all 16 cave prop scenes (`CaveProps_Streaming`,
`Cave_01`-`10`, `HC`, `Snow`, `Junk`, `IE`, `IW` - the caves connect) and
unloads `MainSceneGreebles` + `MainSceneWorldStorySpots`; leaving does the
reverse, with no sweep.

**Walking in through Cave 5's door** (ParitySampler scene events, vanilla
x2 + the tool x1, T-0533 P8, 2026-12-03; the cave-mouth fixture, W 2.5 s
then E at `Cave5Door`): the cave flag turns at once, then only
`CaveProps_Streaming` + `Cave_05_Props_Streaming` load and the two surface
scenes unload, all within ~0.2 s; walking out (S 1.5 s, E) unloads the two
and loads the surface pair back ~1.7 s later. The order of the unloads
against the loads differed between the two vanilla loads - not a tool
difference.

**The cave entry's sweep, and why an exit has none** (IL + bridge,
2026-12-20, T-0950; EXPO off): `GreebleZonesManager.Unload` and
`SceneUnloadInCave.Unload` (both only from `CheckInCave`) each queue
`Invoke("DelayedCleanUp", 0.1)` -> `ResourcesHelper.UnloadUnusedAssets`,
result dropped (nobody waits on it). The operation queues behind the cave
prop scene loads and then walks every asset in **one frame of 376-430 ms**
(n 12 by tp, n 3 on foot; +27..+42 frames after a tp, +280..+315 after
Take at a door) - an entry's worst frame. It runs no managed collection
(`GC.CollectionCount` unchanged across it) and frees ~45 MB of process
memory (the two surface scenes' assets). Refusing the two calls (the
restore's `SweepWindow`, opened by hand) leaves an entry with no frame
over 134 ms by tp and none of 50 ms on foot; the next sweep is no longer
(413 ms after 5 skipped). On foot the two calls
fall into one waiting operation (one of T-0950's three entries came later and
showed two sweeps), and a scene that unloads while it waits should be gone
before the walk (live, v0.24.501: a sweep by hand 10 s later frees
nothing). In 5 of 11 entries the first walk was over 2 frames before the
second call, so the first now leaves it to a call already queued (T-2090;
live, d164887a2: queued by then in 11 of 11 entries, one frame each);
until T-1713 the overlay's merge swept once more after
it: two frames of 361-369 ms next to each other (PC, 2026-12-23).
**Leaving**: `CaveOptimizer.Update` queues
`Invoke("CleanUp", 0.1)`, but `CleanUp` is an iterator method - the
invoke only creates the enumerator, its body (the sweep) never runs: no
`UnloadUnusedAssets` line in 20+ exits. `PlayerStats.dragAwayCutScene`
sweeps too (380-400 ms), under the black `SleepCam`.

**The held map redraws itself on every cave change** (IL + bridge,
2026-12-20, T-0951): `CaveMapDrawer` (`player/ControllerObjects/
SpecialItems/CaveMapDrawer`, grid 20, mesh `plane20` 441 vertices) checks
every 2 s (`InvokeRepeating("CheckMaterialToggle", 1, 2)`) whether its
material matches `LocalPlayer.IsInCaves`; on a change `MaterialToggle`
-> `Clear()` + `Reload()` starts one `RevealMapRoutine` per visited cell
(`_visitedAreas` / `_worldVisitedAreas`), and each, every frame for 1 s
of game time, reads `_mesh.colors` and `_mesh.vertices` just to compare
their lengths: `Color[441]` + `Vector3[441]` = 12.3 KB a cell a frame.
Slot 1 (about 310 world cells): 3.8 MB a frame, 383 MB an exit, 226 MB
an entry -> the heap's own collections, **3-4 of 103-126 ms after an
exit, 1-3 after an entry**, starting up to 2 s after the change. With
the check cancelled (`CancelInvoke CheckMaterialToggle`): 0 collections
in 3 of 3 exits. The component is disabled until the player owns the map
(item 196, `CheckMapOwnerchip`), so a player without it marks no cell
(IL only). The collector here runs after roughly 80-110 MB allocated
since the last one (heap 300-420 MB). A savestate restore's reload of the
player does the same redraw: two collections of 176-182 ms, ~50 frames apart
(profiler, 2026-12-22); `Game/CaveMapRedraw` draws it at once there (T-1046).
Every newly visited cell runs the same routine once: ~3.7 MB at 300 fps in
the second after it is found (IL). `Game/CaveMapFade` (`[Performance]
CaveMapFadeNoGarbage`, T-1711) hands the routine the two lengths without the
arrays, everywhere but in a restore's redraw, which skips the routine; not
seen in game yet.

**The endgame** (`EndgameEntrance/LoadEndgame`, the only `SceneLoadTrigger`):
`StreamSceneRoutine` calls the **synchronous** `SceneManager.LoadScene
(name, Additive)`, yields one frame and carries on, then
`loadEndBossScene`. A load of it after a Full load froze 5.2 s in one
frame. Going async would let the player move during it (a gameplay change
in runs).
**Async measured** (bridge, 2026-09-26, the same unloaded state after
`ForceUnload`): the game's `ForceLoad` 5233 ms in one frame;
`LoadSceneAsync` no frame over 200 ms. In v0.24.99 our restores load it
async (`EndgameLoader.PatchStream`, a transpiler on the routine's
`LoadScene` + the yield after it; switch `EndgameAsyncForRestores`, on):
Full load of `phantom-a` 2.04 s / 332 frames / longest 100 ms (hold 6.0 ->
4.5 s); Quick load of `elevPre` with it unloaded 1.71 s / longest 18 ms
(switch off: a 5000 ms frame, in after 5.7 s). After it the trigger reads
as after the game's load (`_loadedSceneRoot` = `Sections`, action None,
loading HUD off), `endgame_animPrefabs` follows, the red elevator rides.
`backgroundLoadingPriority` is `BelowNormal` in this game (High while
ours runs).
**In a run** (live UnityEvent wiring - IL `refs` cannot see it): the
forward crossing's `_onCrossingForwards` starts `InstantLoad` (a `DoAfter`,
0.01 s) -> `EnterEndgame` event + **`LoadEndgame.ForceLoad`**, which does
nothing until `_canLoad` (set by the vault door's `onDoorOpen`); the
routine's `_onBeforeLoad` runs `SetPoolMasterCulling.Set` and the vault
door's **`DoEnvironmentAnimation`**, then 0.5 s, then the one-frame load;
`_onFinishedLoading` sends `EnterEndgame` again. So the freeze sits inside
the vault door sequence.
**Timed** (bridge, 2026-09-26, a first visit recreated: `ForceUnload`,
`SetCanLoad false`, tp into the box and out towards the door, tp to
`playerPos`, `IsInEndgame` set back - our tp cleared it before v0.24.112 -, door closed,
`sequence.BeginStage(0)`): onDoorOpen -> `PlayerInEndgameTester.
DoPositionningTest` (needs `IsInEndgame`, set by the crossing's
`EnterEndgame`) -> `DelayedLoad` **4.35 s** -> `ForceLoad` -> 0.5 s ->
the frame: 5078 ms, ~4.9 s after the press. The cutscene flag rises ~1 s
after the press and falls at 17.3 s. **`Time.maximumDeltaTime` is 9** in
a process that has loaded a save (0.3333 before its first load: *The
clock at control*), so the frozen frame counts as ~5 s of game time: with the load
async (`EndgameAsyncInRuns`, v0.24.107: 1.09 s, 293 frames, longest
12 ms, all inside the cutscene) the flag fell at 16.7 s, one timing
each. Timed again 2026-12-24 (n 2 a side): with 9 control comes back at the
same time both ways (17.04 s after *Take*); with no save loaded since the
game started nearly the whole freeze is added, 21.5 s against 17.05
(table: decisions.md, T-0868). Only with the practice file since T-2210,
never in an official run.
**A crossing outside the door's cutscene** (maks: Go, door opened, the
endgame not in, ran back through the box) also loads it - `_canLoad` is
already set, so the forward crossing's `ForceLoad` goes through. Async
there pinned the player for the whole load; since v0.24.145 a load that
starts outside a cutscene is the game's own synchronous one (bridge:
`ForceUnload`, `SetCanLoad true`, tp into the box and out forwards ->
one 4610 ms frame, no hold).
**Re-measured at the real door** (bridge, 2026-12-20, T-0952; EXPO off;
the parity fixture `vault-door.fosave` + keycard 210, `press Take` within
4.75 m of `doorTrigger`): `vault-door` +355 frames after the press, the
load ~1615-1665 frames after it. The background load (switch
`EndgameAsyncAtVaultDoor`) on (n 3): 1.10
- 1.17 s over 297-300 frames, longest 14-55 ms, all in the cutscene, no
hold, then **one frame of 130-138 ms** as it ends (the scene's
activation). Off (`EndgameLoader._inRuns` false = the game's own
`LoadScene`, n 2): **4551 / 4574 ms** + 174 / 176 ms. The 4.6 s frames of
2026-12-17 were `ForceLoad` called outside a cutscene - the path left
synchronous on purpose - not the door.

**A Quick load reloads the streamed scenes** (bridge, 2026-09-26,
`elevPre` from a cave): `ForcedUnload(true)` on the greeble zones and
cave loaders before `LoadNow`, `(false)` after - as the game's own save,
and required: the capture is taken with them unloaded, and
`DeleteUnsaved` would otherwise delete their stored objects. Cost: three
hitches of 233-267 ms here (the cave prop scenes unloading and
activating again); maks's log shows two of ~520 ms per restart at the
red elevator. Not changed - it is the restore's correctness.

**A save load** (`Load timing:` lines): `LoadAsync` 'Resume' ~2 s (one
~1.8 s frame), the scene ~1 s frame, `LoadSave.Activation` ~2.4-2.8 s. The
game's `PerfTimerLogger` times these stages but logs to Unity's log, which
this build never keeps (`Debug.Log` output does not reach BepInEx at all).

**`LoadSave.Activation` step by step** (IL + `activation steps:` line,
v0.24.95; the iterator's `$PC` = where it resumes, names in
`LoadTiming.ActName`). Each early step is one load frame of 230-680 ms
(step 0, Astar on, the two activation lists, step 3). The
`WaitPointFiveSeconds` after the game-mode prefab is hit for a Bolt client
**or a missing prefab - and the Standard game has none**, so every
Standard save load takes it, at `timeScale` 0.1: 5.0 s real (T-0534,
2026-12-17, *Loads and frame time for official runs* below; the note here
that it "is not hit in single player" came from a Creative save, which
has a prefab). The other fixed wait is `WaitPointSixSeconds`, after
`sceneTracker.waitForLoadSequence = true` and before the loop on
`doingGlobalNavUpdate` - and it runs **slow**: 0.56-1.35 s real, because
`WaitForSeconds` counts scaled time and each long load frame counts at most
`maximumDeltaTime`. What it covers: `gridObjectBlockerManager.NavCutRountine`
waits on `waitForLoadSequence`, then calls `doNavCut` on every registered
blocker, whose `StartCoroutine(doGlobalStructureBoundsNavRemove)` sets
`doingGlobalNavUpdate` at once (then waits 0.5 s itself and cuts the
graph). Spawns, animals, birds and `astarPreRuntimeSetup` also start on
the flag. **A/B (bridge, v0.24.95):** ending the wait after 3 frames once
the manager is idle - Activation 2.70 -> 1.35 s from the title screen,
2.41 -> 1.47 s on a Full load; player, time, animals, spawners, picture
the same, **but** a surface Full load ran a 339 ms / 69-frame nav update
inside the wait (blockers registering during it) that then runs after
the hand-over. So it is `SaveLoadNoFixedWait`, experimental, off (deleted in T-0473).

**After a Full load of a state captured with the endgame loaded** (Slot 1
states taken on the surface after leaving the lab still read
`IsInEndgame` true and list `endgame_streaming`): the restore loads the
endgame itself - the 5.2 s one-frame freeze - while the player is held
("held ... 6.0 s until the captured scenes were loaded"). That, not the
hand-over, is the freeze seen after those Full loads (author, 2026-09-26).
Also `animClipMemoryManager.UnloadEndGameAnimation` (~1.1 s, a 760-870 ms
frame) runs inside every load.

**Full loads held the old world 30-70 s (T-0034, v0.24.341):** the A*
`Pathfinding.PathPool.pool` keeps old pooled paths (-> PathHandler nodes,
Seeker callback) until the new world reuses them (~100-130 MB; `pool.Clear`
after a Full load: 443 -> 328 MB). Fix: `PathPoolCleanup` empties it in a
prefix on `AstarPath.Awake` (`[Fixes] ClearPathPoolOnLoad`);
`NatureKeeper._lods` dropped on load (~22 MB).

**The heap across restores** (bridge, 2026-09-26, v0.24.108, fresh
launches, Slot 1; `call static:System.GC GetTotalMemory true` = live
bytes after a full collection, and the bridge's reply time for it = the
full-GC pause). **No lasting step:**
- Title load: 276-281 MB, pause 73-85 ms. 20 Quick loads of `phantom-a`:
  284 MB (+4), pause 74-80 ms.
- **Every Full load** (after 20 Quick loads or none) goes to ~410-420 MB,
  pause ~100-115 ms - and **drops back** to ~290-300 MB in two steps
  (e.g. 419 -> 375 -> 302 over two collections), once **30 s** after the
  load and once **68 s** after: the old world is held for a while, then
  released. Earlier readings ("+118 MB that stays", 437 -> 549 -> 556)
  were taken inside that window. **The root (T-0034, bridge, v0.24.341,
  2026-10-18): A*'s static `Pathfinding.PathPool.pool`**
  (`Dictionary<Type, Stack<Path>>`). `Path.OnEnterPool` releases only
  `path` / `vectorPath`; a pooled path keeps `pathHandler` (the old path
  thread's `PathHandler`: a `PathNode` per graph node -> its node -> the
  whole old navmesh), `callback` (the old `Seeker`), `currentR`,
  `hTargetNode`, `next` until `GetPath` pops and `Reset()`s it. LIFO and
  as deep as the old world's peak, so the hold lasts until the new world
  needs as many paths at once: 15 s to minutes, or for good in a quiet
  world (one session: 294 -> 445 -> 580 -> 714 -> 778 MB over four Full
  loads, 446 MB still 5.5 min after the first). `RunScene` 5 s after a
  Full load: `PathPool.pool` reaches 823k `PathNode`, 186k
  `TriangleMeshNode`, 6084 `NavmeshTile` (~112 MB) besides the live graph;
  `call static:Pathfinding.PathPool pool.Clear` then: 443.6 -> 327.7 MB
  (again 397.3 -> 322.7), full-GC pause 112 -> 89 ms. `Seeker.OnDestroy`
  -> `ReleaseClaimedPath` -> `Path.Release` re-pools a path for every
  Seeker destroyed after the AstarPath, so a clean-up belongs at the new
  `AstarPath.Awake`, not the old `OnDestroy`. Ours, smaller:
  `NatureKeeper`'s tree-LOD cache (`_lodsFor` / `_lods`) keeps the last
  world's 8628 trees until the next Quick load (~22 MB); `DrawingsReader`
  (the 100% tab's drawings) searched during the load, kept the old
  `DrawingsInventoryItemView` and through its `_inventory` -> player ->
  `sceneTracker.birdController.rg` the old `RecastGraph` until its next
  search, up to 10 s (433 -> 314 MB at the re-search). **Measuring it:
  read `GetTotalMemory(true)` twice** - the first forced collection after
  a load keeps the old world (reached from objects queued for their
  finalizer; which ones is not known - Unity's `Coroutine` wrapper, whose
  finalizer frees the native coroutine holding the iterator, fits), the
  second frees it: 433 -> 316 MB one frame apart, with no reference
  found from any static. With both fixes (v0.24.342 + `ForgetView`),
  second reads 15 s after each of 4 Full loads: 278 -> 291, 300, 303,
  305 MB; the pool clear off: 280 -> 291, 301, 421, 542.
- **And our cached `LocalPlayer` (T-0056, bridge, v0.24.344,
  2026-10-18):** after a `tp` that switched cave state, every Full load
  stayed at ~416-440 MB (second reads, minutes later). Census: a
  destroyed `LocalPlayer` in `GameBridge._localPlayer` (kept for
  `GotoCave`, re-found only at the next cave switch) reached the old
  `PlayerStats.mutantControl.rg` (`RecastGraph`, 6084 `NavmeshTile`) and
  the old inventory views; `set ... Bridge._localPlayer null`: 440 ->
  314 MB, full-GC pause 104 -> 83 ms. One old world at most, not
  cumulative. Fixed by finding it per call (branch build: 285 -> 293 ->
  300 MB over two Full loads with cave switches between).
- **Collections come from volume, not headroom:** 218 MB of garbage
  (40 x `File.ReadAllBytes` of a 5.45 MB file) = 1 collection on a fresh
  heap, 2 on one grown by Full loads - so pre-growing the heap would not
  space GCs out. In play at ~2 MB/s that is one every ~50 s.
- **Each Quick load forces ~1 collection** (the streamed scenes' asset
  clean-ups). maks's 3-7 GCs per 30 s (report 2026-09-26, i7-9700KF /
  RTX 2070 Super, 150-170 fps) were his restart loop (~every 15 s), at
  120-150 ms each on his machine.
So maks's longer pauses after many restores are not explained by a heap
that stays grown; the elevator-physics lead (Next up 5) loses its best
candidate.

## Frame time: where the main thread goes (bridge + IL, 2026-09-26, v0.24.114-116)

**The instrument.** The game profiler times the game's scripts only
(1.47 ms/frame on the surface, of which ~0.5 ms is its own hooks: ~0.3 us
x 1575 calls). `Game/FrameTimer` cuts every frame at marks seen without
patches (our FixedUpdate / Update / LateUpdate, `Camera.onPreCull` /
`onPostRender` for every camera, `WaitForEndOfFrame`, the frame start from
`Time.unscaledTime`) and writes `Frame (30 s):` + `cameras:` beside the
Perf line; `FrameTimer.Snapshot` (bridge) reads a short window. The game
subscribes nothing to `Camera.onPreCull` / `onPostRender` itself.

**The author's machine is CPU-bound** (7800X3D / 4080 SUPER, D3D11,
graphics jobs / MT rendering on, deferred, quality level 0 "High": 4
cascades, shadow distance 374, vsync off; windowed 1366x768): 203 fps
at 1366x768, 202 at 640x360, 191 at 2560x1440. "Waiting" (end of frame
-> next frame's start: present, the render thread, the GPU) is 0.01 ms.
Slot 1, standing still:
- **Surface** (428, 78, -4), endgame loaded (Slot 1 starts at the vault
  door): 5.0 ms = start to Update 0.28 (a physics step 0.7 ms, in 30% of
  frames) + Update to LateUpdate 0.77 + to rendering 0.36 + cameras and
  OnGUI 3.6.
- **Cave** (Cave 6 spot): 4.06 ms, cameras 2.67.
- **Cameras** (surface, ms/frame, "+after" = its image effects):
  MainCamNew 1.19 +0.09, the endgame's `redcircles/Camera` 0.30 +0.10,
  ParticleCam 0.26 +0.11 (rendered from `OffScreenParticleCamera.
  OnRenderImage`), ActionIconCamera 0.26, `__Far_Shadow Camera` 0.27
  (rendered in `FarShadowCascade.OnPreCull`), terrain
  AFSGrassDisplacementCamera 0.27, Camera_HUD 0.27, `Ceto Reflection
  Camera` 0.20 (when the ocean passes culling), AFSGrassDisplacementCameraTest
  0.18. Six to eight cameras besides the main one = ~2.3 ms of 5.0.

**Each camera render costs ~0.2 ms whatever it draws - Unity's own
overhead, not the world** (`RenderProbe.TimeRender`, v0.24.124: a bare
64x64 forward camera rendered 200 times back to back). Surface, mask 0:
0.22 ms; mask HUD: 0.23; with all 4209 enabled renderers switched off:
0.17; with the lights off / the terrain off: unchanged; **on the title
screen (92 renderers): 0.21**. (Enabled renderers: ~4-5k on the surface
and in Cave 6 alike; the "20.5k" above counted disabled components.)
Camera_HUD by hand 0.29, ActionIconCamera 0.27. Only few game scripts
have `OnRenderObject` (Ceto's notifier, MeshBaker, a wire-frame debug
renderer). So the one lever is fewer camera renders; trimming the world
does nothing for the small cameras. On the runners' machines the three
small cameras cost 0.10-0.46 each - the overhead depends on the machine
/ driver, not only the CPU's speed.

**Two cameras drew for nothing** (`Game/CameraTrim`, v0.24.116, both on,
measured together: 5.11 -> 4.47-4.54 ms/frame on the surface, ~12%):
- `_TerrainEtc_/AFSGrassDisplacementCamera` (scene object) renders layer
  5 into a texture of its own from a fixed spot, 0 renderers in view. The
  grass reads the global `_AfsGrassDisplacementTex`, which
  `AfsGrassDisplacementController.Update` sets every frame to its own
  runtime camera's texture (`AFSGrassDisplacementCameraTest`, created in
  `CreateComponents`, follows the main camera at +50 m). No loaded
  material has either texture in any property (`RenderProbe.TextureUsers`,
  16 property names over 17.5k materials). A leftover.
- `Sections/ControlRoom/redcircles/Camera` renders a diorama (layer 27,
  post-processing) into 'EndPLane', shown only by
  `endPlaneCrashPrefab1/consoleDisplay` (material `EndPlaneMain`, its
  MeshRenderer disabled until the end-crash ending; nothing in the IL
  refers to it - probably an animation). `redcircles` has a
  `LOD_GroupToggle` listing the camera for a 100 m switch, but
  `LodLevel.RefreshComponents` handles Transform / MonoBehaviour / Light /
  Collider / ParticleEmitter / ParticleSystem / Rigidbody - **not
  Camera** - so it renders every frame while the endgame is loaded. Now
  rendered from the screen's `OnWillRenderObject` (the mirror pattern):
  screenshots with the patch on / off / on showed the same screen.

**Switching cameras mid-frame** (bridge, v0.24.117-118, `RenderProbe.
TestLateEnable` / `TestLateDisable`): a camera **enabled** in an earlier
camera's `onPreCull` is not rendered that frame (the frame's camera list
is built up front). One **disabled** there is skipped - but doing that
to ActionIconCamera (depth 95, the last camera drawing to the screen)
**froze the picture**: the game ran at 230 fps, audio played, the image
only moved when the author tabbed out; the Frame line and bridge
screenshots looked normal. v0.24.119 shipped it as a patch, v0.24.120
withdrew it ten minutes later. Never skip a screen camera mid-frame.

**Candidates left, and why not yet:**
- **ActionIconCamera** (0.26 ms, depth 95, perspective, far 40): draws
  NGUI widgets under it (action icons, plane icon, ranged hit target,
  translation overlay). NGUI turns its `UIDrawCall`s on / off in
  `UIPanel.LateUpdate`, so "nothing to draw" is known only after every
  LateUpdate - and a mid-frame skip freezes the screen (above). Left: keep
  it disabled and `Render()` it by hand from Camera_HUD's post-render
  when an active draw call is in view (untested; check the picture with
  the author's eyes, not screenshots).
- **ParticleCam** (0.37 ms): `factor` Full copies the frame to a
  temporary, renders layer 1 (TransparentFX, not in the main camera's
  mask) over it, copies back. Layer 1 holds the held **lighter's flame**,
  pickups' **sheen billboards** and cave waterfall particles
  (`LayerContents 1`: 18 renderers on the surface, 2 in view) - so it
  nearly always has something to draw; not worth a skip. Also: it sets
  the Sun's and Moon's shadows to None and back to **Soft** every frame,
  whatever they were. The component can be **switched off** with layer 1
  OR-ed into MainCamNew's mask instead (T-0198; the plugin did so from
  v0.24.365 until T-2211: the particles then miss the haze and blood
  gets straight-edged dark patches; tasks/notes/T-0198.md).
  **No skip is safe** (T-0030, 2026-10-08, v0.24.254,
  bridge + the game files): an offline census (UnityPy, every level /
  sharedassets / resources / AssetBundles file) finds ~4.7k renderers on
  layer 1 in ~200 kinds - the player's held lighter / flare / torch /
  molotov / dynamite / chainsaw smoke / hairspray and the survival book's
  "Text - Close", every building ghost (`Ghost_*`, 3.4k in
  resources.assets), blood hits, foot dust, rain, water ripples, fish,
  fires, arrows, exploded bodies, broken stalagmites, cassette sheens,
  the surface and cave waterfalls. Most are prefabs instantiated at
  runtime (pools, FX), so only Unity's own culling - the render itself
  - knows whether anything is in view; a list of our own cannot be
  complete. Nothing else in the game touches the component (IL), and
  the two lights' Unity shadows are written only by it, SunshineCamera
  (None around the main camera, then restored) and the quality options
  for other lights. Live, surface (428, 78, -4): the component off for
  10 s = 4.98 -> 4.68 ms/frame (the most a skip could ever save) and
  the held lighter's flame gone from the screenshot; a camera's fixed
  cost does not depend on the sun's shadows (bare camera, mask 0: 0.220
  ms with Soft, 0.233 with None); the flame adds 0.05 ms (bare camera,
  mask 2: 0.261 vs 0.214). Cave 6: 3.44 ms/frame, MainCamNew 0.68,
  ParticleCam 0.25 +0.05, Camera_HUD 0.30, ActionIconCamera 0.25,
  Sunshine 0.29 every other frame; 111 layer-1 renderers loaded, 0 in
  view. **Drawing layer 1 in the main camera instead** (T-0198, bridge,
  2026-10-19, v0.24.364): the component sits on MainCamNew (deferred,
  HDR, mask -134218019 = layers 1, 5, 9, 27 out; `ParticleLayers` 2)
  between SunshinePostprocess / WaterEngine and the underwater /
  post-processing effects. `enabled` false + bit 1 OR'd into the mask:
  nothing turns it back on, the Sun stays Soft, the lighter flame and a
  building ghost look the same and a ghost behind a log stays hidden in
  both; 10 s windows 6.04 / 5.62 / 6.06 / 5.73 ms a frame on the surface
  (~0.37 ms), 4.10 vs 3.79 in Cave 6. Writers of MainCamNew's mask (IL):
  the drag-away death cutscene (saves, sets its own ~10 s, puts it
  back), the VR pause menu, PlayMaker `SetCameraCullingMask`; our
  CaveSurfaceHide clears bit 26 - change single bits, never assign.
  Known limit (T-1020): the inventory camera hold sets MainCam's mask to 0 while the
  inventory is open and puts the saved mask back on Close; our own writers
  (CameraTrim, DeathSequence) edit the saved mask meanwhile (`InventoryCamHold.Mask` /
  `SetMask`), but the game's own writers (above) during the hold are lost on Close.
- **Far shadow** (0.29 ms): re-rendered every main-camera OnPreCull
  (`refresh` 1) along the sun's direction, which moves every frame - a
  skip would change the picture.
- Camera_HUD always has a draw call in view; Ceto's reflection is the
  ocean's own visibility logic.
- Scripts: ~1 ms real; the heaviest are camera work above.
  `PhysicsSfx.Update` runs 781 times a frame (0.09 ms).

**The cascade camera reports a cull and no draw** (PC 2026-12-24,
v0.24.508, a trace per camera): "Sunshine Cascade Camera 0" calls
`Camera.onPreCull` and never `Camera.onPostRender`. Code that changes
something from a camera's cull to that camera's draw cannot wait for
this one (ReplayAnimals, T-2331). Whether it culls before or inside the
main camera's cull is not traced yet.

**Sunshine** (`TimeAndWeather/R10/Sunshine`, the game's sun-shadow
system; bridge + IL, v0.24.125): 1 cascade, 256x256, 60 m, occluder
layers 11 + 17 (mask 133120), `SunLight` = the Sun or the Moon. It is
the sun's shadows - `SunshineCamera.OnPreCull` renders the cascade,
then sets the sun light's Unity shadows to None while it runs - and the
light-shaft occlusion. Always on: `ImageEffectOptimizer.Update` enables
it every frame; the **Sunshine occlusion** option only empties its
occluder mask on the surface (`IsInCaves ? mask : 0` when Off), so the
camera still renders (no saving measured); **Volumetrics type** is read
by the options menu only. It renders in caves too (0.55 ms). Its own
`UpdateInterval` (`EveryFrame` / `AfterXFrames` with
`UpdateIntervalFrames` / `AfterXMovement`) is set by nothing in the
game (only the constructor); `AfterXFrames` 2 re-renders on even frames
(`SunshineCamera.NeedsRefresh`): 0.66 -> 0.32 ms a frame. Shipped as
the Experimental switch `SunShadowsEveryOtherFrame` (v0.24.125, off; deleted in T-0473).

**The endgame leaks one Material a frame** (T-0149; bridge + IL,
2026-10-08, v0.24.252). In the endgame `Sunshine`'s GameObject is
inactive (`activeInHierarchy` False, `enabled` True; its OnDisable ran
`DestroyResources`: `Ready` False, `PostScatterMaterial` / `Lightmap`
null), so `PostProcessSupported` and `RequiresPostprocessing` are
false. Every frame `SunshineCamera.Update` sets the main camera's
`SunshinePostprocess.enabled` to that false and
`ImageEffectOptimizer.Update` sets it true again; `SunshinePostprocess
.OnEnable` does `blitMaterial = new Material(Shader.Find("Hidden/Post
FX/Blit"))` and its OnDisable never destroys the old one. Live: the
Material count grows by exactly the frame count (+3093 over 3093
frames, +1511 / 1511 after a plain Slot 1 load in the lab - no restore
involved), `blitMaterial`'s instance id changes between two reads 0.5
s apart, the allocation tracker shows `UnityEngine.Material` at the
frame rate charged to `ImageEffectOptimizer.Update` (6.5 KB/s = 24
bytes x 278 fps), and with `ImageEffectOptimizer.enabled` false the
count stops (+0 over 1519 frames). Not on the surface or in a cave
(Cave 6: +0; Sunshine active there). The materials are not DontSave:
`Resources.UnloadUnusedAssets` frees them, so leaving the endgame by a
load or a teleport out dropped 68k to 2060 - but in-place restarts in
the lab never run one (the author's 01-57 report: 1.47M Materials,
+243821 over 111 restarts of Labskip Jumping Section). Fixed by the
performance switch `SunPostProcessKeepMaterial` (a prefix on OnEnable
keeps the live material; nothing writes a property on it).

**Far shadow** (`FarShadowCascade.SetShadowCamera`, from MainCamNew's
OnPreCull): renders `__Far_Shadow Camera` every call with
`QualitySettings.shadowDistance` set to 0 around it; the `refresh` /
`c_refresh` fields are not used. The option Far shadows Off removes it
(-0.33 ms). None of the runners measured has it on.

**Graphics options, measured live** (bridge, v0.24.123, surface (428,
78, -4), cannibals near, author's machine: main-thread bound; each
option set on `TheForestQualitySettings.UserSettings`, 6 s windows vs 6 s
before - most are read every frame by `ImageEffectOptimizer.Update`,
`PlayerPreferences.Update`, `LOD_Manager` etc.): **Far shadows Off
-0.35 ms**; **Ocean Flat -0.2 ms while the ocean is in view** (it drops
the `Ceto Reflection Camera`; Reflexion mode Off does not); **Unity
shadows off** (`QualitySettings.shadows`): -0.18 ms in a cave (the main
camera only). No measurable change (under ~0.1 ms, the noise): SSAO,
SSR, bloom, CA, film grain, anti-aliasing, volumetric clouds, Sunshine
occlusion, volumetrics type, grass distance / density, draw distance
(needs a LOD refresh to show - standing still), terrain / material
quality, light distance, cascade count, scatter resolution. Those are
GPU work: they matter only on a GPU-bound machine, and every runner
measured so far is CPU-bound. `PlayerPreferences.LowQualityPhysics`
sets `fixedDeltaTime` 1/30 instead of 1/60 - half the physics steps, a
gameplay change (movement tech). **Hidden**: `MenuOptions` still has the
widget field and the menu asset still names "Option - Low Quality
Physics" (`LOW_QUALITY_PHYSICS`), but the current options menu does not
show it (author); the game reads the saved pref at startup
(`PlayerPreferences.Load`) and has the console command `physics30Fps`.
`treeHitTrigger` and `RaftPush` read the flag. A save load resets the
step (`LevelLoader.Load`). Measured 5.26 -> 4.98 ms a frame (steps in
32% -> 15% of frames). Experimental switch `Physics30Hz` (v0.24.128),
**removed** in v0.24.210 (it changes physics noticeably - maks, author);
a config that had it on is put back to 60 Hz once, pref cleared.

**The grass-bending camera in caves** (`AFSGrassDisplacementCameraTest`,
AfsGrassDisplacementController's own): it draws bend trails for the
terrain grass and the "Touch" foliage shaders (`AFS/Foliage Shader
Deferred SingleSided Touch v4 Stipple VFACE`, ferns) and kept drawing in
caves; within 60 m in Cave 6 no renderer uses a Touch / grass shader
(`ShadersNear`, v0.24.126). From inside, cave mouths are open (the
black walls are for outside), so grass beyond a mouth can be in view.
The controller never sets the camera's `enabled`; its camera clears to
its background colour every render. Experimental switch
`GrassBendingOffInCaves` (v0.24.127; deleted in T-0473).

**Runners' machines** (QA, 2026-09-26, v0.24.116, surface, `Frame`
lines): both **CPU-bound**, "waiting" ~0.1 ms, GPUs at 20-64 %.
- sxczurass: i5-9400F (6 cores / 6 threads), GTX 1650, 16 GB (87 % in
  use), recording video; ~110 fps, 8.8-9.6 ms = start to Update 1.1
  (a physics step 1.7-1.9 ms, in 53 % of frames) + Update to LateUpdate
  1.7 + to rendering 0.6 + cameras 5.3: **AFSGrassDisplacementCameraTest
  2.6-3.1**, MainCamNew 1.2-1.5, `Sunshine Cascade Camera 0` 0.7-0.8,
  Camera_HUD / ParticleCam / ActionIconCamera **0.10-0.13 each**.
- Cheesecake (connor): Ryzen 9 7845HX laptop, RTX 4070 Laptop (20-28 %)
  plus the Radeon iGPU (44-61 %, hybrid graphics); ~125 fps, 7.8-8.2 ms:
  cameras 5.6: grass camera 0.6 **+1.3 after**, MainCamNew 1.6, Sunshine
  0.8, the three small ones 0.40-0.46 each.
- Reading: the grass camera is the first camera of the frame (depth -1),
  and its 2.6-3.1 ms on the i5 while the HUD cameras cost 0.1 there
  looks like the main thread **waiting for the render thread** inside
  the first render, not the camera's own work - the "waiting" phase
  (end of frame -> start) does not catch it. Unproven. Test: add a fixed
  main-thread cost (e.g. a 1 ms spin a frame); if the frame grows by
  less than 1 ms, the main thread had slack and the render thread (D3D11
  submission: draw calls) is the limit.
- **sxczurass's Frame test** (v0.24.125, 2026-09-26, surface, quality
  'Ultra Low', DrawDistance UltraLow, 1680x1050): 9.8-10.1 ms/frame off,
  **9.6-9.8 with +1 ms of main-thread work** - the frame did not grow, so
  his main thread waits on rendering (render thread or GPU), inside the
  first camera (grass camera 2.5-3.3 ms vs ~0.15 here). Main-thread-only
  savings (scripts, physics) do not raise his fps; fewer camera renders /
  draw calls do. GPU vs render thread: not told yet (a lower resolution
  would). His title screen: a physics step of ~9 ms in 99% of frames (the
  author's too - the title scene's own FixedUpdate work).
- Both use **Sunshine** shadows (the game's own cascade system) - the
  author's quality level 0 does not (`Sunshine Cascade Camera 0` x0/f).
  Measure at their quality level before judging shadows.

## The main camera's draw calls (bridge + IL, T-0199, 2026-10-10, v0.24.269)

The table, the method and each cut's verdict: `tasks/notes/T-0199.md`.
- **Measuring the render thread**: `TheForest.exe -force-gfx-direct`
  turns multithreaded rendering off (`SystemInfo.graphicsMultiThreaded`
  False), so the D3D11 submission runs inside each camera's render on the
  main thread and the Frame line times it: MainCamNew 1.45 ms -> 2.70 ms,
  frame 4.8 -> 5.8 ms at (428, 78, -4). With `Time.timeScale 0` (wind,
  animation, particles frozen) two shots of the same pose differ only by
  the image effects' noise - a cut's picture change is a pixel diff.
- **What it draws** (surface, (428, 78, -4) looking north): 448 renderers,
  634 draws (one per material slot), 606 of them shadow casters. The
  pooled trees (layer 11 treeMid, 2 materials each, three meshes) are 316
  draws and 0.64 ms of its 2.7; cliffs / rocks (13) 0.47; terrain + grass
  (26) 0.29; the rest 0.04-0.2 per layer. Removing any layer or any scene
  root that draws changes the picture. Cave 6 spot: 138 renderers, 143
  draws, MainCamNew 1.24 ms.
- **The held lighter renders a shadow cube**: its `particleLight` (Point,
  Soft, range 38, ForcePixel) casts shadows, so every caster within 38 m
  is drawn into 6 faces inside MainCamNew - 0.63 ms of 2.75 on the surface,
  0.27 in the cave, measured with Shadow Level Low. `LightFlicker.Update` /
  `BatteryBasedLight` set the light's shadows every frame through
  `TheForestQualitySettings.ApplyQualitySetting`: `ShadowLevel` VeryHigh /
  High / Medium -> Soft (or the given type), Low / Fastest / UltraLow ->
  None (a `set` of `Light.shadows` is undone the next frame). Lights
  loaded with shadows (`RenderProbe.LightsWithShadows`): the lighter, the
  flashlight (Spot, Hard, range 130), `TapedLight`'s torch light (Spot,
  range 200), the book lamps (range 1), the death camera's light, the Sun, the
  Moon, the lightning flash; no fire or cave light. The Sun's Unity
  shadows are off while MainCamNew renders (`SunshineCamera.OnPreCull`
  sets `None` when `ShadowsActive`, back in `OnPostRender`).
- **Tree billboards** (`Tree_BillBoards`, 25 `CustomBillboard` meshes, one
  per species, the whole map each): bounds of 10 km (`BuildMesh`), so
  they pass every frustum and are drawn every frame, including into the
  lighter's shadow cube; the shader kills a billboard nearer than
  `FadeNearDistance` (57.5, 100 or 312 m) via `_StippleRangeSq`. Cost:
  0.34 ms of MainCamNew on the surface, 0.20 ms in the cave, where they are
  invisible; 0.10 ms of it is the lighter's shadow cube (light mask
  without layer 2: picture identical on the surface and in the cave).
- **The terrain is drawn in caves** (IL: only the debug console's
  `_terrainRender` writes `drawHeightmap`): 0.13 ms at the
  Cave 6 spot, invisible there (cave mouths are open from inside, see
  *black walls* above).
- **Both off in caves** (`[Performance] CaveSurfaceHide`, off by default
  since T-0485, 2026-11-23; was `CaveSurfaceOff`, on, T-0277,
  2026-10-11). Out of bounds after a Cave 6 clip the cave entrance lets
  go with `IsInCaves` still true and the surface in view, so the ground
  vanished (runner report, v0.24.401): layer 26 off MainCamNew's culling mask (nothing in the game
  writes that camera's mask: the IL writers are its shadow / particle /
  reflection / mask cameras) and the 25 `Tree_BillBoards` renderers off
  (CustomBillboard never writes `Renderer.enabled`), while `IsInCaves &&
  !IsInEndgame` (the lab is `IsInCaves` true). Layer 26 holds no renderer
  on the surface or in Cave 6 (`RenderProbe.LayerContents 26`). Measured
  at the Cave 6 spot, `-force-gfx-direct`, `timeScale 0`, 4 s windows:
  MainCamNew 1.47-1.52 ms on vs 1.77-1.79 off, frame 4.03-4.30 vs
  4.46-4.53; on-vs-off pixel diff 0.014% (on-vs-on 0.012%).
- **GPU instancing does not help**: `enableInstancing` on the AFS tree
  bark (8 materials), Standard (Specular setup) (588) or Lux Standard
  Water Flow (98) made the frame 0.13-0.35 ms slower; the bark also
  changed the picture (0.19% of pixels).
- Layer 2 'Ignore Raycast' holds the tree billboards and the sinkhole's
  `Lower_Sinkhole_Cut` / `sinkholeshadow` (the latter's material uses
  `Hidden/InternalErrorShader`).

## The grass-bending cameras and Unity's "current" camera (dump + IL + bridge, v0.24.138-140)

- `AfsSetupAndSkin` carries the one `AfsGrassDisplacementController`
  (A* is unrelated). `Awake` -> `CreateComponents` makes
  `AFSGrassDisplacementCameraTest` at runtime (depth = main - 1 = -1),
  unless `GameObject.Find` already finds one. `createDisplacementTexture`
  runs before the camera is made, so it sets the texture on whatever
  `DisplacementCamera` held then - the scene's
  `_TerrainEtc_/AFSGrassDisplacementCamera` (depth 0) keeps an unnamed
  runtime texture nothing reads (why `TerrainGrassCameraOff` exists).
- `Update` rebuilds the texture when `DisplacementCamera.targetTexture`
  or `DisplacementTexture` reads null (or `RenderTexSize` changed;
  nothing writes it, the scene has `_128`) and sets
  `camera.targetTexture` again. It happens around a load's activation.
- Unity 5.6 keeps the last camera drawn as its current camera until the
  next render (`Camera.current` in `Update` = last frame's last camera:
  `ActionIconCamera` in play, `CameraGhostTint` on the title screen).
  `Camera::SetTargetTextureBuffers` (TheForest.exe RVA 0x1cfb60): an
  enabled camera that is the current one and had a target, given a new
  target, writes it into the render loop's context
  (`GetRenderManager()+8`, then `+0xf8`) - null outside rendering: the
  access violation at `+0x1bd`. So setting `targetTexture` on the current
  camera outside rendering crashes; only order of cameras decides it.
- Symbols: `TheForest.exe` is Unity's `player_win_x64.pdb`, GUID+age
  `4A35955D96D04F0A89A4669DC0C913D11`, on symbolserver.unity3d.com
  (`scripts/symbolize-crash.py`, `--threads` for every thread; cached in
  `%LOCALAPPDATA%\ForestOverlay\symbols`). Who calls a native function,
  a virtual by its vtable slot: `scripts/native-callers.py` (T-0190).

## The native crash in LOD_SimpleToggle at a title load (dump + PDB + IL + bridge, 2026-10-07, T-0143)

One crash in ~6 e2e launches (`2026-10-07_115524`, v0.24.250-251): an
access violation reading `0x500011eb4` at `Renderer_Set_Custom_PropEnabled+0x12`,
in the frame where ForestMain_v08 had just loaded (the log's last line:
`Load timing: scene 'ForestMain_v08' loaded`).

- **The name is one of six.** The linker folded identical icalls: the PDB
  has `Behaviour_`, `Cloth_`, `Collider_`, `LODGroup_`, `ParticleEmitter_`
  and `Renderer_Set_Custom_PropEnabled` at one address (RVA 0x8918b0). The
  code: `self->m_CachedPtr` (`[rcx+0x10]`), null -> NullReferenceException,
  else a virtual call (`[vtable+0xe0]`) with the bool. `rdx` = 1: the value
  set was `true`.
- **Not a destroyed object.** Destroying clears `m_CachedPtr` (an exception,
  no crash). Here it held `0x500011eb4` - not 8-aligned, not a native
  pointer: the managed wrapper's memory held something else (a wrapper
  freed and reused, or a slot pointing at another object).
- **The frames** (rbp chain, see the gotcha): `DelayedCallManager` ->
  `MonoBehaviour::Start` -> `InvokeMethodOrCoroutineChecked` -> mono's
  runtime invoke -> a shared `void ()` invoke wrapper (old JIT code at
  0x6e7f440) -> C at 0x13fb32c60 (the method pointer handed to the invoke;
  new code beside B's, so JIT-compiled during this load)
  -> at C+0x8a, B (also new code) -> a managed-to-native wrapper (old code,
  its LMF holds r12-r15) -> the icall. Stale above it: `Transform::GetPosition`
  (a `transform.position` just before).
- **Whose Start: `LOD_SimpleToggle` on `CaveWoodplanks/woodplanksSolid/Plank2`.**
  C's and B's frames hold the Vector3 (-450.65207, -16.603535, 664.35791);
  live (bridge `find` / `get`), Plank2's `Transform.position` is
  (-450.6521, -16.6035, 664.3579) - to 4 decimals. Plank2 carries
  `MeshRenderer`, `BoxCollider` x2, `BreakWoodSimple` and `LOD_SimpleToggle`
  (`Renderers` = its own MeshRenderer + `fracture2_Plank_2_Chunk_3` +
  `Plank_2_Chunk_1_fracture2`, `Components` empty). `LOD_SimpleToggle.Start`
  (IL): `position = transform.position; ThreadedRefresh();
  RefreshVisibility(force: true)`; `RefreshVisibility` reads
  `transform.position` again and sets `Renderers[i].enabled = nextVisibility`
  for each not `IsNull()` (`== null`). `nextVisibility` starts `true` and
  `ThreadedRefresh` only changes it once `LocalPlayer.Transform` is set -
  not yet in that frame, so `true`, as the dump says. `ThreadedRefresh` also
  runs on WorkScheduler's worker thread (`IThreadSafeTask`, registered in
  `OnEnable`).
- **No plugin code on that path.** Nothing in the plugin names
  `LOD_SimpleToggle`, the planks or `Renderer.enabled` on game objects at a
  load; no patch site in `src/Game` (92 patched methods live, bridge
  `Harmony.GetAllPatchedMethods`) is on it. What the plugin runs in a load
  frame: its `sceneLoaded` handlers, its own `Update`, and the postfixes
  the load hits (AstarPath awake, the FocusLostAudio copy removal).
- **Not reproduced:** 26 more game restarts + Slot 1 loads from the title
  (the same journey, v0.24.251, 2026-10-07 evening): no crash. A wrapper
  whose memory is reused is a managed-heap fault (the GC freeing what a
  serialized array still holds, or a write into freed memory); safe code
  cannot cause it, so the suspects are the runtime (Boehm + async scene
  loading) or anything in the process that writes raw memory - which the
  dump cannot tell apart.
- **A second signature, not this one** (`2026-10-04_083030`,
  `2026-10-05_120832`): the render thread reading `0xec` in
  `d3d11.dll+0x152a5a` - the next section.

## The render-thread crash on a font texture reset (dumps + PDB + exe disassembly + bridge, 2026-10-10, T-0190)

Two crashes (`2026-10-04_083030`, `2026-10-05_120832`; the second while
loading a save), the same to the byte. **The engine's, not the plugin's.**
Threads, the plugin's texture paths and the live checks:
`tasks/notes/T-0190.md`.

- **The fault**: UnityGfxDeviceWorker, `RunCommand` ->
  `GfxDeviceD3D11Base::UploadTextureSubData2D` ->
  `TexturesD3D11::UploadTextureSubData2D` -> `ID3D11DeviceContext::UpdateSubresource`
  with a **null destination resource** (`test dword [rdx+0xec]`, rdx 0).
  The command: a 256 x 256 Alpha8 texture (DXGI 65), x 0 y 0, 65536 bytes.
  The main thread waits in `GfxDeviceClient::BeginFrame`; no async load
  in flight (UnityPreload idle).
- **Only fonts and video send it.** `UploadTextureSubData2D` (GfxDevice
  vtable +0x3c0) is called from `FontImpl::AddCharacterToTexture`,
  `FontImpl::ResetCachedTexture` and `BaseVideoTexture::UploadTextureData`
  only. `Texture2D.Apply` / `LoadRawTextureData` / `SetPixels` /
  `ReadPixels` never send it (full creates, `UploadTexture2D`).
  `ResetCachedTexture` zero-fills a dynamic font's whole atlas with exactly
  the dumps' command (callers: `CacheFontForText` when the atlas is full,
  `AwakeFromLoadImpl`, `CreateDynamicFont`, `LoadAllFonts`, `SetFontNames`).
- **Why the resource is null**: `TexturesD3D11Base::UploadTexture2D`, when
  `CreateTexture2D` fails, logs `d3d11: failed to create 2D texture id=..
  width=.. height=.. mips=.. dxgifmt=.. [D3D error was %x]` and still
  registers the texture id with a null resource; the next sub-upload to it
  crashes. (A destroyed texture leaves no entry: `DeleteTexture` calls
  `TextureIdMap::RemoveTexture`, and a sub-upload to a missing id returns.)
  A 256 x 256 A8 create fails only with the device gone (driver reset /
  removed) or out of memory; which one was never logged.
- **The fonts** (bridge): IMGUI's skin (`GUISkin.current` = `GameSkin`)
  draws with the dynamic `Arial`, atlas `Font Texture` 256 x 256 Alpha8 -
  the dumps' shape; `RequestCharactersInTexture` at size 120 grew it to
  1024 with a new native texture, no crash. The game's NGUI labels use
  dynamic fonts too (`NGUIText.Update` / `Prepare` ->
  `RequestCharactersInTexture`, `UILabel.OnEnable` -> `textureRebuilt`).
- **Unity's errors are in no kept log.** `[Logging.Disk] WriteUnityLog =
  false` keeps Unity messages out of LogOutput.log (bridge: `Debug.LogError`
  and a native scene-not-found error appear only with
  `DiskLogListener.WriteFromUnityLog` true), the game writes no
  `output_log.txt`, and `Application.CallLogCallback` passes a message from
  another thread (the d3d11 line is the render thread's) only to
  `logMessageReceivedThreaded`. Since T-0276 (v0.24.274) the plugin
  subscribes there and writes them as `Unity:` lines + `logs/unity.log`;
  bridge-proved for managed `Debug.LogError` and a native error
  (`SceneManager.LoadScene` of a missing scene); not yet seen for another
  thread.
- **Unity's crash folder** beside TheForest.exe is named after the
  **process start**, `yyyy-MM-dd_HHmmss`, not the crash: `2026-10-04_083030`
  holds a crash at 13:12 of a session from 08:30; `2026-10-07_115524`'s
  error.log says `Error occurred at 2026-10-07_115544`. It holds
  `crash.dmp` + `error.log` (registers, stack bytes, no log text).

## The asset GC's mark walk reads freed objects (dumps + mono.dll disassembly + rig, 2026-12-10, T-0612)

Four crashes (`2026-12-10_010708`, `_023016`, `_025526`, `_133308`), all
with the run file: `mono.dll caused an Access Violation` at mono.dll+0x1528b5
(read of 0; +0x15252d once), stack `PreloadManager::UpdatePreloading ->
UnloadUnusedAssetsOperation::IntegrateMainThread -> GarbageCollectSharedAssets
-> GenericSlowGarbageCollector -> mono_unity_liveness_*`, deep recursion over
1024-element reference arrays (the minidumps hold no heap: the class is not
readable).

From mono.dll's machine code (Unity's Mono 2.0 fork):
- `mono_unity_liveness_calculation_begin` (0x1527f4) stops the world
  (`GC_stop_world_external`: the GC lock + stop); `_end` starts it.
- The walk keeps its `all_objects` / `process_array` in g_malloc memory,
  which Boehm does not scan, and marks a visited object by setting bit 0 of
  its vtable word (cleared again by `_finalize`, 0x15278c).
- `array_safe_grow` (0x152480), when either array is full: clears every
  mark, **starts the world and drops the GC lock** (0x157aa0), reallocs, takes
  the lock and stops the world (0x157a84), re-marks. Other managed threads
  run in that window and a collection there frees what only the walk holds.
- The fault reads the class through an object's vtable word that is 0 or a
  free-list link: the walk is reading objects Boehm has freed.

Rates on one machine (tools/GcHammer, first Continue load of a fresh launch):
run file ~1-2.5 % (3 of ~125, T-0533 included), 0 of 33 later loads;
vanilla 0 of ~160; run file with every [Fixes] / [Performance] switch off 0
of 143. Not raised by 31 FocusLostAudio thread ends inside the load (589 ends: rules
them out at 1-2.5 %, not at the 1 in 700 seen since, T-0787) or by
29 extra `Resources.UnloadUnusedAssets` walks a load. Crash 1 also logged a
corrupt A* graph (a null RecastGraph node in
`AstarSerializer.AnyDestroyedNodesInGraphs`, then `TileHandler` with a null
graph) 3 s before. Which run-file change raises the rate is open (T-0612).

## Pathfinding (A*) and the reload freeze (IL + bridge + stack walks, 2026-09-27)

- A* Pathfinding Project 3.8.4 (`AstarPath.Version`, branch
  `rvo_fix_Pro`), one `Astar` object; 6 path threads
  (`pathProcessor.queue.numReceivers`), a graph-update thread
  (`graphUpdates.graphUpdateThread`).
- `AstarPath.OnDestroy` (the old world going, any scene load):
  `BlockUntilPathQueueBlocked` (Block, then `Thread.Sleep(1)` until all
  receivers park), `FlushWorkItemsInternal(false)`, terminate receivers,
  `GraphUpdateProcessor.DisableMultithreading` (`Join(5000)`),
  `PathProcessor.JoinThreads` (`Join(50)` each, then Abort), return
  paths, destroy graphs. It waits for work in flight.
- A Quick load of the Megan-fight start state (`ruben-megan`) starts a
  graph update 2 s after the restore that runs 16-35 s
  (`graphUpdates.IsAnyGraphUpdateInProgress` true, one
  `graphUpdateQueue` item, `pathProcessor.queue.blocked` true - no
  paths meanwhile). A death in that window: the reload's one frame waits
  for it (26-51 s, main thread in a managed wait, one other thread busy
  in managed code; `scripts/sample-stacks.py --snapshot`). After it:
  1.6 s. Source not found yet; no `DynamicGridObstacle` /
  `GraphUpdateScene` in the world. `UpdateGraphs` callers in the game:
  `gridObjectBlocker` nav cuts, `navRemoveRoot` / `navRemoveReceiver`,
  `sceneTracker.doStructureBoundsNavRemove` /
  `doGlobalStructureBoundsNavRemove`, `stumpRemove`,
  `RecastTileUpdateHandler`.
- **Solved 2026-09-27 (v0.24.141-143, `Game/PathfindingWatch` lines).**
  The long update was ONE graph update of **1533 x 81 x 1407 m** from
  `sceneTracker.doStructureBoundsNavRemove`: a Quick load re-creates the
  save's structures; `gridObjectBlocker.Start` sees
  `Scene.FinishGameLoad` and registers without
  `doingOnGameStartCheck`, so each structure takes the one-at-a-time
  route, which merges every structure waiting at that moment
  (`currentNavStructures`) into one box - across the map for Ruben's 5
  fires / drying racks. A load sets `doingOnGameStartCheck`
  (`loadGameNavSetup`, written nowhere else) -> `doNavCut` takes
  `doGlobalStructureBoundsNavRemove`, which groups structures within
  100 m (`sqrMagnitude < 10000`), one update per group, then
  `FlushWorkItems` on the main thread. v0.24.142: during an in-place
  restore (+2 s) `Start` takes its load branch -> 5 small updates, 0.6 s.
- Second source: `setupNavRemoveRoot.OnDestroy` (added by `doNavCut` to
  structures, and on the plane wreck) -> `sceneTracker.startDummyNavRemove`
  adds the bounds to `dummyNavBounds`, waits 7 s, spawns
  `dummyRootNavRemove` -> `navRemoveRoot.doRootNavRemove` ->
  `startRemove` (0.5 s) -> one update over ALL of `dummyNavBounds`.
  **The game never clears `dummyNavBounds`** (only
  `dummyNavStructures`): every removal re-covers every earlier one. The
  old wreck our restore removes after a cross-save restore merged both
  wreck sites: 988 x 930 m, 16.2 s. v0.24.143 PerfPatches 15
  `NavRemovalOwnArea` clears the list when no batch is gathering (only
  with the practice file loaded since T-0816).
  **And one batch is one box however far apart its removals are**
  (`Encapsulate` over the 7 s): Tom's logs (v0.24.173) show a 1536 x
  1406 m `navRemoveRoot.startRemove` update queued shortly before both
  sessions that ended in a native crash (a Quick load from another save
  deletes structures across the map). Two removals 780 m apart (clones
  of the wreck's `collision_hull`, moved, `gatherBounds`, destroyed):
  one 500 x 600 m update, 6.8 s on a 7800X3D. v0.24.177: switch 15 runs
  the batch itself (same 7 s, the game's `dummyRootNavRemove`) grouped
  by place (150 m) - the same test: 2 updates, 0.3 s, log `building
  removals - 3 at once recalculated in 2 places instead of one area of
  500 x 601 m`.
- Result (bridge, Slot 2 + `ruben-megan`): every graph update after a
  Quick load <= 0.6 s; a repeat Quick load 0.65 s (was 31.5 s); a death
  in the Megan fight (`Death (BossWake)`): `AstarPath ... destroyed in
  116 ms` (was 28584 ms), biggest hitch 1.6 s - the surface reload's.
- A Quick load does **not** re-create `AstarPath` (one `awake` line per
  launch). `graphUpdates.graphUpdateQueue` keeps the next GUO waiting
  while a batch runs on the thread; the running one is not readable -
  log the enqueue (bounds + caller) instead. A lone wreck cut
  (`call <collision_hull> gridObjectBlocker.doPlaneNavCut`) takes
  < 1.3 s; the recast graph's tiles are 45 m (60 cells x 0.75 m).
- Scene unloads by themselves are cheap: `UnloadSceneAsync` of
  `endgame_streaming`, `endgame_animPrefabs` and the six cave prop
  scenes cost no hitch; in the cave state the game streams the cave
  scenes straight back.

## Terrain, and the world from above (bridge + IL, 2026-09-27, v0.24.162-166)

- **Terrain:** one `MainTerrain`, 3500 x 250 x 3500 m at (-1750, 0,
  -1742.63), heightmap 2049^2, 8 splat layers at 512^2 (mud, moss, big
  rock, lake edge, sand, cliff, leaves, grass), shader `Nature/Terrain/CMU_3
  5_2 boosted`. Dumped by `Game/TerrainDump`; heights match
  `Terrain.SampleHeight`. Sea level: Ceto `Ocean.level` 41.5.
- **Plane crash sites:** `PlaneCrashLocations.finalPositions` (12 `HullRef`,
  static); the save's own is `PlaneCrashController.planePosition` /
  `planeRotation` (saved with the game; `Game/PlaneSite`); the 12 sites, how a new game picks one and how to
  pin it: *A new game: the plane crash site*).
- **Detail follows the player twice** (`Game/AerialCapture`): the LOD an
  object shows is measured from the static `PlayerCamLocation.PlayerLoc`
  (`LOD_Settings.GetLOD`, 2D for trees), written by a script on the main
  camera (paused by our freecam); whether it is refreshed at all follows
  the real player - with PlayerLoc alone, 500 m from the player, a tile
  stayed bare and the terrain drew its glossy far shading.
- **LOD ranges:** `LOD_Manager.Update` recomputes every frame: base ranges x
  `RangeMultiplierPerQuality(Small)[quality]` x an fps-based quality
  (`FpsQualityScaling`, target 30 fps - ranges shrink below 30 fps). At the
  author's settings: trees 15 / 115 / 212 m (then a billboard - invisible
  from straight above), bushes 25 / 132, small bushes 10 / 60, rocks 20 /
  77 / 176, small rocks 10 / 30 / 65, pickups 10 / 80.
- **Camera cull distances:** `CullDistanceManager.Update` re-writes the
  main camera's `layerCullDistances` every frame (spherical): Default 85,
  pickups 100, PropSmall 120, treeSmall (bushes, layer 12) 300, trees
  (layer 11) 487, Prop 450.
- **Shadows** reach ~200 m from the camera (`QualitySettings.shadowDistance`,
  re-set every frame by `TheForestAtmosphere.Update` and others);
  Sunshine's own cascade is 60 m / 256 px at the author's settings.
  `Sunshine.OvercastTexture` drifts cloud shadows over the ground.
- **Fog:** `TheForestAtmosphere.Visibility` (~1 km) unless
  `overrideVisibility`; a sun overhead (`TimeOfDay` near 0-45) makes the
  terrain's specular glare from above; `TimeOfDay` 320 = sun in the west,
  ~40 degrees up, no glare.
- **HUD:** NGUI cameras under `HudGui` (`Camera_HUD`, `ActionIconCamera`).
- **The ocean from above (2026-09-28, corrected 2026-10-01):** Ceto's
  ocean (`CetoTF/Ocean`, `Ceto.Ocean`, level 41.5) draws for the freecam
  turned orthographic and straight down, and switching its GameObject off
  hides it within a frame - **but not inside `Game/AerialCapture`**: there
  the sea never shows (a sandy floor with rippled light), on or off. Every
  setting the capture changes was put back one at a time over the bridge
  (fog, sun hold, post effects, LOD ranges, pixel error, HUD cameras,
  player / `PlayerLoc` position, god mode, overlay UI) - the ocean stayed
  away; cloud shadows (`Sunshine.OvercastTexture`) could not be set from
  the bridge and remain untested. Not `IsInClosedArea` (false), not
  `OceanQualitySettings` (quality only). So v0.24.170-177's "-dry" tiles
  were the same pictures; since v0.24.178 the bake draws the sea from the
  heights. `ImageEffectOptimizer.Update` switches `Scene.OceanCeto` /
  `OceanFlat` by the Ocean quality option and off in a closed area.
- **Clock, sway and lightning for a replay** (IL, 2026-12-22, not proved
  live; used by `Game/SkyStage`, T-1212): `TheForestAtmosphere.Update` alone
  turns the clock, by `RotationSpeed` x `GameTimeScale` (static; 0 holds it and
  `DeltaTimeOfDay` too, `Animate = false` leaves that running).
  `Clock` counts a day while `TimeOfDay` is in 266 to 270 and is dark
  between 88 and 270, so writing it across those has effects;
  `OverrideLightingTimeOfDay` + `LightingTimeOfDayOverrideValue` moves the sun
  alone. The trees' and bushes' sway is three private counters of the foliage
  script (`afs`: `domainTime_Wind`, `_2ndBending`, `_Grass`) and nothing else,
  not the clock. Lightning comes once, as rain starts, never in snow or a
  cave: `Scene.Clock.LightningFlashGroup` on for 0.5 s; `Lightning()` itself
  also plays the thunder.
- **Weather** (`TheForest.World.WeatherSystem`, `Scene.WeatherSystem`,
  2026-10-01): rolls rain and clouds on its own; an overcast sky
  (`CloudOvercastCurrentValue` 1, `State` Raining) lit the ground ~1.6x
  darker from above than a clear one (0.1). Even heavy rain is thin streaks, hardly seen
  by a bright day; they show at `TimeOfDay` 80 against the sky (2026-12-24); `TurnOn` brings
  no clouds (T-2651, from the code). `AllOff()` stops the rain;
  in `Idle` the overcast does not ease back - set `CloudOvercastCurrentValue`
  itself. `Game/AerialCapture` sets it clear and disables the component
  for a capture (v0.24.179).
  **Not in the save, and what holds the look** (decompiled source + bridge,
  2026-10-04): the class is `[DoNotSerializePublic]`; only `LastRainTime`
  is `[SerializeThis]`. A Quick load of a clear capture kept the live rain
  (`State` Raining, `CurrentType` Heavy, overcast 1, fog 300 m); a Full load
  builds it afresh (`Idle`, overcast 0, `FogCurrent` 1294 - the scene's
  value). The look: `State` / `CurrentType` and the rain objects under
  `Scene.RainTypes` (`RainLight` / `Medium` / `Heavy`, `Snow*`, switched by
  `AllOff()` / `TurnOn(type)`, which picks snow by the player's place);
  the private cloud floats (`Cloud{Overcast,OpacityScale,AlphaSaturation,
  SkyColorMultiplyer}{Current,Target}Value`, `VCloudCoverage*`, each with a
  `*Velocity` for its SmoothDamp); and what is drawn - the shared material
  `CloudOvercastMat` (`Cloud_Blendable`: `OvercastAmount`,
  `CloudOpacityScale`, `AlphaSaturation`; the easing reads these back every
  frame) and `vClouds.materialUsed._Coverage` (`RaymarchedClouds` on
  `MainCamNew`). `ForceRain(4)` went `GrowingClouds` at once and `Raining`
  (Heavy, `RainDice` 4) ~40 s later, when the overcast reached its target
  (`DoRain` from `GrowClouds`). `RandomClouds` re-rolls the Idle targets
  every 30 s (from 30 s after `Awake`); `RainChance` rolls rain every 60 s
  (from 150 s). Setting all of the above over the bridge turned a heavy
  rain into a sky that matched a fresh Full load, and a clear sky into the
  rain (darker ground, the dark cloud band) - shots `wx-p1/p2/p4/p5`,
  `wx-q1/q2` in the bridge folder. Put back by `Game/WeatherKeeper`
  (`weather` savestate header). `Wind` and `TerrainWetness` (which ease
  with `Raining`) have no live instance in the forest scene.
- **What is saved and runs by the engine's time, not the game's clock** (IL,
  2026-12-24, not seen live; whole: tasks/notes/T-2151-answers.md, and what the
  `WorkScheduler` runs: tasks/notes/T-2010-read1.md):
  - `TheForest.Buildings.World.RainCollector`: `RainCheck` (scheduler) takes off
    `WaterSource._amount` what the clock's time since `_lastUpdateTime` costs, and sets
    `enabled` = raining, whoever started the rain; `Update` then adds water.
  - `Fire2._fuel`: down in `Update` alone. `FireStand`, `Fire`: `Drain` every 4 s.
  - `Cook` (food on a fire, a rack, in a pot): Invokes `CookMe` and `OverCooked`, set
    in `Start` and by a load from `_doneTime`; `CookStew.UpdateCookController` sets them
    anew with every ingredient.
  - Meat in the bag: `LocalPlayer.ItemDecayMachine._commands`, a time for each piece.
  - `enableEffigy`: Invokes `ShutdownFire` and `die` as it is lit; its saved timer
    starts when it is **built**, so a load shortens one lit late.
  - `TreesapSource._amount` every 300 s, `mutantSpawnManager`'s counts every 160 s
    (220 s after a load), `FireDamage` (what burns; a burning thing loads unburnt).
  - The gardens, the water drying, hunger and thirst go by the clock.
- **Fog distance** (`TheForestAtmosphere`, 2026-10-04, source + bridge):
  `FogCurrent` (not saved) is re-rolled by `ChangeFogAmount` every 600 s
  from 500 s after `Awake` - 700-2000 on the surface, 3000 in a cave, 900
  in the endgame; `Visibility` (the drawn distance, a shader global) steps
  1 per frame towards it (x1.2 in the overlook area, x0.5 in the snow), unless
  `overrideVisibility` (the cave exit's fade sets it, then clears it).
  Setting both moves the fog at once. At the test spot / time (322, a
  heavy rain) 150 m and 2000 m looked alike from the forest floor - the
  fog shows in open views, not under trees.
- **Overlay colours: the main camera's image effects** (bridge, 2026-10-04,
  v0.24.242): `MainCamNew` is HDR (`allowHDR` true, deferred, linear colour
  space) and its last image effect is Unity's post-processing stack v1
  (`PostProcessingBehaviour`; `ScionPostProcess` is on the camera but
  disabled; `RaymarchedClouds` and `CameraDepthFix` after it have no
  `OnRenderImage`). Its profile: eye adaptation on (Progressive,
  `keyValue` 0.25, `minLuminance` -7 / `maxLuminance` 1 EV - so up to x32
  exposure in the dark), bloom on, colour grading on with the **Neutral**
  tonemapper, antialiasing **TAA**. GL lines drawn in `OnRenderObject` go
  through all of it: the bridge beacon (1, 0.2, 1) read **255,255,255** at
  the line by day and at night, the hue only in the glow. Switching off
  bloom or colour grading alone left it white; with the whole
  `PostProcessingBehaviour` off (and `ImageEffectOptimizer`, which turns
  it back on every frame) it read 254,124,254 - the exposure is what
  whitens. A component added to the camera last runs its `OnRenderImage`
  after the stack (component order); there `RenderTexture.active` captured
  in `OnRenderObject` is the camera's scene target (`TempBuffer...`, same
  size as the picture, 24-bit depth), and drawing into the picture with
  that depth bound (`Graphics.SetRenderTarget(src.colorBuffer,
  scene.depthBuffer)`, `GL.LoadProjectionMatrix(camera.projectionMatrix)`,
  `GL.modelview = worldToCameraMatrix`) gives the exact colours (255,124,255;
  day and night) with the right way up and depth-tested (a line behind a
  trunk stays hidden). The picture there was ARGBHalf, not sRGB, at
  1920x1200. Built as `Game/LatePass` (probe assembly loaded with
  `Assembly.LoadFrom` over the bridge; reset the bridge's type list with
  `set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes
  null` to reach a type loaded after the first `static:`).
- **Eye adaptation can't be switched off** (2026-10-01): setting
  `PostProcessingBehaviour.profile.eyeAdaptation.enabled` false is undone
  by `PostProcessingBehaviour.OnGUI` (`EnableScionEyeAdaption(PostEffects
  System == 0)` + `CheckScionEyeAdaptation`: one frame of Scion's own auto
  exposure, then eye adaptation back on). To hold one exposure, clamp its
  `settings` (a struct - write back a changed copy): `minLuminance =
  maxLuminance = EV`, `adaptationType = Fixed`. From 500 m up at midday
  light, EV -3.5 looks like the adapted forest; the auto exposure lifts
  dark forest and holds snow down (the photo map's brightness bands).
- **Lakes' far stand-in** (bridge + IL, 2026-10-01): each lake under
  `Water_placed` (`Lake 4`, ... 20 of them) carries a `LOD_GroupToggle`
  - level 0 the lake itself (`TheForest.Graphics.Lake`, shader "The
  Forest/Water", `SnowLake` in the snow) within **150 m**, level 1 its
  child `LakeLod` (material `LakeFake`, Standard Specular, black) within
  400 m. `LOD_GroupToggle.ThreadedRefresh` (a worker thread) compares the
  horizontal distance from `PlayerCamLocation.PlayerLoc` with its own
  `_levels[i].VisibleDistance` (5 m hysteresis) - **not** LOD_Manager's
  ranges. 963 toggles (lakes, boulders, cliffs). So within 5 m of a border what is drawn
  depends on where he came from (a fire's borders are at 10 and 40 m, read live 2026-12-24): an armour mannequin (border at 10 m) showed its near look to a
  runner 10 m off (round 36, 2026-12-25). Changing a
  `VisibleDistance` takes effect within a second (checked both ways).
- **What goes by the player's BODY, not by `PlayerLoc`** (IL, and seen live
  with probes, 2026-12-24): `WorkScheduler.ProcessArea` asks only the 5 x 5
  cells of 250 m round `LocalPlayer.Transform` for looks, plants, pickups and
  rain collectors; `CullingGrid.Update` has the large trees' renderers on only
  in cells of 75 m whose middle is within 356 m (`_onRadius` 250 + a cell's
  diagonal) of that place, read once; a `LOD_GroupToggle` with `_mpCheckAllPlayers`
  on measures by `sceneTracker.GetClosestPlayerDistanceFromPos` in its
  `ThreadedRefresh` (IL and live, 2026-12-31: of 22 toggles within 400 m of a place
  on the plain the three named `Waterfall` had it, their rock bodies included);
  so does a `GreebleZone` with `MpSync` on (IL, T-2010-read1.md; 83 of 1,838, suitcases and flare cases among them, live 2026-12-31); `CullingGridRenderer.OnEnable` takes the
  state of the cell it stands in at that moment, `OnDisable` switches it on.
  `PickUp.OwnershipCheck` destroys or hides a pickup the player owns as
  soon as its cell is asked. One that is kept hidden instead of destroyed is
  very likely cleared out again at every such look (photo cache 226 after a Full load: 728 times
  in 22 s, live 2026-12-30; that this look is the caller is from the IL, not traced live). A `GreebleZone` that shows writes 255 (taken) for
  every plant not there as a save is written.
- **The sinkhole is a hole in the terrain** (2026-10-01): the heights go
  to 0 (the terrain's lowest) over a ~10k-sample pit centred near (161,
  52); the game draws no terrain there, and the pit's floor, cliffs and
  water are models down to y -304 (`Cave_SH_Streaming ... sinkhole_floor`,
  `Nature_Placed/SinkHole`, `SinkHoleCenter` -274). A teleport to (120, 90,
  20) falls into it (a death). Its trigger (`CaveTriggers`, `IsOutsideArea`
  True) only turns the player's terrain collision off, it never sends
  `InACave` (IL, `tasks/notes/pc-2026-12-22j-tester2` on
  `claude/project-thread-zs6jkm`): `IsInCaves` stays
  false down there, and a move out has to make the ground solid again
  (`PlayerStats.IgnoreCollisionWithTerrain(false)`, T-1593). The only other height-0 samples inland of
  the coast are under the open sea (the yacht's cove).
- **The yacht moves at run time** (2026-10-01): the scene's `Yacht` root
  (level2, at about (469, 71, 1315)) is reparented under a spawned
  `yachtWobblePrefab(Clone)` and stands at (367, 41, 1390), bobbing - its
  parts keep their scene handles (positive) under the clone's negative
  one. Hull `BodyHigh` ("BoatHull deferred", `Custom/NewSurfaceShader`, no
  texture; teak decking), `Exterior_Tophull` (`MoldyWall`), `LodFar` (LOD
  1, Simplygon). `Game/WorldDump.Placed` dumps it as it stands.
- **The player's camera carries the hurt / weather overlays**:
  `MainCamNew` has `BleedBehavior` (screen blood: `BloodAmount`, set by
  `Hit` - starvation and thirst damage hit even in god mode), `Frost`
  (`coverage` with the cold), `Grayscale` (low health), `WaterBlurEffect`,
  `Blur`, `Ceto.UnderWaterPostEffect`. Anything that flies that camera
  (our freecam, the aerial capture) shows them.
- **Meshes are not readable** (`Mesh.isReadable` false, collision meshes
  too): geometry is read offline from the game's files
  (`scripts/world-extract.py`, UnityPy). **Their GPU copy is there**
  (T-0367, bridge 2026-10-16): `Mesh.GetNativeVertexBufferPtr(0)` /
  `GetNativeIndexBufferPtr()` are non-zero on collision-only meshes
  (cliff caps' `Collision`, convex, 327 verts; `Caves/Cave_10_Collision
  /Collision`, non-convex, 2,661 verts), and `GL.wireframe` +
  `Graphics.DrawMeshNow` draws them in the late pass (the Views tab's
  mesh colliders since T-0367; Hidden/Internal-Colored's `_Color`
  shows, so a mesh with no vertex colours reads as white).
  `vertexCount` / `bounds` / `subMeshCount` read fine, and so do
  `GetTopology(i)` / `GetIndexCount(i)` (uint) on these non-readable
  meshes (T-0390, bridge 2026-10-18: cliff cap `Collision` convex, 1
  submesh, `Triangles`, 504 indices; a `Cave_10_Collision/Collision`
  non-convex, 462 verts, `Triangles`, 1,980); an index past
  `subMeshCount - 1` throws `IndexOutOfRangeException`. Collision objects
  carry a `MeshFilter` beside the `MeshCollider` (no renderer); 9,333
  MeshColliders in the main scene, most of them cave collision. The
  bridge's `find` / `type` radius is the transform's distance, while
  `Physics.OverlapSphere` goes by bounds: a 70 m `collision_hull`
  whose pivot is 45 m away is in a 30 m overlap but not in `type
  MeshCollider 40`. Scene order = BuildSettings:
  level2 ForestMain_v08, 7 endgame_streaming, 10 MainSceneGreebles
  (empty), 11 MainSceneWorldStorySpots, 15-30 the cave prop scenes.
  Meshes live in `sharedassets*.assets`.
- **Pooled objects:** trees, bushes, saplings, plants, rocks and the
  caves' walls are **not** in the scene files - their placeholders are
  (`LOD_Base` subclasses: LOD_Trees 17.5k, LOD_Bush, LOD_Sapling,
  LOD_Plant, LOD_Rocks, LOD_SmallRocks, LOD_Cave, LOD_CaveEntrance; 30.6k
  outside `Pooling`). `LOD_Base.SetLOD` spawns `High` / `Mid` / `Low` at
  `_position` with the placeholder's rotation and the prefab's own scale
  (a tree placeholder 9.79, its spawned Mid 11 = the prefab's). Greeble
  rocks under `Pooling/Pool_Greebles` are spawned again per visit.
- **The endgame's props are switched off in the scene file** (7.2k
  renderers, 5.3k of them disabled; Area turns them on). Switched-off
  Cubes on the Blocker layer with `Base_Orange` are invisible volumes;
  the empty `Walls` / `Ceiling` objects in level7 are leftovers.
- **Rock / cliff look (Lux "Standard Specular Custom Ambient Water
  Flow"):** `_MainTex` is the grey rock; `_WnAlbedoSmoothness` (snow
  `FlatWhite`, grass, moss) is laid over faces that look up; the albedo
  alpha is smoothness, not a cut-out. Foliage uses AFS shaders (alpha
  cut-out).

## The game ships a debug console — 185 commands

`TheForest.DebugConsole` (static `Instance`, `_availableConsoleMethods`) is a
full developer console in the retail build (185 commands: the class has 256
methods, 185 of them start with `_`; IL, 2026-12-22, the table with each
command's words: `tasks/notes/console-commands-2026-12-22.tsv`). Methods are instance methods named
`_<command>` taking a `String` or `Object`, invokable by reflection without the
console UI.

Useful: `_godmode`, `_invisible`, `_capsulemode` (closest thing to a hitbox
view), `_speedyrun`, `_timescale`, `GotoPosition(Vector3)` (typed),
`_additem` / `_spawnitem` / `_removeitem`, `_setDrawDistance`,
`_eval(sCSCode)` (runtime C#).

**It runs without the cheat** (bridge, 2026-12-22, `Cheats.DebugConsole` off):
added to a GameObject that is not active, its `Awake` never runs, so it does
not destroy itself, and its private commands can be invoked. `_caveLight`
and `_checkDay` worked so; `_caveLight` leaves an inactive `CaveLight` under
the player. By rule of the engine such a console starts no coroutine, and the
fields `Awake` or the scene fills are empty: `Game/ConsoleCode` reads from
each command's IL which ones need neither (T-1443).

**No wireframe, trigger or collider view, and no freecam** — those are drawn by
the plugin (`Game/DebugDraw.cs`, `Game/ZonePreview.cs`) with `GL` lines and
`Hidden/Internal-Colored`.

---

## Cheats and Creative (IL + bridge, 2026-10-02)

`Cheats` (MonoBehaviour) keeps the switches as statics: `GodMode`,
`InfiniteEnergy`, `NoSurvival`, `UnlimitedHairspray`, `DebugConsole`,
`Creative`, `PermaDeath`, `NoEnemiesInternal`, ... A **Creative** game sets
`GodMode`, `InfiniteEnergy` and `NoSurvival` itself
(`TheForest.Player.GameMode_Creative`; `RestoreSettings` / `OnDestroy` put
them back). Read on Slot 1: `GameSetup.Game = Creative`, `Difficulty =
Peaceful`. `GameSetup` (static) also says `IsNewGame` (Init = New; a menu or
our Full load sets Continue) - run mode started an attempt on it until
v0.24.213 (now a run spot's Restart).

---

## Speedrun tech and the endgame gate (IL + bridge, 2026-10-03)

The runners' common tech, read from the code; what can be detected is in
[`run-mode.md`](run-mode.md) *Banned moves: detection*. Marked **live** where
the bridge reproduced it, otherwise IL only.

**Bomb boost** (live). An explosion within 15 m (`Explode.RunExplode` ->
`PlayerStats.ExplosionPlayer` / `Explosion(dist)`, ignored while the view is
below `World`, in the enter-cave animation or a cutscene) does 25 damage,
closes the inventory and sends the damage FSM `toHitFall` -> `gotHitFall`,
which starts `playerHitReactions.enableExplodeCamera`. That coroutine runs
`while (timer < 0.5) { timer += Time.deltaTime; rb.AddForce(-forward * 8,
VelocityChange); yield null; }` - **8 m/s per rendered frame**, gated on game
time. The pause menu (`HudGui.TogglePauseMenu(true)`, timeScale 0) stops
physics and `deltaTime` but not coroutines: the timer never runs out and the
push piles up each frame, all of it applied by the first physics step after
the menu closes. Bridge, ~200 fps: a knockback alone peaked at ~95 m/s and
moved the player 4 m; with 1.0 s in the pause menu the velocity after closing
was **1,564 m/s** (8 x ~196 frames) - 270 m and 350 m up in 4 s. So the
distance goes with fps x time paused (sxczurass's table,
`Downloads\qa-reports\sxczurass\image.png`); the direction is the player's
back at each frame (the mouse rotators are off during the knockback) - and a
real explosion first turns the player to face it (`lookAtExplosion`, live
2026-10-08: *The multi-thrower and the Cave 6 body slide* below), so the
push goes straight away from the blast.
`FirstPersonCharacter.Update` zeroes the horizontal velocity while the pause
menu is up, but forces waiting for the physics step are untouched.
Other senders of `Explosion` to the player start the same knockback, so the
same stacking: the **large swinging rock trap** (confirmed by the author
2026-10-04: the trap boost works, but takes longer to build and is less
versatile than a small bomb trap)
(`trapHit.registerTrapHit`: `largeSwingingRock`, rock speed > 11 m/s,
`Explosion(-1)` to whatever it hits - `Player` / `playerHitDetect`
included), thrown rocks (`thrownRockDamage`: enemies' and the multi-thrower's,
live 2026-10-08 below), the fat creepy's charge
(`fatCreepyCharger`) - not melee (corrected in the overnight sweep below). No other
per-frame push on the player exists (every `AddForce` on its rigidbody
checked: zipline exit, glider drop, raft are one-off or other bodies).

**Fall damage and the slide cancel** (IL). `FirstPersonCharacter.HandleLanded`
runs on the `Grounded` rising edge in `FixedUpdate`; damage =
`0.9 * v * v / 27.5` (1000 if `jumpingTimer` > 3.8 s) only when `prevVelocity`
> 28, `allowFallDamage`, `jumpingTimer` > 0.75 and not `jumpLand`.
**`prevVelocity` is the `relativeVelocity.y` of the most recent
`OnCollisionEnter`** of any collider - written nowhere else. A landing that
is not a new collision enter (contact kept while sliding off a smooth edge),
or one preceded by a new enter at low vertical speed (grazing a seam between
colliders), is judged on that small value: no damage, and no 3.8 s death
either. The runners' slide cancel: reproduced on the Cave 6 body piles
(live 2026-10-08, *The multi-thrower and the Cave 6 body slide* below - a
steep face deflects the fall into a slide without grounding, and the next
enter is slow). Steep terrain
does not give one by itself (live, 2026-10-03): the game holds the player
on a 55-80 degree terrain slope at ~3 m/s, so no speed builds while the
contact is kept. Detected since v0.24.230 (docs/run-mode.md). `jumpingTimer`
counts `Time.deltaTime` (stops in the pause menu; one 9 s frame counts 9 s).
**A fall is capped at 55.43 m/s** (live, 2026-10-03: from y 1,500 the
speed held there for 16 s; rigidbody drag 0, mass 7). Air control also
pulls a forced horizontal speed down within a physics step or two (a
300 m/s set every frame moved the player ~78 m/s) while
`FirstPersonCharacter` is enabled - the knockback disables it.

**Cave state force load** (IL). `playerEnterCaveAction.doCave` (crawl /
climb entrances): locks the player, sets `enterCaveInt`, then sends
`InACave` **on a timer** (2.5 s, then 0.5 s) and afterwards waits only while
layer 0's tag is `enterCaveHash`. If the enter animation never plays (a
smash in the air holds the animator) the player is not moved, the timer
still sends `InACave` (terrain collision off, cave lighting, cave streaming).
Correction (IL re-read + live, 2026-10-03): after `InACave` the coroutine
waits until layer 0 or 2 is tagged `enterCave`, then holds the player
while it stays tagged and lets go the frame it is not - so the let-go
comes wherever the root motion had got to when the animation stopped.
Live: an `Animator.Rebind` 1.7 s in let the player go standing at the
Cave 1 mouth, 1.9 m above the terrain, in cave state - the runners'
description. A normal entry lets go 7.5-300 m under the terrain (survey of
every crawl / swim entrance; `activateCave` needs the look raycast -
`set <trigger> activateCave.enabled true` + `press Take` drives one). Falling through the terrain from there is
`InACave`'s terrain collision being ignored.

**The walk through a cave door** (IL, 2026-12-24, I-1170; dump in
`tasks/notes/pc-2026-12-24-tester-1cx` at 9cca607d4). `activateCave.Update`
on Take: `SetCurrentCave(CaveNum)`, `enterCave(enterPos)` / `exitCave(exitPos)`,
and on itself `disable-` / `enableCaveBlackRoutine`. `playerEnterCaveAction`
starts `doCave` on itself:
- `$PC` 0: `enteringACave`, FSM `noControl`, controller and both rotators off,
  body and head colliders triggers, `lockGravity`, `useRootMotion`, `onRope`,
  **`Transform.parent = posGo`** at local (0, 0.02, 0); weapon memorized and
  stashed (not in a swim); `enterCaveInt` 1 in / 2 out; layer weights 1 to 4 to 0;
  `Invoke("resetCaveParams", 2.4)` (`enterCaveInt` 0). Swim: `smoothLock`,
  `Buoyancy.ignoreOceanTriggers = enter`, layer 2 at 1.
- 1 s (swim 2.5 s), the loading line, 0.5 s, then `InACave` / `NotInACave`;
  waits for layer 0 or 2 tagged `enterCave`; `$PC` 5 holds the body to the
  animation while it stays tagged.
- The let-go (IL_0733 on) undoes it and returns false, but for: the stashed
  weapon, `enterCaveInt` (the Invoke's), layers 2 and 3, and in a swim layers 1
  and 4, `smoothLock` and `ignoreOceanTriggers`. A door with
  `ignoreLightingSwitch` opens in either cave state and never sends
  `InACave` / `NotInACave`. At `$PC` 5 the tags tested are the KEPT ones (`layer0`,
  `<layer2>__0`), read before the yield: with both cleared the next `MoveNext`
  is the let-go and nothing else. `Game/CaveDoorWalk` ends a walk that way.
- Nothing else ends it. `exitClimbMode` (`onRope` is true, so the rope's exit
  answers) undoes part and leaves the coroutine and the parent.
- **While the parent stands**, a position written as local (the save's) lands
  that far from the entrance. Two exceptions follow from it:
  `exitClimb.OnTriggerStay` reads `other.transform.root`'s inventory (the root
  is the entrance: null); `CaveMapDrawer.Update` on the surface past the
  end of the map in x (clamped to the grid's end, by the IL) reveals row -1, a
  negative index for `RevealMapRoutine`.

**Axe / wall clips and log boosts** (not read in depth). Both look like
PhysX depenetration: the capsule grows back from crouch
(`DisableCrouch` / `ScaleCapsuleForCrouching`) or is squeezed by a log wall,
and the solver pushes it out on the far side / upwards. No game script
moves the player through.

**The endgame gate - can the game be beaten without the vault keycard?**
Beating it = Take twice on `Sections/ControlRoom/endPlaneCrashPrefab1/
TriggerFINISHGAME` or `TriggerDEACTIVATE` (`activateEndCrash.Update`: no
item, Megan or flag check - only in range, view `World`), at (-446, 707.5,
-1757) / (-430, 705.7, -1766). Those exist only in **`endgame_streaming`**.
It loads only through `EndgameEntrance/LoadEndgame` (`SceneLoadTrigger`):
`ForceLoad` does nothing until `_canLoad`, and `SetCanLoad` has exactly two
callers - the vault door's `onDoorOpen` (UnityEvent) and
`LoadSave.Activation` when the save says `HasActiveEndgameArea`
(`_isInEndgame` and an active area hash). The door: `activateKeypadDoor.Update`
needs `Owns(210, allowFallback)` within 4.75 m; the Keycard (210) and
KeycardElevator (242) have **no fallback items**; `Owns` asks an
`ItemFilter` first, set only by the dev console's `itemhack` /
`LocalPlayer.UnlimitedItems` (no caller; Creative leaves it null). The
save path: `_isInEndgame` is set by crossing the box forwards (no keycard),
but the active area only by `Area.OnEnter`, whose callers are the
`AreaGate`s (all 23 inside `endgame_streaming`), `EndgameWakeUp` (boss
fight), `Area.Awake` on a save with that hash, and the dev console. The two
`Area`s in the main scene (`EndCollision/Collision_StairCase`,
`Collision_StorageRoom`) are only entered by gates in the lab. So in single
player the lab - and the buttons - load only after the vault door opened
with keycard 210 in this save, or from a save made inside an already loaded
lab. There is one keycard 210 in the world (`C6_Props/C6_secretRoom02/
Keycard`, a world pickup that respawns on every save load). Not covered:
multiplayer (a client of a host who opened it) and anything physical that
reaches the buttons with the lab loaded.
Facts on the way (the red elevator itself checks no keycard - *Overnight sweep* below): **the lab's collision is in the main scene**
(`EndCollision`, layer 25 `Blocker`, which the player collides with:
artifact room, boss room, offices, corridors...) - always there, drawn or
not (the "invisible section"); `ConsoleMacros/loadEndGame_macro` is the dev
console's loader; `SceneLoadTrigger` with `DelayedLoad` forwards waits in
`_runningAction` until a `ForceLoad`.

**The game's own teleports** (for the 2026-10-03 teleport decision).
`LocalPlayer.Goto(Vector3)`: cave state by terrain height, velocity zero,
position - nothing else. `Goto(Transform)` (the console's `goto <target>`):
also `GotoArea` (enters the target's `Area`) and, within 150 m on the lab
side of `LoadEndgame`, invokes its `_onCrossingForwards` (`EnterEndgame` +
`ForceLoad`, which still needs `_canLoad`). The console never loads the lab
without the door either.

**First death** (`PlayerStats.KillPlayer`, `DeadTimes == 1`, single player):
in the endgame, `LoadEndgame.ForceUnload` + `ExitOverlookArea` /
`ExitEndgame`; then a teleport to a random `DeadSpotController.DeadSpots`
entry, cave state (`SetCurrentCave(1)`, `InACave`), `WakeInCave`, starvation
0, thirst 0.35, `TimeOfDay` 1. In the endgame's boss fight it is
`EndgameWakeUp` instead.

### Overnight sweep (IL + bridge, 2026-10-03/04)

The rest of the avenues from the tech sweep. Method: the game's assembly
decompiled to C# (ILSpy, `ilspycmd`, into a scratch folder - faster to read
than `ilscan body`), UnityEvent wiring read live over the bridge
(`m_PersistentCalls.m_Calls[i].m_Target` / `m_MethodName`), tests at
~220-240 fps on Slot 1 (Creative, god mode). **live** = reproduced over the
bridge; **IL** = read only. The runners' own descriptions come from
sxczurass's *Creative Bombless Any% Guide (2025)* (speedrun.com guides,
YouTube `qGNfvSwsdII`, transcript) and the chapter list of fruich's 2023
Creative tutorial; the other guide videos have no speech or no transcript.

**Player physics numbers** (live). `Physics.gravity` is (0, -16, 0) and
`FirstPersonCharacter.FixedUpdate` adds its own `-gravity * mass` (10 m/s²):
**26 m/s²** in all. Jump = `sqrt(2 * jumpHeight 8 * gravity 10)` = 12.65 m/s
up, ~3.1 m, ~1 s in the air. Physics runs at 60 Hz (`fixedDeltaTime`
0.0167). Speed cap `maximumVelocity` 55 (applied each physics step while
grounded or `jumping`, inside `if (!MovementLocked && (!Locked || landing))`).
Walk 6.5, run 13.5 (x up to 1.3 with athleticism), crouch 4.5 (run-crouch
x1.75), swim 3.75, glider cap 40. The player's rigidbody is **Discrete**
(Continuous only during an explosion knockback), no interpolation, and
`maxDepenetrationVelocity` is 1e32 (unlimited).

**Bomb boost, refined** (live). Not new to the runners: the author's QA
post of 2026-09-26 (15:02 on the bot's clock) already says the distance
comes from fps x time in the menu (+ the velocity when pausing), and
sxczurass's table (QA `1553447134911664168`,
`Downloads\qa-reports\sxczurass\image.png`: frame-by-frame steps with a
"last usable frame", and distances at 180 / 210 / 240 fps for 1-5 s paused)
measured it. What follows is the *why*. The knockback coroutine pushes 8 m/s per
rendered frame, but the push only builds freely until the player's animator
(layer 2) enters the `explode`-tagged state, about **0.13 s of game time**
(~30 frames at 230 fps); from then on `playerAnimatorControl.Update` sets the
horizontal velocity to 0 every frame while that state plays. Measured:
- knockback alone: up to 215-264 m/s, 25-40 m (stopped by the first tree);
- **pause early** (within those ~0.13 s): the frames spent paused stay in the
  velocity after the menu closes, for the rest of the free phase: 0.5 s
  paused (~120 frames) = ~1,000 m/s for several physics steps, **120-170 m**;
- **pause late** (the explode animation already playing, which lasts 0.5 s +
  up to 0.25 s of game time): the piled-up push is applied for **one physics
  step** and then zeroed: a hop of 8 x frames paused / 60 m = **0.13 m per
  paused frame** (0.5 s at 240 fps = 16 m).
So the long boost is "pause the instant the bomb goes off". The menu's
`LockView` makes a grounded player kinematic (forces would be lost), but
during the knockback `OnAnimatorMove` sets `isKinematic = false` every frame
(root motion is on), so the push keeps piling up even from the ground. The
direction is the player's back at the blast (both mouse rotators are off) -
and a real blast turns the player to face it first, so: away from the blast
(live 2026-10-08, *The multi-thrower and the Cave 6 body slide*).
Against the runners' open questions (author's post: "why sometimes they are
hitting game objects or flying off course", what the velocity at the pause
does, a way to visualise it):
- **"Last usable frame"** = the end of the free phase: the frame the explode
  animation state starts and the horizontal velocity is zeroed each frame.
  sxczurass's per-frame steps (growing each physics step, then stopping)
  are exactly this. It is ~0.13 s of *game time*, so more frames at high fps.
- **Velocity at the pause**: in the late regime the explode state zeroes the
  horizontal velocity every frame, so only the vertical part survives; in the
  early regime the existing velocity adds to the piled-up push (IL + live).
- **Hitting objects**: the knockback is Continuous (CCD) - the sweep stops the
  player at the first collider in the path (a tree 23 m out ended one live
  test) instead of passing it.
- **Measured with real pauses (2026-10-03, v0.24.225, bridge `press Esc`
  = the game's own pause menu; `Stats.Explosion 5`; ~235 fps; fixed step
  1/60 s, gravity -16).** In the air (no ground, nothing to hit), the
  velocity after closing the menu is 8 m/s x frames paused (+ the frames
  before the pause), held for **~10 physics steps (~0.163 s of game time)**
  and then zeroed horizontally - every time, whatever the pause length:
  0.5 s / 1 s / 2 s paused (123 / 237 / 475 frames) = 170 / 308 / 652 m,
  **1.30-1.38 m per paused frame** (8 m/s x 0.163 s). So the distance is
  linear in frames paused when nothing is hit: **~1.3 m x fps x seconds
  paused**.
- **Pausing late costs a third per 0.05 s.** The free window is counted
  from the blast in game time: pause 0 / 0.05 / 0.10 / 0.15 s after it ->
  317 / 239 / 91 / 51 m for the same 1 s paused (window left 0.163 / 0.11 /
  0.04 s, then one physics step = the late regime). sxczurass's table sits
  at 0.8-0.9 of the air figure (240 fps 1 s: 276 m vs 312), what a pause
  ~0.02-0.03 s after the blast gives - a human reaction.
- **The "less than linear" and the drift are the ground.** Same test on
  the ground where sxczurass ran (from x 772, z 0, back to +x, 1 s and 2 s
  paused): both flew straight at ~1,870 / ~3,700 m/s for 2 steps, then hit
  the same terrain rise at x ~887 - the CCD contact turned the velocity
  into **sideways (-z) and up** (1,870 m/s -> (315, 198, -633)): only
  ~170 / ~250 m of horizontal travel instead of ~310 / ~620, and the
  vertical part is **not** zeroed by the explode state (only the horizontal
  is): a launch of 540 m / 1,100 m straight up. A faster boost covers more
  ground inside the same 0.163 s, so it is more likely to meet a slope or
  an object - the longer pauses lose more (the table's 3-5 s rows), and the
  hit decides the sideways drift. Off course = something touched inside
  the window; a level runway (or a jump just before) is the optimal setup.
- **A boost visualiser** (not built; Experimental if wanted): the path is a
  straight line along the player's back (after the hit: straight away from
  the blast, level - `lookAtExplosion`), length 8 x frames paused x the
  window left (0.163 s - game time since the blast), swept with the
  player's capsule (`Physics.CapsuleCast`) to show the first hit - where
  the boost bends and launches.
The knockback uses **Continuous** collision detection: a boost cannot tunnel
through static colliders (gold door test below: 200 and 1,500 m/s stopped).
The inventory cannot replace the pause menu: it refuses to open while
`useRootMotion` (the knockback) or `jumping`.
Knockback sources (`Explosion(dist)` with dist < 15 to the player): bombs and
explosives (`Explode`), the large swinging rock trap (`trapHit`, rock faster
than 11 m/s, `Explosion(-1)`), thrown rocks with `checkVel` >= 12
(`thrownRockDamage`: enemies' rocks and the player-built multi-thrower's
projectiles, `MultiThrowerProjectile`; `checkVel` is speed x 1.667, so
7.2 m/s - live 2026-10-08, *The multi-thrower and the Cave 6 body slide*), the fat creepy's charge
(`fatCreepyCharger`), and in co-op the server's explosion event. A second
explosion within 2.2 s is ignored (`isExplode`); a swimming player only gets
the hit state. **Correction:** `enemyWeaponMelee` sends `Explosion` to *trees*
(creepy male / boss), not to the player - melee does not knock the player
back this way.

**Position writers** (2026-10-03, decompiled C# + live; tech round 2d).
Every script that sets the player's position or parent directly (97
methods reference the player's transform and a position / parent write;
~30 really move the player). For each: where it puts the player, what
starts it, and whether it checks walls - a snap is a free teleport through
whatever the start check cannot see.
- **Cliff climb (climbing axe, item 138) - goes through walls, live.**
  `activateCliffClimb.scanForCliff` casts **5 m** from the camera with
  layer mask 67117056 = **ReflectBig (13) + Terrain (26) only**; Take
  snaps the player to `hit.point - forward` (`enterClimbCliff`). Anything
  on another layer between the camera and a climbable surface is
  invisible to the ray: live, a 0.3 m wall (a Default-layer cube) at 1.9 m
  in front of a `Cliff_Rock` 3.8 m away - Take put the player 0.5 m past
  the wall's far face, climbing. On the surface any ReflectBig rock
  counts; in caves the hit must be tagged `climbWall`. Which real walls
  qualify (layers: player-built walls, doors, the lab) is not checked -
  read a wall's `layer` before trying one.
- **Rope grab** (`enterClimbRope`): from up to **6.1 m** (camera to the
  rope's bottom trigger), and if the player is more than 2.5 m below the
  attach point, the position is set to it (a pull up to ~6 m). The wall
  check casts trigger -> camera on Default, ReflectBig, Cave, Wall, Prop,
  Blocker, Terrain - only small props / trees / animals let it through.
- **Keypad walk-up** (`openKeypadDoor`): parents the player to the door's
  `playerPos` from anywhere within **4.75 m** of the keypad while the
  Grabber touches its trigger, idle / walking - no line-of-sight check.
  A walk-up from behind or below a wall is plausible; untested, and the
  pull goes to the door's front (where a runner already is).
- **Rafts, houseboats, cranes** (`DynamicFloor.UpdatePlayerPosition`):
  carry the player by writing the position every physics step (no
  collision) while on the floor's extents or counted on it.
- **Bench / chair** (`PlayerSitAction`): getting up puts the player back
  where they sat down - no gain. **Skinning**: moves to 1.3 m (3 m for
  type 5) from the animal, then back up to 2 m toward the start - stays
  near the start. **Zipline grab**: within 2.5 m, snapped 2.5 m under the
  line. **Rock thrower**: held at its seat, released there. **Cave crawl
  entrances** (`doCave`): parented to the entrance and moved by the
  animation (the force load above). **Crane climb**: x / z held on the
  rope.
- **Dead code**: `CaveTriggers.CaveDoorRoutine` (mirror the player through
  a door, depth x 1.25 / 1.5) is never started.
- Cutscenes (`TriggerCutScene`, `PlayerStats` drag-away / hanging / wake-up,
  Timmy / Megan pickups, the endings) place the player at fixed markers -
  no player-chosen destination.

**Diagonal running is 10% faster** (live). `DetermineVelocityChange` clamps
the input vector to length **1.1**, not 1: W alone = 1.0, W+A / W+D = 1.1.
Walking: strafe 6.23 m/s, diagonal 6.91 m/s on the same floor. This is the
runners' "always run diagonally".

**Air keeps speed ~5x longer than the ground** (live). Extra speed (40 m/s
set by hand, W held): on the ground 40 -> 6.3 m/s in 0.1 s (up to 4 m/s
removed per physics step plus friction); in the air 40 -> 6.5 m/s over
~0.6 s (`HandleJumpSpeed`'s air control, fading with `clampAirTouch`). A real
jump also zeroes all input for 0.2 s (`clampInput`), so the first 0.2 s of a
jump loses nothing. Why runners jump after a zipline exit or a boost.

**Jump and grounding rules** (IL). A jump needs `allowJump`, `CanJump`, not
crouch-blocked, not on a rope / sled / climbing / diving / locked / in the
inventory, and `Grounded` **or** within 0.21 s of the last grounded physics
step (`fauxGroundedTimer`, coyote time; then `blockFauxJump` for 0.5 s).
`allowJump` turns off 0.25 s after leaving the ground; a jump blocks the next
press for 0.2 s. `Grounded` is set by any collision with a contact below the
capsule's lower sphere (or 3+ contacts in its lower 0.8 m) - **there is no
slope-angle check**, except for CapsuleColliders (normal steeper than 45° does
not ground) and surfaces marked slippery (`getWalkableSurface`: there the jump
is 1/9 high). Above 65° (`extremeAngleGroundedLimit`) friction drops to 0, so
the player slides - but stays grounded and may jump. Live: sliding down an
~80° terrain face read `Grounded` and `allowJump` true. Jump-climbing (bridge
`press Jump` every 0.1 s, 2026-10-03): against the sinkhole's steep west wall
(a mesh - terrain collision is off there) walking and jump spam both stopped
at the same height (y 19.9): no gain. An open terrain face is not tested.

**Water** (IL). `FirstPersonCharacter.Update` has a swim-jump branch
(touching a wall at the side or a low mesh contact = 1.5x the land jump, no
cooldown; else a small water jump with a 1 s block). The author: "there is
no way to jump in water". Live with a real Jump (bridge, 2026-10-03): at the
surface the small jump works - 6.3 m/s up, a ~0.3 m hop, once a second -
too small to notice; it is gated on `!Diving`, and `Diving` (head sensor
0.25 m under the surface) only clears once the sensor is back above it, so
after sinking (a fall in, a tp) no jump works until the player surfaces.
The 1.5x wall-side jump is not tested. Surface swimming is capped at 3 m/s
(`maxSwimVelocity`) even when sprinting (target 3.75 x 2.2 = 8.25), **except
while touching a wall at the side or with the head under water** - the cap is
not applied then (diving has its own 6.5-7 m/s cap). So sprint-swimming along
a shore or wall, or diving, is up to ~2.5x faster than open-water swimming
(untested; the author: "might be gimmicky").
The inventory cannot open under water.

**Looking down moves the player's colliders** (live). Every frame
`playerAnimatorControl` sets the body capsule's and the head sphere's centre
`z = Clamp(normCamX, 0, 0.4)`: looking down shifts both **0.4 m forward**.

**The axe ground smash and the panel / elevator clip** (live, the clip itself
not reproduced). The runners' recipe: crouch, face the wall / panel,
Shift+W, jump, smash the axe into the ground at the top of the jump (looking
down), and as the axe hits the ground move the mouse up and **uncrouch**; it
needs uncapped fps. Measured pieces:
- during a ground smash (`axeAttackGround1`, `doingGroundChop`) the head
  sphere (r 0.6) follows the head bone: centre forward 0.4 -> **1.63 m** and
  down 1.76 -> 0.97 m over ~30 frames. Pressed against the gold door it pushed
  the body back 0.24 m (no clip, standing);
- `ScaleCapsuleForCrouching` does nothing while `doingGroundChop`. Standing up
  during the smash lets the stand-up routine finish without resizing: the
  player stands (`crouching` false) with the **body capsule still crouch-size
  (3 m, centre -0.85) until the next crouch**, and the head sphere snaps back
  to standing height when the smash ends - a 0.5 m gap between body and head
  colliders. This is the "uncrouch when the axe hits the ground" step.
`doingGroundChop` is set in `playerAnimatorControl.OnAnimatorMove` while
the full-body layer plays `axeGround2` or `axeAttack`, and stays true ~1.5 s
per smash (live; it comes on ~0.2 s after the swing event). Facing a wall,
the smash's head sphere shoves the player ~1.5 m back from it within 0.1 s.
Why fps matters and how it ends up on the far side were not found; a real
input recording (or the author doing it with `anim watch` and per-frame
position reads) is the next step.

**Movers in the world** (live, 2026-10-03). The yacht
(`yachtWobblePrefab(Clone)/.../yacht_alec_collision/Object40`, a
non-convex MeshCollider) sits on a **kinematic Rigidbody that bobs**: ~0.1 m
and ~0.2 degrees over half a second. A player on it is pushed with no
velocity (a 1.0 m rise while walking). The game also unhooks collision per
pair with `Physics.IgnoreCollision` in 50+ places (terrain at cave doors /
zones / holes, ropes, ziplines, structures on rafts, bodies on sleds); Unity
5.6 has no `GetIgnoreCollision` to read them back - only contacts
(`OnCollisionEnterProxy` / `OnCollisionExitProxy` on the player) show what
the player really collides with.

**Depenetration** (live). A static collider appearing inside the player (a
box moved into the feet by 0.3 / 1 / 2 m) lifts the player out by exactly
that depth in one step, with **no** velocity left over. So a wall or log
placed where the player stands lifts them onto it - the likely core of the
runners' custom-wall "climbing wall boost" (and log boosts) - but it is a
lift, not a launch.

**Tunnelling** (live). The player (Discrete) through the gold door's 0.11 m
leaves: 20 / 40 / 55 m/s stopped; with the speed cap off (as during a
knockback) **100 / 200 / 500 m/s passed through**; the same with Continuous
(the knockback's mode) stopped at 200 and 1,500 m/s. The 55 cap and the
knockback's CCD close this in normal play; a way to be over ~60-100 m/s
while Discrete and not capped (Locked / MovementLocked when the knockback
ends) was not found.

**Red elevator: no keycard anywhere** (live wiring + IL).
`Sections/HellCorridor/Elevator_01a`: the **Enter Button**
(`ButtonDoorSystem.ActivateButton`) opens and unlocks the car door; Take on
`Trigger_Elevator` (car door closed) -> `AnimationSequence` stage 1 ->
`PlayerPositionTest1` (within 7 m of the car) -> `PlayerPositionTest2`
(inside, in front of the trigger) -> `ElevatorSystem.GotoRemotePoint`.
`setKeycardId(242)` there only picks the animation; nothing calls `Owns`.
Live without keycard 242: 5 s wait (no animation played, the player was not
moved) -> car and player teleported together (relative offset kept) to the
overlook (-542.44, 704.79, -1967.46) -> **25 s** with the car door
**locked** (`MovingDummy` is active during the ride: its `OnEnableProxy` sends
`Lock`, `OnDisableProxy` `Unlock`) -> door opens. Entering the door's trigger
mid-ride did nothing; after the ride it opened the door. The door leaves are
0.1 m boxes - the runners' "elevator skip" clips out of the locked car early
(up to 25 s). The ride is a teleport (`ElevatorSystem.Goto`: the car is set
to the top and the player put at the same offset from it, twice, a physics
step apart): a player outside the door plane at that moment arrives outside
the top door too (live). The door is `AutomatedDoorSystem` (`_alpha`,
`_state`, `_locked`); `Lock()` only sets the flag - an already open door
stays open while "locked" (the leaves move in `Update`, off once a door
finishes). Live with real input (2026-10-03, v0.24.226, door shut): from the
arrival spot a sprint stops at x -538.27 (capsule against the leaf); the
runners' recipe scripted (crouch, look down, axe smash, uncrouch 0.25-0.55 s
later, Jump every 0.05 s; at the seam and at the corner) never got through -
the smash's head sphere pushes the player *back* ~1 m. A capsule set 0.07 m
past the leaf's middle is pushed out the far side by depenetration, so the
clip needs only a few cm past mid-leaf; how the runners get there (fps?
the exact corner?) is still open - the author or maks doing it with `anim
watch` and per-frame reads is the next step. **Before v0.24.226 a Quick load
kept the door as the last ride left it (open): the car stayed open for the
whole ride and a plain sprint left it** - fixed (`SlidingDoorKeeper`). The keycard is checked only at the gold door
(`ArtifactRoom/ElevatorCardReader/Trigger`, `activateKeypadDoor`, 242), which
unlocks `LabDoor_Door (4)` between the ArtifactRoom and the BrokenCorridor.
Area gates (route order): ... GlassOffice_C -> ArtifactRoom -> CorridorBasic
-> Meetingrooms -> Lab Corridor -> BossRoom (Megan), and ArtifactRoom ->
**(gold door)** BrokenCorridor -> EndgameCaves -> HellCorridor (red elevator)
-> ControlRoom. Getting past the gold door any other way skips Timmy, Megan
and the boss: that is the runners' **lab skip** (rocks, ledges and seven jumps
on invisible collision - the lab's `EndCollision` is always present, the
sections draw only when entered through their gates - then a smash clip into
the elevator corridor), which the keyless elevator makes work. Use limit 1.
Also: the overlook's second elevator (`Elevator_ToSnowCave EG`) is one-way
down to the snow cave (the car starts at the top, its trigger is disabled
once it moves) - no way up from below. With the lab **unloaded** (after
leaving it backwards, a tp out, a first death) the main-scene collision has an
**open doorway** where the gold door stands (only the side wall
`Collision_ArtifactRoom/collision (31)`); the door leaves, the elevator and the
end buttons all live in `endgame_streaming`. `_canLoad` stays true once the
vault door opened, so re-entering reloads the lab fresh (doors locked again).

**Keypad prompts** (IL). `activateKeypadDoor.Update` shows the Take prompt
only within 4.75 m, not on a rope, and with the base animator layer in an
idle- or walk-tagged state - not jumping, falling or landing. Hence "jump from
the lowest point so the keycard button shows up instantly". In co-op the door
opening (`DoEnvironmentAnimation` -> `onDoorOpen` -> `SetCanLoad`) runs on
every player, so one keycard opens the lab for all.

**The game's timers and pauses** (IL). The inventory sets `timeScale` 0 (and
caps fps at 60) only in Normal / Peaceful / Creative single player - not Hard,
Hard Survival, co-op or VR. While on a zipline the inventory component is
disabled: no inventory and no pause menu on a zipline. Real-time timers that
keep running while paused: the adrenaline rush cooldown (120 s,
`realtimeSinceStartup`; the rush gives back half the missing stamina when
health drops into the grey zone) and the crafting / upgrade animation.
`jumpingTimer` and the 0.35 s fall-damage arm (`Invoke`) are game time; a
load hitch counts in full (`maximumDeltaTime` 9 s), so a hitch mid-fall can
turn a survivable landing into the 3.8 s "fell too long" death.

**Deaths** (live + IL). All seven `DeadSpotController.DeadSpots` entries are
the same `Cave2DeadPlace` (-692.29, 110.44, 1110.9): the first death's
"random" warp is always there (single player, outside the boss fight; the
first death outside a cave plays the drag-away cutscene first, then the
same warp). IL: a death **while swimming** (drowning, or killed in the water)
goes to `DeathInWater` -> `KillMeFast` after 7 s - the game-over camera, no
warp, even on the first death (single player).

**Rides** (IL). Zipline: +10 m/s² along the line per physics step, capped
50 m/s; Jump or Take lets go and keeps the velocity (`PreserveExitVelocity`
adds a fading push along the line for 1 s) and restarts `jumpingTimer`. The
runners' zipline boost is that exit speed kept by staying in the air.

**The runners' words, mapped** (sxczurass's guide; mechanism status):
uncapped fps for the panel clip (fps dependence not explained yet);
"plane clip" / "panel clip" / lab-skip clip / "elevator boost" = the
crouch-smash-uncrouch above; "slide on the bodies to not get fall damage"
(cave 6 drop to the keycard) = the fall-damage rule above (*Fall damage and
the slide cancel*: damage is judged on the last collision enter, and a body's
steep collider turns the fall into a slide; reproduced by drops onto the
piles 2026-10-08, not with the runners' input); "custom wall ... boost
yourself to the top" = the depenetration lift; "spam 1 after the keycard
pickup" = equipping cancels the pickup animation before the book opens;
"a trigger loads the rest of the caves" (cave 4) - pass it or the cave stays
unloaded; "jump from the lowest point" = the keypad prompt rule; "always run
diagonally" = the 1.1 input clamp; zipline boost = the kept exit speed.

**Dead ends** (this sweep): the inventory as a bomb-boost pause (refused, see
above); other per-frame pushes (the zipline, the glider and the shell sled
push once per physics step, not per frame); leaving the red elevator car
through its door trigger mid-ride (locked); calling the red elevator from
outside the car (the "in front" test needs the player inside); riding the
snow-cave elevator up; saving mid-air (the game saves only at shelters);
falling "through" steep terrain (it was the player walking off a ledge into a
hole - and a capsule spawned inside a 77° face by our own tp).

### Knowledge base pass (decompiled C#, 2026-10-03)

Read while writing the bot's cards (`knowledge/cards/`); code only unless
marked.
- **The fall cap is the speed cap.** Leaving the ground sets `jumping`
  (`HandleStartJumping`); in the air `HandleJumpSpeed` clamps the speed to
  `maximumVelocity` (55 on the player; the script default 25 is overridden),
  on the ground `ClampVelocity` does. The step's gravity (26 x 1/60 = 0.43)
  is added after the clamp: 55.43 m/s, the measured fall speed.
  `ClampVelocity` also has 3 m/s (`hitByEnemy`) and 5.5 m/s
  (`setNearEnemyVelocity`, `doClampVelocity`, 0.65 s) caps - no caller of
  either found in C# or the exported FSMs.
- **Peaceful = no enemies at all.** `Cheats.NoEnemies` is
  `NoEnemiesInternal || (!IsCreativeGame && IsPeacefulMode) ||
  (IsCreativeGame && !PlayerPreferences.AllowEnemiesCreative)`;
  `spawnMutants.Start` returns at once on Peaceful or NoEnemies (surface,
  caves, the boss-room babies), and the cave / worm spawns check it too.
- **Stamina and building** (2026-10-03, live with InfiniteEnergy off):
  sprint costs 3.5/s (`staminaCostPerSec`), regen 6/s from 0.4 s after the
  sprint (`timeToRecoverFromRun`), never above Energy; `running` = Run held
  and animator speed > 0.4 (no regen while it holds). Soda +50 stamina /
  +80 energy (carry 10); EnergyMix (coneflower + chicory) +30 / +100, Plus
  (+ aloe) +60 / +100 (carry 5). Creative blueprints: hold Build, one item
  per 0.065 s, nothing taken. The hole cutter cuts holes only in floors /
  roofs / rafts (`IHoleStructure`); any other building it touches is
  destroyed on placing (`FloorHoleArchitect.OnPlaced`).
- **The pause menu stops time on every single-player difficulty**
  (`HudGui.TogglePauseMenu`: `if (!BoltNetwork.isRunning) timeScale = 0`);
  only the inventory skips Hard / Hard Survival
  (`PlayerInventory.PauseTimeInInventory`, also `targetFrameRate = 60`
  while open, 0.05 s after opening). So the bomb boost works on Hard.
- **The knockback's second phase also pushes**: after the 0.5 s loop,
  while layer 2 is `explode`-tagged, `AddForce(-forward * 8)` continues for
  0.25 s of game time (`playerHitReactions.enableExplodeCamera`) - but
  `playerAnimatorControl.Update` zeroes the horizontal velocity every frame
  in that state, which is what ends the boost.
- **Zipline exit**: `ExitZipLine` over 10 m/s starts `PreserveExitVelocity`
  (1 s of game time, `_doingExitVelocity`); during it
  `FirstPersonCharacter.FixedUpdate` applies the input's velocity change
  with `ForceMode.Acceleration` instead of `VelocityChange` (ground and air)
  - the controller's braking is ~1/60 as strong. The ride: gravity off,
  +10 m/s² along the line, cap 50, lets go within 1.5 m of ground / under
  0.8 m/s after 1.3 s / on Take or Jump; the exit restarts `startJumpTimer`.
- **`doCave` timings**: crawl / climb entrances send `InACave` 1.5 s in
  (1 s + 0.5 s), swim entrances 3 s in (2.5 s + 0.5 s); the player's
  colliders are triggers (no collision) for the whole entry, and the player
  is parented to the entrance. (*Cave state force load* above said 2.5 s +
  0.5 s - that is the swim case.)
- **`PlayerStats.Explosion`**: ignored during `isExplode` (2.2 s), an
  endgame cutscene, the enter-cave animation, an `explode` state, or views
  below World; 25 damage (x3 from the player's own explosive with realistic
  player damage), minus armour; must survive it to be knocked back.
- **Red elevator split, keyless**: `ElevatorSystem.Goto` sends
  `openDoorRoutine` when `_playKeycardAnim` and (`!_sequence ||
  _sequence.IsActor`), then waits 5 s; the keyless live ride waited 5 s with
  no animation - whether `endGameCutScene` rose (the ASL's split) is not
  checked. `_useCount` counts rides.

### Bot queue pass (game files + decompiled C#, 2026-10-04)

Read for the knowledge bot's research queue; offline, no live game.
- **Blueprint costs are data in `resources.assets`**: 144
  `Craft_Structure` components (MonoScript path id 6502 in
  `globalgamemanagers.assets`) on the `Ghost_<X>/Trigger` prefabs; their
  `_requiredIngredients` (item id + amount, then the renderer lists) read
  with UnityPy from the raw data (the files carry no type trees; layout:
  MonoBehaviour header, `manualLoading`, two Colors, `Built`, `_type`,
  the list). Log cabin 82 logs, small cabin 13, wall 5, defensive wall
  piece 6 ... - `knowledge/cards/building-costs.md`. No difficulty
  multiplier; custom (`Ex_`) blueprints store 0 and their architects set
  the count: `WallChunkArchitect.GetLogCost` = the upright logs drawn for
  a piece up to 3.5 log widths, else `(int)_height` (5) for horizontal
  logs scaled to any length; defensive / small walls, fences, rock path =
  pieces drawn; `ZiplineArchitect` adds one rope per `_ziplineRoot` child
  to the ghost's 10 logs.
- **The recipe database** is a ScriptableObject in
  `globalgamemanagers.assets` (MonoScript path id 5087, object 32960):
  145 recipes, `_lastId` 263; parsed the same way (each `Receipe`: id,
  type, name, batch flag, product type / id, `RandomRange`, ingredients,
  `WeaponStatUpgrade[]` (type, float, item id), hidden, force unique) -
  `knowledge/cards/crafting-recipes.md`. Item ids to names from the 100%
  tab's item dump (`ForestOverlayDumps/items_*.txt`).
- **Ground vs air friction**: `HandleFrictionParams` sets the player's
  material to friction 0 off the ground, 0.2 (Minimum) on the ground with
  input, 1 standing still, 0 above `extremeAngleGroundedLimit`;
  `ApplyGroundingForce` adds a downward `speed x mass x groundStableForce`
  on the ground with input. `HandleJumpSpeed` only steers toward input x
  speed - the air never exceeds run speed but is not braked under it.
- **Smash angle**: the ground smash needs the animator's `normCamX` above
  `treeHitTrigger`'s `axeSmashAngle` (0.43; up to 0.63 facing downhill
  within 0.5 m of terrain); with the axe `normCamX = pitch / 82 - 0.1`, so
  ~43 deg down. `playerAnimatorControl.LateUpdate` sets the body capsule's
  and head sphere's z to `Clamp(normCamX, 0, 0.4)` (full from 41 deg) - the
  head's only when not `doingGroundChop` / `doingJumpCrouch`.
- **Uncrouch timing**: `DisableCrouch` eases `crouch` 10 -> 0 with
  `SmoothDamp(0.1)` and calls `ScaleCapsuleForCrouching(val)` with the raw
  0-10 value (the `Lerp` clamps), so the capsule only changes below 1:
  ~0.2-0.46 s after the release at a steady frame rate (computed).

### The multi-thrower and the Cave 6 body slide (IL + bridge, 2026-10-08, T-0043)

Bridge on v0.24.256, Slot 1 (Creative), god mode off for the measurements
(god mode resets `Health` to 100 every `Update`, so a landing's damage only
shows with it off); `Physics.gravity` -16, fixed step 1/60 s.

**Knockback direction: away from the source, not out of the player's back
(live).** Every knockback sender that reaches the player through
`playerHitDetect` also sends `lookAtExplosion(sourcePos)` right after
`Explosion` (`Explode.RunExplode`, `thrownRockDamage`, `trapHit`,
`fatCreepyCharger`); `playerDamage.lookAtExplosion` ->
`playerHitReactions.lookAtExplosion` does `transform.LookAt(source with
y = the player's y)` on the player root (skipped on a rope). So the player
is turned to face the blast on the hit frame, and the knockback's
`-forward * 8` pushes straight away from it horizontally. Live, a real
timed bomb (`MTP_BombTimed` instantiated, `enableGoReceiver.doEnableGo`,
`Bomb.WaitTime` 3 s): player facing yaw 0, bomb 4 m at +x -> yaw 87.3,
thrown 33 m to -x; facing yaw 200, bomb at (+3, +3) -> yaw 44.1, pushed
along (-0.72, -0.69). The bomb-boost measurements above called
`Stats.Explosion` directly (no `lookAtExplosion`), which is why they saw
"the player's back".

**The multi-thrower** (`MultiThrowerBuilt`, `BuildingTypes.RockThrower`;
IL + live). Ammo: timed bomb 29, rock 53, molotov 71, skull 94, dynamite
175 (`MultiThrowerItemHolder._whiteListedItemIds`), up to 3 per shot.
`rockThrowerAnimEvents.throwRocks` spawns each `MultiThrowerProjectile` at
`releasePos + up*2` (±0.6 m) and gives it the ballistic velocity
(`calculateBestThrowSpeed`) to land on a point **exactly 2.2 m from the aim
point** (`randomCircle2` = `insideUnitCircle.normalized * 2.2`) in a random
**2.4-2.6 s**. A rock-type projectile's `damage` child (`thrownRockDamage`,
a kinematic trigger sphere, radius 5 x scale 0.4 = **2 m**, layer 25) is
switched on **0.75 s** after launch (`Invoke("enableDamageGo")`); an
explosive (the ammo's `MTP_*` renderer has an `enableGoReceiver`) destroys
the pickup and damage children and arms the item itself instead (the timed
bomb's own 3 s `Bomb.WaitTime`). `thrownRockDamage.OnTriggerEnter` on
`playerHitDetect` needs `checkVel >= 12`, where `checkVel` = distance moved
in the last `FixedUpdate` x 100 - with the 1/60 s step that is **speed x
1.667, i.e. the rock must move at 7.2 m/s or more**; then
`SendMessageUpwards("Explosion", 8)` (an `int`, received by
`PlayerStats.Explosion(float)`) and `lookAtExplosion`. Live with a spawned
projectile (`Object.Instantiate` of the prefab, `InitProjectile 53 null`,
gravity off, velocity set): 15 m/s -> `checkVel` 25, knockback when its
centre was 1.75 m from the player, 25 damage, yaw 0 -> 90.2 (facing the
rock), pushed away at +8 m/s per frame up to 167 m/s; 8 m/s -> `checkVel`
13.3, knockback (from the front, pushed back); 6 m/s -> `checkVel` 10.0,
no knockback although it bounced off the player. A real shot
(`throwRocks` on an instantiated thrower 20 m away, aimed at the player's
feet) knocked the player back on landing (yaw 0 -> 315.8, 25 damage). A
landing rock is always well over 7.2 m/s (about 20 m/s downward for a
level target: `dy/t - g*t/2` with g 16, t 2.5 - computed), so a shot that
lands within ~2 m of a player knocks them back - one knockback per 2.2 s
(`isExplode`), so 3 rocks give one. The thrower itself:
`playerEnterRockThrowerAction.doThrower` holds the player kinematic at the
seat; Fire1 shoots, Take leaves at once (`exitThrower`). `thrownRockDamage`
disables itself 8 s after its `Start` (`enabled = false`), so `checkVel`
stops updating then - whether a trigger still fires after that is not
tested.

**The Cave 6 body slide** (live). The keycard room's bodies are zone
greebles `Pooling/Pool_Greebles/DeadBodyPile_01(Clone)NNN` / `_02`
(deterministic, `WorldDump.Greebles` matched them): each a static,
**non-convex `MeshCollider`** child `Collision` (1,001 vertices, layer 0
Default, tag `enemyCollide`, no physic material, no rigidbody), a lumpy
mound ~1.6 m high and ~7 m across, scale 3.5. The rope shaft above
(`C6_Props/C6_secretRoom02/ropeClimbTemp_underground`, top ~y -42, bottom
ledge ~-67 at (1273, 573)) drops onto the room's floor (player y -70.59)
beside the piles (around (1278-1288, 579-593)). Per-frame traces (player
position / velocity / `PrevVelocity` / `Grounded` / health):
- **Floor**: enter at 32.5 m/s, stopped dead, `Grounded` the next steps,
  judged 32.5 -> 34 damage. The rope-bottom ledge alike: 37.27 -> 45.
- **Pile, damage**: enter at 31.63, deflected to (-7, +1, -4.6) but still
  touching, `Grounded` 2 steps later on the same contact -> judged 31.63,
  32 damage.
- **Pile, cancelled**: enter at 32.07, deflected into a slide down a
  steep face at (-8, -5, 9.8) m/s, **not grounded**; then new enters at
  6.22 and 3.47 (the floor / another lump at the slide's speed) and only
  then `Grounded` -> judged 3.47, no damage, after 1.5 s in the air.
So the cancel is: the fast first contact is a face too steep to ground on
(PhysX turns the fall into a slide and removes most of the speed), and the
next collision **enter** - which overwrites `prevVelocity` - happens at the
slide's speed before any grounded step. A grid of 80 drops from y -50
(~20 m; 32.5 m/s measured at the impact - more than g 16 over 20 m
gives, not explained yet) over x 1277-1287.5, z 579-593 (1.5 m step): straight onto
the floor 20 of 21 took damage; drops that touched a pile were cancelled
20 of 45 times (on the pile or after sliding off it onto the floor);
14 stopped on rock ledges at y -49..-54. At four cancelling spots, from
y -40 (~30 m) 4 of 4 cancelled, from y -30 (~40 m) 2 of 4 (34 and 60
damage on the others). Repeating a drop from the same point gave the same
result (deterministic). It works on specific spots of the piles, not on
bodies in general - the runners' fixed line ("the hole in the bodies").
**By hand (T-0204, 2026-10-08, the author's real input, health read per
try):** the guide's "a rock, then the hole in the bodies" is two slides -
the rope drop before the keycard area (top (1254.9, 9.2, 436.0), ~33 m):
3 clean lines 0 damage, landing ~(1262-1264, -24.6, 476-483), a missed
line 52; the keycard shaft (ledge (1269.7, -36.6, 562.1)): 2 clean slides
0 damage, landing ~(1282, -70.4, 608-610). Jump spam changes nothing: spam
and no-spam on the same line landed 0.5 m apart, both 0 damage (as
`HandleLanded` says - it judges before a jump can start).
The plugin's `Move seen: fall-damage-cancel` caught all 5 clean slides
(practice, no attempt): every one really fell at 40-41 m/s; the bodies
were judged at 8.4-9.7 m/s, the rock at 21.4-22.4 m/s (closer to the 28
threshold - the tighter line); 52-55 damage at the real speed.

### Colliders that change between attempts (IL + bridge, 2026-10-10, T-0075)

The runners' report (2026-09-23): no-fall-damage tech is inconsistent
because colliders change between attempts (cave drop, rebreather cave
stalagmite drop, keycard cave body slide, wall climbs). Bridge on v0.24.267,
Slot 1, a collider census (`Physics.OverlapSphere` + per-collider path,
bounds, transform, mesh) at the keycard shaft compared across visits.

**What never changes.** The cave walls and floors are static colliders
`Caves/Cave_0N_Collision /Collision` (MeshCollider, layer 17 Cave or 13
ReflectBig, tag `UnderfootRock`) plus the ground mesh
`Caves/Cave_06_Streaming/Cave06_Ground_Collision/...`. The rock models
the cave LODs spawn into `Pooling/Pool_Caves` (`CaveLedge_*`, `CaveType*`,
`Cliff_Stone*`, `Rock_Ground_*`, `CaveSpikes*`) carry **no collider** -
the static `Collision` copy sits at the same transform - so wall climbs
and ledges do not depend on the LOD. One exception: `HoleFiller`
(`LOD_Cave`, the same prefab at every LOD, its own MeshCollider) exists
only while its LOD has a model (Cave ranges live 50 / 100 / 280 m,
`CaveMode` CaveOnly: none outside caves), refreshed by the WorkScheduler;
two sit near the Cave 6 rope drop's top ((1270, 13.9, 455), (1246, 22, 433)).

**The cave props scene can be missing.** Each cave's `Cave_0N_Props_Streaming`
(its greeble zones - body piles, stalagmites, sticks - ropes, planks,
pickups) is loaded by `CaveOptimizer.Update` only while
`LocalPlayer.IsInCaves && !LocalPlayer.IsInEndgame` (unless that cave's
`AllowInEndgame`); with the endgame flag set it unloads them.
`IsInEndgame` is a static auto-property (`SetInEndGame`), not in the save.
Live: Slot 1 loaded (in the lab), then the plugin's in-place restart of the
Cave 6 body slide spot: `IsInEndgame` still true, `Savestate areas after
the restore: caves yes, endgame yes ... (no Cave_0N_Props_Streaming)`, no
`DeadBodyPile` and no `C6_Props` rope after 60 s - the landing area had 4
colliders instead of 20. `AreaReport.LeaveEndgame()` (the LoadEndgame
box's backward crossing, `ExitEndgame`) by bridge: flag false, Cave 6's
props loaded and 16 pile colliders there within 4 s. Fixed in the restore
(docs/savestates.md). Sending ExitEndgame after the cave state does not
light the cave: its listener switches `TimeAndWeather/R10` (the sun) on,
but R10 is on in a normal cave visit too - live, a restart from the lab
and one from inside the cave read the same (R10 active, `caveAmt` 1,
ambient 1 / 0.206 grey) and looked the same on screen.

**The Cave 6 body piles are deterministic.** Five `GreebleZone`s
(`C6_Props/C6_secretRoom02/Greeble_BodyPiles*`: Box 5 x 5 x 10, 4-8
instances, `DeadBodyPile_01` / `_02`, `AllowRegrowth` false, seed
`(int)x + (int)y + (int)z + RandomSeed`) cast each pile onto
`SurfaceMask` 139264 = Cave | ReflectBig only - not Default, where the
piles' own `Collision` lives, nor the player - so neither the spawn order
nor the player changes a position. A zone shows while the camera is
within `ToggleDistance` (75) x `DrawDistanceGreebleRatio` (Ultra 2,
VeryHigh 1.5, every other draw distance 1; x1.1 once shown) of its edge
(`|(Size.x, Size.z)|` = 11.2 m), i.e. 86 m at most settings; the drop
ledge is 55-75 m from the five zones, so the piles are there before the
drop at any setting; one instance spawns per WorkScheduler one-shot.
Census: the 45 colliders around the shaft were identical (path, bounds,
position, rotation, scale) after two separate loads of Slot 1 (a restart
from the cave floor in one, from the surface in the other) - only the pool
clone numbers differ; from the surface
all 20 piles were up within 0.5 s of the restart. So a bouncy body slide
(T-0267) is not a pile that moved. Live 2026-10-11 (T-0267): the
author's one recorded bounce (fall stopped at ~40 m/s, then +22 m/s up
on the next 30 Hz sample, no jump input) was not reproduced in 34
driven tries (7 on a plain Slot 1 load, 27 after the spot restore):
peak upward speed after the landing 4.5-8.5 m/s. The player's physics
state is the same on a plain load and after the restore (mass 7, drag
0, Discrete, `maxDepenetrationVelocity` 1e32, capsule material
bounciness 0 / Minimum - non-zero only while riding a turtle shell);
the fall accelerates at 26 m/s2 (`Physics.gravity` 16 +
`FirstPersonCharacter.gravity` 10 applied in `FixedUpdate`). Taken as a
one-off PhysX contact quirk.

**Breakable stalagmites move between visits** (live). Cave 5's swim room
and secret channel and Cave 6's corridor (two zones beside the rope
drop's top, (1265, 9.9, 437) and (1270, 8, 447)) spawn `Stalagmite*_low`
greebles (`_large`, `_small`, 1-4): the pooled root has a child `default`
with a kinematic Rigidbody, a CapsuleCollider (layer 28 PickUp - collides
with the player, layer 18) and `BreakCrate` (health 1, so any `Hit`
breaks it). Breaking instantiates `Stalagmite4Broken` (chunks on layer 30
SmallDynamic, which the player ignores; `destroyAfter` 30 s) and
**destroys the `default` child, leaving the pooled root active and
empty**. `GreebleZone.Despawn` marks an instance destroyed only when it is
missing or inactive, so the zone never learns. Live: (1) a restart in
place kept the stalagmite broken (no collider; greebles are not in the
save); (2) leaving (tp to the surface) and coming back, the broken spot
came back intact from another pool object, and the empty root was handed
to another spot - `Stalagmite4_low(Clone)001` moved from (1230.81, -33.94,
525.16) to (1230.04, -34, 523.86), where the stalagmite was then missing.
So in one session every broken stalagmite takes one stalagmite away
somewhere, a different one per visit, until a scene load builds fresh
pools. Repair, by bridge: the zone's `Despawn()`, then
`GreeblePlugin.Remove(root)` (`Pool.KillInstance`) on each empty root,
then the zone's `Spawn()` - both spots had their capsules back.
`GreebleZone.Spawn` calls `Despawn` itself, then `ScheduledSpawn`
(instances over the next frames, each through `SpawnIndex(i)`; the zone's
`instances[i]` is the root). The zones beside the swim room
(`C6_Props/C6_Corridor01/Greeble_StalagmiteLarge` /
`...Small`) are scene objects with manager `GZData`, `AllowRegrowth`
false. The break's debris `Stalagmite4Broken(Clone)` is a scene root
(`destroyAfter`, 25 chunks on layer 30) at the child's place, ~0.7 m
below the root. A restore puts all this back as captured
(`Game/BreakableKeeper`, T-0273, bridge 2026-10-10: 10 restores in a row
kept 11 roots / 10 whole, a Full load re-broke the captured one).

## The loaded game code in memory (bridge + process memory read, 2026-10-18, T-0111)

- **Where the loaded image is.** `Assembly-CSharp`'s
  `ManifestModule._impl` (Mono's `System.Reflection.Module`, an internal
  IntPtr) is the `MonoImage*`; `Assembly._mono_assembly` is the
  `MonoAssembly*`. In the x64 player (Unity 5.6.5's Mono): `ref_count`
  int at +0, `raw_data_handle` at +8 (0 - Mono read the file into memory,
  nothing mapped), **`raw_data` at +16, `raw_data_len` (uint32) at +24**.
  Read live from outside the process (ReadProcessMemory on the image
  pointer the bridge printed): length 8,231,936 = the file's, the bytes
  start `MZ`, and their SHA-256 is the file's, `3fcb3958...` (the Steam
  build). The fields follow Mono's `struct _MonoImage` (int, then
  pointers), so x86 would be +8 / +12 - not seen live.
- **mono.dll exports no raw-data getter** (`mono_image_get_raw_data`
  is newer than this Mono); it has `mono_assembly_get_image`,
  `mono_image_get_filename`, `mono_image_loaded[_full]`.
  `Assembly.Location` is `...\TheForest_Data\Managed\Assembly-CSharp.dll`.
- **The per-type IL hash of the loaded code** (`RunIntegrity.HashTypes`,
  `GetMethodBody().GetILAsByteArray()` per method) with our Harmony
  patches in place equals `site/ForestSite/GameCode/steam-types.txt` line
  for line: patches leave the IL that reflection returns alone.
- **What that pass costs** (main thread over the bridge, so the GC count
  is the game's own trigger): 275-371 ms the first time, 187 ms again;
  ~42.7 MB of garbage (strings 24 MB, `byte[]` 10 MB, `string[]` 4.6 MB,
  StringBuilder 2 MB; the allocation tracker), 1-2 collections. **It also
  keeps ~28-30 MB for the rest of the session**: title screen live heap
  39.1 -> 68.6 MB (`GetTotalMemory(true)`, twice each), a full GC 8 ->
  13 ms; in a loaded Slot 1, 279.0 -> 306.5 MB, a full GC 69-71 -> 79-81
  ms. A second pass keeps nothing more: the reflection objects
  (`MethodInfo` / `MethodBody` per method) are cached by the runtime once
  made - not read in Mono's source.

## Has a static constructor run? (mono.dll exports + live, 2026-12-02, T-0533)

- **A reflection read of a static field runs the type's `.cctor`** when it
  has not run yet - a read-only observer must not. A **literal** (`const`)
  does not: the bridge's `get static:ICSharpCode.SharpZipLib.Checksums.Crc32
  CrcSeed` left the type uninitialised, `CrcTable.Length` (256) ran it.
- **The answer without running it**: Unity 5.6.5's `mono.dll` exports
  `mono_domain_get`, `mono_class_from_mono_type` and `mono_class_vtable`
  (its export table, 782 names; also `mono_vtable_get_static_field_data`,
  no "is initialized" getter). `Type.TypeHandle.Value` is the `MonoType*`;
  `mono_class_vtable(domain, class)` gives the `MonoVTable*` (creating it
  when the game never touched the type - static storage only, no `.cctor`).
  **`initialized` is bit 0x02 of byte 52** of the x64 MonoVTable (Mono's
  `remote:1, initialized:1, init_failed:1` bitfield in a 4-byte unit
  after `max_interface_id` (u16 at 48) and `rank` (u8 at 50), MSVC
  layout). Proved by a probe type of our own with a `.cctor` that sets a
  flag: bytes 0-63 before / after touching it differ in exactly that bit
  while the flag went false -> true, and an untouched probe reads 0 - on
  four launches, with and without ForestOverlay. On a game type: Crc32
  read "not run" through three samples, then "run" right after the
  bridge's CrcTable read. `tools/ParitySampler/ClassInit.cs` re-finds the
  bit at every launch and reads no static of a type with a `.cctor`
  until it is set.
- **How many**: in a loaded Slot 3 (Normal, day 0), 974 types of the
  game's assemblies (Assembly-CSharp, -firstpass, UnityScript, PlayMaker,
  bolt, bolt.user) hold statics; 476-479 have a `.cctor` that has not run
  (bolt.user 280, Assembly-CSharp 132-134, bolt 29); two Assembly-CSharp
  types ran theirs between load +5 s and +35 s.
- **A derived type's static read does not run its base class's `.cctor`**
  (live, 2026-12-02, T-0533 round 2; the checker's question on
  `Statics.SafeToRead`). Probe pairs of our own - a base with an explicit
  `.cctor` that sets a flag, a derived class with a static field and no
  `.cctor` of its own (`TypeInitializer` null) - read on Mono 2.0 in game:
  `FieldInfo.GetValue(null)` on the derived field (the sampler's own path)
  and a typed `ldsfld` (the JIT path) both left the base's flag false and
  its vtable `initialized` bit 0 (`ParitySampler: base-class probe - ...
  base .cctor ran before=False after=False (vtable bit False -> False);
  typed ldsfld read ... before=False after=False; derived read inits base
  = False`), with and without ForestOverlay. So only the declaring type's
  own `.cctor` needs to have run; `ClassInit.BaseProbe` re-checks this at
  every launch and, if it ever saw the base run (or could not tell),
  `Statics.SafeToRead` gates on every base class's `.cctor` too.

## Restarting the game from inside it: Steam and Doorstop (bridge + registry + process tree, 2026-12-09, T-0562)

Why the tool switch's relaunch first came back without ForestOverlay
(`ProfileSwitch.RelaunchScript`, `UpdateModule.ApplySwitch`):

- **The game's environment turns BepInEx off in any child.** Doorstop 3
  (`winhttp.dll`, `doorstop_config.ini` with `ignore_disable_switch =
  false`) sets `DOORSTOP_DISABLE=TRUE`, `DOORSTOP_INITIALIZED=TRUE` and
  `DOORSTOP_INVOKE_DLL_PATH` in the game's own environment
  (`Environment.GetEnvironmentVariable` over the bridge), and a process
  started from the game inherits them. A `TheForest.exe` started by a
  `cmd` child of the game: no BepInEx at all (`LogOutput.log` untouched
  30 s after Play). The same with the `DOORSTOP_*` variables cleared
  (`set DOORSTOP_DISABLE=` ...) in that cmd: BepInEx and `Profile:
  Practice` as normal.
- **Steam counts the app as running while any child of the game lives,
  and drops a launch asked meanwhile.** `HKCU\Software\Valve\Steam\Apps\242760`
  `Running` stayed `0x1` for as long as a `cmd` the game started lived
  after the game had exited, went `0x0` about 2 s after that cmd ended,
  and a `steam://rungameid/242760` asked while it was `0x1` started
  nothing, then or later (not queued). The game also carries
  `SteamAppId=242760` / `SteamGameId`.
- **`explorer.exe <file.cmd>` run from the game hands the file to the
  shell's explorer**: the cmd's parent is an `explorer.exe /factory,...
  -Embedding` (not the game), its environment is the user's (no
  `DOORSTOP_*`, no `SteamAppId`), and Steam's `Running` went `0x0` while
  it still lived. The relaunch goes this way; the switch then came back
  through Steam (new `TheForest.exe` a child of `steam.exe`) 4 s after
  Restart now, both directions, with Unity's "TheForest Configuration"
  dialog as on any Steam start.
- **Hidden console (T-0990, not yet proved live):** explorer is handed a
  tiny `.vbs` (`CreateObject("WScript.Shell").Run """<cmd>""", 0, False`,
  UTF-16LE with a BOM) instead of the `.cmd`, so wscript runs the cmd with
  window style 0 and no console shows; the cmd's parent is then wscript, a
  child of explorer, not the game. Falls back to the `.cmd` (through
  explorer) when any check fails: wscript.exe and vbscript.dll in System32,
  the VBScript COM class registered, Windows Script Host not turned off
  (`Enabled` 0 under HKCU / HKLM), `.vbs` opening with wscript / cscript, or
  the `.vbs` cannot be written. The `Update: relaunch route - ...` line says
  which route ran and why not the hidden one. Still to prove: no console window, the game back with
  BepInEx, `Running` going `0x0`.
- **Steam can go on counting a game that has ended** (PC tester,
  2026-12-23, v0.24.499; one PC, cause not proved): the process gone,
  `Running` still `0x1`, every start refused ("Game already running",
  `AppError_16`) until Steam is restarted. What an exe start does then:
  without a `steam_appid.txt` in the folder the game asks Steam itself, is
  refused and ends after about 10 s; with `SteamAppId` and `SteamGameId` =
  242760 in its environment it stays up with Steam (build id 20229486, two
  of two). With the file, right after a refused start: `SteamAPI_Init()
  failed`, the title keeps the placeholder 12345678 and the game reads the
  saves folder `0`, so the slots look empty.
- **A Steam started from inside the Claude desktop app's shell** (test
  sessions on the PC, notes of 2026-12-24, parts 1cq and 1dh) writes its
  registry values to that app's private copy: everything outside, the game
  and the restart script too, reads `ActiveProcess` `pid` 0 (seen), and by
  inference no `Running` 1. So the script asks a Steam that refuses, and a game it starts has no
  Steam. That fits v0.24.527's smoke (2 of 2; how that session started
  Steam is not in its notes, so not proved). With a Steam started
  outside the app the restart came back with Steam each time it was looked
  at (v0.24.500 to v0.24.506), also where Steam still counted the old game.
  A runner has no such private copy; whether their Steam sticks at all is not known.
- **`pid` 0 where the script would start the exe with the two variables
  (T-2645, not yet proved live)**: it starts nothing and opens the "not
  running" window.
- **What the restart script does with that (T-1750, not yet proved
  live)**: the old game still there after 60 s -> nothing is started, a
  console window says to end it. `Running` still `0x1` 15 s after the game ended and steam.exe
  there -> Steam is not asked, the exe starts at once (unless `pid` is 0, above) with the two
  variables. Steam not running at all -> the exe without them, so that the
  game starts Steam. After an exe start it watches for 60 s (180 s where the game has to start Steam): not up for
  20 s in a row -> a console window says to restart Steam and start the game
  there. A game started with the two variables also carries `FORESTOVERLAY_RELAUNCH`
  and logs at the title whether it has Steam (`SteamManager.Initialized`);
  without it the notice STARTED WITHOUT STEAM says what to do. The exe
  start without the variables has no such line or notice (that Steam would
  hand the marker on to later games).

## The Options display mode row (IL, 2026-12-12, T-0587)

**IL (Assembly-CSharp, ILScan) + bridge 2026-12-12 (PR 2 check):** the
row's items are `ON` / `OFF` (index 0 / 1; the < > arrows run opposite to
the index); **`CopySettingsFromGUI` calls `OnChangePreset` itself**: a postfix on
`OnChangePreset` runs inside it, before a postfix on
`CopySettingsFromGUI` (the pick is read in a prefix); no `LooseFocus` is live in the title scene or
ForestMain; a windowed game resized by Win32 renders at the new size
(`Screen.width / height` follow the window).

- `MenuOptions : MonoBehaviour` holds the DISPLAY tab's popups as fields
  `UIPopupList Fullscreen` and `UIPopupList Resolution`; also
  `ignoreCounter`, `BeginIgnoreEvents()` / `EndIgnoreEvents()` /
  `get_IgnoreEvents()`, `OnOff(list)` (= `items.IndexOf(value) == 0`),
  `OffOn` (`== 1`), `PopupIndex`, `GetPopupItem(list, i)` (clamped),
  `OnChangePreset()`, `CopySettingsFromGUI()`, `OnChange()`, `Save()`.
- `Awake` fills `Resolution.items` from `Screen.resolutions` ("{0}x{1}",
  no duplicates) and wires `Preset.onChange -> OnChangePreset`,
  `Resolution.onChange` and `Fullscreen.onChange -> OnChange` with
  `EventDelegate.Add`. No code adds the Fullscreen row's items: they are
  serialized in the scene (read `MenuOptions.Fullscreen.items` live).
- `OnChange`: `if (IgnoreEvents) return; CopySettingsFromGUI();`. Its tail:
  `fs = OnOff(Fullscreen)`; `w, h` from `Resolution.value.Split('x')`
  (else `Screen.width / height`); if any differs from the screen,
  `Screen.SetResolution(w, h, fs)` and the parent `TweenTransform`
  re-enabled. **The row maps by index**: 0 fullscreen, any other windowed.
- `OnChangePreset` (returns if ignoring, else inside Begin / End ignore)
  sets `Resolution` to "{w}x{h}" of the screen and `Fullscreen` to
  `GetPopupItem(Fullscreen, Screen.fullScreen ? 0 : 1)`; the `Start`
  iterator calls it after a `WaitForEndOfFrame`.
- **The game keeps no display mode of its own**: `PlayerPreferences` has
  no screen field; only Unity's Screenmanager player prefs (written by
  `SetResolution`) carry it to the next launch, and no game code applies
  it at startup. `MenuOptions.Save` is `PlayerPreferences.Save` only.
- `Screen.SetResolution` callers: `MenuOptions.CopySettingsFromGUI`,
  `LooseFocus.OnApplicationFocus` (`if (Started) SetResolution(800, 600,
  false)` - **a live `LooseFocus` forces 800x600 windowed on every focus
  change**; which scene holds one is not known), a PlayMaker action, an
  A* example. `Screen.fullScreen` is set only by an Oculus sample.
- `UIPopupList` (in Assembly-CSharp, not firstpass): `List<string> items`,
  `isLocalized` (the label shows `Localization.Get(value)`, so items are
  keys), `toUpper`, `List<EventDelegate> onChange`, `value` (get / set;
  the setter calls `TriggerCallbacks()` every time, no same-value check),
  `Clear()`, `AddItem(string)`, `RemoveItem`, static `isOpen`, `Close()`.
  The < > arrows are `TheForest.UI.ToggleUIPopupListSelection`
  (`_target`, `_direction`): `value = items[Repeat(IndexOf(value) +- 1,
  items.Count)]`, so they cycle through an added item.
- **Alt+Enter is Unity's own**: nothing sets the row after it, so it keeps its old word until the menu is built anew
  (seen 2027-01-01, T-2873). Full screen left that way comes back with the window's frame on.
- Used by `Game/DisplayModeOption` (borderless windowed as a third item).

## The game's option menus (IL + bridge, 2026-12-13, T-0588)

Groundwork for the < > rows becoming dropdowns. **Live** = proved over the
bridge (v0.24.460 Dev, title screen and Slot 1's pause menu, 1920x1080
windowed, DX11, no VR); **IL** = read from the IL only.

**One prefab, two places (live).** `TheForest.UI.OptionMenuLoader` sits on
`TitleSceneMain/TitleScreen/Menu/Panel - Options` and on `HudGui/PauseMenu/
LeftScreenAnchor/Panel - Options`. Its `Awake` (the first time OPTIONS is
clicked - before that no `MenuOptions` exists in the scene) instantiates
`_optionMenuPrefab` (a `Transform`: `Option Panel_Graphics`; `_optionMenuPrefabPS4` is
the console one) as its child `Option Panel_Graphics(Clone)`: `UIPanel`,
`MenuOptions`, `OptionMenuTweens`. Both instances hold the same 61
`UIPopupList`s with the same `items` and 118 arrows (compared item by
item). Under `Window/DynamicAspectRatioContainer` the pages are siblings,
one active at a time: `Display`, `Graphics`, `GamePlay`,
`ControlSettings`, `Keybinding` (no < > row: Rewired mapping buttons),
`VR`. Each page carries its own copy of the tab buttons (`Button -
Display / GRAPHICS / GamePlay / Control settings / Keybinding / VR`,
`UIButtonActivateN`); `Icons/Button - Back` closes the menu. The menu
reopens on the page it was left on. No other screen of the title scene or
`ForestMain` holds a < > arrow (`type ToggleUIPopupListSelection all`:
every one of the 118 targets a popup of the option panel). Outside it:
the title's and the pause menu's `Option - Language` (`LanguageMenu`, a
`UIPopupListIcon`, no arrows, already a click-to-open NGUI dropdown), the
`GamutCalibration` panel's `ArrowLeft / ArrowRight` (inactive; not a
choice list), and `CoopSteamNGUI.LobbySetupScreen._playerCountInput` (a
`UIPopupList` in the co-op lobby scene - IL only, not loaded here).

**A row (live).** `Option - <name>` has these children (in any order;
`GHOST BUILDING TINT` adds two swatch `Cube`s):

| Child | Components | Role |
|---|---|---|
| `Label` | `UILabel`, `UiTranslationLabel` | the setting's name |
| `Popup List` | `UIPopupList`, `BoxCollider` (**disabled**), `UIButtonColor`, `UIPlaySound`, `UIKeyNavigation`; child `PopupLABEL_SWITCH` (`UILabel`, `UiTranslationPopupLabel`, a disabled `BoxCollider`) on the Display / Graphics rows, `PopupLabel` (`UILabel`, `UiTranslationPopupLabel`) on the Controls / Gameplay rows (bridge 2026-12-17, T-0879: 29 PopupLABEL_SWITCH, all on Display / Graphics; `UILabel.enabled = false` on a PopupLabel hides it and the game does not switch it back on; tasks/notes/T-0879-probe.md) | holds the choices and the pick; the label shows it |
| `Fwd`, `Bwd` | `UITexture`, `UIButton`, `BoxCollider`, `TheForest.UI.ToggleUIPopupListSelection` (`_target` the popup, `_direction` `Previous` / `Next`, `_active`), `UIKeyNavigation` | the right / left arrow |
| `BG` | `UISprite` (depth -18), `BoxCollider` (trigger, enabled), `UIButtonColor` | the row's dark box and hover; covers the arrows' span |

- **The choices** are `UIPopupList.items` (`List<string>`), the pick is
  `UIPopupList.value` (`mSelectedItem`); the index is always
  `items.IndexOf(value)` - nothing stores one. `itemData` is empty on
  every row (the VR audio driver's get one each in VR - IL).
- **The arrows stop at the ends, they do not wrap (live).**
  `ToggleUIPopupListSelection.OnClick`: `if (_active && items.Count > 0)
  value = items[Repeat(IndexOf(value) +- 1, Count)]`; but `RefreshState`
  (on the popup's `onChange` and in `OnEnable`) sets `_active` false and
  `UIButton.isEnabled` false (the arrow greys, its collider goes off)
  when `Previous` is at index 0 or `Next` at the last. V-SYNC at `ON`:
  `Fwd._active` False, collider off, a second `OnClick` left `ON`.
- **Which way the right arrow goes differs per row**: on 35 of the 44
  shown rows `Fwd` is `Previous` (the lists run ON, OFF or best first, so
  right = towards index 0); on the other 9 it is `Next` (the table).
- `UIPopupList.onChange` on a shown row has four delegates:
  `UILabel.SetCurrentSelection`, the `MenuOptions` callback, and the two
  arrows' `RefreshState`; on a page not shown yet only two (the popup's
  `Start` and the arrows' `Awake` have not run - the label catches up
  when the page opens).

**How a change is applied (live on V-SYNC, IL for the rest).** There is
no apply button. `UIPopupList.set_value` stores the string and calls
`TriggerCallbacks()` every time (no same-value check; `mExecuting` stops
re-entry; `UIPopupList.current` = the popup while the delegates run).
`MenuOptions.Awake` wires every popup, slider and toggle's `onChange` to
**`OnChange`** (`if (IgnoreEvents) return; CopySettingsFromGUI();`), but
`Preset` -> **`OnChangePreset`** and `Language` -> **`OnLanguageChange`**
(`UiTranslationDatabase.SetLanguage(value)`), then `BeginIgnoreEvents()`;
the `Start` coroutine, after a `WaitForEndOfFrame`, sets `Language`, ends
the ignore, sets `Preset` and calls `OnChangePreset()`, which fills every
widget from the settings.

- `CopySettingsFromGUI` reads **every** widget each time, by index
  (`PopupIndex`, `OnOff` = index 0, `OffOn` = index 1), into
  `TheForestQualitySettings.UserSettings` and `PlayerPreferences`
  statics, calls `Screen.SetResolution` if the size or mode differs,
  `PlayerPreferences.ApplyValues()`, and last - inside Begin / End ignore
  - sets `Preset` to item 0 (`CUSTOM`) when
  `TheForestQualitySettings.IsCustomized`, else to the preset's item.
  (So `OnChangePreset` runs inside it but returns at once on
  `IgnoreEvents`; it is not called directly.)
- `OnChangePreset` (ignore on): `PlayerPreferences.Preset =
  UiIndexToPreset(PopupIndex(Preset))` (UI 0 `CUSTOM` = preset 5, UI n =
  preset n - 1), copies the preset into the user settings unless custom,
  then writes **every** other popup / slider from the settings and calls
  `ApplyValues()`. **It returns without `EndIgnoreEvents()` when the
  index is below 0** (IL): a `Preset.value` that is not in `items` leaves
  `ignoreCounter` at 1 and the whole menu dead, with
  `PlayerPreferences.Preset` -2. Only ever set a string taken from
  `items`.
- **Setting `value` in code is the arrow's path (live).** `UICamera
  .Notify(Fwd, "OnClick", null)` on V-SYNC: value `OFF` -> `ON`,
  `PlayerPreferences.VSync` True, `QualitySettings.vSyncCount` 1, arrows
  refreshed. `set <Popup List> UIPopupList.value OFF`: the same four
  back (False, 0). It also works on a popup of a page that is not shown.
- **Saved when the menu closes (live).** `MenuOptions.OnDisable`: `if
  (shouldSave) Save()` = `PlayerPreferences.Save()` (PlayerPrefs, the
  registry key `HKCU\Software\SKS\TheForest`). `VSync_h...` stayed 0
  after the change and read 1 only after BACK. `OnEnable` sets
  `shouldSave` true again.
- `MenuOptions.Update` runs `RefreshOptionalWidgets()` every frame (rows
  shown or hidden by `ShowMenuWidget`: their parent's `SetActive`, and
  the neighbours' `UIKeyNavigation` re-linked) and
  `Input.SetState(1, true)`.

**Lists that change at runtime.**

- **Every translated row, on a language change (live).**
  `UiTranslationPopupLabel.ApplyTranslation` replaces `items` in place
  with the translation's lines (one item a line; only when the line
  count equals `items.Count`, else the English text if that fits) and
  sets `value` to the item at the old index. `Language` -> `Deutsch`:
  V-SYNC's items `ON, OFF` -> `AN, AUS`, value `AUS`,
  `PlayerPreferences.VSync` unchanged; back with `English`. `Preset`'s
  items stayed English. So items are display text in the current
  language (`isLocalized` is false on every row) and only the index
  means anything. A row given an extra item no longer matches its
  translation's line count (IL) - T-0587's third display mode.
- `Resolution`: `MenuOptions.Awake` fills it from `Screen.resolutions`
  (`"{0}x{1}"`, no duplicates) - once per menu instance, so it differs
  per monitor (here `1920x1080, 2560x1440, 2560x1664, 3840x2160`).
- `Language`: `Awake` fills it from `UiTranslationDatabase
  .GetAvailableTranslations()` (16 here).
- `AudioDrivers` (VR only): `OnEnable` refills it from
  `PlayerPreferences.GetAudioDrivers()` with `AddItem(name, index)`.
- `Preset` and every other row: serialized in the prefab.
- Rows come and go: `Eye Adaptation` only on DX11
  (`!PlayerPreferences.IsBelowDX11`), `Allow enemies (creative)` only in
  a creative game, `Grass Mode` never, the three brightness sliders only
  when `Eye Adaptation` is not item 0 (`LEGACY`), the VR rows only in VR.

**The 44 rows shown (live; title and pause menu alike).**

| Tab | Label on screen | Row (`Option - ...`) | `MenuOptions` field | `items` (index 0 first) | Right arrow |
|---|---|---|---|---|---|
| DISPLAY | RESOLUTION | `Resolution` | `Resolution` | `Screen.resolutions` as `WxH`, no duplicates (here 4) | index + 1 |
| DISPLAY | PRESET | `Preset` | `Preset` | CUSTOM, HIGH, MEDIUM, LOW, VERY LOW, ULTRA LOW | index - 1 |
| DISPLAY | EYE ADAPTATION | `Eye Adaptation` | `PostEffectsSystem` | LEGACY, DX11 | index - 1 |
| DISPLAY | V-SYNC | `Vsync` | `VSync` | ON, OFF | index - 1 |
| DISPLAY | FULLSCREEN | `Fullscreen` | `Fullscreen` | ON, OFF | index - 1 |
| DISPLAY | MAX FRAME RATE | `Max Frame Rate` | `MaxFrameRate` | 60 FPS, NO LIMIT | index + 1 |
| GRAPHICS | ANTIALIASING | `Antialiasing` | `Antialias` | DISABLED, MEDIUM (FXAA), HIGH (TAA) | index + 1 |
| GRAPHICS | SHADOWS | `Shadows` | `Shadows` | VERY HIGH, HIGH, MEDIUM, LOW, FASTEST, ULTRA LOW | index - 1 |
| GRAPHICS | FAR SHADOWS | `FarShadows` | `FarShadows` | ON, OFF | index - 1 |
| GRAPHICS | DRAW DISTANCE | `DrawDistance` | `DrawDistance` | VERY HIGH, HIGH, MEDIUM, LOW, ULTRA LOW | index - 1 |
| GRAPHICS | SUNSHINE OCCLUSION | `Sunshine Occlusion` | `SunshineOcclusion` | ON, OFF | index - 1 |
| GRAPHICS | LIGHT SCATTER | `Scatter` | `Scatter` | HIGH, MEDIUM, LOW, FASTEST, ULTRA LOW | index - 1 |
| GRAPHICS | TERRAIN | `Terrain` | `TerrainQuality` | PARALLAX, RELIEF, SIMPLE | index - 1 |
| GRAPHICS | TEXTURE QUALITY | `TextureQuality` | `TextureQuality` | FULL RESOLUTION, HALF RESOLUTION, QUARTER RESOLUTION | index - 1 |
| GRAPHICS | GRASS DISTANCE | `Grass Distance` | `Grass` | VERY FAR, FAR, MEDIUM, NEAR, VERY NEAR | index - 1 |
| GRAPHICS | GRASS DENSITY | `GrassDensity` | `GrassD` | ULTRA, HIGH, MEDIUM, LOW, VERY LOW | index - 1 |
| GRAPHICS | OCEAN QUALITY | `OceanQuality` | `OceanQuality` | HIGH, LOW, FLAT | index - 1 |
| GRAPHICS | SSAO TYPE | `SSAO Type` | `SSAOType` | AMPLIFY, UNITY | index - 1 |
| GRAPHICS | SSAO QUALITY | `SSAO` | `SSAO` | ULTRA, HIGH, LOW, OFF | index - 1 |
| GRAPHICS | MOTION BLUR | `Motion Blur` | `MotionBlur` | DISABLED, LOW, MEDIUM, HIGH, ULTRA | index + 1 |
| GRAPHICS | CHROMATIC ABBERATION | `ChromaticAbberation` | `ChromaticAberation` | ON, OFF | index - 1 |
| GRAPHICS | BLOOM | `Bloom` | `Bloom` | ON, OFF | index - 1 |
| GRAPHICS | FILM GRAIN | `FilmGrain` | `FilmGrain` | ON, OFF | index - 1 |
| GRAPHICS | COLOR GRADING | `Color Grading` | `ColorGrading` | ORIGINAL, MODERN, B5310, ... M131 (13) | index - 1 |
| GRAPHICS | SCREEN SPACE REFLECTION | `Screen Space Reflection` | `ScreenSpaceReflection` | ON, OFF | index - 1 |
| GRAPHICS | VOLUMETRIC CLOUDS | `Volumetric Clouds` | `VolumetricClouds` | ON, OFF | index - 1 |
| GAMEPLAY | REGROWING TREES | `Regrow mode` | `RegrowMode` | OFF, ON | index + 1 |
| GAMEPLAY | ALLOW CHEATS | `Allow Cheats` | `AllowCheats` | ON, OFF | index - 1 |
| GAMEPLAY | ALLOW BUILDING DESTRUCTION | `Allow Destruction Mode` | `IronForestMode` | ON, OFF | index - 1 |
| GAMEPLAY | FULL PVP DAMAGE (MULTIPLAYER) | `Realistic Player Damage` | `RealisticPlayerDamage` | ON, OFF | index - 1 |
| GAMEPLAY | VOICE COUNT | `Voice Count` | `VoiceCount` | 128, 96, 64, 32 | index - 1 |
| GAMEPLAY | GHOST BUILDING TINT | `Ghost Tint` | `GhostTint` | 0, 1, 2, 3 | index + 1 |
| GAMEPLAY | SHOW HUD | `Show Hud` | `ShowHud` | ON, OFF | index - 1 |
| GAMEPLAY | SHOW OVERLAY ICONS | `OverlayIcons` | `ShowOverlayIcons` | ON, OFF | index - 1 |
| GAMEPLAY | GROUP OVERLAY ICONS | `OverlayIconsGrouping` | `OverlayIconsGrouping` | ON, OFF | index - 1 |
| GAMEPLAY | SHOW PROJECTILE RETICLE | `Show Projectile Reticle` | `ShowProjectileReticle` | ON, OFF | index - 1 |
| GAMEPLAY | SHOW PLAYER NAMES | `Show Player Names` | `ShowPlayerNamesMP` | ON, OFF | index - 1 |
| GAMEPLAY | SHOW STEALTH METER | `Show StealthMeter` | `ShowStealthMeter` | ON, OFF | index - 1 |
| GAMEPLAY | LANGUAGE | `Language` | `Language` | 16 languages (`UiTranslationDatabase.GetAvailableTranslations()`) | index + 1 |
| CONTROLS | CROUCH MODE | `Crouch mode` | `CrouchMode` | HOLD, TOGGLE | index + 1 |
| CONTROLS | SPRINT MODE | `Sprint mode` | `SprintMode` | HOLD, TOGGLE | index + 1 |
| CONTROLS | GAMEPAD RUMBLE | `Gamepad Rumble mode` | `GamepadRumbleMode` | ON, OFF | index - 1 |
| CONTROLS | INVERT LOOK | `Invert Mouse` | `MouseInvert` | ON, OFF | index - 1 |
| CONTROLS | ADVANCED CONTROLLER SUPPORT (XINPUT) | `Xinput` | `UseXInput` | ON, OFF | index - 1 |

`GHOST BUILDING TINT` shows a colour swatch (`Cube`, `Cube (1)`), not
its item text `0`-`3`. **The swatch (IL + live, forest-tester 2026-12-13, T-0710):** `Cube` /
`Cube (1)` (layer TransparentFX, MeshRenderer) use the materials
`GhostClearColorMenu` / `GhostClearAlphaMenu`, shader `Custom/Ghost
Object`. `PlayerPreferences.SetGhostTint(int, float)`: `GhostTintNum` =
`Max(n, 0)` (0 when past the array), `GhostTintOpacity` = `Clamp(op,
0.0784, 0.75)`; c = `Prefabs.GhostTints[GhostTintNum]`
(`PlayerPreferences.Instance.Prefabs`, else the static `Prefabs.Instance`,
null on the title screen); `_TintColor` = c on GhostClearColorMenu, c with
a = opacity on GhostClearAlphaMenu, GhostClear and GhostClearGround.
Called from `MenuOptions.CopySettingsFromGUI` and `PlayerPreferences.Load`.
Live `GhostTints` (Color[4]): (0.796, 0.796, 0.796), (0, 0.392, 0.784),
(0.514, 0, 0.784), (0.254, 0.784, 0). The shader draws them about ten
times darker (Tint 2 at 66%: pixels ~(15,17,25) on a ~(13,13,13) row), the
same with the plugin uninstalled; `Cube (1)` previews the opacity, not a
second colour. **The swatch's picture, drawn by a camera of ours (live,
forest-researcher 2026-12-20, T-1030).** The cubes: layer 1, mesh `Cube`
(bounds 1 x 1 x 1), localScale 20 (lossyScale 0.05), `sharedMaterial` the
shared `GhostClearColorMenu` / `GhostClearAlphaMenu` - **never read
`.material` on them** (it clones the material and the row's cube stops
following `SetGhostTint`; the "(Instance)" of the first read was that). The
x3 on `_TintColor` is the plugin's (`OptionMenus.BoostSwatch`). They are drawn
by the menu's own camera `CameraGhostTint` (title `TitleScreen/`, game
`HudGui/PauseMenu/`): cullingMask 2, clearFlags Depth, perspective, field
of view 60, at the UI camera's position, no rotation; title: the cube is
at camera-local (1.136, 0.596, 2.076), seen about 32 degrees off axis (its
outline depends on that). The shader writes **no alpha** (renderQueue 2900,
two passes: the colour added over what is behind, a black rim). Its colour
follows the world's ambient (the game's own row cube: 185 by day, 134 at
night; title 138); a render of ours elsewhere gets the same value, so a
picture is rendered when the list opens. A RenderTexture is sRGB in this
linear project: drawn as is it shows 255 * (v/255)^2.2 (gotcha 132), so
ours is read back into a linear Texture2D. `LANGUAGE` is the one row whose `Popup List`
collider is already on: a click on its value opens NGUI's own dropdown,
and it has arrows too. Not shown here: `Low Quality Physics`,
`Reflection Mode` (no arrows), `VolumetricType` (twice), `DOF`, `Grass
Mode`, `Inventory Cursor Style` (no `MenuOptions` field), `OLD`,
`OLD_materialQUality`, `Allow enemies (creative)` and the seven VR rows.
`MenuOptions.MaterialQuality`, `Gi` and `GamepadCursorMode` are null.

**NGUI's own dropdown works on a < > row, but shields nothing (live).**
With V-SYNC's `Popup List` collider enabled, `UICamera.Notify(popup,
"OnClick", null)` ran `UIPopupList.Show()`: `UIPopupList.isOpen` True,
`mChild` a `Drop-down List` under the option panel (two sprites and one
`UILabel` + `UIEventListener` + `BoxCollider` per item, as wide as the
longest item - tiny, drawn over the next row). While it was open
`UICamera.Raycast` at FULLSCREEN's right arrow still hit that arrow:
the list closes when another object is selected (IL: `OnSelect(false)`
-> `CloseSelf`) and nothing swallows that click. `UIPopupList.Close()`
closes it.

**Where a row is on screen, and what a click hits (live).** The menu
camera is `UICamera.eventHandler` (in a game the only one in
`UICamera.list`; event type `UI_3D`, a perspective camera). `BG.UISprite.worldCorners` through that
camera's `WorldToScreenPoint` gave V-SYNC's box as x 464-728, y 569-617
from the bottom (1920x1080) - the box drawn on a screenshot sits on the
row. `UICamera.Raycast(pos)` + `UICamera.mRayHitObject`: the middle of
the row -> `BG`, the right arrow -> `Fwd`, the greyed left arrow -> `BG`
(its collider is off). So a click on the value between the arrows reaches
`BG`, which has no click handler; NGUI sends `OnClick` to every component
on the collider's GameObject (`UICamera.Notify` -> `SendMessage`), which
`Game/PauseMenuEntry` already relies on. Input reaches the menu only through
`UICamera.Update` (*The game's menus read the mouse under an overlay
window* above): `Game/MenuShield` already skips it while an overlay
window is open, which stops mouse, keys, pad and hover alike. In a game
Esc is not NGUI (`PlayerInventory.Update` -> `TogglePauseMenu`), so the
pause menu can close under an open list.

**The slider rows (live, 2026-12-20, T-0996; tasks/notes/T-0996.md).** 11 `UISlider`
rows, a row `Option - <name>` holding `Slider` (collider, `UISlider`, input),
`Slider/Background` (`UISprite` track), `Slider/Foreground` (`UISprite`, Filled,
the fill and the bar's rectangle), `Slider/Thumb` (not seen), `BG`, `Label (n)`
(`NumericOptionValueLabel`, the game's number) and, on the two brightness rows and
Contrast, `defaultTop` / `defaultBot` (the ticks). `UISprite.enabled = false` /
`UILabel.enabled = false` stops each drawing and the slider's mouse still works at
the title. **In the pause menu it does not once every sprite under `Slider` is off**
(live, 2026-12-22, T-1341): `NGUITools.CalculateRaycastDepth(Slider)` is then
2147483647 and `UICamera.hoveredObject` over it the root `HUD_Ngui` (nothing hit).
IL: the depth is the least `raycastDepth` (`mDepth` + panel depth * 1000, whatever
the alpha) of the enabled widgets under the collider, int.Max with none; `Raycast`
leaves such a hit out of several in event type `UI_3D` (the pause menu's camera),
and looks at no depth in `World_3D` (the title's). `isVisible` reads alpha only for
a widget on the hit object itself.
`UISlider.value` is 0..1; `set_value` returns when unchanged, else runs `onChange`
(`MenuOptions.OnChange`, which stores and applies) only while the slider is active:
a set on a page that is not shown does not store. Stored: Fov = 60 + 35 v, volumes
and mouse values = v, brightness / contrast / microphone / ghost opacity a Lerp.

## Loads and frame time for official runs: the profile (bridge + IL + stack samples, 2026-12-17, T-0534, v0.24.472)

**Setup, and what these numbers may be compared with.** The author's PC:
Ryzen 7 7800X3D (16 logical cores), 63 GB, RTX 4080 SUPER, D3D11
multithreaded, 1920x1080 windowed, vsync 0, frame cap -1 in game (60 on the
title screen), quality 'Ultra Low', shadows HardOnly, draw distance Medium.
**Every timing in this section was taken on 2026-12-17, after the BIOS
reset of 2026-12-16: EXPO (the RAM profile) is OFF. Do not compare them
with timings from before 2026-12-16 as if the setup were the same.** Slot 1
(a Standard game, Hard, single player, saved on the surface at (428, 78,
-4)); the v0.24.472 Dev build, the pair (practice file loaded) unless a
line says "run file alone". Instruments: the plugin's `Load timing:` /
`Perf (30 s)` / `Frame (30 s)` lines, `FrameTimer.Spikes`, the game
profiler, and `scripts/profile-timeline.py` (the main thread's stack every
10 ms with Unity's PDB names, CPU time per thread).

### A save load: where the time goes

Click (or call) to `Scene.FinishGameLoad`, EXPO off:

| Load | Total | Notes |
|---|---|---|
| Continue from the title, first after launch | 12.3-12.5 s | pair 12.5, run file alone 12.3 |
| Continue from the title, later ones | 11.6-11.7 s | pair 11.7; run file alone 11.61, 11.61 |
| In-game reload (the death reload's path: `SlotReload` -> `LevelSerializer.Resume`) | 10.0-10.5 s | 9.99, 10.18, 10.18 by bridge poll; 10.5 from the samples |
| New game from the title (run file alone) | ~4.3 s to play (heavy work 3.1 s) | no save: no prefab frame, a real 0.5 s wait |

The practice file adds nothing measurable to a load (11.7 vs 11.61 s).
Phases of the second Continue load (samples; the log arrives in 2 s
flushes, so phases are cut by what the main thread was in):

| Phase | Time | What the main thread does |
|---|---|---|
| `LoadAsync` 'Resume' frame | 1.85 s (2.2 s the first time) | one frame, 100% busy in Unity's `Resources.LoadAsync("PreloadingPrefabs")` -> `Instantiate` -> `LevelSerializer.InitPrefabList()` (sampled inside the resource manager's dependency walk). Game timer 'Resume' 2.02-2.16 s. Title path only: the in-game reload's call frame is 0.48 s (`PrefabList.Ensure`, the event registry clear, `Resume`) |
| Async scene read | 1.0-1.2 s (0.7 s in game) | waits on the loading thread (0.7 s CPU there); frames still render |
| Scene activation + the save's deserialization | ~3.0 s | five frames: 895-1271, 672-806, 319-373, 344-486, 207-224 ms. 100% main thread, every other thread together 0.59 s CPU. In the in-game reload: mono.dll 48% (the managed liveness walk of two `UnloadUnusedAssets` sweeps ~0.75 s, `GC_mark_from` 0.50 s), Unity 33% (old scene destroy ~0.45 s, `GarbageCollectSharedAssets` ~0.3 s), JIT script code 14% (0.43 s) |
| **`WaitPointFiveSeconds` at `Time.timeScale` 0.1** | **4.9-5.0 s** | the game renders normal frames (~250 fps), nothing loads on the main thread; see below |
| 0.6 s wait + the nav update | 0.7-1.2 s | `RecastMeshGatherer` mesh extraction, one or two GCs |

`activation steps:` lines: step 0 204-258 ms, Astar on 244-277, lists
370-478 ms / 2 frames, step 3 62-70, **0.5 s wait 5.02 s / 1 step**, 0.6 s
wait 585 ms; `Activation` 6.60-6.73 s. `Perf` over a load: GC x6-11, GC
frames up to 672-737 ms (a GC landing in a long frame). Heap after: 289 MB
(load 1), 419, 623, 455 MB (the old world's hold, *The heap across
restores* above).

**The half-second wait takes five seconds (IL + live).**
`LoadSave.LevelSerializer_Progress("Done", 1)` sets `Time.timeScale = 0.1f`
and starts `Activation(true)`. In `Activation`, with no game-mode prefab
(`Prefabs.Instance.GameModePrefabs[GameSetup.Game]` and
`GameModeStarter.Prefab` both null: the Standard game) or on a Bolt client,
it yields `YieldPresets.WaitPointFiveSeconds` (the iterator's state 9) and
only the step after it (`OnGameStart`) sets `Time.timeScale = 1`.
`WaitForSeconds` counts scaled time, so the 0.5 s wait lasts 5.0 s real on
every save load of a Standard game: Continue, the death reload, a Full
load. Live: a bridge poll during a Continue load read `timeScale` 0.1 for
4.9 s (`realtimeSinceStartup` 251.3 -> 256.2 while `Time.time` moved
228.08 -> 228.57), then 1, `FinishGameLoad` 0.7 s later. A new game
(`LoadSave.Awake`, no save) keeps `timeScale` 1: its wait is a real 0.5 s.
(The note above that said the wait "is not hit in single player" was
measured on a Creative save, which has a prefab.)
**A/B over the bridge (run file alone, Continue from the title, two rounds
each):** left alone 11.61 / 11.61 s; `set static:UnityEngine.Time timeScale
1` by the poll that first saw 0.1 (0.2 s into the wait): **7.31 / 7.52 s** -
4.1-4.3 s less, the game in play as usual after (screenshot: surface, HUD).
Not checked there: whether the world at hand-over is the same (the streamed
scenes `MainSceneGreebles` / `MainSceneWorldStorySpots` and the cave prop
scenes load during those 5 s; ~1250 frames become ~125) - that is the
parity sampler's job (T-0533) before a build may ship for runs.
Built as the fix `SaveLoadWaitAtFullSpeed` (T-0793, `Game/LoadWaitSpeed`; on
only with the practice file, T-2210): a postfix on the iterator's `MoveNext` sets
`timeScale` 1 when it has just yielded `WaitPointFiveSeconds` at state 9
from 0.1, single player only. In game (2026-12-17, n 3): the wait 0.52 s,
not 5.02, a Continue 8.3 s, not 12.3; the parity sampler (run file alone)
judged no field different after a save load and a death reload, at n 3 a
side, where many fields are too few to judge.

**Forced collections and asset sweeps in a load (IL).** `GC.Collect`
callers on the path: `LevelLoader.Load` (several), `LevelSerializer.Resume`,
`LevelSerializer.LoadSavedLevel`, `ResourcesHelper.GCCollect`;
`Resources.UnloadUnusedAssets` directly: `LevelLoader.Load`,
`ResourcesHelper.UnloadUnusedAssets`; plus Unity's own sweep on a
single-mode scene load. Each sweep's managed liveness walk is ~0.4 s at
this heap size, each forced GC 0.1-0.25 s at 450-620 MB.
A Continue (PR 64 round 10, counted by a transpiler on every caller): 3
direct `GC.Collect` (230-244 ms) and 1 sweep after the save-load
operation starts, none through `ResourcesHelper`. Holding the 3 back to
one at the activation's 0.5 s wait left Activation unchanged (6.55 vs
6.58 s): that wait (5 s real at timeScale 0.1) absorbs the time. One of 4
such loads kept 443 MB in play with no GC in 60 s (T-0794, dropped). A
gain here needs the wait itself shortened first (T-0793).

**Fewer cores do not change a load:** the in-game reload with the process
held to 4 physical cores (affinity 0x55): 10.18 s, full affinity 9.99 /
10.18 s. The load's work is one thread's.

### Play: frame time and hitches

EXPO off, frame cap off, the pair:

| Where | fps (ms/frame) | Worst frame | GC | Notes |
|---|---|---|---|---|
| Surface, standing at (428, 78, -4) | 252-294 (3.40-3.96) | 13-15 ms | x0 per 30 s | heap +35-60 KB/s |
| Surface, sprinting 417 m in 50 s from there | 271-276 (3.62-3.69) | 10-13 ms, 0 frames >= 25 ms | x0 | a further 41 s: 3 frames >= 8 ms (9, 10, 10 ms) |
| Cave 2 (the hanging cave after a capture, about (-682, 104, 1101)), still | 325-329 (3.04-3.08) | 11-14 ms | x0 | the sun-shadow and grass cameras still render there |
| Run file alone: a new game's opening on the plane (two 30 s windows) | 278-279 | 10-14 ms | x0 | heap +50-55 KB/s. No surface or cave window was taken with the run file alone; the pair's overlay tick is 0.02-0.03 ms a frame |

`Frame (30 s)`, surface: 3.57-3.96 ms = waiting 0.01-0.05 + start to
Update 0.22-0.43 (a physics step in 18% of frames) + Update to LateUpdate
0.96 + to rendering 0.34 + cameras and OnGUI 2.15; cameras: MainCamNew
0.96-0.99, Sunshine Cascade Camera 0 0.44-0.45, AFSGrassDisplacementCameraTest
0.16-0.17 (+0.06-0.08 after), Camera_HUD 0.22-0.28, ActionIconCamera
0.19-0.23. Cave 2: 3.06 ms = 0.01 + 0.19 + 0.70 + 0.29 + 1.88; MainCamNew
0.91, Sunshine 0.51, ActionIconCamera 0.27, the grass camera 0.13 (+0.06).
The overlay's own tick: 0.02-0.03 ms a frame. Game profiler (272 hooked
script methods, surface): 0.89 ms/frame hooked, 884 calls a frame;
`SunshineCamera.OnPreCull` 0.28 ms, the rest each <= 0.05 ms.

**Hitches come from loads and streaming, not from steady play.** Frames of
25 ms or more seen in this session, all tied to a named cause: the capture
cutscene into Cave 2 (384 ms: `UnloadUnusedAssets` by
`PlayerStats.dragAwayCutScene`, 367 ms; 227 ms: `CaveProps_Streaming`
loading with the sweeps of `GreebleZonesManager.DelayedCleanUp` and
`SceneUnloadInCave.DelayedCleanUp` merged; 376 ms; GC x2 at 116 ms), a
teleport out of the cave (135, 76, 115, 113, 116 ms: the surface scenes
streaming back, GC x4 at ~115 ms), and the loads above. A forced GC costs
~115 ms at this heap (EXPO off). No stall-watch line (10 s) in any session.

**Where the main thread is in play (stack samples, 55 s surface / 50 s
Cave 2):** busy 96-97% of wall time (CPU-bound, as before); 51-52% of
samples in system calls from Unity's job scheduling (`JobQueue::ScheduleGroup`
/ `JobBatchDispatcher::KickJobs` -> a semaphore signal), Unity's own code
38-39%, JIT script code 6.9-8.3% (~0.3 ms/frame), mono.dll 1.3-1.5%.
Kernel time is 27-42% of the main thread's CPU time. **`Camera.main`**
(`FindMainCamera` -> `FindGameObjectsWithTag`) is 6.7% of samples on the
surface and 8.7% in the cave: ~0.25-0.29 ms a frame. 65 methods in
Assembly-CSharp read `Camera.main`; which ones run each frame is not
measured (per-frame candidates by IL: `LODSwitcher.NearestCameraPositionForLOD`
/ `ScreenPortion`, `AdvancedTerrainGrass.GrassManager.DrawGrass`,
`AfsGrassDisplacementController.Update`, `creatureVis.Update`,
`mutantVis.Update`, `DynamicShadowSettings.Update`, `CopyCam.Update`,
`TheForest.UI.VirtualCursor.LateUpdate`, `Ceto.Projection3d.UpdateProjection`).
Counted live (PR 64 round 10, 2026-12-17, a transpiler counter on every
Assembly-CSharp caller): at the start area, the cannibal family spot and
cave 6, **no game method reads `Camera.main` every frame** - 0.0 calls a
frame; `mutantVis.Update` about 0.01 a frame next to active cannibals,
the others 0. The readers return before the lookup, so live instance
counts (9 mutantVis, 99 animalController) say nothing about calls. A
once-a-frame cache gained 0-0.06 ms (noise), so the stack samples'
`FindMainCamera` time comes from elsewhere (another assembly, the
plugin or Unity itself: not traced; T-0798, dropped).
Other threads (surface): the render thread 33% of a core, one managed
thread 21% (34% in the cave; which one is not known - the game starts
managed threads in `WorkScheduler.OnEnable`, `AdvancedTerrainGrass.GrassManager.Init`,
`Pathfinding.PathProcessor`, `GraphUpdateProcessor`, `RVO.Simulator.Worker`,
`FocusLostAudio.OnEnable`, `Loom.RunAsync`), the NVIDIA driver thread 16%,
15 job workers ~7.6% each.

**Fewer cores, faster frames (live A/B, `SetProcessAffinityMask` on the
running game, 5 s windows, standing; EXPO off).** Unity 5.6 starts 15 job
workers on this 16-thread CPU, and waking them costs the main thread
kernel time:

| Affinity mask | Cores | Surface fps | Cave 2 fps |
|---|---|---|---|
| 0xFFFF (default) | 8 cores, 16 threads | 264-294 | 321-329 |
| 0x5555 | 8 cores, no SMT siblings | 298 | - |
| 0x0555 | 6 cores | 324 | - |
| 0x0155 | 5 cores | 357 | 422 |
| 0x0055 | 4 cores | 381-389 | 433 |
| 0x0015 | 3 cores | 412 | 442 |
| 0x0005 | 2 cores | 235 | - |
| 0x00FF | 4 cores with their siblings | 258 | - |
| 0x00AA / 0x5500 | 4 other logical cores | 370 / 356 | - |

So +30-40% fps at 3-4 physical cores here, and the main thread's kernel
time drops from 2.1-2.95 s to 1.0-1.3 s per 7 s. Measured standing only, on
one CPU (an X3D with 16 threads); not measured: sprinting through
streaming, fights, a 6- or 8-thread CPU, where fewer cores could cost.
State-neutral by construction (the OS's scheduling, nothing in the game is
touched), but the job count Unity picked at start stays 15.

**Seen on the way (the game's own exceptions, not ours):** the in-game
reload logs `KeyNotFoundException: A Pool with the name 'Trees' not found.
Pools=[]` and `GameObjects can not be made active when they are being
destroyed` (objects of the old world running during the swap); cave
streaming logs an `ArgumentOutOfRangeException` from a `List<GameObject>`
index. The problem reporter files them.

## The game's UI sounds (IL + bridge, 2026-12-22, T-1055)

`FMOD_StudioSystem.instance.PlayOneShot(string path, Vector3 position,
<parameters> null)` plays an event once through the game's own mix (what
`PlayBuildingComplete` calls, IL). `PlayerSfx.PlayEvent` (via
`LocalPlayer.Sfx`) also sends it to a multiplayer session and plays
nothing while the view is 0 or below. Measured live (length | loudest
rms): `event:/ui/ingame/ui_upgrade_success` 0.80 s | 0.074;
`event:/ui/ingame/ui_complete` 3.33 s | 0.361 (most of it in the first
0.7 s); `ui_find_body` 3.19 s; `ui_remove` 2.54 s; `pencil_tick` 1.14 s;
`event:/ui/menu/menu_select` does not exist. Notes:
`tasks/notes/pc-2026-12-22zb-tester2/run.md` and `pc-2026-12-22n-tester2/`
(tester notes branch `claude/project-thread-9kykfb`).

## How to extend this file

0. **Decompiled C#** (2026-10-03, the overnight sweep) - for reading whole
   behaviours, faster than `ilscan body`:
   `dotnet tool install ilspycmd --tool-path <scratch>/ilspy`, then
   `ilspycmd "<Managed>/Assembly-CSharp.dll" -r "<Managed>" -p -o <scratch>/src`
   (~3,700 files, a few minutes) and grep it. Never commit the output. Live
   UnityEvent wiring (who a trigger / button / sequence calls) is not in the
   code: read `<event>.m_PersistentCalls.m_Calls[i].m_Target` /
   `.m_MethodName` over the bridge.

1. **In-game dump (`F11`)** — reflection metadata: type names, field names and
   types, live values. The explorer's "Dump filtered" gives full method
   signatures for a subset. Lands in `<game root>/ForestOverlayDumps/`.

2. **`tools/ILScan`** — reads `Assembly-CSharp.dll` with Mono.Cecil offline and
   sees real IL, which the dump cannot:

   ```bash
   dotnet build tools/ILScan/ILScan.csproj -c Release
   dotnet tools/ILScan/bin/Release/net8.0/ilscan.dll writes "UnityEngine.Cursor"
   dotnet tools/ILScan/bin/Release/net8.0/ilscan.dll refs  "IsMouseLocked"
   dotnet tools/ILScan/bin/Release/net8.0/ilscan.dll body  "VirtualCursor::LateUpdate"
   dotnet tools/ILScan/bin/Release/net8.0/ilscan.dll type  "TheForest.Items.Item"
   ```

   `writes` is the one to reach for when the question is "what keeps changing
   this every frame". `strings` finds string literals — the only way to see
   `SendMessage("name")` / `StartCoroutine("name")` callers, which `refs`
   cannot:

   ```bash
   dotnet tools/ILScan/bin/Release/net8.0/ilscan.dll strings "pickupTimmyRoutine"
   ```
