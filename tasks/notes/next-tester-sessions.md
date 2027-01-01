# For the tester sessions: what holds beside the sittings

**What is still open, and who can play it, stands in [`hand-sittings.md`](hand-sittings.md)**, brought up to date 1 January 2027. The lists this page had (sessions AG to Q, 0 to 12, the 156 by kind) are played or moved there;
they can be read at 8477b9a17 (`git show 8477b9a17:tasks/notes/next-tester-sessions.md`).

One tester a session, a fresh one each time, about ten minutes of game. Commands go after `python scripts/play-round.py`, with `--by <tester>`. The tester who saw a thing writes its evidence and closes it. Never two at once. The slot list must say ANONYMOUS before a load. A step that stops: its line says where; play it once more from a fresh start, then note it and go on.

Every script asks for a look at the slot list before it loads a save, once at each start of the game: run it in the background, read its `LOOK at ...` line, look at the picture, then `python scripts/play-hands.py ok` (ANONYMOUS) or `no`.

## On the main install

Every round's command runs with `--main`. Before it: `game-copy.py off` in the tester's own worktree, uploads off, the bridge on, a Dev build; a new worktree's first start builds the bridge's program and seems to do nothing for two minutes. Each of these rounds brings its own config, spots and local website and puts denis's back at its end; the steps that lean on a setting or a key set it themselves. The slot is 1 of the test saves: the list must say ANONYMOUS. `49`'s 3 and `56`'s 1f hold UPDATES against NOT CHECKED here too. Pictures of Settings > GENERAL may show denis's runner name: leave those out of the repo.

**What to look for in G to L**, never played in this form. Beside its own words:
- G, H: T-2290 wants the meat in the watcher's own bag as before the replay. T-1224 the crouch eye beside the dial.
- I: `28 --alone` moves the real mouse over the bag. One look more, no task waits for it (T-2250.md 6): your own menu opened while the runner has the bag, then the book open; say if their cards or cursor lie over it.
- J: T-1080 is the swing as far on in the replay as in the run; T-1184 clothes, armour, blood, mud and the wash.
- K: `3g` is also a part of T-1626, which stays open. L: T-1366 is the ring of a hold read from the file after a new start.


Q: no script hears. T-1296: 27 step 4's hand line (the watcher's own burning torch is silent in a replay, crackles once again after ESC). T-1196: 29 step 3's (steps, a swing, the book, each once at its moment; silent in the pause). T-2292: 34 step 1's crackle, run against replay. Beside it 31 step 1's "nothing is heard that was not in the run" (part of T-1226), and T-1360, closed but never listened to: after a replay the game's own sounds are back, none of the replay's goes on; wrong = a new task. A tester can read the sound's level and count its rises, as the gates of T-2814 did, but not tell one sound from another; so a person's ear, when denis has the time for ten minutes.

For later hand lines: `python scripts/play-hands.py --by tester-2 --slot 5 --wait 7000` in the background, one start, then pieces of python in the running game (`play-hands.py do < piece.py`); `step("9_...", "2")` plays a round's own step (the round's file name without `.py`). A piece must not end near x 638 on the flat place: that is the finish box. It pictures the slot list and loads nothing until `play-hands.py ok`: the list must say ANONYMOUS, the path alone is not enough. If the start stops because the game reads an account's saves, close Steam (never while the other tester's game runs) and start again. Killing a cannibal: wait near him first, `EnemyHealth.Health 1`, `EnemyHealth.Hit 5`, 6 s, then `type DamageCorpse 80`.


T-2251 and T-2252 (round 35 step 6) failed or were not read four times by script, as no cannibal hit him in noclip: if one is near anyway, let it hit him by hand.

Gone, set to wontfix on 30 December, not seen passing (the coordinator's call, not denis's word): T-0824 (WORLD's PREVIEW went with the new filter, T-1066, a5a3cb9dc), T-0597 and T-0726 (the next-death line went with the new Deaths page, T-0759, 7d255ce28).

## Single ones worth knowing

- Round 51 (the website) was played on 27 December on a local copy, 14 of its 17 tasks closed, T-0096 dropped as replaced by the redesign (ad2a21103; the coordinator's call, not denis's word). T-1353 closed on 28 December. Left: T-0037 (the COMPARE page, for denis's eyes).

## Round 7's finish

How the script measures a finish:
- A clean-up of the memory after the finish. The game cleans up once in one to three minutes, for 0.1 s, whenever what the run asks for (76 MB in the three minutes with the tracker on) has filled the heap; saving asked for 411 KB of it (27 December; the send and the finish card were not summed). In a window of some seconds it is mostly chance, and it stood in the way of the question. The script now cleans up a second before the finish. The limit stays 50 ms; in steps 1 and 4 a clean-up that still comes then was asked for by the finish and fails the line, in step 2, whose window is half a minute, it is printed and not judged (T-2670). A finish that asks for much memory without filling the heap is not caught by that: step 4's `Finish memory` lines say how much, and no limit judges it.
- He was put into the end by the bridge, so the frame of that jump was in the finish's number. He walks in now; when he can't, the output says so.
- The bombs: he was being hit. He is put 30 m off for each try. The game's own call ends in the same throw as the key, and the recording hears that throw, so such a bomb counts for what a bomb does afterwards (the run, its replay, its file), not for a line about the key itself; the line says which it was (the coordinator, 28 December). No line of rounds 7 and 29 is about the key.

# The 33 tasks not worth a game test

The plan's 33.

denis, 28 December 2026, card "Close all 32": closed with these reasons, not as "seen in the game" (status wontfix in the task file). T-1712, the 33rd, stays open: it waits for the moderators.

What they were about is gone from the tool:
- T-0603: the name in the game; it reads FOREST OVERLAY now.
- T-0579: panels mode, a close button that was an empty square.
- T-0580: panels mode, a new panel covered the one before.
- T-0581: the first Edit HUD, a button cut by the scroll bar.
- T-0582: the old search, its empty first view.
- T-0583: the first Runs page, a long text and a category picker.
- T-0585: panels mode had no EDIT HUD, the old search found no spot.
- T-0586: the first Edit HUD, a long instruction text.
- T-0736: the old default menu had no switch to hold back runs.
- T-0767: groundwork for the old search.
- T-0772: groundwork for panels mode.
- T-1406: the old search listed keys that only act while held.
- T-1570: ESC did not leave the old search.

Replaced by a later task with its own check:
- T-0793: a shorter wait in loads; T-2210 decides now where it is used.

Only in our own test build, no runner gets it:
- T-0500: commands with which we set up a practice spot from outside.
- T-0885: the look of the button "Let deter see this game".

No game test can show it, the automatic tests do on every build:
- T-0306: small follow-ups of the redesign.
- T-0621: rare ways to lose a problem report as the game closes.
- T-0946: a test that failed now and then.
- T-1051: a refused speedrun.com send no longer removes a good key.

Measured, a known small difference at the start of a new game (exact counts are not critical: denis, 17 and 19 December):
- T-0790: the plain game keeps about 20 more trees from the opening.
- T-0832: about 4 to 9 fewer trees at one place after a save was loaded.
- T-0838: fewer plant places at one place, 498 against 1198.

Passed in the game; what is left is a small thing noted by itself in the list of ideas:
- T-0746: Edit HUD's Inputs page (left: a choice about the replay's keys, I-0099, and the pressed colour's opacity, I-0172).
- T-0777: two keys as one bind (left: long names are cut in one list, I-0173).
- T-1178: a replay over a frozen moment (left: one small jump, I-0384).
- T-1227: the gate of a defensive wall in replays (left: two rare gates, I-0432).
- T-1321: own online spots update by themselves (left: a wrong comment in the code, I-0604).
- T-1565: a spot file that could not be tidied (left: the same for a HUD profile's message, I-0620).
- T-1583: a gun on a rack, a seed in a garden (left: four small gaps, I-0630).
- T-1605: the Run timer's tick in Edit HUD (left: its row in one rare order of clicks, I-0637).
- T-1622: nothing of a building twice in a replay (left: three rare cases, I-0660 to I-0662).

Switched off until the speedrun.com moderators decide:
- T-1712: the 0.4 s freeze at a cave's entry.
