# Mock audit, 2026-12-17, round 3 (main v0.24.473 Dev pair, 1920x1080, Slot 1, practice + run files; uploads and update checks off)

Setup: the `forest` MCP here has no game / run tools, so the game was started via Steam + the launcher's Play press, driven with `scripts/bridge.sh` and `scripts/sendinput.py` (real clicks, keys, wheel; a typing helper). Mocks rendered with LibreWolf headless (`T-0712-timer.html#<state>`; all 18 timer states rendered, not committed). Backups of Slot1 / Slot3 (identical after: removed), cfg, categories.txt, hud/, runs/, segments/ restored; test spot deleted (`delspot`); game closed; main-473 Dev pair untouched. This round stopped at the turn limit.

Edit HUD Timer / Finish / Inputs pages changed in PR 63: frames marked **recheck after merge**.

## Reached
- **Timer 00 IN A RUN, 13 FINISHED first run** (r3-timer-00-inrun, -00b-midrun, -13-finish-first): as round 2 (no comparison, clean). A fresh install shows no timer at all until the first-open box is answered (Timing was off): T-0821 (round 2) still stands.
- **02 LONG SPLIT NAME** (r3-timer-02-longname, -02b): the live panel cuts it with "..." and keeps the delta and time columns: matches the mock.
- **03 LONG NAME FINISHED** (r3-timer-03-longname-finished): the name is cut mid-word at the column edge, no ellipsis ("...CLIFF THEN JUMP"); mock note: "the same on the finish panel". Sev 1 -> inbox.
- **06 TWO SUMMARY LINES** (r3-timer-06-two-summary-lines, in Edit HUD with Sum of best + Best possible time ticked): lines draw small grey under the clock; ATTEMPTS is also there with neither of its own ticks changed (round 2: attempts by default, sev 1). Edit HUD sample frame leaves a tall blank between END and the clock when 4 of 8 shown splits are used (the in-world panel does not). Sev 1, not filed.
- **07 TIMER ONLY** (layout CLOCK, r3-edithud-02-timer-clock): clock alone on a dark chip, as the mock. The page still shows controls for rows that are not drawn (inbox, sev 1, PR 63 recheck).
- **08 TRANSPARENT** (r3-timer-08-transparent, -world): backdrop gone, outlined text, delta chips stay dark. Over a bright sky the ATTEMPTS line and clock are hard to read (outline only). Sev 1, not filed.
- **09 COMPACT** (r3-timer-09-compact-world): right-aligned list matches; the long name (cut) and the ATTEMPTS label are left-aligned in the ragged list. Sev 1, not filed.
- **Edit HUD 05 value typing, 06 one value** (r3-edithud-05-value-typing, -06-one-value, -04-values): Speed page = Show, Place COLUMN / FREE / IN THE TIMER, Text before, Text after, Trend colour; typing shows yellow label + caret. Values list is now flat (no bands, unlike round 1). Edit HUD > Timer (r3-edithud-01-timer): LAYOUT / COLUMNS / UNDER THE CLOCK present (PR 63 recheck).
- **Timer 05 LIVE DELTA PLACED**: the Values page has "Live delta" (unticked, bottom of the list); not ticked for lack of turns.
- First-open box (Overlay features) seen again at the first F2 on a config with all features off: as round 2.

## Not reached (reason)
Timer 01 loading screen, 10 ABORTED, 11 / 17 many splits, 15 / 16 NOT VALID, 18 customised finish (run file / abort key / 23 splits / Edit HUD finish page: PR 63 changes it); HUD 03-08 and Notices 02-06 (events); Edit HUD 02 (changes), 08, 09, 10 (action names, a key picked, adding a key: Inputs page changed in PR 63); Settings NOT SIGNED IN, DELETE box, FIRST START (run file deploy); Updates 01-08; paint 04-06, game 01-02, 100% 01-08. Reason: turn limit (85), most of it spent on getting the game up, a finished run and the typing helper.
Note: in the practice file an enemy captured the player while the test spot was idle (the game's own death, first death) and moved the player into a cave; `restart` on the spot brought it back. Not a UI fault.

## Findings filed (inbox)
See `python scripts/tasks.py inbox list`: finish panel long-name ellipsis (sev 1), Edit HUD CLOCK layout shows unused controls (sev 1, recheck after PR 63).
