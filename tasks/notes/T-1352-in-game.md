# In-game check: the picture follows a RESTART into the first-move wait (T-1352)

Cause and reads: tasks/notes/pc-2026-12-23-tester-1be (claude/project-thread-ipnz35).
Uploads off. Never print the config whole or list environment variables.
Spot with no start state, starts on the first input, spawn some 10 m from its finish.

1. Finish it, open Practice > ONLINE, click RESTART, touch nothing: the picture
   stands at the spawn at once, not at the finish; the finish card is gone; the
   splits panel still has the last times. Read player, player_BASE and MainCamNew:
   within 0.3 m of each other level. Time scale 0.
2. The same from Practice > LOCAL, and with F7 with no window open.
3. While it waits, walk nowhere and RESTART another spot 10 m or more away:
   the picture goes there.
4. W: the first frames show no jump or slide of the picture.
5. Auto-restart on: finish; after the restart the card is still up while it
   waits, and closes with the first input.
6. WATCH the finished run (F9), Esc: the card behaves as before this change.
7. A spot with a start state (Quick load), one captured on a rope and one in the
   air: the picture and hands as before.
8. Pause menu opened and closed in the wait: the picture stays at the spawn.
