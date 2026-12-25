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
