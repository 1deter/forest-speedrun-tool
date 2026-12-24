# PC tester-2, 2026-12-24 04:24 to 04:45 UTC: I-1196's questions answered; v0.24.503 set up, **no gate judged yet**

Stopped at the 250k context cap. I-1196 parts A to E: `I-1196-answers.md` (2c35fa31d). Part F is open.

## v0.24.503 (947312b0a, Dev, calls itself v0.24.502), copy 2: where it stands

| Item of T-2094.md | State |
|---|---|
| 1 `e2e.py`, all | not run |
| 2 the log | first start and one recorded run: none of the listed lines, no exception but Steam's own. **No replay played yet**, so not judged |
| 3 T-2151, T-2150 | run recorded, own things built once, then the game was closed for tester-1. Nothing measured |
| 4 to 8, 10 to 12 | not started |
| 9 | tester-1's |

T-2151's "one more ilscan" (read, no game): `Cook.CookMe` and `OverCooked` are called directly by `Cook.OnStatusUpdate` and by the load's coroutine, `CookMe` by `Cook.Start` too; `CookStew` holds
its `Cook` in `_cookController` and only cancels / invokes by name in `UpdateCookController`. `enableEffigy.die` is called directly by `CoopEffigy.OnLitChanged` (co-op);
`ShutdownFire` by nobody. Only `FireDamageTree` derives from `FireDamage`, and it has no `Update` of its own.

## Go on from here (`C:\ForestCopies\t56`)

- Deployed: the Dev build of 947312b0a is in copy 2. Tools: `t56\tools` (a copy of 24d's with the paths changed); `g.py` line 3 names the checkout `festive-mendeleev-ae4412`, whose
  git-ignored `.forest-root` points at copy 2. A new checkout needs both.
- Take the `game-2` lock first (`loop.py lock take game-2 --by tester-2`), then `launch.py`; read the build id in `t56\title.png` (12345678 also with Steam running, seen once).
- `hold.py own`: loads the start state of the recorded run and builds the watcher's own fire, rack with food, collector, sap collector, two effigies (one lit), meat in the bag, and keeps it as
  savestate `e2e-own`. **It needs slot 5 loaded first** (`rec` does that by itself, `own` does not). Its first go had two faults, mended but not tried in the game: the effigy was not lit (its component is off until the
  player stands at it, `Light` turns it on) and collector, sap and stats were not in the list (their namespaces).
- `hold.py case <name> <from s> esc|tog|restart|state [keep] [watchon <n>]`: new steak, numbers before WATCH, in it twice and after it, only what differs; `watchon` samples every 6 s after.
  **Never run yet.** T-2151 1: `case s1 60 esc watchon 9`; 2: `case s2 0 esc watchon 9`. Steak: 25 s to cooked, 90 s to burnt here (not 60).
- **The recorded run may have no rain:** no rain can be seen in its pictures (`hold_run.jpg`) although `TurnOn Heavy` gave no error. `rec` now prints what the rain objects say (`Rain`); record it again (1.5 min)
  if they are off. T-2150 needs a rainy run.
- The run has: a fire lit before it and broken at about 8 s, an own fire lit at about 18 s with food on it, a bush set alight, 72 s long. `hold.json` names it.
- Official runs (T-1690): `t56\srv\a\b\lsite.py <checkout> <port>` starts a local site with a new-game category that ends at a cave (worked on 5095, stopped again; the site is built in the
  checkout). Copy 2's `[Site] Url` is still `http://127.0.0.1:9`. The bridge's `press` / `axis` should count as keys by the code of `ActionRecorder`; not seen.

## End

Game closed, local site stopped, no lock held. Folder 0 equals the start by bytes. **Not put back, on purpose, for the next session:** copy 2's config (the start is `t56\config-start`; put it back
with `t56\tools\fin.py`, then `t56\back.py`), and the stored window size, 1920x1080 as I found it: 2560x1664 at the very end. `C:\ForestCopies\2` holds the new build.
