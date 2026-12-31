# Mouse sensitivity: measured in the live game

The answers to `tasks/notes/mouse-sensitivity-measure.md` (branch claude/project-thread-d7nlc9, 8223c89ec), step by step; a file of its own so the two branches merge cleanly.

## Results, part 1 (tester-2, 2026-12-31, game copy 2, Dev build of main fd4320e04 = v0.24.539, 1920x1080 window)

Title and pause menu were each measured whole and are **the same** in every number below unless a line says otherwise. Overlay's own option rows were on (as runners have it). No real mouse, keyboard or pad was used: steps and hits were asked of the game's own code (`UIKeyNavigation.OnNavigate`, `UICamera.Raycast`). Pictures: `mouse-sensitivity-shots/`. Settings before and after: X 0.0721, Y 0.0658, smoothing 0, invert off.

**1. Parents.** `ControlSettings` holds two panels side by side. `Panel - Input` holds all eight rows (X, Y, SMOOTHING and XINPUT among them) and the INPUT heading. ALLOWED DEVICES (heading, ALL DEVICES tick, its label, the device list) is under the sibling `Panel - Devices`, a `UIPanel` of its own. Roots: title `TitleSceneMain/TitleScreen/Menu/Panel - Options/Option Panel_Graphics(Clone)/Window/DynamicAspectRatioContainer/ControlSettings`, pause `HudGui/PauseMenu/LeftScreenAnchor/Panel - Options/` + the same.

**2. Row pitch: not in the rows' localPosition.** Every `Option - ...` row stands at (0, -23, 0); the offset is in its children. By `Label` y: 225.65, 182.21, 138.72, 95.22, 51.7 (X), 7.39 (Y), -37.11 (SMOOTHING), -80.59 (XINPUT): steps 43.44, 43.49, 43.5, 43.52, 44.31, 44.5, 43.48, mean 43.75 (52.9 px at 1080). The slider bars do not follow their labels exactly: `Slider` y 51.6, 7.3, -33.9 (steps 44.3, 41.2). So move a whole row by its own localPosition.y (-23 + n x 43.75).

**3. Keys / pad (`UIKeyNavigation`, `constraint` Explicit everywhere, `onLeft` / `onRight` null everywhere).** `CanNavigateToWhenDisabled` True and `SkipToNextWhenDisabled` False on INVERT LOOK, X, Y, SMOOTHING, XINPUT (pause menu) and X and ALL DEVICES (title).

```
Invert Mouse/Popup List constraint=Explicit | onUp=Gamepad Rumble mode/Popup List | onDown=Mouse X Sensitivity/Slider | onLeft=null | onRight=null
Invert Mouse/Fwd constraint=Explicit | onUp=Gamepad Rumble mode/Popup List | onDown=Mouse X Sensitivity/Slider | onLeft=null | onRight=null
Invert Mouse/Bwd constraint=Explicit | onUp=Gamepad Rumble mode/Popup List | onDown=Mouse X Sensitivity/Slider | onLeft=null | onRight=null
Mouse X Sensitivity/Slider constraint=Explicit | onUp=Invert Mouse/Popup List | onDown=Mouse Y Sensitivity/Slider | onLeft=null | onRight=null
Mouse Y Sensitivity/Slider constraint=Explicit | onUp=Mouse X Sensitivity/Slider | onDown=Mouse SMOOTHING/Slider | onLeft=null | onRight=null
Mouse SMOOTHING/Slider constraint=Explicit | onUp=Mouse Y Sensitivity/Slider | onDown=Xinput/Popup List | onLeft=null | onRight=null
Xinput/Popup List constraint=Explicit | onUp=Mouse SMOOTHING/Slider | onDown=Panel - Devices/Checkbox  - all devices | onLeft=null | onRight=null
Xinput/Fwd constraint=Explicit | onUp=Mouse SMOOTHING/Slider | onDown=Panel - Devices/Checkbox  - all devices | onLeft=null | onRight=null
Xinput/Bwd constraint=Explicit | onUp=Mouse SMOOTHING/Slider | onDown=Panel - Devices/Checkbox  - all devices | onLeft=null | onRight=null
Panel - Devices/Checkbox  - all devices constraint=Explicit | onUp=Xinput/Popup List | onDown=Crouch mode/Popup List | onLeft=null | onRight=null
^Icons/Button - Back constraint=Explicit | onUp=^Window/DynamicAspectRatioContainer/Display/BasicSettings/Brightness Caves And Night/Slider | onDown=null | onLeft=null | onRight=null
```

(BACK's `onUp` in the pause menu is a `Slider` whose row was not read.)

**4. Labels.** `Label` text X SENSITIVITY / Y SENSITIVITY / MOUSE SMOOTHING, `UiTranslationLabel._key` X_SENSITIVITY / Y_SENSITIVITY / MOUSE_SMOOTHING. Set to `TEST` from code: still `TEST` after 2 s on all three; put back. Nothing writes it back while the page stands. Not tried: a language change, or whether a set text survives a page switch or reopen. The game's number labels (`Label (2)`) read "7 %", "7 %", "0 %".

**5. Y row off (`SetActive false` on the row).**
- Nothing else moves; it leaves a gap of one row.
- **Keys and pad get stuck there:** Down from X stays on X, Up from SMOOTHING stays on SMOOTHING. With `onDown` of X set to SMOOTHING's slider and `onUp` of SMOOTHING to X's (pause menu), the steps go X - SMOOTHING and back; both put back.
- X still stores: slider 0.2 -> `MouseSensitivityX` 0.2, Y kept 0.0658.
- Y's slider set to 0.3 while its row is off: `MouseSensitivityY` does not follow at once (0.0658). **The next change of X then stores it** (X 0.21 -> Y 0.3). So with the row off, writing Y's slider first and X's second stores both.
- On again: everything as before.

**6. Y set from code, row shown:** slider 0.3 -> `MouseSensitivityY` 0.3 by the next command, X unchanged. Confirmed for this row.

**7. SMOOTHING, XINPUT and `Panel - Devices` moved down 43.75** (rows to y -66.75, the panel -162.7 -> -206.45):
- Nothing snaps back: the same after 2 s, after GAMEPLAY and back, and after BACK and reopen. The move lives as long as that menu instance, so a build has to put it back itself.
- Our drawn sliders and options follow the moved rows (pictures).
- Key steps are unchanged: Y - SMOOTHING - XINPUT - ALL DEVICES.
- The game's own hit test follows: the ALL DEVICES tick is hit at its new place in both menus. For the option rows it says little, as our overlay owns their mouse: slider colliders are 0 wide, and in the pause menu no option row, moved or not, takes the game's hit test (the T-1341 effect).
- Real clicks, drags, hover and arrow keys on moved rows: at the end of part 2.
- All put back: (0, -23, 0), (0, -23, 0), (-974, -162.7, 0.01).

ALL DEVICES was ticked, so the device list was empty. Its rows would hang under `Panel - Devices/Available Devices/Table` and move with the panel; not seen.

**Every child, pause menu** (the title's has the same names; positions to three levels were read there too):

```
root HudGui/PauseMenu/LeftScreenAnchor/Panel - Options/Option Panel_Graphics(Clone)/Window/DynamicAspectRatioContainer/ControlSettings
name | active | localPosition | components (Transform left out)
ControlSettings | on | (794, -49.93, -12) | VRGameobjectSwitcherOLD
  Panel - Input | on | (0, 0, 0) | GamepadInputIconPosition
    Option - Crouch mode | on | (0, -23, 0) | 
      Label | on | (-968.33, 225.65, 0) | UILabel, UiTranslationLabel
      Popup List | on | (-554.07, 225.65, 0) | BoxCollider, UIPopupList, UIButtonColor, UIPlaySound, UIKeyNavigation
        PopupLabel | on | (0, 0, 0) | UILabel, UiTranslationPopupLabel
      Fwd | on | (-454.6, 225.76, -3.72) | UITexture, UIButton, BoxCollider, ToggleUIPopupListSelection, UIKeyNavigation, UIButtonColor
      Bwd | on | (-654.66, 225.76, -3.72) | UITexture, UIButton, BoxCollider, ToggleUIPopupListSelection, UIKeyNavigation, UIButtonColor, TweenColor
      BG | on | (-555, 225.72, 0.03) | UISprite, BoxCollider, UIButtonColor, TweenColor
    Option - Sprint mode | on | (0, -23, 0) | 
      Label | on | (-968.33, 182.21, 0) | UILabel, UiTranslationLabel
      Popup List | on | (-554.07, 182.09, 0) | BoxCollider, UIPopupList, UIButtonColor, UIPlaySound, UIKeyNavigation
        PopupLabel | on | (0, 0, 0) | UILabel, UiTranslationPopupLabel
      Fwd | on | (-454.6, 182.08, -3.72) | UITexture, UIButton, BoxCollider, ToggleUIPopupListSelection, UIKeyNavigation, UIButtonColor, TweenColor
      Bwd | on | (-654.66, 182.08, -3.72) | UITexture, UIButton, BoxCollider, ToggleUIPopupListSelection, UIKeyNavigation, UIButtonColor
      BG | on | (-555, 182.09, 0.03) | UISprite, BoxCollider, UIButtonColor
    Option - Gamepad Rumble mode | on | (0, -23, 0) | 
      Label | on | (-968.33, 138.72, 0) | UILabel, UiTranslationLabel
      Popup List | on | (-554.07, 137.9, 0) | BoxCollider, UIPopupList, UIButtonColor, UIPlaySound, UIKeyNavigation
        PopupLabel | on | (0, 0, 0) | UILabel, UiTranslationPopupLabel
      Fwd | on | (-454.6, 138.72, -3.72) | UITexture, UIButton, BoxCollider, ToggleUIPopupListSelection, UIKeyNavigation, UIButtonColor, TweenColor
      Bwd | on | (-654.66, 138.72, -3.72) | UITexture, UIButton, BoxCollider, ToggleUIPopupListSelection, UIKeyNavigation, UIButtonColor
      BG | on | (-555, 137.65, 0.03) | UISprite, BoxCollider, UIButtonColor
    Option - Invert Mouse | on | (0, -23, 0) | 
      Label | on | (-968.33, 95.22, 0) | UILabel, UiTranslationLabel
      Popup List | on | (-554.07, 95.06, 0) | BoxCollider, UIPopupList, UIButtonColor, UIPlaySound, UIKeyNavigation
        PopupLabel | on | (0, 0, 0) | UILabel, UiTranslationPopupLabel
      Fwd | on | (-454.6, 95.31, -3.72) | UITexture, UIButton, BoxCollider, ToggleUIPopupListSelection, UIKeyNavigation, UIButtonColor
      Bwd | on | (-654.66, 95.31, -3.72) | UITexture, UIButton, BoxCollider, ToggleUIPopupListSelection, UIKeyNavigation, UIButtonColor, TweenColor
      BG | on | (-555, 95.22, 0.03) | UISprite, BoxCollider, UIButtonColor
    Option - Mouse X Sensitivity | on | (0, -23, 0) | 
      Slider | on | (-671.3, 51.6, 0) | BoxCollider, UISlider, UIKeyNavigation, ActionTriggerEvent, EnableOnHoverProxy, UIButtonColor, UIEventListener
        Background | on | (0, 0, 0) | UISprite
        Foreground | on | (0, 0, 0) | UISprite
        Thumb | on | (14, 0, 0) | UISprite, BoxCollider, UIButtonColor, UIEventListener
      Label | on | (-968.33, 51.7, 0) | UILabel, UiTranslationLabel
      Label (2) | on | (-484.9, 50.5, 0) | UILabel, UiTranslationLabel, NumericOptionValueLabel
      BG | on | (-555, 51.61, 0.03) | UISprite, BoxCollider, UIButtonColor
    Option - Mouse Y Sensitivity | on | (0, -23, 0) | 
      Slider | on | (-671.3, 7.3, 0) | BoxCollider, UISlider, UIKeyNavigation, ActionTriggerEvent, EnableOnHoverProxy, UIButtonColor, UIEventListener
        Background | on | (0, 0, 0) | UISprite
        Foreground | on | (0, 0, 0) | UISprite
        Thumb | on | (13, 0, 0) | UISprite, BoxCollider, UIButtonColor, UIEventListener
      Label | on | (-968.33, 7.39, 0) | UILabel, UiTranslationLabel
      Label (2) | on | (-484.9, 6.7, 0) | UILabel, UiTranslationLabel, NumericOptionValueLabel
      BG | on | (-555, 8.2, 0.03) | UISprite, BoxCollider, UIButtonColor
    Option - Mouse SMOOTHING | on | (0, -23, 0) | 
      Slider | on | (-671.3, -33.9, 0) | BoxCollider, UISlider, UIKeyNavigation, ActionTriggerEvent, EnableOnHoverProxy, UIButtonColor, UIEventListener
        Background | on | (0, 0, 0) | UISprite
        Foreground | on | (0, 0, 0) | UISprite
        Thumb | on | (0, 0, 0) | UISprite, BoxCollider, UIButtonColor, UIEventListener
      Label (2) | on | (-484.9, -35.6, 0) | UILabel, UiTranslationLabel, NumericOptionValueLabel
      BG | on | (-555, -35.11, 0.03) | UISprite, BoxCollider, UIButtonColor
      Label | on | (-968.33, -37.11, 0) | UILabel, UiTranslationLabel
    Option - Xinput | on | (0, -23, 0) | 
      Label | on | (-968.33, -80.59, 0) | UILabel, UiTranslationLabel
      Popup List | on | (-554.07, -78.9, 0) | BoxCollider, UIPopupList, UIButtonColor, UIPlaySound, UIKeyNavigation
        PopupLabel | on | (0, 0, 0) | UILabel, UiTranslationPopupLabel
      Fwd | on | (-454.6, -78.8, -3.72) | UITexture, UIButton, BoxCollider, ToggleUIPopupListSelection, UIKeyNavigation, UIButtonColor, TweenColor
      Bwd | on | (-654.66, -78.8, -3.72) | UITexture, UIButton, BoxCollider, ToggleUIPopupListSelection, UIKeyNavigation, UIButtonColor
      BG | on | (-555, -78.84, 0.03) | UISprite, BoxCollider, UIButtonColor
    Label - Title Input | on | (-968.3, 262.8, 0) | UILabel, UiTranslationLabel
  Panel - Devices | on | (-974, -162.7, 0.01) | UIPanel, InputDeviceManager, GamepadInputIconPosition
    Available Devices | on | (27.2, -63.9, 0) | 
      Prefabs | off | (0, 0, 0) | 
        InputDeviceRow | on | (-0.7, -116.6, 0) | InputDeviceRow, UIWidget
      Table | on | (0, 0, 0) | UITable
    Checkbox  - all devices | on | (25.68, -60.2, 3.36) | 
      Animation | on | (0, 0, 0) | 
        Checkmark | on | (0, 0, 0) | Animation, ActiveAnimation
        SlicedSprite | on | (0, 0, 0) | UISprite
    Label - all devices | on | (62, -61.1, 0) | UILabel, UiTranslationLabel
    Label - Allowed Devices | on | (5.7, -17.2, 0) | UILabel, UiTranslationLabel
  Button - Display | on | (-972, 323, 0) | BoxCollider, UIPlaySound, UIButton, UIWidget, UIButtonActivateN
    DISPLAY | on | (0, 0, 0) | UILabel, UiTranslationLabel
  Button - GRAPHICS | on | (-792, 323, 0) | BoxCollider, UIPlaySound, UIButton, UIWidget, UIButtonActivateN
    GRAPHICS | on | (0, 0, 0) | UILabel, UiTranslationLabel
  Button - GamePlay | on | (-584, 323, 0) | BoxCollider, UIPlaySound, UIButton, UIWidget, UIButtonActivateN
    GAMEPLAY | on | (0, 0, 0) | UILabel, UiTranslationLabel
  Button - Control settings | on | (-364, 323, 0) | BoxCollider, UIPlaySound, UIButton, UIWidget, UIButtonActivateN
    CONTROLS | on | (2, 0, 0) | UILabel, UiTranslationLabel
  Button - Keybinding | on | (-146, 323, 0) | BoxCollider, UIPlaySound, UIButton, UIWidget, UIButtonActivateN
    KEYBINDING | on | (2, 0, 0) | UILabel, UiTranslationLabel
  Button - VR | off | (-138, 323, 0) | BoxCollider, UIPlaySound, UIButton, UIWidget, UIButtonActivateN
    VR | on | (2, 0, 0) | UILabel, UiTranslationLabel
  Gamepad nav | on | (-523, 323, 0) | ActionTriggerEvent, ActionTriggerEvent
```

## Results, part 2: counts to degrees (tester-2, 2026-12-31, game copy 2, Dev build of main fd4320e04 = v0.24.539, 1920x1080 window)

Real Windows input (`SendInput`, relative moves), standing still in slot 5, smoothing 0. Every line as read: `mouse-sensitivity-raw.txt`.

**The formula from IL holds exactly: degrees = counts x 0.05 x (0.25 + 2.75 s) x `rotationSpeed`** (5 for X, 4 for Y). `s` is the stored setting, 0 to 1. Counts for a full turn in X: 1440 / (0.25 + 2.75 s).

| Setting | X, degrees per count | X, 1000 counts | Y, degrees per count | Y, 300 counts | Counts for 360 in X |
|---|---|---|---|---|---|
| as found, X 0.0721, Y 0.0658 | 0.11207 | 112.07 | 0.0862 | 25.86 | 3212 |
| 0.1 | 0.13125 | 131.25 | 0.105 | 31.5 | 2743 |
| 0.5 | 0.40625 | 406.25 (measured with 400: 162.5) | 0.325 | 97.5 (measured with 100: 32.5) | 886 |

- At 0.5, `targetAngles.y` wraps at 360 (1000 counts read 46.25) and the pitch stops at 72.5 (300 counts), so 400 and 100 counts were used there.
- The same both ways (+ and -). `targetAngles`, the body's yaw and the camera's pitch agree. The mouse down turns `targetAngles.x` negative and the camera's own angle positive.
- **2. One move of 10 counts** (5 fps, frame by frame): `TheForest.Utils.Input.GetAxis("Mouse X")` reads 0.5 on one frame and 0 on the others, `Mouse Y` -0.5 for a move down. `UnityEngine.Input.GetAxisRaw("Mouse X")` reads 0.5 too. So 0.05 per count, already in Unity's axis.
- **6.** 1000 counts in one call, and 30 fps: the same degrees to four decimals.
- The 0.1 and 0.5 were set in `PlayerPreferences` from code, not on the CONTROLS page (part 1, 6 has the page storing there).

**5. Windows' pointer settings do not change the turn.** Changed for the session only (`SystemParametersInfo`, nothing written to the profile), no prompt. The cursor column is the check that the change took: 200 counts with the overlay open.

| Windows | 1000 counts, X (10s, 2s, one call) | 300 counts, Y | Cursor for 200 counts: by 20 / by 2 / one call |
|---|---|---|---|
| as found: speed 10, precision off | 112.07 | 25.86 | 300 / 300 / 300 px |
| speed 6 (two notches lower) | 112.07 | 25.86 | 150 / 150 / 150 |
| speed 14 (two notches higher) | 112.07 | 25.86 | 600 / 600 / 600 |
| speed 10, "Enhance pointer precision" on | 112.07 | 25.86 | 473 / 192 / 515 |
| back as found | 112.07 | 25.86 | 300 / 300 / 300 |

Limit: the counts came from `SendInput`, not from a mouse in a hand; what a mouse's own driver does to its counts before Windows is not covered.

**Part 1, 7, the rest: real mouse and keys, pause menu**, SMOOTHING, XINPUT and `Panel - Devices` 43.75 down (52.5 px):

- Hover: SMOOTHING's handle, XINPUT's OFF and the ALL DEVICES box light up at the new place; SMOOTHING's old place does nothing.
- Click: SMOOTHING's bar in the middle stores 0.4986, XINPUT OFF and ON switch, ALL DEVICES goes off and on. A click on SMOOTHING's or ALL DEVICES' old place changes nothing.
- Drag: SMOOTHING from the middle to a fifth stores 0.1977, past the left end 0.
- With ALL DEVICES off no device row was listed (picture after 0.8 s), so how its rows stand when moved is still not seen.
- **Arrow keys do nothing on this page, moved or in place:** after a click on SMOOTHING and with the pointer away, Left / Right change no value and Up / Down move no selection (`controllerNavigationObject` stays, `currentScheme` stays Mouse). The keys do reach the game (`UnityEngine.Input.GetKey` True in the pause menu), so this is not the move's doing. A gamepad was not tried.
- The title's CONTROLS page was not played with the real mouse, only the pause menu's.

Pictures: `mouse-sensitivity-shots/real-mouse-smoothing-moved.jpg`, `real-mouse-xinput-devices-moved.jpg`, `arrow-keys-moved-and-in-place.jpg`.

**Put back and read again:** X 0.0721, Y 0.0658, smoothing 0, invert off, XINPUT on, ALL DEVICES on, no frame cap; pointer speed 10, precision off; the three rows at their places.

## Part 2: what was read before it, without the mouse (tester-2, 2026-12-31)

Read in the pause menu (steps 1 and 7):

| What | Value |
|---|---|
| `MainRotator.rotationSpeed` / `dampingTime` / `dampingOverride` / `rotationRange` | 5 / 0.01 / 0 / (0, 999) |
| `CamRotator.rotationSpeed` / `dampingTime` / `dampingOverride` / `rotationRange` | **4** / 0.01 / 0 / (145, 0) |
| `MouseSensitivityX` / `Y` / `MouseSmoothing` / `MouseInvert` | 0.0721 / 0.0658 / 0 / False |
| Windows pointer speed; "Enhance pointer precision" | 10 (the middle notch); off (0, 0, 0). As found, not changed |
| Rewired (1.1.10.0.U5) `InputBehavior` "Default", the project's only one | `mouseXYAxisSensitivity` **0.1**, `mouseXYAxisMode` MouseAxis, `mouseXYAxisDeltaCalc` Normal |
| Rewired's mouse source | `UnityUnifiedMouseSource`, `inputSource` UnityKeyboardAndMouse |
| Frame cap | `MaxFrameRate` -1 |

So Rewired has a sensitivity of its own (0.1), and the names say it takes the mouse from Unity's input, not from a raw input path of its own. The behaviour was read from Rewired's `UserData`; the running player's own copy (`mapping.GetInputBehavior 0 0`) was not opened. X and Y turn at different speeds at the same setting (5 against 4, measured above).

Scripts used, on the PC: `C:\ForestCopies\t2841` (`b.py` drives copy 2 over the bridge; `lib.py`, `nav.py`, `exp.py`, `hits.py`, `lay2.py` are part 1). They name this session's worktree in `b.py`'s first lines.
