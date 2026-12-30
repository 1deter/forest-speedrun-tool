# Doubled mushroom on v0.24.531, and the paused replay (T-2808). "tester-1", 2026-12-30, from 19:19 UTC

Main install, exe start with Steam closed, slot list ANONYMOUS seen (slot 5's save copied to slot 1 of folder 0 for the test).

## 1. The doubled mushroom: YES, v0.24.531 has it (Dev build of b904ddda6, the released code)

Liberty cap at (-435.4, 124.8, 1444.7); counts are the active `PickUp`s there. The run takes it.

| Order | Count |
|---|---|
| Full load, WATCH | 1 before the take, 0 after, 1 on a jump back |
| Full load, by it, away (M1), back | 1 |
| Full load, by it, away, Quick load of a state made elsewhere (M2), back | 1, same clone |
| Full load, by it, away, WATCH (M3) | 1, 0, 1; own after ESC: 0 near him, he was far |
| take it, away, Quick load of a state made elsewhere, back | 1, a new clone (002) |
| **take it, away 8 s, RESTART of the run's own spot (M4)** | **2 at once, and later** |
| the same after a second take without a Full load between | **3** (001, 002, 003) |
| WATCH with those three | 3 before the take, **2 stay after it**, 3 on a jump back |

Cause's test: T-2263's order is right (taken, away, brought back), its pool part is not. Right after the take, away 8 s, at once after RESTART and 3 s later, the pool's `_spawned` holds the taken clone and `_despawned` is EMPTY: the pool never counts it as free. `IsSpawned` is true for all three. So "do not switch on what lies in `_despawned`" would not stop it. What was not read: the scene object's `CurrentLodTransform` and `isSpawned`.
The last tester's order (visited, left by `tp`, nothing taken, WATCH) gave 1 here, once.
Berries: section 4.

## 2. T-2808, session 1 (Dev build of c74327e10, says v0.24.531; saved runs `e2e-t116-snd`, `-tour`)

**The shine: cause proved.** `SheenTimeManager.Update` (the only writer, one object in the world) sets the global float `_SheenTime` = `Time.unscaledTime / 20`: no counter of its own, never starts again. In a paused replay (time scale 0, game time still) it went on, 23.053 to 23.305 in 5 s. Two pictures 3 s apart differ on the soda can (`shine-diffs.jpg`, by 118 to 128 of 255). With that component's `enabled` off: `_SheenTime` stands, the can is still.

**The sounds: a normal pause IS silent. The pause does not start while the world gets a moment to settle**, and there both sound and world run on. `WorldPace.Hold` calls `PauseSound(want == 0)`, and `want` is not 0 while `settling`.

| Paused | Windows' level of the game | |
|---|---|---|
| playing (B1) | max 0.064, mean 0.019 | |
| SPACE, 3 s later (B2) | 0, 100% silent | master group `paused True`, its clock stands |
| **WATCH, paused at its start** | **mean 0.013, never silent** | clock paused, time scale 1, `_soundPaused` False for **4.2 and 4.0 s**: `EnemyKeeper.Restoring` stays true |
| **a jump to another place while paused** | not metered | 2.4 s (plane; `Restoring`, then the 1.5 s of `Settle`), 1.9 s (cave), 0.2 s (water) |
| **free camera flown 84 m while paused, then still** | **32% of 2.5 s has sound** | `Settle` when it rests (`LendFarViews`), 1.5 s |
| short jump, free camera still, 4 quick SPACEs | 0 | |
| another window in front, back again (B4) | 0, 0, 0 | `runInBackground` True; master stays paused |
| the replay ran to its end (B5) | 0, 3 s later 0 | |
| after ESC | sound is back | |

Not found: a sound that goes on for good in a paused replay. What denis did as he heard it is not known; the start of a WATCH and flying about fit. B3 (each way of pausing alone) not played: the master's pause works, nothing was left to silence. The game's volumes were not touched: effects 1, music 0.0945. Windows' own level not touched and NOT read; the meter reads the game's own session.

**C, what else moves** (mushroom, plane, water, dynamite cave; 350 to 1299 things looked at): nothing but `_SheenTime`. In the pictures also the HUD's hunger dial blinks. No fire and no lab looked at. The probe's answer is cut at 1500 characters by the bridge.

**A, code:**
- Real time in the world, besides the shine: `UnscaledTimeParticle` (runs a particle system on while the time scale is low), `MaterialTween` (a material's colour or number, a light's strength), `AutoMoveAndRotate` (only with `ignoreTimescale`), `WallChunkLods` (the fade of wall pieces). From the reads' names only, bodies not read: PlayMaker's `Flicker`, `Blink`, `ColorInterpolate`, `AnimateFloat`, `EaseFsmAction` with their real time switch, `iTween`, `LighterControler`, `Mood`, `sceneTracker.swooshObjectRoutine`. The other global shader calls were not gone through one by one.
- FMOD: nobody calls `setPaused` on a group or bus but FMOD's own wrappers. `FMOD_StudioSystem.OnApplicationPause` calls `mixerSuspend` / `mixerResume`; there is no `OnApplicationFocus`; `Update` only updates FMOD. `AudioListener.pause` is set by nobody; its volume by `PlayerPreferences.Update` and PlayMaker's `SetGameVolume`.
- `FMOD.Studio.System` has `getBus` (no `getMixerStrip`), and `Bus` has `setPaused(bool)`. Names asked for: `bus:/Music`, `vca:/SFX`.

## 3. The dynamite cave: it stays BLACK live

Mean brightness of the middle: 7.7 at 5 s, 6.2 at 15, 30 and 60 s (`cave-5-15-30-60s.jpg`); the replay at the same place 40. `LocalPlayer.IsInCaves`: live True at all four, in the replay **False** (standing in the cave, read there); his body stands outside meanwhile, at (650, 95, -693). `ambientIntensity` and `ambientLight` read the same in both. So the replay shows the cave too bright. That the False is the cause is a guess. He was put there by `tp`; walking in was not tried.

## 4. Berries (T-2263), same build: cause narrowed

Bush at (828.11, 97.71, -706.56), Full load before each, nothing taken.

| | Round 1 | 2 | 3 |
|---|---|---|---|
| B1, away and back | 3 | 3 | 3 |
| B2, away, Quick load, back | **2** | **0** | **0** |

So a Quick load alone does it, no replay needed. In a repeat, `Twinberries_03` was gone from under the same bush (clone 005), not switched off. The log says who, after the way back: `Savestate after the load: pickups - removed 4 that appeared late the scene load since the capture brought back (taken before the capture: twinberry x4).` Nothing had been taken: the state was made far from the bush. `SavestateModule.cs:2754` writes that line; why it counts them as taken was not looked into. The same line once named `Small Rock x1`. B3, B4 not played.

## Errors seen

SteamAPI (exe start); `GameObjects can not be made active when they are being destroyed` twice; one `ArgumentOutOfRangeException` in the game's `WorkScheduler` (`Array.LastIndexOf`), 19:38:58, once, in job 2's game; not looked into. The round's own clean-up called the window size lost (1920x1080 saved); `window-size.py back` says 2560x1664.

## The PC afterwards

v0.24.531's released files, updater, config (117) and saves (48) byte-equal to the start; test slot 1 gone; window 2560x1664; game closed, Steam process running; `game-copy.py off` run. `runner.txt` lists the live site alone. Nothing sent. No firewall question seen.
