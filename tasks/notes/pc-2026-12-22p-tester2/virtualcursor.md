# `TheForest.UI.VirtualCursor::LateUpdate` (IL, game copy 2, 2026-12-22)

Full body: `virtualcursor-il.txt`. View numbers read live from the enum: World 2, Inventory 3, ClosingInventory 4, Book 5, Pause 6.
`CursorLockMode`: None 0, Locked 1.

| When | `Cursor.lockState` / `visible` | IL |
|---|---|---|
| `Input.IsMouseLocked` true | Locked, hidden, each only when it is not so already; `_active` false, `HudGui.MouseSprite` off | 000c-0078 |
| not locked, view **Inventory or Book** (or a gamepad), HudGui and an enabled inventory there | `UseVirtualPosition` true. **Only when `_active` is false or `Cursor.visible` is true:** Locked (0187), hidden (018d), `MouseSprite` on, `_active` true, `_position` taken from Rewired's mouse. Else no write | 007d-01a9 |
| not locked, any other view, gamepad | None, hidden | 0436-0482 |
| not locked, any other view, mouse | None, **visible**, every frame (0493 / 04cb) | 0487-04d1 |

So in Inventory and Book the game **locks** the real cursor although `IsMouseLocked` is false, and draws its own sprite.
It is not written every frame: the trigger is `!_active || Cursor.visible`. Whatever shows the cursor (`visible = true`) gets it locked and
hidden again at the next LateUpdate. Setting only `lockState = None` while the cursor stays hidden is **not** undone by this method.
A locked cursor sits at the window's centre, which would explain an overlay that takes no clicks: from the IL, not proved in game.
Other writers of `lockState` in the game's assembly: `UICamera.set_currentKey`; the rest are VR or sample classes.
