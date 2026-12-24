# PC tester "tester-1", 2026-12-24 from 00:55 UTC: v0.24.500's smoke (T-1892), v0.24.501's items 1 and 2 in part

Main install. Follows `pc-2026-12-24-tester-1cr`. Sends off, key and token empty in the test config. Stopped at the session's 250k context cap. **Nothing found against v0.24.501 so far; its gates are not finished.**

## v0.24.500, T-1892
| Step | Result |
|---|---|
| Update from v0.24.499, game started through Steam | **PASS**: AVAILABLE, UPDATE, DOWNLOADED; both files and the updater installed, hashes equal the release |
| RESTART TO INSTALL (Enter), v0.24.499's script, `steam_appid.txt` moved away as I expect on a runner's PC (not checked on one) | **It did not come back by itself.** Steam's box at 21 s, `Running` stayed 1; the script started the exe at 112 s; that game started a second one at 135 s, both gone at 136 s. The end 1cm saw for an exe start without that file. The update was in |
| Title | **PASS**: v0.24.500, build id 12345678 (exe, Steam closed) |
| Timed spot, WATCH, ESC, release files | **PASS**: 3.568 s; plays; back at the same place, health 100, stamina 55; no exception |
| Live site | **PASS**: practice page; Andromeda bridge plays 1 s a second for 10 s, no page error (`cdp.py`, headless Edge). The official category links only to speedrun.com, so no official run page was there to open |
| e2e smoke on the tag's own Dev build; an official run and its WATCH | **NOT TESTED** |

## v0.24.501, frozen 93f7075f4, Dev build (calls itself v0.24.500), exe start, Steam closed, build id 12345678
| T-1772.md | Result |
|---|---|
| 1, `e2e.py` | **PASS** 7/7, against a local site. `runmode` ran its part with the practice file; **the run file alone NOT TESTED** |
| 2, T-1226 step 2 | **PASS**: 0 of 1688 zones differ 1 s and 15 s after ESC, runs of 300 m and 700 m. WATCH three times (ESC at the far end; back at the start; 0.5 s after a jump of about 230 m): 0 differ. During the replay 4 zones did differ (1 on the 700 m run), so the loan is at work |
| 2, step 2, never used plants | (130, 87, -718), all `FE`, showed in the replay and is `FE` after ESC. The replay itself never turned one to `FD` / `FC`, so putting that back was not exercised |
| 2, step 4, a save in the replay | **PASS**: saved into my Slot1 at the run's far end; the replay stayed; log `a save during a replay, 8 plant zone(s) written as they were before it` (then 4); after ESC 0 differ; that save loaded: 0 differ |
| 2, step 4, a run into a cave and out | **NOT TESTED** |
| 2, step 5, restores | **NOT TESTED** |
| 2, step 2: save and load after ESC; FREE CAM look for plants left standing; ESC in the first second *while zones fill* by eye | **NOT TESTED** |
| I-0970, sea plants | **NOT TESTED** |
| 3 to 7 | **NOT TESTED** |

- One zone more was showing after the second ESC than before WATCH (168, 81, -731), its data the same. Not looked at by eye.
- In no log of these replays: `not all kept`, `not put back`, or an exception from the far views.
- The four problem reports held in my test config were read: three `SteamAPI_Init() failed`, one `Steamworks is not initialized`, both from starting with Steam closed. That likely explains 1cr's two as well.
- Seen once in the Dev log, not looked into: `GlobalDataSaver this._intData.Count missmatch (858/0)` and `GameObjects can not be made active when they are being destroyed`.

## How to go on
Order: rest of item 2 (step 5, the cave run of 4, I-0970), then 3 (**ALONE**), 4 to 7. The run file alone (`runmode`, T-1691 1 and 2) in one sitting.
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\851094846280\scratchpad`: copy, replace that id and `wizardly-zhukovsky-e038c5`, take your own `bak`. `t\dll\n501` = this Dev build, `rel500` = the release. Checkout: branch claude/project-thread-ibktlq is the frozen commit plus notes; build `scripts/build-mcp.py` and the test CLI there.
- Start: `slot1-out` as `0\SinglePlayer\Slot1`, `tc.sh`, the two DLLs, `spots0.py`, `fl.sh`, build id, `load.py 1`.
- Item 2: `python -u z0.py` (writes spots zz3 and zz7, loads the probe `mp\zp\out\Zp1.dll`, records both runs, 1 min), `z2b.py` reloads the slot, `z2.py zz3 a`, `z2c.py`, `z4.py`. Recordings kept in `keep501`. `spots(keep=("zz3",))` writes the spot as Keep loaded; a start state: `call <practice module>.CaptureStartState #segment` (not tried).
- `mp\foot.py` is the walk through the Cave 5 door for item 3.
- e2e: `gw.py`, `lsite.py <checkout> 5085`, `tc.sh http://127.0.0.1:5084`, `E2E_SITE`, `E2E_TOKFILE`, `e2e.sh`: 3 min.
- The app's own browser pane draws no frames while hidden, so a replay stands still there; use `cdp.py <url> <png>`.

## End
Game closed; v0.24.500's release files and its updater installed, v0.24.499 as `.bak`; config, saves, runner.txt and `steam_appid.txt` compared equal to the start; borrowed save out; window size set back to 2560x1664 in both registry views (`regset.py`; the games had stored 1920x1080). Local site stopped. Nothing sent. Steam started from the terminal panel.
