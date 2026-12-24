# PC tester "tester-1", 2026-12-24 16:16 to 16:28 UTC: v0.24.507, the last open parts of the gates

Main install, Dev build of 238d8071e, both files, exe start, saves folder 0 (build id 12345678, slot list ANONYMOUS), borrowed save in Slot 1, local site on 5085.

## Gate 8 (T-2328 step 5): not repeated
Passed by tester-2 on the same commit (8bebda598, `pc-2026-12-24y-tester2/run.md`). I only read those notes.

## Gate 6, T-2329 step 3, the label at the place: PASS
Run `zz-e` of 16:12, WATCHED at 13.6 s with `Ghost = true`, FREE CAM by the real V, flown back by the real S (14 m): the label over the place says
`Hit by an enemy: Cannibal x9`, `Enemy killed: Cannibal`, `Hit by an enemy: Armsy`, `Enemy killed: Armsy` (`gate6-label.jpg`), the runner's figure stands under it.
**Not the Ghost setting**: with `Ghost = false`, the camera put 7 m behind the place through `_replayCam.Place`, label and figure show just the same. In the code the labels
hang on `ReplayMarkers` and a distance under 25 m from the camera, not on `Ghost`. Why the session before saw neither is not known; the way it set the view over the bridge is the likely cause.
From the runner's own eyes the label isn't on the screen: it is above the runner's head.

## Gate 6, T-2329 step 6 (pairs of hits): not answered
36 hits in the two runs `zz-e` and `zz-p`, none two at one moment (the closest 0.42 s apart), so there was no pair to read the health around.

## Gate 5, T-2297 step 3, a run that ends still in Cave 2: PASS
Run `zz-c`, 33.660 s: the first death by a fall, woken in Cave 2, the end there.
- The file: `death` 4.499, `cave-enter` Cave 2 23.900, once each, no `cave-exit`.
- WATCH (`cave2-end.jpg`, times 2, 8, 20, 24, 28, 33, back to 2.5, after): surface until the wake-up, cave from there to the end, the surface again after the jump back. No line `taken from its path`.
- A second WATCH, standing in the cave: place, look, hands, bag view and cave state the same before and after.
  (In the first one the runner came out 1.7 m lower and looking level: the run had ended with it still hanging in the wake-up's scene.)

Seen, not looked into: at 13.6 s, paused, the replay's health dial was once drawn without its red part and once with it, 1 s apart. It may be the game's own blinking at low health.

## End
Game closed, local site stopped, locks free. v0.24.506's release files, config, patchers, `steam_appid.txt`, saves and `runner.txt` compare equal to the start; borrowed save out;
the registry's window size reads 2560x1664 (tester-2's game was up, read it again once it is closed); Steam running. Nothing sent to speedrun.com or the live site.
Set up again as in `pc-2026-12-24-tester-1hg/run.md`; the slot list without a real click: `tools/sl1.py`. The runs are in `keep\1n` of that scratchpad.
