# PC tester-2, 2026-12-22 from 10:33 UTC

Game copy 2, Slot 4, bridge and probe only, no keyboard or mouse. Follows `pc-2026-12-22zb-tester2`. Uploads off, speedrun.com key empty.

## Handover (stopped at the session's context cap)
Unfinished, in this order (new heads from the coordinator first):
1. **PR 119 at c8de7b84** (its Dev build is in the copy):
   - T-1172: only a savestate's Full load in the replay's FIRST second is left (`loads.py <n> full full <savestate> s-16a000000001 nf1 0.3`).
   - Movement: a running male cannibal with sudden stops (`hopf.py <n> nf2 fight`, then `jump.py ../out-c nf2 0`), the boss (`bossrun.py`, `bosswatch.py`), a thrown cannibal.
   - Next head: the counts below again, the animals (`hopf.py <n> na2 animals`), the full e2e.
2. **Skinny test:** not started. Fresh launch, `slot.py 4`, FIRST `call player GameObject.SendMessage NotInACave`, then `skinny.py <n> cap,restore,full 543 -240 46`.

State: game closed, lock game-2 free, the copy's config put back from this start's backup, spots and start states out, checkout friendly-gauss-84c4dd unbound. Left in the copy: savestates ql26, qlb26 (18 enemies), qlh26 (8 enemies, axe held), my run of 9.928 s at t16 surf. No new saves backup was made: nothing was saved to a slot, the last one is `C:\ForestCopies\saves-backup-t25-start` (10:15 UTC today).
Tools: `C:\ForestCopies\t26\tools`, probe `t26\rprobe\R.cs` (last number 221), notes in `notes-c`, output in `out-c`. New: `loads.py`, `two.py`, `cie.py`, `pcave.py`, probe class `Lo` (a load at a replay's clock time, then what is seen). For the counts on a spot with 18 enemies, t19 long was given a start state (`Rep Cap`) and checkpoint states; both are deleted again.

## T-1172 at c8de7b84 (main in): a load during a replay ends it: PASS
15 loads called at the replay's clock time by the probe and watched 12 s (Full load 26 s), and one quick load over the bridge at 8.2 s (`cie.py`, looked at 2 s after).
- **Every one of the 15** (11 quick, 3 checkpoint, 1 Full): camera off in the same frame, log `off - a state is restored`, the runner at the load's place from 0.4 s (Full load 3.2 s) to the end. Calling the Esc end afterwards moved nothing (called over the bridge, not a real key).
- **Hands:** the 7 loads of a state with the axe held (3 checkpoint, 3 quick, 1 Full) ended with the axe in hand; the others, captured empty, stayed empty.
- **No cave switch afterwards:** a run that enters a cave at 2.0 s, quick load at 1.0 s: no switch in the 12 s after. Control: the same replay left alone switches at 2.00 s (3 of 3).
- That run (`pcie.run`) is EDITED: a real recording with the cave entry and the broken panel's place written in by hand.

### Live enemies (probe: awake `mutantAI`)
| Load | State holds | Replay clock | Before WATCH | 10 s after |
|---|---|---|---|---|
| quick qlb26, from t16 surf | 18 | 0.07 / 0.30 s | 8 | **13 / 13** |
| the same | 18 | 0.90 / 4.0 s | 8 | 18 / 18 |
| quick qlb26, from t19 long | 18 | 0.11 / 0.36 s | 18 | 18 / 18 |
| quick qlh26, from t19 long | 8 | 0.12 / 0.36 s | 18 | **7 / 7** |
| the same | 8 | 4.0 s | 18 | 8 |
| checkpoint, spot with a start state | 18 | 0.11 s | 18 | 18 |
| checkpoint, spot without one | 8 | 0.11 / 4.0 s | 8 | 8 / 8 |
| Full load qlh26, from t16 surf | 8 | 4.0 s | 5 | 17 (no control without a replay) |

**So these loads can lose enemies in the first second too, up to 5 of 18; from 0.9 s on none did.** Not in the table: the quick load at 1.0 s of the cave run gave 15, all 15 cannibals of its state; the 3 babies were gone since my own cave messages earlier.

**The same happens with NO replay** (`two.py`): a restart, then a load 0.3 s later. qlh26 from t19 long: 7 of 8, the same as in the replay. qlb26 from t16 surf: 17 of 18 (13 in the replay). Two restarts of t19 long 0.1, 1.5 or 5 s apart, and qlb26 from t19 long: 18 of 18. One reading each. WATCH restores the start state itself, so a load in its first second is a second restore on top of the first; right then the count is doubled (33 for 18). Likely two restores overlapping, made worse by the replay in one case; NOT proved.

## A panel from a cave loaded during the replay: PASS
`cie.py`, `pcie.run`. The 36 `CIE_Props` panels are not loaded on the surface. The replay switches to Underwater Cave 2 at 2.0 s: 36 there, whole. After the break at 6.12 s: 35.
- Ended by Esc, and by a quick load, at 8.2 s: `panels put back (the replay ended) - 0 healed, 1 rebuilt`, then on the surface 0 loaded, and back in the caves 36 of 36 whole.
- The cave is unloaded and loaded again between, which alone would bring a whole panel; that the replay itself put it back rests on the log line.
- **New fact (I-0376 had it open): `CIE_Props` does stream.** Of the 15 cave names only Underwater Cave 2 brought it, and so does a cave state with no cave named (all cave scenes, 17 loaded). The panel at (39.5, 82.0, 668.9) is loaded on the surface too.

`loads-panel.jpg`: checkpoint load at 0.1 s | quick load at 1.0 s | Full load at 4 s | the replay after its panel broke.
