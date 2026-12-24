# I-1196 / I-1197: answers to parts A, B, D, E (tasks/notes/I-1196-questions.md; C is covered by the same reading)

PC tester-2, 2026-12-24, read with ILScan on the game's DLL, no game running. Values set in the editor (inspector) are **not** in the code; those come with part F.

**In short:** the blood effect draws a value of its own that runs after `BloodAmount` on game time, so it stands still while the game is paused, and it is kept while the effect
is off. A paused jump from a red moment therefore can keep the red of the moment left. The size of a sheen picture is made by its shader from one global vector.

## A. BleedBehavior
1. Instance fields (code default): `TestingBloodAmount` 0.5, `EdgeSharpness` 1, `minAlpha` 0, `maxAlpha` 1, `distortion` 0.2, `autoFadeOut` true, `autoFadeOutAbsReduc` 0.05,
   `autoFadeOutRelReduc` 0.5, `updateSpeed` 20, **`prevBloodAmount` 0**; `Image`, `Normals`, `Shader`, `_material`. One more static: `minBloodAmount` 0 (never written).
   `BloodReductionRatio` starts at 1; `PlayerStats.Awake`, `AteMeds` and `AteAloe` write it. The values on `MainCamNew`: part F.
2. A value of its own: `prevBloodAmount`, given to the material as `_BlendAmount`.
3. Moved in `OnRenderImage`, once a draw. Target = `BloodAmount` clamped to 0..1, stretched to `minBloodAmount`..1, then to `minAlpha`..`maxAlpha`, clamped again. The new value goes
   from the old one towards the target by the share `updateSpeed * Time.deltaTime` (at most all of it). **Scaled time: at `timeScale` 0 the share is 0 and it does not move at all.**
   Everything above 1 in `BloodAmount` looks the same as 1.
4. `BleedBehavior.Update`, only with `autoFadeOut` and a value above 0, on `Time.deltaTime`: first minus `autoFadeOutAbsReduc * deltaTime * BloodReductionRatio`, then times
   (1 + ((1 - `autoFadeOutRelReduc`) ^ deltaTime - 1) * `BloodReductionRatio`), then not below 0. It reaches exactly 0. As it is in the component's own Update, nothing fades while it is off.
5. There is no OnEnable or OnDisable. Start only makes the material and gives it the two textures. So `prevBloodAmount` **stays as it was** while the effect is off, and is what the first
   draw starts from when it is on again.
6. It always draws through its material, there is no plain copy for 0. What the shader does with `_BlendAmount` 0 is not in the code.

## B. ImageEffectOptimizer
7. Update, every frame, no remembered state: blood on while `BloodAmount` > 0; frost on while `Frost.coverage` > 0. The grey: no switch for one in either method; Update only eases
   exposure and contrast to the player's gamma and contrast settings. LateUpdate only switches the water blur by `WaterViz.InWater`.
   `InventoryImageEffectOptimizer.Update` (the bag's camera) switches its own blood effect by the same rule; it has its own `prevBloodAmount`.
8. No. Menu, cave, VR and settings do not enter into the blood or the frost switch (only whether the component is there).

## C. Who writes BloodAmount
9. "Hit's amount" = 0.9 * clamp01(3 * damage / Health), **added** to what is there.
   - `Hit` (after armour, only if damage is left): Hit's amount. `HitShark`, `Explosion`, `DeathInWater`: the same with their damage; `FallDownDead` with 50; `hitFallDown` with 5.
   - **`PlayerStats.Update`, thirst damage: calls `Hit`, then adds 0.6 itself, outside `Hit`.** With `Hit` skipped this one is still left.
   - `KnockOut`: adds 1, no `Hit` on the way. The drag-away cutscene sets 1, the hanging-in-cave cutscene and `Awake` set 0. `BleedBehavior.Update` fades.
   - So with your list skipped, these are left: thirst in `Update` (+0.6), `KnockOut` (+1), `hitFallDown`, `FallDownDead`, `DeathInWater` and the two cutscenes. `Fell` and `HealthChange` do not write it.

## D. SheenBillboard
10. Nothing on scale, turn or material. Awake puts one shared quad on its MeshFilter (all four corners at the same point; the corner is in the uv). LateUpdate, each frame: only the
    renderer on or off. OnEnable / OnDisable only register and drop the key icon.
11. The size is the shader's. `SheenBillboardSettings.Update` sets the **global** vector `_SheenGlobals` each frame = (`Size`, (1 - `MaxSize`) * 10, `DistanceRatio`, `HeightOfset`);
    code defaults give (0.22, 2, 10, 0.6). No script writes a size to a material or a property block. Whether the shader also uses the object's matrix, the field of view or a material
    property is not in the code; part F.
12. Renderer on while the player's camera is nearer than `_Distance` and `PlayerPreferences.ShowHud` is on; the component itself is on only within 3 * `_Distance` measured flat
    (height left out). The house at the shelter: the run file says which it is, see E: the pictures' materials are `BillBoardDoorLockPickup` and `BillBoardDoorLockSheen`. That
    the component on it is a SheenBillboard, and its `_Distance`, is not proved; part F. (`ShelterTrigger` has the fields `SleepIcon` and `SaveIcon`.)

## E. The run of 24d
13. `I-1196-e-lines.txt` beside this file: 2 `qm`, 9 `qi`, 9 `q`, 1050 `sx`. Every `qi` has size 1, 1, 1.

| Time | Run's `BloodAmount` in the file |
|---|---|
| 17 s | 0 |
| 58 s | 0.254 |
| 77 s | 0.361 |
| 78 s | 0.185 |

So at the three red moments the effect is on in the replay and its value is not 0, and at 17 s it is off. The test paused, then jumped, for every picture (`ico.py watch`), so the drawn
value could not follow. That fits A3 and A5 as the cause; it is a reading, not yet seen live.
