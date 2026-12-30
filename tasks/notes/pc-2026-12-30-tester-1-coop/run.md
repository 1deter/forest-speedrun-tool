# The co-op checks with the mended script (T-2805), 2026-12-30, tester 1

Dev build of 072fb025f (shows v0.24.531) in `C:\ForestCopies\2` and `3`, 20:10 to 20:13 UTC. **One player: everything passed.
Two players: not played.** The script refused to start copy 3: no active incoming firewall rule names its game, and
there is no yes from denis for `--may-ask`. The refusal is the script's own guard and worked as meant.

| Step | Output | Result |
|---|---|---|
| `alone` | [1-alone.txt](1-alone.txt) | PASS, first try, nothing by hand: started through explorer.exe, Steam was there, lobby, world (42 s) |
| `check --alone` | [2-check-alone.txt](2-check-alone.txt) | PASS: 0 failed, 0 not read, 0 stopped (93 s) |
| `close` | [3-close.txt](3-close.txt) | PASS |
| `try` | [4-try.txt](4-try.txt) | REFUSED (exit 2), copy 3 has no firewall rule. Nothing was started. Not tried again: the rules had not changed |
| `check` (`seen`, `look`, `end`, `wait` both ways) | - | NOT PLAYED, needs `try` |

No picture of the game was taken between the clicks inside the script; the pictures are the one after `alone` (looked
at: he sits in the plane, PRESS SPACE TO SKIP) and those the checks take. Whether joining still needs a hand is
therefore **not known**.

## The checks, one player

- `wait` PASS: the world ran on (time scale 1, 2.0 s in 2 s); a hit of 1000 while waiting took nothing (60 to 60, not
  dead); he moved 0.0 m; the first move started the clock; a hit of 20 after it took health (80), so the call does hurt.
  This is what the first trial could not prove.
- `replay` PASS: the world ran on while it played and while paused; health 60 before and after, still waiting after.
  Live enemies: told only, not proved (it hid 0, but the run recorded none and no enemy is in the picture).
- `title` PASS, by eye too ([title-row.png](title-row.png)): MULTIPLAYER: THE GAME IS NOT PAUSED is whole at 1024x768,
  over nothing.
- `death` PASS ([death.jpg](death.jpg)): the game's own red screen, no reload in the log 12 s later, still in the co-op game.

## Seen beside the checks (not filed)

- In the replay the game's own tips at the bottom left (LOW ENERGY, HUNGRY, NEW ITEM ADDED TO TODO LIST) lie under the
  replay's key row and make DONE / PAUSE hard to read ([replay-bar.png](replay-bar.png)). One picture; they are dimmer
  than in the death picture, so perhaps fading. Whether it also happens with one player outside co-op was not looked at.
- After the death the spot's clock ran on (16.905, +16.2 against the best). Seen, not judged.

## Firewall rules as read (HKLM, 20:08 UTC)

Active incoming Allow for `C:\ForestCopies\2\TheForest.exe` (TCP and UDP, public profile). None for
`C:\ForestCopies\3`, neither allow nor block. Next: denis's yes, then `try --may-ask`, `check`, `close`.

## Left behind

- Both games closed, Steam running, locks free, `game-copy.py off`, window size put back.
- Saves equal to the start (backup `C:\ForestCopies\saves-backup-t2805b-start`).
- Copy 2's plugin settings file was written again during the session and its hash differs from the start. The death
  choice is GameDeath, sends are off and tokens empty; what else differs is not known (only the hash was kept). Copy 3's
  and both BepInEx.cfg are as before.
- Both copies hold the Dev build of 072fb025f. The check removed its own spot.
