# Mouse sensitivity: what to read in the live game (T-2841, T-2842)

Research only: no plugin code changes. Any Dev build of main will do (commit 07d8d1be or later has the notes). Formula from IL: `docs/game-notes.md` *Mouse look: sensitivity to degrees*. Put every setting and Windows pointer option back at the end and say so. Write the numbers into this file, raw, and add a line to `docs/confirmed.md`.

## Part 1: the CONTROLS page's layout (for T-2841, needed first)

At the title and again in the pause menu, CONTROLS shown:

1. Every child under `ControlSettings` (and whatever holds the ALLOWED DEVICES heading and its rows), two levels deep: name, active, localPosition, components. Which object is the parent of `Option - Mouse X Sensitivity`, `Option - Mouse Y Sensitivity`, `Option - Mouse SMOOTHING` and the XINPUT row, and is ALLOWED DEVICES under the same parent or a sibling panel.
2. The row pitch: localPosition.y of each `Option - ...` row in order.
3. Each row's `UIKeyNavigation` (on the row's `Slider` or its buttons): `constraint`, `onUp`, `onDown`, `onLeft`, `onRight` (object names), for INVERT LOOK down to the XINPUT row.
4. The three sliders' name labels: the `Label` child's `UILabel.text`, and whether a `UiTranslationLabel` writes it back when the text is set from code (set it to `TEST`, wait 2 s, read it, put it back).
5. Try, with pictures: set `Option - Mouse Y Sensitivity` inactive (the whole row). Does anything else move, do the keys / a pad step from X to SMOOTHING or get stuck, is X still stored when dragged (`PlayerPreferences.MouseSensitivityX`), and does `MouseSensitivityY` keep its value. Then active again.
6. Try: with the Y row active, set its `UISlider.value` from code while the page shows: `PlayerPreferences.MouseSensitivityY` follows at once (T-0996 says a shown page stores; confirm for this row).
7. Try: move `Option - Mouse SMOOTHING`, the XINPUT row and everything of ALLOWED DEVICES down by one row pitch (localPosition.y). Picture. Do clicks, hover and keys still land on them, does anything snap back after 2 s, after a tab switch and back, after BACK and reopen. Put them back.

## Part 2: counts to degrees (for T-2842)

In play, look unlocked, standing still, nothing held, no menu.

1. Read `LocalPlayer.MainRotator` and `LocalPlayer.CamRotator`: `rotationSpeed`, `dampingTime`, `dampingOverride`, `rotationRange`; `PlayerPreferences.MouseSensitivityX`, `MouseSensitivityY`, `MouseSmoothing`, `MouseInvert`. Windows: pointer speed notch and "Enhance pointer precision" as found.
2. One move of 10 counts in X by real OS input (`scripts/sendinput.py`): what `TheForest.Utils.Input.GetAxis("Mouse X")` reads on the frame it arrives (the sum over the frames if it is split).
3. 1000 counts in X as 100 moves of 10, a frame or more apart; `MainRotator.targetAngles.y` (and the body's yaw) before and after, once it has settled. The same for Y, 300 counts, and `CamRotator.targetAngles.x` (keep inside the pitch range).
4. Step 3 again at sensitivity 0.1 and 0.5 on both sliders (set on the shown CONTROLS page). Expected if the IL reading holds: degrees = counts x k x (0.25 + 2.75 s) x rotationSpeed with one k.
5. Step 3 again at one sensitivity with: pointer speed two notches lower; two notches higher; "Enhance pointer precision" on (a fast move of 1000 counts in one go and a slow one in steps of 2); then back as found. We need to know whether any of these change the degrees.
6. Step 3 once more as one move of 1000 counts in a single call, and once at a capped 30 fps: the same degrees.
7. If it is a minute's work: the mouse's real path. Whether Rewired has its own mouse sensitivity (`ReInput.controllers.Mouse` / the player's `InputBehavior` mouse settings: `mouseXYAxisSensitivity`, `mouseXYAxisMode`, `mouseXYAxisDeltaCalc`), read only.
