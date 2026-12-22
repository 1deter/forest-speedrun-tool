# PC tester-3, ninth start, 2026-12-22 from 15:16 UTC

Game copy `C:\ForestCopies\3` (slot 5), Dev build of **a88d7165**, unchanged. Continues `pc-2026-12-22-tester3g` (c64c6ba54). Stopped early: usage limit.

## 1. The replayed night is darker: two differences measured, the cause not yet proved by a switch
`dusk2.run` paused at 27.02 s against live, both with the light at clock 153.456, the same place and view, hands empty (`lights.txt`, `night.jpg`). Live camera about 1 m further on in two of the four live pictures.

| Read while the main camera draws | Replay | Live |
|---|---|---|
| Moon's direction | (0.999, 0.044, 0): flat along the ground, a little upwards | (0.447, -0.895, 0): from above |
| `Clock.Dark` | False | True |
| `postExposure` | 2.3 (the day setting) | 2.5 (the night setting) |
| Moon's intensity | 0.858 | 0.776 as rolled, 0.858 when set to the replay's |
| Ambient, sky colour, fog, contrast, lights switched on beside the enemies' and lighter's | the same | the same |

Grass brightness (0 to 255, a fixed part of the picture, which also holds a piece of the bright patch): replay 16.2, live 38.9 with the same moon intensity, 36.9 with the rolled one.
- **Strongest suspect: the moon's direction.** With it flat, the moon hardly lights the ground. Not proved: nobody has turned the moon in the replay and compared yet, and why it stands like that was not traced (`TimeOfDay` is held at 87.5 there, the light override is at 153.456).
- **Exposure:** 0.2 stops, about 15 % by calculation. From the IL, `ImageEffectOptimizer.Update` takes `GammaCavesAndNight` when `Clock.Dark` or in a cave. 2.3 and 2.5 are what this PC's preferences hold; the game's defaults were not checked.
- **The moon's random strength** is small here: 38.9 against 36.9.

**The bright patch on the grass is not the lighter's.** With the hands empty it is there; with the lighter lit and with only its light switched off it is there too. The only other lights on nearby are on an enemy (`mutant_male(Clone)00100/.../leaderCapeFlashLight/leaderProps_skullLight/PlasticTorch`: Spotlight 0.5, range 34.8, and a Point light), 12.6 m away. That lamp was not switched off by itself, so this is by elimination. In the replay picture no such lamp is on; whether the runner's enemies had one in the run, or the replay's enemy copy lacks it, was not checked.
The lit lighter is a Point light 0.249, range 38, and turns the grass near the player orange. This corrects 3f's guess that the patch is one of the player's own lights hidden by `PlayerLightsHide`.

## Not done
1. Rest of the night: in the paused replay turn `Moon` to (0.447, -0.895, 0) and compare the grass; then `set static:PlayerPreferences GammaWorldAndDay 2.5` (put 2.3 back). Switch the leader's lamp off alone live: `call static:RD519Nt Dark leaderCape`.
2. The finish hitch: **not started**. The probe is written, compiled and loaded, never run: `call static:RD519Gc On <file>`, `Note <text>` at the restart (sets the zero), `Off` writes the file. It logs each collection, each frame over 35 ms and each change of the run's state, with seconds since the note, the run's time, the frame's length and the heap. Runs to finish at about 22, 31, 40 s; if they follow the finish, the same on 9b5b2790. No `alone` lock needed (coordinator, 15:16); say how noisy it was.
3. The items 3 to 7 of `pc-2026-12-22-tester3f/run.md`, starting with 5 and 6.

## State and how to go on
Game closed, lock game-3 free, this checkout (`wizardly-mirzakhani-7134aa`) no longer aimed at the copy, the copy's config put back from `x3\keep\config.cfg.before8`. Its `my-segments.txt` was overwritten before I had copied it; put back from `keep\my-segments.7before.txt`, the previous start's copy. Token fields in the config: none present. The save slot was not saved to.
1. `game-copy.py use C:\ForestCopies\3 --slot 5`, lock game-3; no deploy needed.
2. `x3\keep\x5-segments.txt` over the copy's `segments\my-segments.txt`.
3. In `C:\ForestCopies\x3\tools`: replace `wizardly-mirzakhani-7134aa` with your worktree's name, 519 with 520 in `*.py` and `out\n.txt`, then `up.py` (about 40 s).
4. `nt1.py` (replay), then `nt2.py` (live).
