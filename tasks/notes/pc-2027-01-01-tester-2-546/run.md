# Version 546's test: T-2856, T-2854 step 2, the wall of sitting 5a. tester-2, 2027-01-01

Dev build of a7a6d1359 (calls itself v0.24.545), test copy 2, slot 5 (list looked at: ANONYMOUS), `alone` held, site token empty, address a local site. One start. All printed: `output.txt`; pieces: `tools/`.
"Stands" = `instances[i]` there and active, for Meds (5), Coins, Coins (1) of the snow camp.

## T-2856

| Step | Result | Seen |
|---|---|---|
| 1 capture | PASS | Two meds and a coin taken: `Meds 00111`, `Coins (1) 00111011`, the same 5 s after the capture (`step1.jpg`). Log: 8 read, 3 thing(s) not there; 8 given back, 8 as the game filled them |
| 2 Quick load | PASS | One more med and coin taken, `restore`: both stand again, the first three stay gone. Two more at once: the same |
| 3 just after a capture | PASS | A med 1 s after, a coin 3 s after: both stay gone, also after 400 m away and back. (The first press at 3 s, and two more, hit nothing; played again until one did) |
| 4 WATCH with a start | PASS | Start far from the camp, and start at the camp: after ESC as before WATCH |
| 4 WATCH without a start | PASS, one limit | Taken, 400 m away, capture, WATCH, ESC, back: still taken. The replay was ON 3.2 s after the capture; the moment WATCH was asked for was not timed. The log shows the give-back before the scene was filled (`0 as the game filled them`) |
| 4 ESC, take, capture | PASS | Capture 1.6 s after ESC (third try took the coin): stays gone |
| 5 quick captures | PASS | Two captures 0.2 s apart; a capture 0.3 s after a Quick load: nothing more gone. Files 2 and 3 load right as well. (The two `DIFFERS` lines of piece 5b are my script's: its expected values were missing; the readings are the right ones) |
| 6 Full load | PASS | As at the capture |
| 7 caves | PASS | Put into a cave and out by teleport, not on foot: all stands again, the game's own doing. A cave state loaded at the camp and the camp's in the cave: no error |
| 8 older file | LOADS, NOT AS WRITTEN | See below |
| 9 times | PASS | `camp zones read` 1.39 and 1.55 ms at the camp, 1.37 ms 400 m away. Quick loads 166 to 195 ms (the notes of 545: 168 to 196), one of 223 and one of 302 ms; the capture of a WATCH 47 to 51 ms (545: 48). Full captures 332 to 405 ms, no number of 545 to set them against |

Both numbers of the log were 8 and 8 each time; with two captures, or a load and a capture, in quick succession 8 and 16, as the page says they may not fit.

**Step 9's reading:** the log's `Replay start` line names it only in a frame of 50 ms or more, and it was in none. Read from `WatchCost.Frames` while the replay began (`tools/9b.py`).

**Step 8:** no file of v0.24.545 is left in the copy. I played this version's file with its `campzones` line taken out, and one of v0.24.505 (loads, no error). With the line gone, what was taken BEFORE the capture stayed gone, where the page says all stand. What was taken after it stood again.
Seen at the same time: the zone's marks say untouched (253 each) and the things are there but off. The log says the pickups step removed things "taken before the capture", so most likely the file's older `pickups` list does it: a guess from those lines. In session 545f the same load made all stand, with the 545 build. A true 545 file in this build was NOT played.

## T-2854 step 2: PASS

A med and a coin taken beside the camp, WATCH at once, 3 s before the run's cave, ESC inside it: 2 and 8 s after it the same gone, the others there. Log: `3 plant zone(s) put back as they came in again`. Played three times, right each time.
Seen ONCE and not explained: in the first one's pictures (`replays.jpg`, upper pair) an orange suitcase and two cans lie by the frozen man after ESC that were not in the picture before WATCH. I had not touched them. In two repeats with a list of every pickup and mesh within 14 m (pieces 12, 14), one from a fresh way out of a cave, only loose stones, a stick and the like differed (`cave-replay.jpg`, `fresh-from-cave.jpg`).

## The log

One clean start, many Quick loads, one Full load: no error and no warning of the plugin but `FirstPersonCharacter not found yet` at the title. Steamworks' own line comes with a start from the exe.

## Sitting 5a

| Task | Result | Seen |
|---|---|---|
| T-1589, the wall | PASS | Four strokes at 1.6 m: health 400 to 285, 3 meshes changed in the run, 0 differ in the replay (`wall.jpg`) |
| T-2254, log holder's card | NOT SHOWN | It stays a blueprint (`Ghost_LogHolder`), so there is no card. It has to be finished first |
| T-2152, cabin and raft's repair | NOT PLAYED | |

## The PC afterwards

Game closed by the script, no crash. Steam runs, not restarted. Window size put back and read. Saves put back from `C:\ForestCopies\keep-tester2-0101-546a`, kept. Copy 2 holds this Dev build. The round's `PROBLEM` line about 1920x1080 is the known one.
