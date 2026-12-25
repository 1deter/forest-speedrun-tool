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
| RESTART RUN on the Runs page (over the pause menu), before the first move | 28 to 19 | 100 to 80 | 17.8 |

PLAY was played four times in all: the blow took 20 each time (in the first, 28 to 8). Left with the cannibal after the last one he went down as usual. `check1.jpg`.

## 2. Item 9, a run spot the site does not have: PASS

The site up: RUN NOT STARTED, "the site does not have this run spot" (log: HTTP 404). The site closed: "the site did not answer, try again". No run opens either time.
At the title screen (`check2.jpg`) and in play at 1920x1080 (`notice-in-play-and-feature-box.jpg`): one line, under the code box, clear of the timer's card. Asked for by the bridge's `newrun`, the way PLAY takes.
Seen with it, told only: after a run of a run spot is aborted the notice says "the next run starts a new game", though the category starts from a save. Not compared with v0.24.513.

## 3. Settings > KEYS in the Release build, both files, 1920x1080: PASS

Real mouse wheel, a picture after each notch (one notch near the middle without one): `keys-1.jpg` (both columns), then `keys-2-left.jpg` and `keys-2-right.jpg` to the end.
Every row of both columns has its title above it at every notch; `Undo split` stands under TIMER, at the end together with `Split`, so the lone last row can't come up at this size.
No half row, and in each of the pictures up to the end something moved. Told only: a title can stand alone at the lower edge, its rows under it (TIMER, OVERLAY, FLY, OVERLAY TABS, one notch each).
Not played: back up again, the run file's own Release build.

## 4. Item 8's rest

**`open views` with the run file alone: the list's words don't hold, the build is as before.** The run file has no Views tab at all (RUNS, 100%, SETTINGS, UPDATES), so nothing is offered, `world` neither: "No tab 'views world'", also for run lines and replay.
The tab is one of the practice file's modules in v0.24.513 too (read in both versions' sources). Nothing of the practice file is offered.

**Key caps at 1024x768: PASS**, measured from what was drawn (at 1920x1080 in brackets):
the Runs list ESC 11.5 (14.9); a category's page ESC 11.5, ENTER 11.5 (14.9, 12.2); RULES ESC 11.5 (12.2); the not-valid box ESC, ENTER 11.5 (12.2); the sure-box in Settings ESC, ENTER 11.5 (12.2);
the feature box A, ENTER 11.5 (13.5); the send question ENTER 11.0. `caps-768.jpg`. The sure-box was opened by a call with words of the script's; it is the one box all of Settings' questions use.
The sure-box over a spot (Practice), and the speedrun.com box: not opened.

## 5. The ArgumentOutOfRangeException: older than this build

In the last session's log (09:53:27) it comes after a first death, in the drag into the cave: right after the cave's two scenes were loaded, the surface's two unloaded and the game's own unload of assets ended. The log has only the list's own line, no caller, so whose call it is stays unread.
The copy's kept error log has the same line in nine earlier sessions: v0.24.487 (two), .502, .504, .506 (two), .510, .511 (two). It is I-0972, held to be the game's own. So this candidate did not bring it.
Five first deaths with the run file alone in this session: none. **On the released v0.24.513 at a death: NOT PLAYED**, and no kept log of it has one.

## The PC after it

Game closed, saved window size set back to 2560x1664, Steam running, copy and lock free. Slot 5 and the copy's spots, savestates and runs are as in the backup `C:\ForestCopies\t84`. The copy holds this candidate's Dev build, both files.
The main install, its saves, screenshots and replays were not touched; nothing was sent to the live site or speedrun.com.
