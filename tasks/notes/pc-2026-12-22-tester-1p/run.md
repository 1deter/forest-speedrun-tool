# PC tester "tester-1", part 32, 2026-12-22

Goes on from `pc-2026-12-22-tester-1o/run.md` (branch claude/project-thread-i7pswl, 208037a5d). Main install, Slot 1, 1920x1080 window, Dev builds, real keys and mouse unless a row says bridge.

## PR 136 at 51f539d1 (holds PRs 133 to 135 and main 7c61619f)
| Check | Result |
|---|---|
| T-1139: F7 about 10 times a second for 4 s from the mouse click on Slot 1 | PASS: 17 refusals, no restart, load ends at the slot's place |
| One F7 0.3 s after the click | PASS: refused, same |
| RESTART clicked for 4 s, window open (slot picked over the bridge) | PASS: refused 14 times, "Still busy." under the list, load ends as normal. Two earlier tries logged no RESTART at all: the pointer was set only once, before the pick |
| F7, and the RESTART button, at the idle title (spot zzt119w) | PASS, both load its start (`tt1`) |
| T-1055, row off | PASS: 0 sounds in 2 finishes |
| Row on | PASS: checkpoint and slower finish `ui_upgrade_success` (0.85 to 0.88 s), new best `ui_complete` (3.4 s); 0 sounds in 4 WATCHes |
| Game volume 0.5 / 0.1 / 0 (static field over the bridge) | PASS: short sound's peak in the whole mix 0.070 / 0.014 / 0.000 rms |
| Last checkpoint and finish in one zone | Both play, 1 frame (31 to 38 ms) apart; peak 0.142 against about 0.070 for one |
| The row beside its neighbours | PASS, aligned, text fits (`eh1`, `sb_all`) |
| T-1145 | PASS: WATCH of the new best "VS PREVIOUS PB", fits; next run "VS PB" (`vs_c1`) |
| T-1144, 32 letters | PASS: "..." closed and in the open list (`n_all`) |
| Full e2e, practice file | PASS 7/7 |
| runmode, run file alone | PASS 1/1 on a throwaway local site (`lsite.py`). First try failed: my category was not published |

- Sounds were read from `FMOD_StudioSystem.PlayOneShot` with a probe (`F.cs`, `ldf.py <n>`); nobody listened.
- F7 is bound to R in the author's config; `tt.py` sets it to F7 for the test. The author's game volume is 0.
- Found, not from this diff, not run on main: WATCH of an attempt that is not the comparison shows the last finished run's splits (watching 1.05 s showed 2.33, `vsx`). By the code (`RunTimerModule.Splits.cs`, `WatchingComparison`) only the comparison run shows its own; the `ReplaySplits` text promises the watched run's.

## PR 119 at 6124d84a, `RecordActors = true`, spot zzt119w, one fresh launch
- RESTART at 0.58 to 0.63 s of the replay's clock (`rs2.py r:0.3`): **18 cannibals, 5 of 5** (3 asked, 2 more). "EnemyKeeper: waited 22 to 29 ms for 18 cannibal(s) of the setup before".
- **Open: live babies pile up, 4 for each such RESTART.** `activeBabies` was 20 after 5 of them, all switched on, near (1050, 60, 430), about 1.5 km from the spot. The "live enemies N hidden" line went 18, 22, 26, 30, 34, 38. Two plain restarts between added none; a plain restart removes none; a replay left by ESC at about 3.6 s added none. Not run: the head before, main. Earlier parts counted `activeCannibals` only, so they could not see it.
- ESC at about 3.6 s: 18 live, 9 moving.

## Handover, in this order (stopped at the 250k context cap)
1. PR 119: the babies on main and on 66e82cc4 (`lk.py p p r r`, then `activeBabies.Count`), and on the next head. A second fresh launch for the early RESTART.
2. PR 119: WATCH with the inventory open, then the book (`w132.py` has the keys); the end of the replay; Views off; a run without the flag has no enemy lines; cave panels; the preview's hand before and after a replay; full e2e.
3. Alone, after the coordinator says tester-2's game is closed: the recorder's cost and whole frame times, flag on against off, in a fight; a surface quick load against main.
4. Main 7c61619f: the `ArgumentOutOfRangeException` (part 31), T-1038, T-1042, T-1045, PR 112's plain `game launch`, T-0978, T-1016, the Trees pool error, T-1036. None started.
5. After the coordinator says the v0.24.489 tag is there: the release's own files, install left on it.

- Tools: part 31's set with these on top, all in `C:\Users\user\AppData\Local\Temp\claude\s\646802238453\scratchpad\t`. Change the session number in `back.py` and `e2e.sh`; the checkout in `nc.py` / `m.py` is `tester1-108` (its bridge server is built).
- Checkouts, built (Dev): `tester1-108` on 51f539d1, `tester1-109` on 6124d84a.

## End
Game closed; config and plugins put back to the copies from the start (not v0.24.489). `runner.txt` from my game removed. Local site stopped. `game` free, `alone` never taken. No upload to the live site, submission or tag.
