# I-1197 (questions 15, 16 of I-1196-questions.md, the house's size in T-2252.md)

2026-12-24, tester-2, copy 2, f3e457d8e Dev build, 1920x1080. Run `e2e-blueprints-103416`: a shelter built in the run, looked at from 5, 9, 20, 40 m, `ShowOverlayIcons` off.
Picture: `tasks/notes/shots/2026-12-24-i1197-house.jpg` (top the run, bottom the replay).

**Reproduced, and it is neither a SheenBillboard nor `ForestOverlay_PromptPicture`.** The house with an R over it is the game's **HUD card for turning a building's icon on or off**:
`HudGui/HUD_Ngui/Camera_HUD/AlwaysOnHud/Buildings/HomeWidget Horizontal` (NGUI; sprites 80x80 under `Grid/1 Yellow`). In the replay it is our card copy,
`ForestOverlay_Card<n>/ForestOverlay_CardCopy/Grid/1 Yellow`, with the key as `ForestOverlay_Key`.

| Yellow door, in pixels of the picture | Run | Replay, watcher's icons on | Replay, watcher's icons off |
|---|---|---|---|
| 5 m | 15 x 19 at 921, 565 | 21 x 25 at 921, 570 | the same |
| 9 m | 16 x 19 at 943, 567 | 21 x 25 at 944, 572 | 21 x 26, same place |
| 20, 40 m | no house | no house | no house (40 m not looked at) |

- **So our copy is drawn about 1.35 times as large and its door 5 pixels lower.** The size does not depend on the distance. The R looks as large as in the run.
- Read on both: sprite width and height 80, alpha 1, `lossyScale` 0.003 (three decimals, so a difference of a third may hide in it: read it finer). The game's card has local position z 3125.5 under its parent.
  **Not looked into:** where the 1.35 comes from (the card's own scale, or a scale it was easing to when it was copied).
- **15.** With `Thirst` 0.59 and no wound, just before / after a WATCH: health 100 / 100, thirst 0.59 / 0.59, food 0.3235 / 0.3229, armour 0 / 0, `BloodAmount` 0.097 / 0.084 (an old red fading on).
- **16.** The one yellow-door house up to 9 m is the card above; field of view 95 both times. The separate house icon over a building (T-1551) is a `GUITexture`, `pixelInset` 58 x 58, `Home_Outer` / `Home_Inner`.
- **T-2252's three:** there is one material `BillBoardDoorLockPickup` and one `BillBoardDoorLockSheen` (scale 1, `_SheenGlobals` 0.22, 2, 10, 0.8). They are the **lock at a door or gate** (texture `Lock`), not this house, and did not show here.
  So the test of `localScale` 0.5 and of the field of view 60 and 95 on them says nothing about the house: NOT DONE.
