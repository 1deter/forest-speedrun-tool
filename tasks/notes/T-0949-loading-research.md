# T-0949 research: the game's two loading screens, their assets, and input under the cover (forest-researcher, PC, 2026-12-19)

Research only, no fix. For PR 84 (the new-game start's cover should look like the game's loading screen). T-0949 lives on PR 84's branch; this note is its research record.

Build: Dev v0.24.481 from origin/main 43c69d1a (run b95473a3..., practice 58be0034...; second launch with a local, never committed probe `RenderProbe.TexturesNamed`: run a0694e43..., practice 142263c8...). The updater swapped nothing (hashes checked after both launches). Window 2560x1664 borderless (the install's `BorderlessWindowed`; `Screen.SetResolution 1920 1080` is put back within 1 s by the title's options), so every rect below is converted to 1920x1080: both UI roots are `Constrained`, `fitHeight` only, so px(1080) = (px - 1280) x 1080 / 1664 + 960 across and px x 1080 / 1664 down. The model was checked against live `worldCorners` -> `Camera.WorldToScreenPoint` (the yellow texture at P = 1: 963.9-1594.7 x 706.5-958.1 at 2560x1664 = 754.8-1164.2 x 458.5-621.8 at 1080p; the model says 754.9-1165.1 x 458.7-621.3) and against the shots. Shots are in the game's bridge folder (names given). Keys were real keys (SendInput scan codes to the focused game window, key repeat for holds), not the bridge's injection.

## Short answers

1. Two screens, the same logo block in both. Title: `TitleSceneMain/Loading` (logo + LOADING + a hint on a brush splash). In game: `HudGui/HUD_Ngui/LoadCam` (in a new game the logo only: its `LoadingHolder` is off). Trees and rects below.
2. Textures: `Loading_Progress` 409x169 RGBA32 (the yellow fill), `Loading_Logo_Full white` 369x160 RGBA32 (the logo, used as a panel clip mask, not drawn as a widget), `Hint_Splash` 512x119 RGBA32 (title only), atlas `Hud` sprite `FlatWhite` (black backdrop, grey logo backing). Labels: Montserrat-Medium, white.
3. The sweep is not a fill amount, a shader property or an animation. `TheForest.UI.LoadingProgress.Update` moves the yellow `Sprite - Progress` UITexture from local x -520 to 0 inside a `UIPanel` clipped by the logo texture (`Clipping.TextureMask`); behind it a grey sprite shows the unlit logo. It follows the static `LoadingProgress.Progress` (0..1), which the load writes: 0..0.5 on the title screen (`AsyncOperation.progress x 0.5`), 0.6..1 in game (`LoadSave.SetStartSequenceStep`). "Only the F lit" is Progress 0: the screen's first frame. Fully revealed: the whole THE FOREST logo in yellow (shot `t0949-05-ingame-full-message`).
4. `Resources.FindObjectsOfTypeAll(typeof(Texture2D))` by name: at the title all of `Loading_Progress`, `Loading_Logo_Full white`, `Hint_Splash`, `CoopLoaderTexture`; in game (title scene unloaded) `Loading_Progress` and `Loading_Logo_Full white` are still there, the same objects (same instance ids), because HudGui's LoadCam uses them; **`Hint_Splash` is gone in game**. Font `Montserrat-Medium` is loaded in both.
5. Shots: title screen at its fullest (logo 45% lit, LOADING, hint) `v3-008`; first frame `v3-000`; in game during a real load `v3-016` (92%); in game forced to 100% `t0949-04-ingame-full` (logo only) and `t0949-05-ingame-full-message` (with LOADING).
6. No. In vanilla the title's loading screen is on screen in the first frame after the New Game click (t+0.03 s, mean brightness 2.6 of 255) and never black. The whole vanilla load is about 4.4 s here: title screen 0-2.8 s, in-game screen 2.8-3.7 s, black 3.75-4.4 s, then the plane fades in over ~2 s. The screen is dim by design: its brightest frame has a mean of 3.5 of 255.
7. The game's loading path holds no input state. `Input.SetState(Locked, true)` has one caller in the whole game (the Timmy pickup). During both loading screens, the plane and the wake-up the state is `World` (the Default Rewired map on); what stops input is the player's components being off. `Locked` disables every Rewired map category, and live it blocks W, Run, Esc, Tab, Space and C; the cover could use it (details below).
8. Vanilla plane and wake-up: Esc, Tab, W, C, Shift do nothing; Space skips the plane. **But Esc during the in-game loading screen opens the pause menu behind the loading screen, in vanilla too, and the load hangs** (timeScale 0). Under the plugin's cover the same Esc hangs the start on a black screen (one start took 41.2 s to control, another Esc resumed it). W, C, Shift, Space, Tab under the cover change nothing before control; a key still held at control acts from the first frame (W walks at once), as in vanilla.

## 1-2. The title's loading screen: `TitleSceneMain/Loading` (inactive until New Game)

`LoadAsync` (`_levelName` "ForestMain_v08", `showGUI` true, `delayForCleanup` false, `Menu` = TitleSceneMain) + `UiTranslationNode`. `LoadAsync.Start` (IL): `LoadingProgress.ResetVisuals()`, `Input.LockMouse()`, unparents itself, destroys `Menu` (the whole title menu) and `Scenery`, starts `LoadLevelWithProgress`; that makes it `DontDestroyOnLoad`, runs `SceneManager.LoadSceneAsync`, writes `Progress = async.progress x 0.5` each frame, then 0.5 and destroys itself when the scene is active.

UI root `Loading/TitleScreen`: `UIRoot` Constrained, manualHeight 800, fitHeight only (scale 2/800), `UIPanel` depth 0. Its camera `Loading/TitleScreen/Camera` is **perspective**, fov 60, depth 10, clear Color black, culling mask everything, at local z -700; the widgets sit at two depths, so 1 UI unit = 1.336 px at 1080p for the holder (700 away) and 0.7195 px for the logo block (1300 away).

| Path under `TitleSceneMain/Loading` | Widget | What | Rect at 1920x1080 (x, y from top-left) |
|---|---|---|---|
| `Main Camera` | Camera (GUILayer, FlareLayer, AudioListener) | depth 6, clear black | - |
| `TitleScreen/Camera` | Camera + UICamera | above | full screen |
| `TitleScreen/Background` (inactive) | UISprite | atlas `Hud` / `FlatWhite` 7400x4880, black a 0.98 | not shown |
| `TitleScreen/LoadingProgress` | `LoadingProgress` (`_progressBar` = Sprite - Progress, `_from` (-520, 0, 0.1), `_to` (0, 0, 0.1)) | local z 600 | - |
| `.../LoadingProgress/Sprite` | UISprite | `Hud` / `FlatWhite` 8000x4000, black, depth -3, local z -179: the black backdrop | covers the screen |
| `.../LoadingProgress/Panel - Mask` | UIPanel | depth 52, `Clipping.TextureMask`, `clipTexture` `Loading_Logo_Full white` (369x160), clip region 536x226, softness 4,4 | 767-1153, 459-621 (386 x 163 px): the logo |
| `.../Panel - Mask/Sprite - Backing` | UISprite | `Hud` / `FlatWhite` 600x300, grey (0.133), depth 0: the unlit logo | 744-1176, 432-648, clipped to the logo |
| `.../Panel - Mask/Sprite - Progress` | UITexture | `Loading_Progress` (409x169), widget 570x226, colour (0.898, 0.773, 0.004), shader `Unlit/Transparent Colored`, depth 0 | 410 x 163 px; at P 1: 755-1165, 459-621; at P 0: 381-791 (covers the logo's left 24 px: the F's stem) |
| `TitleScreen/LoadingHolder/LOADING` | UILabel + TweenAlpha + UiTranslationLabel | "LOADING" (key LOADING), Montserrat-Medium (dynamic TTF) size 34, object scale 0.5, white, pivot Top, 162x34; TweenAlpha 1 -> 0.078, 1 s, Loop, ignoreTimeScale: it pulses | 906-1014, 678-701 |
| `TitleScreen/LoadingHolder/Hint` | UILabel + UiTranslationLabel + `HintText` | Montserrat-Medium 19, white, pivot Top, resizes to the text; `HintText.Awake` picks `texts[Random.Range(0, 10)]` of 11 (the last, "FIND A POT TO BOIL WATER", is never picked), translated by key `HINT_n` | centred on x 960, y 901-928; width by text |
| `TitleScreen/LoadingHolder/Texture` | UITexture | `Hint_Splash` (512x119), widget 490x105, object scale (-1.55, 1.32): mirrored; colour grey (0.206) alpha 0.284, depth -1: the brush stroke under the hint | 453-1467, 816-1001 |
| `TitleScreen/LoadingHolder/Label` (inactive) | UILabel | "THE FOLLOWING IS AN IN DEVELOPMENT ALPHA BUILD.", Montserrat-Regular 12 | not shown |
| `LoadIcon` (inactive) | `LoadIcon` | `texture_Loader` = `CoopLoaderTexture` (128x128 DXT5) | not shown |

The 11 hints: COVER YOURSELF IN MUD TO HIDE FROM ENEMIES / BEING COLD WILL DRAIN YOUR ENERGY / KEEP YOUR ENERGY UP BY EATING REGULARLY / YOU CAN REGAIN ENERGY BY RESTING ON BENCH / EXPLOSIVES AND MOLOTOVS ARE EFFECTIVE AGAINST MOST ENEMIES / TRY UPGRADING YOUR WEAPONS / YOU CAN MAKE ARMOR OUT OF LIZARD SKIN / LIT EFFIGIES WILL SCARE ENEMIES AWAY FROM YOUR CAMP / HIDE IN BUSHES TO ESCAPE FROM ENEMIES / BUILD A SHELTER TO SAVE YOUR GAME / FIND A POT TO BOIL WATER (each prefixed "HINT: ").

`TitleSceneMain/LoadingCoOP` is a second `LoadAsync` with its own `TitleScreen/LoadingHolder` (LOADING, Label), not looked at further.

## 1-2. The in-game loading screen: `HudGui/HUD_Ngui/LoadCam` (`HudGui.Loading._cam`)

`HUD_Ngui`: `UIRoot` Constrained, manualHeight 720, fitHeight only. `LoadCam`: Camera, perspective fov 60, depth 100, clearFlags Depth, culling mask -2147483392 (layer 8 HUD + layer 31), at local (0, -1200, 0). `LoadSave.Activation` turns it on and off.

| Path under `HudGui/HUD_Ngui/LoadCam` | Widget | What | Rect at 1920x1080 |
|---|---|---|---|
| `LoadingProgress` | `LoadingProgress` (same `_from` / `_to`) | local (0, 0, 1300) | - |
| `LoadingProgress/Sprite` | UISprite | `Hud` / `FlatWhite` 8000x4000 black, depth -3, z -179 | covers the screen |
| `LoadingProgress/Panel - Mask` | UIPanel | depth 52, TextureMask `Loading_Logo_Full white`, 536x226, softness 4,4 | 767-1153, 459-621 (same as the title's) |
| `.../Sprite - Backing` | UISprite | `FlatWhite` 600x300 grey (0.133) | as the title's |
| `.../Sprite - Progress` | UITexture | `Loading_Progress`, 570x226, colour (0.898, 0.773, 0.004) | as the title's |
| `LoadingHolder` (`HudGui.Loading._message`; **inactive in a new game**) | - | local (0, -49, 700) | - |
| `LoadingHolder/LOADING` | UILabel + TweenAlpha + UiTranslationLabel | "LOADING", Montserrat-Medium 34, scale 0.5, white, local (0, -55, 0) | 906-1014, 679-702 when shown |
| `LoadingHolder/Label` (inactive) | UILabel | the alpha build line, Montserrat-Regular 50 | not shown |
| `LoadingHolder/LoadIcon` (inactive) | `LoadIcon` | `CoopLoaderTexture` | not shown |
| `Background` (inactive) | UISprite | `FlatWhite` 7400x4880, (0.051) | not shown |

No hint and no `Hint_Splash` here. `_message` is read by `LoadSave.Awake` and `CaveTriggers.CaveDoorRoutine` (IL refs; bodies not read): in a new game it stayed off in every frame.

## 3. The sweep

`TheForest.UI.LoadingProgress` (IL `Update`, `Awake`): static `Progress` (clamped 0..1), static `_forceReset` (set by `ResetVisuals()`, zeroes everything on the next Update). Each Update: `_alpha += Time.fixedDeltaTime x 3`; shown = `Lerp(_lastProgressStep, Progress, _alpha)`; when `LevelSerializer.LevelLoadingOperation` is not null, `Progress` = its progress x 0.5; a new target restarts the ease from the shown value; `_progressBar.localPosition = Vector3.Lerp(_from, _to, shown)`. So the shown value eases over about 17 Updates and stands still when no frame runs. Writers of `Progress` (IL refs): `ClearStaticVars.Awake` (0), `LoadAsync.LoadLevelWithProgress` (0..0.5), `LoadSave.LevelSerializer_Progress`, `LoadSave.SetStartSequenceStep(step, t)` = 0.6 + clamp01(Lerp(step-1, step, t) / 5) x 0.4, called through `LoadSave.Activation` for steps 1..5.

Live (vanilla, second new game of the launch, `v3-000`..`v3-039` every ~0.1 s; `v2` run the same within 0.1 s):

| t after the New Game call | Progress | Bar x | Screen | Mean brightness |
|---|---|---|---|---|
| 0.03 | 0 | -520 | title screen: F stem lit, LOADING, hint | 2.60 |
| 0.22-0.62 | 0.15 -> 0.45 | -467 -> -308 | title screen, sweep running | 2.8-3.4 |
| 0.71-1.10 | 0.45 | -286 | title screen, "FOR" lit: its fullest | 3.5 |
| 1.10-2.78 | - | - | one frame of ~1.7 s (scene activation): the last title frame stands | - |
| 2.78 | 0.68 | - | in-game LoadCam: logo only | 1.64 |
| 3.25-3.64 | 0.92 | - | in-game LoadCam, logo ~92% | 2.46 |
| 3.75-4.24 | 1 | - | black, LoadCam still on | 0.00 |
| 4.33 | 0 | - | LoadCam off; the plane fades in to 4.4+ | 0 -> 11.5 at 6.3 s |

First launch, first new game: the same order, the title screen up at t+1.1 s (`v1-00`), LoadCam at 3.8 s (`v1-01`), the plane by 7 s.

What this means for the cover (a reading, not built): the title's loading screen lives under 3 s, renders frames for about 1 s of that, and its brightest frame is a mean of 3.5 of 255 with the logo 45% lit. A screen read 2.5 s after it came up (`CoverFrame.Settle`) falls in the 1.7 s frame with no repaint, or after the screen is gone. The fully lit logo never appears on the title screen; it appears only at the end of the in-game screen, for well under a second. Both textures needed to draw the logo are loaded in game (item 4), and the plugin could draw it itself at any Progress.

## 4. Textures by name (live, a local probe: `Resources.FindObjectsOfTypeAll(typeof(Texture2D))`, name match)

| Texture | At the title (1613 Texture2D loaded) | In game, title scene unloaded (2619 loaded) |
|---|---|---|
| `Loading_Progress` 409x169 RGBA32, Bilinear | found, #257164 | found, #257164 (also `LoadCam/LoadingProgress/Panel - Mask/Sprite - Progress`.mainTexture) |
| `Loading_Logo_Full white` 369x160 RGBA32 | found, #257244 | found, #257244 (also that `Panel - Mask`'s `UIPanel.clipTexture`) |
| `Hint_Splash` 512x119 RGBA32 | found, #257264 | **not found** |
| `CoopLoaderTexture` 128x128 DXT5 | found, #257330 | found, #257330 |

After a return to the title (`LoadScene("TitleScene")`) `Hint_Splash` is found again with the same id. Fonts loaded in both: Arial, Montserrat-Light / -Bold / -Regular / -Medium (#22080, dynamic). hideFlags None on all. Readability (`GetPixels`) was not checked.

## 7. Input states in the loading path (IL, checked live)

`TheForest.Utils.Input.SetState(state, on)` keeps a `Dictionary<InputState, bool>`; with World off and nothing else on, World goes back on; then `ForceRefreshState` enables exactly one Rewired map category for three controller types, by priority: SavingMaps -> Default, **Locked -> none (every category off: Chat, Default, Menu, Inventory, Book, RadialWorld)**, Chat, Menu, RadialWorld, Book, Inventory, else Default. InputState: Locked 0, Menu 1, World 2, Inventory 3, Chat 4, Book 5, RadialWorld 6, SavingMaps 1000.

All 23 callers of `SetState` (IL): Menu on / off by `TitleScreen.OnEnable` (also World off) / `OnDisable` / `Update`, `MenuMain.OnEnable` / `OnDisable`, `MenuOptions.Update`, `HudGui.TogglePauseMenu`, `PlayerStats.JustSave`, `CoopSteamNGUI.Awake` / `OnDestroy`; Inventory by `PlayerInventory.Open` / `Close`; Book by `SurvivalBook.OnEnable` / `OnDisable`; Chat by `ChatBox` and `DebugConsole.ShowConsole`; SavingMaps by `InputMappingButtonManager.Save`; `LoadSave.Activation`: `SetState(Menu, false)` at its start and `SetState(World, true)` near its end. **Locked: on only in `PlayerPickupTimmyAction.pickupTimmyRoutine`, off in its `unlockPlayerParams` and `spectatorReset`.** Nothing in `LoadAsync`, `HudGui.Loading`, `LoadSave.Activation` or `TriggerCutScene` sets Locked.

Live in the vanilla plane: `States` = { World: True, Menu: False }, `GetState(Locked)` False. So the game's loading screens, the plane and the wake-up run with the Default map on. What holds input there is component state: `LocalPlayer.Inventory.enabled` False with `CurrentView` PlaneCrash / WakingUp, `FpCharacter.enabled` False (read live). `TriggerCutScene.Update` (IL): while the opening is not skipped and `Clock.planecrash`: pause menu not open -> `GetButtonDown("Jump")` or `("Skip")` or `FastStart` skips; pause menu open -> `GetButtonDown("Esc")` closes it (`TogglePauseMenu(false)`). The pause menu is opened by `PlayerInventory.Update` (`GetButtonDown("Esc")` -> `TogglePauseMenu`), which runs whenever the inventory component is enabled - **and it is enabled during the in-game loading screen** (`CurrentView` Loading, `Inventory.enabled` True, read live), which is the hole in item 8.

`Input.GetButton*` and `Input.GetAxis` read `Rewired.Player` (so the mouse axes go through the maps too); `Input.GetKeyDown(KeyCode)` and `GetMouseButtonDown` read `UnityEngine.Input` and are outside any state.

**Could the cover use the game's hold? Yes for everything read through Rewired** (live, in control after a start): `call Input.SetState Locked true` -> W held: `GetAxis("Vertical")` 0, `GetButton("Run")` False, the player does not move; Esc: no pause menu; Tab: no inventory; Space, C: nothing. `SetState Locked false` -> W reads 1 and the player walks. Locked outranks Menu and World, so the title's `SetState(Menu, true)` every frame and Activation's `SetState(World, true)` do not lift it (IL order; not run through a whole start). Not checked: the mouse axes under Locked with a moving mouse (IL says 0), a gamepad, and that the plugin's own skip press (a patch on the getter) still lands - it should, it does not go through the maps. Each `SetState` logs "Input States: ..." to the game's log. The hold must be lifted on every exit path of the start (the game lifts Locked only in the Timmy pickup).

## 8. Keys, live

Bindings on this install: Tab = Inventory, C = Crouch, Shift = Run, Space = Jump, Esc = Esc (each read back with `Input.GetButton` while the real key was down).

**Vanilla new game** (title New Game by `TitleScreen.OnSinglePlayer` + `OnNewNormalGame`; no overlay start):
- Plane, not skipped: W held 2 s: `GetAxis("Vertical")` 1, position unchanged; C, Shift read True, nothing happens; Tab: view stays PlaneCrash; Esc: no pause menu (shots `t0949-02-plane-tab`, `t0949-03-plane-esc`).
- Space: skips (WakingUp within 3 s).
- Wake-up (~12 s, W held throughout, Tab / Esc / C tapped every ~3 s): no pause menu, no inventory, the position only follows the animation. At control the same taps open the inventory and the pause menu, and W walks.
- **Loading screens, Esc tapped every ~0.8 s from the click: at 2.2 s the in-game LoadCam is on with `CurrentView` Loading and `Inventory.enabled` True, and at 3.2 s the pause menu is open: `PauseMenu.activeSelf` True, `CurrentView` Pause, timeScale 0, LoadCam still on.** The screen shows the loading logo at ~92% and stays there (shot `t0949-06-vanilla-esc-during-loading`); 24 more Esc taps over ~20 s did not close it; `HudGui.TogglePauseMenu(false)` by call resumed the load at once. A vanilla hang: the pause menu draws behind the loading camera.

**Under the plugin's cover** (v0.24.481, a temp spot `run = any-percent`, `newgame = Normal planecrashPos14`, started with `BridgeRestart` from in game; control normally 12.7-13.3 s):
- W held from before the start to after control (key repeat; `GetAxis("Vertical")` 1 in every sample): position under the cover = the site's (891.73, 100.12, 349.77) just before control, yaw 290.18 at control; **from the control frame the player walks** (881.9 one sample later). C, Shift, Space tapped every ~1.8 s: no effect before control (kb2; kb1 the same with a W that the scene change dropped).
- Tab alone, tapped every ~1.6 s (kb6, overlay closed): view Loading -> PlaneCrash -> WakingUp, never Inventory; the first Tab after control opens the inventory.
- Esc alone every ~1.6 s (kb7) and every ~0.4 s for 8 s (kb8): no hang, control after 13.1 / 13.2 s (no tap stayed open; a pause opened and closed by the next tap cannot be ruled out in kb8).
- **One Esc 4.0 s after the start (kb9; `CurrentView` Loading, LoadCam on just before the press): pause menu open, timeScale 0, `CurrentView` Pause, LoadCam on - for about 29 s, every shot pure black (`kb9-00`..`kb9-11`, mean 0.0).** A second Esc closed it and the start went on: log `control after 41.2 s`. So one Esc at the wrong moment leaves the runner on a black screen until Esc is pressed again (or the start's 180 s timeout).

So: the keyboard does not bleed through the cover in the sense of moving or changing the player before control. Two things remain: (a) the Esc hang above - the game's own hole, but invisible under a black cover; (b) keys held at control act from the first frame, which is vanilla behaviour and also what `event first-input` reads.

### The Steam overlay mishap

Pass kb3 (first launch) and kb4 (second launch) held Shift for the whole pass while tapping Tab: Shift+Tab is Steam's overlay hotkey, so the overlay toggled on every tap. It first opened in kb3 (the game was closed right after that pass), opened again in kb4 and stayed open through kb5 (in kb5 the game window lost the foreground and the helper sent no key: its guard sends only to the game's window). Closed with one Shift+Tab and confirmed by a desktop capture before the redo. Affected and thrown away: kb3, kb4, kb5 (keys may have gone to the overlay; bridge shots do not show the overlay; kb3's timing was off). Redone with the overlay closed and no key held: kb6 (Tab), kb7 / kb8 / kb9 (Esc). Not affected: every vanilla run (keys one at a time, Shift never down with Tab; the vanilla Esc-during-loading run came before kb4 in its launch), kb1, kb2, the Locked test (after the overlay was closed), all of items 1-6 (no keys). kb3 did show the same thing as kb9 (pause open under the cover, the plane after 8.6 s instead of ~5, control after 16.7 s), but only kb9 counts.

## Clean-up

Release pair back byte for byte (run 83e34742..., practice 07d6e105...); Slot1-5: 15 files, hashes equal to before; uploads off as found (`SendRuns` false; no run mode attempt: `_attemptId` empty, practice file loaded); temp spot file removed and reloaded (0 entries, no runs folder); main window closed as found; resolution untouched (the 1920x1080 request did not stick); the probe reverted, not committed; game closed.
