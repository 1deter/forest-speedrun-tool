# PC tester-2, 2026-12-24 01:20 to 01:45 UTC: v0.24.501's gates 4, 5, 6 on 93f7075f4 (Dev), copy 2, slot 5

Build id 12345678, saves folder 0, uploads off, speedrun.com key and site token empty, `RecordActors = true`, 1920x1080. The install's game was open beside
it, so times are rough. New ids (not filed in the task file yet): I-1050, I-1051.

**Verdict: item 4 (T-1670 short steps 1 to 5 and 7) PASS, item 5 PASS, item 6 (T-1770) PASS. NOT TESTED: the rest of T-1551 (group and slide, flag, SHOW OVERLAY ICONS off, own Esc menu
during the replay).** Stopped by the context cap.

## Item 4, T-1670 (run left, replay right in `options.jpg`)
| Step | Result |
|---|---|
| 1 WATCH first after a load, own menu never opened | **PASS**: list with OVERLAY, OPTIONS, all five pages (GAMEPLAY, CONTROLS, KEY BINDING seen for the first time), the lit entry. `card 91 with 407 piece(s)`, none "not in the game", no "were not found", no UIPanel error |
| 2 own menu and OPTIONS opened before | **PASS**: the same pictures by eye (the world behind differs: own contrast was 30 in the first, 100 in the second) |
| 3 numbers | **PASS**: contrast 30, both brightness rows 100, right of the box; WINDOWED. Contrast was already 30 when the run began, so its change during a run was not seen here |
| 4 hand and blur | **PASS**: 32 px, tip at 200,696, the real cursor was put at 200,694 (`sendinput.py hover`); `ready, 2 blur(s)` |
| 5 LINES | **PASS**: none over the runner's menu, there again after the real Esc with it up. Third person with the menu up **NOT TESTED** |
| 6 start in ms | waits for one game alone. Beside another game: one hitch of 490 ms after a load, 605 ms the second time |
| 7 bag | **PASS**, one look. The item card and a building's card **NOT TESTED** |

- **I-1050**: GHOST BUILDING TINT (GAMEPLAY) is an empty box in the replay; the runner saw two colour swatches there. The page's other rows are right.
- Sliding: one picture of an earlier run (to KEY BINDING) has the replay's page less far in than the run's at the same time. One sample, not measured.
- Each options page has its own tab buttons: click the one of the page that is open (`Graphics/Button - GamePlay`). That is why the last session's clicks did nothing.

## Item 5, the seam (`seam.py`, `leave.py`; pictures `leaves-1.jpg` a, b, c and `leaves-2.jpg` d, d2, e: before, in the replay, 2 s after, own Esc menu)
38.7 s, 300 m, start state with 4 StickyProjectile; a hut, a bomb that broke it, Esc with OPTIONS. The watcher 6 m from the start with 2 BurningAmmo. In every replay 4 sticky.

| Left by | Own upgrades | Place | Plant zones (of 1688) |
|---|---|---|---|
| a real Esc at the far end | 2 burning | 0.00 m off | 0 differ |
| b real Esc under the runner's menu | 2 burning | 0.00 m | 0 |
| c RESTART (bridge `restart`) while it plays | the start's 4 sticky, right | the start | 0 |
| d WATCH, WATCH again while it plays | 2 burning | 0.00 m | 0 |
| d2 the key's replay, WATCH while it plays, real Esc | 2 burning | 0.00 m | 0 |
| e to the end, 3 s, real Esc | 2 burning | 0.00 m | 0 |

- Each time also: both blurs off, own Esc menu opens, blurs, closes; 3.8 m walked in 0.6 s of input; near plants and trees by eye as before; the clock goes on, from the start
  state's time (WATCH restores the start). Own building icons were not looked at one by one.
- d: the second WATCH of the same run stops the replay (`WatchAttempt`), so no Esc is needed. d2 is the case where one replay follows the other.
- No exception, no `not all kept`, no `not put back` in the whole session's log.
- **I-1051**: over the watcher's OWN Esc menu the route line and the run's words ("Built: Shelter", "Bomb went off", ...) are drawn (`own-menu-lines.jpg`). Not compared with v0.24.500.

## Item 6, T-1770 (`r2b.py 1 3 2`, `r4.py watch`; ended by `ToggleReplayCamera`)
One of 2 bombs burning: PASS. None: none after. 3 poison arrows, bow in hand: 3 after, `BowPoisonMat` again. Saved after the WATCH and loaded: the 3 at the same places 0, 1, 2 with
their material. Log `item upgrade(s) set back` each time.

## For the next session: T-1551's rest
- `python scripts/game-copy.py use C:\ForestCopies\2 --slot 5`; the build of 93f7075f4 is in the copy. Tools `C:\ForestCopies\t53\tools` (your checkout in `g.py`); new ones also in `tools/` here.
- **The bridge's `press Esc` does not end a replay: it opens the own Esc menu during it.** That is the way to step 6. The real key (`sendinput.py key 0 01 0.06`, with the `alone` lock) ends it.
- Group: GROUP OVERLAY ICONS is ON. `ic.py` lists each `HomeIcon` with `_color`, `_type` and place; slot 5's own four are `Home`, colour 1, over 1 km away. Build two huts 18 to 70 m apart,
  compare their `_color` first, then look from more than 25 m + the group's reach.
- Flag: `StickMarker` in the kinds list is my guess for it; read its `_type`. Not tried.
- SHOW OVERLAY ICONS: `PlayerPreferences.ShowOverlayIcons`; it is in the registry, put it back.
- The runs are in `C:\ForestCopies\t53\after\config\ForestOverlay\runs`, the log in `C:\ForestCopies\t53\LogOutput.log`.

## End
Game closed, lock free, copy off. Slot 5 and copy 2's config equal the start (compared by bytes); what the tests left is in `C:\ForestCopies\t53\after`. The account's saves are unchanged.
- Folder 0 has a `Slot1` that was not there at 01:19 and is not mine: left alone.
- Registry: contrast, music volume and mouse smoothing were changed by the test and put back. `Screenmanager Resolution` was 2560x1664 at the start and is 1920x1080 now; the install's
  game was started in the same minute, so whose it is was not found out. Not put back while that game runs.
