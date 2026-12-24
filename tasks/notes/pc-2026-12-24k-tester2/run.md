# PC tester-2, third session, 2026-12-24 from 09:07 UTC: v0.24.504, the last replay checks of T-2095

f3e457d8e, Dev build (calls itself v0.24.503), copy 2, build id 12345678, slot 5. Uploads off, keys empty. Goes on from `pc-2026-12-24j-tester2/run.md`. Files: `C:\ForestCopies\t63`.

**Every way out of a replay below was the module's `ToggleReplayCamera`, not a real ESC**, but one: `alone` is refused while another tester holds a game lock. **The real key, 10:20 UTC: PASS** (`resc.py`, run E): in the bush at 40.5 s, the body burning, one ESC: replay off, at 650, 95.05, -693, no flame object, blood 0, the own pause menu not open, time scale 1, no exception.

## T-2252 3, 4 and T-2251 1 to 4: PASS (run `e2e-hitC3`)

The hits are `hitFromEnemy 12` over the bridge; no cannibal hit the player.

| Step | State |
|---|---|
| T-2252 3, own screen clean | PASS: left at a red moment (8.66 s), `BloodAmount` 0 and the picture clean at once and 1.5 s later |
| T-2252 3, own screen red | PASS: `BloodAmount` 3, WATCH 0.3 s later, 1 s of replay (clean picture), left: red as before (1.13, picture the same as before WATCH), 0.12 after 1.6 s, gone after 4.6 s. The own red fades on during the replay, as without one: with 1 instead of 3 it was at 0.12 after 2 s in it |
| T-2252 4 | PASS: thirst hits once every 30 s (`ThirstCurrentDuration` counts down), set to 2 s and watched for 5 s. With neither: health 90 to 79, blood 0.93, twice. In a replay and in noclip: the delay ran out and started anew, health 90, blood 0. Also a minute of replay and a minute of noclip at `Thirst` 1: 0 |
| T-2251 1 | PASS: three hits in the replay, `_Damage1` to `4` 0, armour 20, no health lost, arms clean. Health was 90, one piece of armour on |
| T-2251 2 | PASS: the same in noclip |
| T-2251 3 | PASS: with neither, no armour: 90 to 78, skin 0.2 on all four, blood 0.36, arms thrown up. The same after a replay and after noclip |
| T-2251 4 | PASS: no `not found` in the log |

A trap for the next one: `Health` alone set to 90 after a hit stands still, as `HealthTarget` is lower: set both.

## Item 9, the seams with run E (`e2e-seamE`, 51.7 s): PASS

Start state by the Cave 5 door, with an own lit fire and meat on it. In the run: a cannibal lit at about 9 s and killed, a hit at 18.1 s, then in the bush from 35 s while a second one burns and dies in front of it.
WATCH by `/ watch e2e seamE` 0.6 s after RESTART (Take), every time.

| Check | State |
|---|---|
| Pictures, paused after a jump | Hit red as in the run, also jumped to from the bush; clean moment clean after it; burning one, burning body and bush as in the run. Known and seen again: no flames until it plays (I-1201), the bush bent another way (I-1203) |
| ESC, RESTART, Quick load, title and load, each in the bush at about 39 s with the second body burning (its flame objects counted in the replay) | After each: no flame object, `BloodAmount` 0, skin 0, the bush upright 4 s later and up close, no bush missing, visitor at 0, -5000, 0 (none at all after the title), no exception, nothing `not put back` |
| Place | ESC, RESTART: 650, 95.05, -693, the start state's, same view. Quick load: the savestate's (640, -660). Title: the save's |
| Own fire and food | Stood still for the whole replay (4.4 to 14.1 s, log line), then went on from the start state's: fuel 98.7 before, 97.6 some 3 s after |

**Seen, not a replay fault:** RESTART puts the fire's fuel back (99) but not the food on it: the meat of the start state (2.6 s old at Take) cooks on from RESTART to RESTART and is burnt after 90 s, also with no replay at all. Filed as **I-1207**.

In the esc case the first leave (with all the jumps) was at 44.6 s, after the flames were out; it was done again at 39 s.

## Left, in this order (nothing of these begun)

1. **I-1206 part B**, B1 to B4 of `I-1206-questions.md` (ba46d44b5); part A is in `I-1206-answers.md` here. The enemies thread waits for it. The crow sat at 649.889, 93.358, -691.565.
2. **Questions 15 and 16** of `I-1196-questions.md`, and the three on the house's size (end of `T-2252.md`). The menus thread waits for the numbers.
3. **T-2153** 3's rest (half and double pace, a pause while walking inside a bush), and 8.

Real input: `bash al.sh resc.py`; `sendinput.py` brings the game to the front itself.

## Set up again

`game-copy.py use C:\ForestCopies\2 --slot 5` (run `off` in the checkout that had it), this checkout's path in `t63\tools\g.py` and `t63\al.sh`, `import g; g.e2e.ensure_cli()` once per checkout, then `python launch.py` and `python ld.py`.
`d3` to `d6`: T-2252 / T-2251. `e1.py own`, `e1.py rec`: run E. `e2.py esc|esc2|restart|quick|title`: the ways out.

## End

Copy 2 closed, game-2 free, uploads off, keys empty. Slot 5 unchanged. Backups: `saves-backup-t63-start`, `t63\config-start`. Left in copy 2: spot and run `e2e-seamE`, savestates `e2e-seamE-src`, `e2e-seamE-ql`.
The window size (2560x1664) is still to be put back when the last tester ends.
