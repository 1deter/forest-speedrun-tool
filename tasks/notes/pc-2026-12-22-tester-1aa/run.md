# PC tester "tester-1", part 43, 2026-12-22

Goes on from `pc-2026-12-22-tester-1z/run.md` (f678ba57e). Main install, Slot 1, 1920x1080 window, real mouse and keys.

Builds (Dev, no local change): 75855766 (claude/watch-walls-fix-1797967404, worktree `tester1-107`), v0.24.491 (`tester1-106`).

## T-1341, the short list (75855766)
The ON / OFF rows and the lists DO take the mouse in the pause menu; only the sliders do not. Part 42's "no row" came from what NGUI hovers (`HUD_Ngui` over every row, also here), not from clicks on these rows.

1. Pause menu, OPTIONS, DISPLAY, real clicks:

| Click | PlayerPreferences.VSync | MenuShield.Skipped | List open | Log |
|---|---|---|---|---|
| before | False | 0 | no | |
| V-SYNC, ON | True | 9 | no | `OptionMenus: Vsync -> ON (click)`, then once `MenuShield: the game's menus read no input while an overlay window is open (first time this launch).` |
| V-SYNC, OFF | False | 13 | no | `OptionMenus: Vsync -> OFF (click)` |
| RESOLUTION | False | 344 (counts on while the list is open) | yes, drawn under the row | none |

   Esc closed the list and stayed on the page. No entry of the list was picked. V-SYNC ended on OFF, as it was.
2. IL (ILScan, `Assembly-CSharp.dll`):
   - `NGUITools::CalculateRaycastDepth(go)`: a `UIWidget` on the object itself gives its `raycastDepth`. Else `GetComponentsInChildren<UIWidget>()` (inactive ones left out); none gives 0; else the smallest `raycastDepth` of those with `Behaviour.enabled`, starting from 2147483647. All children disabled = 2147483647.
   - `UICamera::Raycast(Vector3)`: per camera, by `eventType`. World_3D is one `Physics.Raycast`, no widget or depth check. UI_3D is `RaycastAll`; with more than one hit: a widget on the hit object must be `isVisible` (and pass `hitCheck`), without one the parent `UIRect.finalAlpha` must be at least 0.001; then the depth, and a hit with depth 2147483647 is left out (IL_02ca to IL_02d4). With exactly one hit there is no depth check.
   - `UIWidget::set_color`: does nothing when equal; else stores `mColor` and calls `Invalidate(alpha changed)`. It does not touch `enabled`.
   - `UIWidget::get_raycastDepth`: makes the panel if there is none; `mDepth + panel.depth * 1000`, or `mDepth` without a panel. No look at `enabled`, colour or alpha.
   - `UIWidget::get_isVisible`: by panel, by alpha, in front, `finalAlpha` above 0.001, and active and enabled.
3. `eventType` at the title: `World_3D` (the only `UICamera`, `TitleSceneMain/TitleScreen/Camera`). In the pause menu: `UI_3D` (`HudGui/PauseMenu/Camera`).

So the title has no depth check and hits the slider; the pause menu leaves it out, its child widgets being off. The rest of the list was not read, as the clicks worked.
