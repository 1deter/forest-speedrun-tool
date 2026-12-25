# The gate of v0.24.514 on the PC, 25 December 2026, fifth session (tester-1)

Candidate 8505cd896, Dev build of that commit in the game copy, slot 5 (folder 0), 1920x1080, a local website. The script: `tools/90_gate514e.py`
(put into `tests/rounds/`, then `play-round.py 90 --only STEP`).

## 1. The run file alone: a hit in an official run hurts, also right after RESTART of a run spot: PASS

A run spot of the suite's own save, whose start has 28 health and no armour. God mode off, enemies on. No helper DLL: the Dev build's own test bridge
called up one real cannibal of the game beside him and read his health; that bridge alone makes the run NOT VALID.
"Call" = the game's own Hit of 9, at once when he had control. Then health set to 100, him put on open ground, and the cannibal's own blow.
The log names each blow (`hit-by-enemy (regularMale)`).

| start | call | cannibal's blow | seconds after control |
|---|---|---|---|
| PLAY, moved first | 28 to 19 | 100 to 80 | 40.1 |
| RESTART (real F7, held), before the first move | 28 to 19 | 100 to 80 | 18.4 |
| RESTART (real F7, held), moved first | 28 to 19 | 100 to 80 | 34.8 |

PLAY was played four times in all: the blow took 20 each time (in the first, 28 to 8). Left with the cannibal after the last one he went down as usual. `check1.jpg`.
