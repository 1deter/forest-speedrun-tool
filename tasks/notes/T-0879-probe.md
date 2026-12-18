# T-0879 probe (v0.24.477 Dev, title screen, 2560x1664, 2026-12-17 ~18:30 UTC)
Raw results over the bridge (handles are valid for this launch). Options > CONTROLS then GAMEPLAY drawn by the overlay.
OPT = TitleSceneMain/TitleScreen/Menu/Panel - Options/Option Panel_Graphics(Clone)/Window/DynamicAspectRatioContainer

## 1. UILabels under 'Option - Crouch mode' (OPT/ControlSettings/Panel - Input/Option - Crouch mode)
Children: Label, Popup List (BoxCollider disabled, UIPopupList, ...) > PopupLabel, Fwd (UITexture disabled), Bwd (UITexture disabled), BG (UISprite disabled). Only two UILabels:
| handle | path under the row | enabled | active in hierarchy | text |
|---|---|---|---|---|
| #-185374 | Label | True | True | "CROUCH MODE" |
| #-185396 | Popup List/PopupLabel (UILabel + UiTranslationPopupLabel; alpha 1, depth 13, colour white) | True | True | "HOLD" |
No PopupLABEL_SWITCH exists under this row (nor under any Controls or Gameplay row).
Sprint row (same shape): Label #-185450 "SPRINT MODE" True; PopupLabel #-185472 "TOGGLE" True. Gamepad Rumble PopupLabel #-185548 "ON" True; Invert Mouse #-185624 True.

## 2. Every UILabel whose text is HOLD
Scanned 403 UILabels (the bridge `type UILabel` cap; all with a path in the nearest-first list). Exact "HOLD": only #-185396 (the Crouch row's PopupLabel above, enabled True, active True). Containing HOLD: #-186598 OPT/Keybinding/Panel - Mappings/Label - Selection Screen/Label 1 "OR HOLD DOWN TO USE MODIFIER KEYS" (inactive page, enabled True). The big HOLD / TOGGLE words next to the small one are the overlay's own IMGUI draw, not UILabels.
Full scan (handle, path, inactive, text, enabled): tasks/notes/T-0879-probe-labels.txt

## 3. PopupLABEL_SWITCH enabled, read a second apart
29 PopupLABEL_SWITCH objects exist, all on the Display and Graphics pages (Resolution, Preset, Eye Adaptation, V-Sync, Max Frame Rate, Fullscreen, Low Quality Physics, Antialiasing, Shadows, ...). They are enabled = False already while the overlay draws the rows (e.g. #-180402 Resolution "2560x1664" False at t0 and t+1 s, #-180724 V-Sync "OFF" False, #-180486 Preset "CUSTOM" False, #-180570 Eye Adaptation "DX11" False). They stay False (no flip back). Their sibling-less rows show no duplicate word.
The rows that overlap (Crouch / Sprint / Gamepad Rumble / Invert, GAMEPLAY rows) have only the plain PopupLabel (enabled True), which the overlay does not disable.

## 4. Same for the Gameplay page's Language row
OPT/GamePlay/Interface/Option - Language: Label #-185070 "LANGUAGE " True; Popup List #-185078 > PopupLabel #-185092 "ENGLISH" (UILabel + UiTranslationPopupLabel) enabled True, active True; at +1 s still True. No PopupLABEL_SWITCH in this row.
Other Gameplay rows: Show StealthMeter PopupLabel #-185016 "ON" True; Show Player Names #-184940 True.

## Extra: the fix works from the bridge
`set #-185396 UILabel.enabled false` (Crouch PopupLabel): the small HOLD disappears at once (shot s3-probe-crop / bridge s3-probe-controls-disabled); read at +1 s and +2 s it was still False: the game does not turn it back on by itself. Sprint's small TOGGLE stayed (not touched). Language PopupLabel set False: read at +1 s and +2 s False, then set back True. All set back to True before leaving.
