# I-1206, part B (2026-12-24, tester-2, copy 2, f3e457d8e Dev build)

Questions: `I-1206-questions.md` at ba46d44b5. Part A: `pc-2026-12-24k-tester2/I-1206-answers.md`.

**In short: (b), and the wing is most likely not the copy at all.** The recorded crow sat below the edge of the runner's view, in the run and in the replay. The wing in the old pictures is
too high to be that copy; it fits a **live bird of the watcher's own world**, which a replay leaves switched on and drawn, and which hangs still in the air while the replay is paused.

- **B1.** 16 entries in `myBirds`, always the same objects. Switched off: at 0, 0, 0. Switched on, over three stands of 20 s at the place: 6 to 8 birds, 8 to 28 m away and more, all `enabled` and
  drawn when in view, scale 1.3 (crow 2.5). Small birds have three renderers, two of them on objects switched off: only one is drawn. Bools seen on the flying ones: `idle`, `flying`, `isPath`, `initBool`, `onValidArea`.
- **B2.** None came within 8 m, so no bird that is near and hidden was found. In ten recorded runs from this place no other crow starts near the runner either.
- **B3.** `e2e-hitC3`, paused at 5.3 s, 5.29, 8.41, 10.1, 25.85, 34.36 (and 16.75, bag open): the copy's root is at 0, 0, 0 with scale 1, the crow in it at 649.89, 93.36, -691.57 with scale 2.5, renderer `enabled`. No live crow there.
  It is posed anew at each jump (preen, peck, idle), wings closed. What is drawn of it goes from 93.34 to 94.2 in height, the camera is at 97.0 with field of view 95 and looks level: at the crow's distance the lowest thing in view is at about 95.6.
  **So the copy is not in the picture, and in none of today's pictures is there a wing.** The run's own pictures cannot show it for the same reason.
- **B4.** A new 20 s run (`e2e-crow1`), nothing touched: five small birds recorded, 24 m and more away, no crow. WATCH: no bird within 5 m of the camera, none in the pictures. (Birds fly at random: the crow at the feet was chance.)

## The wing in `t62\c\d_*.png`

- It has the same shape and place in every picture, though the copy is posed differently at each of these times. The replay was paused for all of them, so game time stood still.
- Its tip is 95.6 or higher if it is as far off as the copy: 1.4 m above the copy's highest point.
- Live birds in a replay: during 30 s of WATCH of `e2e-hitC3`, 6 live birds, renderer on in 869 of 869 readings, one crow 15 m from the camera. A live crow put 1.5 m before the camera of the paused replay (moved by hand) is drawn there, large, and stays.
- `d_4.png` (5.26 s) also shows a crow hanging in the air at the upper left that the run's picture (5.27 s) and today's replay at 5.3 s do not have.
- Not proved: nobody read the live birds in the session of the old pictures, so that the wing was one of them is by exclusion.

What this means for the replay: the watcher's own live birds (`docs/decisions.md`, "Not covered: live animals") can be seen in it. Other animals were not looked at.
