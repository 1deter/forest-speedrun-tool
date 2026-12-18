# UI review list: open design calls and what was cut to match the mocks

One place for the author's later review (asked 2026-12-18): every design
call the UI sweep (PR 73) parked, and every built feature switched off
because an accepted T-0712 mock has no row for it ("match the mock for
now", decisions.md 2026-12-17). Each cut is one switch in code; the code
and the runner's settings are kept, so bringing one back is a flag flip
plus a place in a mock. Details live on each task (`tasks/notes/T-n.md`);
this list only points at them. Remove a line once its task is decided.

## Design calls waiting for an answer

| Task | Question | Options in short |
|---|---|---|
| T-0922 | Practice time precision | one decimal as the mock (now) / the timer's Decimals setting / fixed 2; a delta that rounds to zero shows a plain 0.0 either way (today +0.0 red, -0.0 green); ONLINE shows "0:06.77" in the list and "6.77" in the table |
| T-0923 | In-world modes on 16:10 screens draw 10-13% smaller | one smaller scale (now) / shrink only the key row / wrap the key row between groups |
| T-0928 | Speed value units | the Edit HUD mock's Speed page shows "m/s" after the value; the 2026-10-05 decision says no units on a run screen (now: none) |
| T-0936 | Practice empty screen: F6 NEW SPOT HERE at the foot | the NOTHING YET mock has none (BACK only); ui-pass rev 2 keeps one F6 prompt (now: shown). Since T-0940 it is a working action in play |
| T-0937 | Edit HUD headings and sliders | the Edit HUD mock's 12 px grey headings and 150 px yellow sliders / the dark bands and hairline sliders the closing review gave Settings and Views (now: bands, hairlines, three slider lengths) |
| T-0938 | First-start box at 16:10 | it covers the last letters of SINGLE PLAYER / MULTIPLAYER: move it right of the title menu / keep it centred as the mock |

Made for you to look over (the coordinator's call, easy to change): T-0915, practice keeps
recordings for the best, the last five, pinned **and the run Compare to races now** (AVERAGE's
nearest attempt is often none of the others, and would lose its ghost and replay); every other
attempt keeps its times only. One line in `RecordingDrop.Drops`. Only the run compared at that
finish is kept: switching Compare to AVERAGE later, or its nearest moving to an older attempt, can
land on one with times only (no ghost or replay). KEPT does not list the compared run; ALL rings it.

Settled since: T-0908 (Finish panel width: the author's install sets
`[HUD] ReferenceHeight = 1200`; the default draws the mock's 640), T-0940
(F6 NEW SPOT HERE works with the menu open, author 2026-12-18).

## Cut to match the mocks (held: review after 1.0)

| Where | What is off | Switch | Task |
|---|---|---|---|
| Practice EDIT | the MORE fold: spawn coordinates, cave, delete the start, Quick / Full load, keep loaded, Open on the website, dev notes. A runner has no other way to pick a spot's load type or delete its start | `PracticeMock.ShowMore` | T-0914 |
| Practice EDIT | the notes under Start and On the site | `PracticeMock.ShowRowNotes` | T-0914 |
| Practice pane | the foot lines ("finished 00:10.918 NEW BEST", the "-> spot" breadcrumb); the "Timing is off" / "not timed" sentences (TIMES greys instead) | PracticeMock | T-0914 |
| Practice ONLINE | the DOWNLOADED tag, SPLITS / TOP TIMES bands, DUPLICATE / REMOVE on a downloaded copy (no other way to remove one) | `PracticeMock.ShowOnlineExtras` | T-0914 |
| Views REPLAY | watch details and the "Replay bar values" chooser (the chosen values still drive the bar) | `ViewsMock.ShowWatchDetails` | T-0916 |
| Views RUN LINES | label extras beyond the mock's three fields | `ViewsMock.ShowLabelExtras`, `MarkSpec.Limited` | T-0916 |
| Views WORLD | the Zones row (ALL / NEXT ONLY / OFF) | `ViewsMock.ShowZonesRow` | T-0916 |
| Edit HUD key row | DRAG THE GRIP / MOVE THE COLUMN | `MainWindowModule.ShowGripKey` | T-0916 |
| Edit HUD Values | Freecam, Trajectory preview, Bomb boost preview, Dump status, the update check (Dev lines) | `HudLines.DevLinesListed` | T-0919 |
| Edit HUD Values | total speed, velocity, passengers found, loads, items carried, logs, current spot, practice messages, load-removed time. Logs was on by default and has no readout now | `HudLines.ValuesCutToMock` | T-0919 |
| Edit HUD Timer | the 100% LINES chooser (the lines under the clock still draw from the saved choice) | `HundredTimerLines.ChooserCutToMock` | T-0919 |
| Edit HUD Inputs | the colour's name beside the swatch | `InputOverlayModule.ColourNameShown` | T-0919 |
| Timer page | Clock on its own; clock coloured ahead / behind; Delta decimals row; Segment delta, Best segment, load-removed split columns | T-0849 | T-0850, T-0851, T-0852, T-0853 |
| Finish screen | Golds line; the mock's Sum of best line | T-0849 | T-0854, T-0855 |
| Settings | Runner Name's SPEEDRUN.COM tag; a reason on the greyed DELETE | T-0865 | T-0856, T-0871 |

Kept although no mock has it (forest-ux's call, check 5: it is the only
way in): Views REPLAY's "Comparison run WATCH" row (T-0886; note on
T-0916).

Not a cut, waiting for a live read: Timmy's drawings read "Drawing N"
until their names are read in game (`BookWords.DrawingsNamed`, T-0921).
