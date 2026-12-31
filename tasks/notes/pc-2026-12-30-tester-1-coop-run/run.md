# Official co-op runs, first try in the game (T-2806, PR 225), 2026-12-30, tester 1

Dev build of 958ce4f36 (shows v0.24.531), the run file alone, in `C:\ForestCopies\2` (host) and `3` (teammate), 23:23 to
23:42 UTC. Steps: tasks/notes/T-2806.md. **The run itself works from START GAME to the end panel. PR 225 is not ready to
merge: two faults stop real runs (A, B).** `Co-op run: not found in this game` came in neither log. No firewall question.

## Faults

**A. A teammate's tool takes the lobby for a load and waits (step 2, 3 of 3 joins).** `Run start: 'Co-op try' waits for the
load under way`, no `joined '...'` line in the lobby.
- Start within 3 minutes: it goes on when the world has loaded (waited 88.3 s and 22.7 s), and the attempt was right.
- **More than 3 minutes in the lobby: `did not start - the load before it did not finish within 180 s`, no attempt**
  ([2-timeout.txt](2-timeout.txt)). It does not try again for that lobby.
- Cause, read live in the lobby: `Scene.FinishGameLoad` False, `LevelLoadingOperation` null, `IsDeserializing` False.
  `RunStartLoad.Start` asks `GameLoading.UnderWay`, which excuses the title but not the lobby's scene
  (`SteamStartSceneNGUI`). A joined preset presses nothing, so it has no load to wait for.

**B. HOST or F7 inside a hosted co-op game does nothing (steps 7 and 9, 2 of 2).** Unity: `Coroutine couldn't be started
because the the game object 'Panel - Main' is inactive!`
- Once in normal play, pause menu closed: the open attempt was ended ("reset"), then both players simply stood in the same
  world. Once in the end cutscene: 60 s later `did not start - the title screen did not come`. (In normal play the games
  were closed before those 60 s were over.)
- Cause (IL): with Bolt running `MenuMain.OnExitMenu` starts `WaitForBoltShutdown` as a coroutine on itself, the pause menu's
  panel, which is off while the menu is closed. The tool closes an open menu first (`MenuClose.IfOpen`), so it is always off.
- Before that point `OnExitMenu` has cleared `UniqueIdentifier.AllIdentifiers` and the `WorkScheduler` instance and set
  `exitingToMenu` and `selected`. Read after: `exitingToMenu` True. So the game that goes on is damaged, and a second call
  returns at once (`selected`; from IL, not tried).

**C. Smaller.**
- A teammate who has never picked a category and presses F7 reads "pick a category", not "the host starts the next run"
  ([picture](step9-teammate-f7-no-pick.jpg)). `StartNewGame` asks `JoinedAttempt` only after the pick is checked.
- Teammate's control line: `the game's collected line NOT hidden`; the host's says hidden. `Start` calls `ArmPick(null)` for a
  teammate, so the patch is likely never made there (reading, not checked). The game's line was not seen in a picture.

## Per step

| Step | Result | Seen |
|---|---|---|
| 1 HOST from the title | PASS | HOST GAME screen by itself, the host's log line ([1-lobby.txt](1-lobby.txt)) |
| 2 lobby, join | **FAIL (A)** | The host's line is in the lobby and the teammate's tool finds it, then waits. `isClient`: True on the teammate, False on the host |
| 3 START GAME | PASS | Both in the picked wreck, control line at the change to view World with `FpCharacter` on, 2 players on both ([2-start.txt](2-start.txt), [3-control.txt](3-control.txt)) |
| 4 own clocks | PASS | Host 1.480 while the teammate stood at 0.00; then 9.201 and 1.50 ([picture](step4-clocks.jpg)) |
| 5 the end | PASS | 1/2: no line, clocks run on. 2/2 at 1:24.558 / 1:16.785, Esc 0.9 s later: `no longer every player` on both. Again 2/2 at 1:40.059 / 1:32.273: both ended at exactly that, the clock was at 1:41.063 / 1:33.276 ([5-panel.txt](5-panel.txt), [5-end.txt](5-end.txt), [picture](step5-times.jpg)) |
| 6 reports | PASS, one part not judged | Same team word, `2`, the same `newgame` hash on both and as in the start line, `all-ready` / `all-ready-off` / `all-ready` as played. Neither report has a line that calls the hash right or wrong. Verdict "not valid" is the bridge and GodMode |
| 7 HOST from inside a game | from single player PASS, **from hosted co-op FAIL (B)** | [7-from-solo.txt](7-from-solo.txt), [9-f7-picked.txt](9-f7-picked.txt) |
| 8 BACK, CREATE LOBBY again | PASS for what was played | The line came a second time, the teammate was sent to the title and joined again, the run started on both ([8-back.txt](8-back.txt)). Not seen: `the lobby was left before the game started` (the teammate's wait had already timed out through A). BACK to the title not played |
| 9 F7 in the run | **host FAIL (B)**; teammate PASS with a category picked, else C | [9-f7.txt](9-f7.txt), [picture](step9-teammate-f7.jpg). Another team word: not reached |
| 10 practice file on the teammate | not played | |
| 11 CONTINUE | not played | Needs a saved co-op character, which the game would write into the author's own save folder |
| 12 single player | start PASS, end not played | Skip, x3, control after 11.7 s ([12-solo-start.txt](12-solo-start.txt)); the cover was not watched |

10, 11 and the end of 12 were left because the session was at its size limit; they fit the retest after A and B.

## Good to know

- Step 3, "the axe is held": it is given into the inventory (`AmountOf 80` = 1 on both), nothing is in the hand
  (`RightHand` empty). That is what `GiveAxe` says it does.
- **The host's opening waits for the host**, for minutes: FSM state `enablePlayer` until the book is taken off the tray, or
  Space. That is the game's own (IL: `beginPlaneCrash` sends "continue" after `getBook`). A teammate has no book and had
  control about 2 minutes earlier. The skip was pressed by the bridge; the full opening was not watched on the host.
- `NullReferenceException ... CoopTreeId.State_Pristine` in the teammate's log as the world loads, both sessions; no plugin
  code in the line read. Whether it comes without the tool was not checked.

## The scripts

- `run_pair.py lobby` stopped where fault A is (it waits 30 s for `joined`); `start`, `log` and `close` worked first time.
- `end.py` / `fin.py` play step 5 in an official run (`tp` is refused there, so the place is set by hand). `drv.py` + `s8.py` /
  `s9b.py`: steps 8 and 9. `AutoJoinAfterMPInvite.SetInvitedToGameId <lobby>` at the title invites a running copy again, no
  restart needed. They hold paths of `C:\ForestCopies\t2806`.
- `newrun` stores no spawn, so F7 after it says "Pick a spawn first": the test's, not a runner's.

## Left behind

- Both games closed, Steam running (not restarted), locks free, `game-copy.py off`, window size back at 2560x1664.
- Settings and category lists of both copies byte-equal to the start, their plugin files put back as they were.
- Saves equal to the start (backup `C:\ForestCopies\t2806\saves-start`); the empty `Multiplayer\cs` folder the second game made
  is removed.
- **Not from this session:** the save folder holds a full copy of itself, `TheForest\TheForest`, made at 23:19 before this
  session began. Same content as the real saves. Left alone.
- Logs and pictures: `C:\ForestCopies\t2806`.
