# PC tester-2, 2026-12-23 23:10 to 23:30 UTC, T-1551 and T-1670 on 4ebaf8157 (Dev), copy 2, slot 5

Build id 12345678, saves folder 0, uploads off, speedrun.com key and site token empty, `RecordActors = true`, 1920x1080. Tester-1's game was open beside it.
Pictures: run left, replay right in each pair. New ids (not filed in the task file yet): I-0870 to I-0874.

## T-1670, the four reads (paused with Esc, then OPTIONS)
1. CONTINUE and `Panel - Main/Title_Classic`: `isVisible` true, `finalAlpha` 1.000. `finalAlpha` is a field, on widgets and on `UIPanel`. On DISPLAY the four `Slider/Background` are on, not visible, alpha 0; tabs not lit 0.859.
2. Panel depths: PauseMenu 4, Panel - Main 3, Panel - Cursor 9, `Option Panel_Graphics(Clone)` 10 (sortingOrder 1), its `Panel` 1 (the black backing). Off: Save Slot Selection Screen 51, Slots 5, each slot's Panel 8, Confirm 101. `PauseMenu/Camera`: depth 99, Depth, mask 0x800100, perspective, on; also on: CameraGhostTint (100, 0x2), IconCam Pause (100, 0x100).
3. No `Blur` field in `HudGui`. `LocalPlayer.PauseMenuBlur` and `.PauseMenuBlurPsCam` (static, IL of `HudGui.TogglePauseMenu`); in the scene two `Blur`, on `MainCamNew` and its child `ParticleCam`, both on while paused. `Replay pause menu: ready, 1 blur(s)`: the second is missed. The replay switches the one on MainCamNew, so that is its camera.
4. The system's cursor is a white pointing hand (`VirtualCursor.Awake`: `Cursor.SetCursor(_mouseIcon = NewHUD_pointhand)`), 32 px, hotspot 5,3; read from Windows with the main install in front. `HudGui.MouseSprite` is off, below it Texture Hand, InventoryInner, InventoryOuter, InventoryArrowOnly.

## T-1670, the WATCH
| What | Result |
|---|---|
| Title, backing, entries, OVERLAY, their size, place and order; a lit entry (EXIT TO MAIN MENU, `UIButton.OnHover`) | **PASS** by eye |
| OPTIONS, the three changed: V-SYNC off to ON, FIELD OF VIEW 95 to 74, DRAW DISTANCE medium to LOW | **PASS**, in the game's look, value and bar as the runner's (`options-values.jpg`) |
| Slider with its number | FIELD OF VIEW yes; **CONTRAST (30), WORLD AND DAY, CAVES AND NIGHT: the bar is right, no number** (I-0871) |
| WINDOW MODE | shows OFF where the runner saw WINDOWED, the game's own word (I-0872) |
| **WATCH as the first thing after a load, own menu never opened** | **FAIL** (I-0870): menu there, but OPTIONS is not: only the blurred world and the cursor (`after-load-no-options.jpg`, row 1 and 2). `card 91 with 7 piece(s), 108 not in the game`, `the pause menu's options pages were not found.` |
| No blur after ESC out of the replay while the runner's menu is up | **PASS** for MainCamNew and ParticleCam; own Esc menu then opens and blurs, closes and is sharp |
| Third person, free camera | **PASS**: no menu, no blur; back in first person it is there |
| Replay over the menu | the replay's yellow route lines are drawn over the black backing and the blur (I-0873) |
| Hitch at the start | 705 ms with options pages in the run (two starts of the same run, the same number, beside another game; not split into parts). None logged for the short run in either WATCH |
| Blur's ParticleCam, cursor's picture | known, fixed in the next build |

**Cause of I-0870 (IL and code):** `OptionMenuLoader._optionMenuPrefab` is a `Transform`; `Game/UiStage.Whole` reads it `as GameObject`, which is null every time. So "were not found" is in the log of every WATCH, and the pages only show when the watcher's own OPTIONS was opened before in that load. `Transform` to `.gameObject` should do it; not tried.

**NOT TESTED:** the tabs GAMEPLAY, CONTROLS, KEY BINDING (my clicks after GRAPHICS did not switch the page, in the run either), mouse hover with the real cursor and the cursor's place, F2, sliding between the pages at 1x and slowly, own sound and settings, an older run, frame time, file size.

## T-1551, the icons (`icons-and-options.jpg`)
| Step | Result |
|---|---|
| 1, 2 hammer of a blueprint, house at 5, 9, 15, 40 m, standing turns to 40, 90, 180, 320 degrees and two looks in a turning view | **PASS**: same icons, place, size, colour and brightness (looked at closely: 90 degrees, 40 m, a hammer, 30 and 120 m), each once; also those of older buildings of the world |
| 1 colour changed with Rotate | **NOT TESTED**: the run recorded 2 looks only (house, hammer), so the press did not change it |
| 3 a second hut, 18 to 120 m away, and back | the replay shows what the run showed; **the runner's icons never became one**, so a group and its slide are **NOT TESTED** |
| 4 inside the trigger, bag, book, Esc menu | **PASS**: off and on as in the run; jumps right at once |
| 5 third person, free camera | seen without icons of the run; the watcher's own after ESC **PASS** |
| 6 own Esc menu during the replay, 7 SHOW OVERLAY ICONS off, 8 a world without a building, 9 other window size, flag, 10 | **NOT TESTED** (10 waits for one game alone) |

WATCH right after a load, with buildings in the world: 12 icons ready, 0 not in the game. No `Replay icons:` warning, no `playFMODEvent` exception, no I-0667.

I-0874: `[Error] Can't remove UIPanel (Script) because UIScrollView (Script) depends on it`, once at each of three WATCH starts; no effect seen.

## Not started
**T-1770 on 35bcedacd (all five), T-1588 steps 8 by eye, 11, 16, 14, 18 after a load on 4f14356a9.** Stopped by the context cap.

## For the next session
- **Starting copy 2 without Steam:** `game launch` at 23:14 gave `SteamManager.Initialized` false, 12345678 and folder 0 by itself, though Steam was running (tester-1's game too). Check with `call static:TheForest.Utils.SaveSlotUtils GetUserPath`, which must end in `/0/`. `SaveSlotUtils.UserId` is what decides the folder and has a setter (not tried).
- `game-copy.py off` was run in elegant-blackwell-12a766 (its session is over) and here, so `use C:\ForestCopies\2 --slot 5` works again. Then `python -c` with `e2e.ensure_cli()` once, or `cl.py` finds no server.
- Tools: `C:\ForestCopies\t51\tools` (put your checkout's path in `g.py`): `cl.py launch|close`, `ld.py` loads slot 5 only from folder 0, `sg.py` + `sgw.py` the big run and its WATCH, `op.py` / `op2.py` the options with / without a load (25 s), `pic.py` crops. Don't run two of them at once: replies mix (a WATCH ended by that here).
- NGUI menus over the bridge: `call "HudGui/PauseMenu/Panel - Main/Button - Options" GameObject.SendMessage OnClick`, `UIButton.OnHover true`.
- The run files are kept in `C:\ForestCopies\t51\runs`.

## End
Game closed, lock free. Saves of both folders equal the start (compared by bytes), copy 2's config and runs too; the Dev build of 4ebaf8157 stays in it. Registry: only the game's two session timers differ (options I changed were put back before leaving the page).
