# The rest of sitting 8: tester-2, 2027-01-01

Dev build of bdfc93ef3 (the code of 577aacfb5, calls itself v0.24.547), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone` held, local site. One start of the game, about 50 minutes. All printed: `output.txt`; pieces: `tools/`, started by `tools/do.sh <piece>`.

| Task | Result | Seen |
|---|---|---|
| T-2153, 8 | PASS | A run into a bush, WATCH, ESC, saved by the game's own save screen, title, loaded: he stands where he saved, the bush and the other 3 within 40 m are at their places, none missing or new; upright, not cut (`save.jpg`: before the save, after the load). Leaves near the lens are of another bush he stands in |
| T-1223, the mushrooms | PASS | From the free camera, both liberty caps: there before the take, gone after, there again when stepped back (`caps-free.jpg`: first cap, second cap, second from the north; columns before, after, back) |
| T-2296, 5 | PASS by its numbers, the look not seen | Burnt piece (94.3 s), fire broken, RESTART: fire lit, one piece, Burnt, 93.2 s. Cooked piece: round 33 `2`, 29.4 s for 26.8 at the capture. `GameStats._cookedFood` read 2 before and after each RESTART: no count added. In my pictures his arm hides the piece. Eating it: not played |
| T-2296, 6 | PASS | Round 33 `2`: fire and food back |
| T-2296, 8 | PASS | Pot with one thing: after RESTART the same again; a second thing put in after the capture is gone after the next (children of the pot 5, 5, 6, 5). No warning. `CookStew` is on `stew trigger`, a child; its `_cookController` is on `Cooking_WaterPot(Clone)` above it: **not** one object |
| T-2296, 9 | PARTLY | Raw food on the rack is there after RESTART (round 33 `2r`; the picture shows the rack end-on). A finished one NOT PLAYED: it dries for 500 s |
| T-2296, 10 | PASS for plain food (round 33 `2w`), a fault for a stew | Below, I-1733 |
| T-2296, 11 | PASS, burnt by its state only | The piece lies cooked on the fire at the replay's cooked moment (`pot-leak.jpg`, left). Round 33's own pictures don't show the fire: he looks level. The burnt moment was covered by the pot of I-1732 |
| T-2296, 12 | PASS | Raw on a fire that is out (6.0 s), the fire lit, 30 s later Cooked; RESTART: raw, 6.0 s, fire out, 12 s old 5 s on. Cooked on one that is out: still Cooked 20 s later and after RESTART. Food cooks by time with the fire out too, as known |
| T-1552, A | PASS | `watching 993 piece(s), 23 part(s) of the HUD found by what they stand on`, nothing after `not found`. The fields on no card are in `output-cards.txt`; by their names none is an icon at a thing in the world |
| T-1552, B2 | PASS | A pot of water, berries and then meat put in during the run, first person: pot, both things, icon, count and keys as in the run at all four moments, none left when he looks away (`stew.jpg`: run above, replay below). None in third person; the free camera's picture was from the same place. Nothing named `ForestOverlay_Card` after ESC |

## Two faults, in the inbox

- **I-1732.** An own pot on a fire, then the world is replaced: the game throws the pot down as a real pick-up (`Pot_1_PickUP_Dynamic`) at the fire. WATCH of a run that had no pot shows it (`pot-leak.jpg`: no own pot before, then one). After RESTART of a spot without a pot it lies there, active. Seen 1 of 1 by the list for each, and in 2 more pictures. After ESC the own pot is back on the fire and that pick-up is gone.
- **I-1733.** The own stew starts cooking anew after WATCH of a run whose start state has to be loaded: `_startTime` new, `_doneTime` 0, done 52.9 s of the game's time after the last thing, against 29.5 s without a replay. Timed once; the new start was read twice. What is in the pot stays.

`tasks.py` took T-1552 as confirmed and refused T-1223 (no evidence by a checker): left open.

## Left

T-2296: a finished rack (500 s), eating the cooked piece after RESTART, a look at the burnt piece. T-2153: how far the branches spread, once mended. Sitting 9: not begun.

## The PC afterwards

Game closed by the script, Steam running, not restarted. The round put slot 5 back; `C:\ForestCopies\keep-tester2-0101-12` against the saves: 0 of 48 files differ (kept). Window size 2560x1664. None of the game's options were touched. Copy 2 holds both Dev files. Exit code 1 is for the 1920x1080 line that is known, slot 5 changed by my save, and the inbox written meanwhile.
