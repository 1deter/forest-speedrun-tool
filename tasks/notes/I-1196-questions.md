# Questions for I-1196 (red edge in a replay) and I-1197 (house over a shelter)

For a PC tester. Read the methods with ILScan on the PC and answer **in words, no listing of the game's code** (names of fields and methods, numbers and
the order of steps are what is needed). Where an answer is not clear from the code, say so.

What we do now: `Game/ScreenFxShow` writes the run's `BloodAmount` after every Update and puts the watcher's own back at the end of the frame; it switches
the effect on only while the run's value is above 0. `Game/PromptWatch` writes a picture's size and turn down once, when it first shows.

## A. BleedBehavior, all methods
1. Which fields does it have besides the statics `BloodAmount` and `BloodReductionRatio`: names, types, their values on `MainCamNew`?
2. What does it hand to its material when it draws: `BloodAmount` itself, or a value of its own that runs after it (eased, smoothed)?
3. If it has one: which method moves it (Update, LateUpdate, OnRenderImage), by what formula, and on which clock (`deltaTime`, `unscaledDeltaTime`)?
4. What fades `BloodAmount`: which method, the formula, which clock? Does it go to exactly 0 or stop at a lowest value?
5. Is anything done in OnEnable / OnDisable / Start: does the value of its own start again, or stay as it was while the effect is off?
6. Does it draw in OnRenderImage when the value is 0 (a plain copy, or still the red)?

## B. ImageEffectOptimizer, Update and LateUpdate
7. By which value and which limit are the blood effect, the frost and the grey switched on and off? Each frame, or only on a change it remembers?
8. Does it hold them off for another reason (a menu, a cave, VR, a setting)?

## C. Who writes BloodAmount
9. Every method that writes it (`refs` on the field), with what amount, and whether `PlayerStats.Hit` is on the way. We skip Hit, Explosion, HitShark,
   Fell, hitFromEnemy and every loss by HealthChange in a replay: which writer is left?

## D. SheenBillboard, all methods, and the shader if its name says something
10. Does it write its object's scale, turn, mesh or material: in which method, how often, by what (distance, field of view, screen height)?
11. If the size is not the script's: does the material have a property that sets it (name, value), and does the script or a property block write it?
12. Until which distance does it show (`_Distance` was 10 at a pickup), and which object shows the yellow-door house at a shelter up to 40 m: is it a
    SheenBillboard at all? If not, what is it, and what sizes it?

## E. From the icon run of 24d (`C:\ForestCopies\t55`, red at 58, 77 and 78 s): our own file, copy the lines
13. All lines starting `sx|`, `qm|` and `qi|`, and the `q|` lines with the same numbers as those `qi|`.

## F. Live, the same run, WATCH in first person
14. `BleedBehavior.BloodAmount`, its `enabled` and the fields of question 1: a) paused at 17 s; b) paused at 58 s after a jump there from a red moment;
    c) paused at 58 s after a jump from 17 s; d) at 58 s when it played there at 1x from 50 s; e) 2 s after the replay ended. A picture of b, c and d.
15. Health, armour, thirst, food and `BloodAmount` just before the WATCH and just after it.
16. At the shelter, at 5, 9 and 20 m, in the run's world and at the same places in the replay: path, `lossyScale` and material of the yellow-door house,
    the camera's field of view, and a picture. In the replay ours is called `ForestOverlay_PromptPicture`.
17. Steps 1 to 3 of tasks/notes/T-2251.md.
