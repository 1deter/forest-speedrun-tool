# The gate of v0.24.514 on the PC, 25 December 2026, second session (tester-1)

Candidate c7526263, Dev build deployed at 08:26 UTC, both files, the game copy, slot 5 (folder 0, ANONYMOUS), 1920x1080. Known and not
played again: the start's two logs stay on the shoulder after a replay.

## Step 9: PASS

Save asked with the call a shelter's button makes (`PlayerStats.JustSave`), not by holding the key at a shelter.
- In the replay: GAME NOT SAVED, "a replay is on, leave it first", no slot screen.
- After leaving (once by the camera's switch, once with the real ESC key, asked every 0.1 s): refused before the `your own game is back` line (0.47 and
  0.55 s) and for more than a second after it, "your game is still coming back after the replay". Then the slot screen opens.
- The slot's files: unchanged (hash and time) after both.
- Saved after that, title, slot 5 loaded: the list is as before the save but for energy, fullness, thirst, battery and the clock running on.
  The axe is in the hand and the shoulder is free after the load.

## Step 10: PASS

Closed in the middle of a replay, once by the game's own quit, once by ending the process: every file of the slot has the same hash and time as
before WATCH, no new file or folder.

## Step 7: FAIL with cannibals near, the rest passes

**No enemies: PASS.** WATCH in the first-move wait took 1.67 and 1.05 s, as fast as else; after leaving he waits for the first move again, then walks and takes damage.
ESC (real key) 0.35 to 0.9 s after the input began, so while the own game was being kept: `cancelled before the start was loaded`, waiting again at once, walks, takes damage.

**Start that can't be read (file cut to 200 bytes): PASS.** START STATE NOT RESTORED, "start state unreadable: no data line"; the replay plays, he stands held and unharmed in it.
Left by the switch and by ESC: `your own game is back, 0.66 / 0.53 s`, walks and takes damage (asked 2 to 4 s after), list as before.

**Three cannibals at 4.7 to 5.2 m, four bone pieces on, god mode off (`e2e-g-camp`), WATCH of `e2e-g-arm` in the wait, Space pressed in the loading in the first four:**

| ESC | armour lost for good |
|---|---|
| while the start loads | 4 of 8 tries |
| once the replay is on (0 to about 1 s in) | 1 of 7 tries, piece 1 from 40 to 4 |

Worst: pieces 4, 40, 40, 40 before WATCH, 0, 0, 12, 40 after: two of four bone pieces gone. Health stayed 100, no blood, no infection, no unfinished attempt.
Read line by line in one of them (seconds after the RESTART; ESC at about 7.2):
7.81 the first piece breaks, 8.52 the pieces are 0, 8, 40, 40, 9.22 they are 0, 0, 12, 40, 9.80 the world stands again.
Log of that try, in its order:

    Deaths: no damage (noclip or a replay), health 100.
    Savestate restore start state of 'e2e-g-arm' in place: starting.
    Deaths: damage back on (noclip or a replay), health 100.
    Replay camera: cancelled while the start loads - Esc.
    Savestate restore start state of 'e2e-g-arm' in place: done in 210 ms
    Replay camera: start restored, surface.
    Replay camera: not started - cancelled.
    Savestate restore 'the watcher's own game' in place: starting.
    Load timing: hitch 216 ms
    Savestate restore 'the watcher's own game' in place: done in 196 ms
    Replay camera: your own game is back, 0.96 s after the replay.
    Run 'e2e-g-camp': held after the restart (start) until your first input.

So the ESC gives the damage back at once, while the start's load and then the own game's load still run, and the cannibals hit in that time
(what the lines show; the code was only searched for the log's text). The pieces are also hit between the own game's load and the hold.

Older, not this version's (not compared with v0.24.513): a plain RESTART next to them loses armour too before the wait begins: 40 to 4 on the first piece
within 0.5 s, in one of four a whole piece.
