# The co-op checks with two players (T-2805), 2026-12-30, tester 1

Dev build of 9b31922a9 (shows v0.24.531) in `C:\ForestCopies\2` (host) and `3` (join), 21:19 to 21:29 UTC. **`try`
got both players into one world by itself, first try, nothing by hand.** No firewall question came for copy 3: the
visible windows were read every second during `try` and `check`, only game windows were in front. **Every check passed in
the end, two of them only with a hand:** the second player's `wait`, and `end`. Both stops look like the test's, not the tool's.

| Step | Output | Result |
|---|---|---|
| `try --may-ask` | [1-try.txt](1-try.txt) | PASS, exit 0, about 80 s |
| `check` | [2-check.txt](2-check.txt) | 1 failed, 2 stopped |
| `check wait end`, unchanged | [3-check-again.txt](3-check-again.txt) | the same 1 and 2 |
| `check wait`, Timing on in copy 3 | [4-check-wait-timing-on.txt](4-check-wait-timing-on.txt) | PASS, both ways |
| `end` by hand ([end_by_hand.py](end_by_hand.py)) | [5-end-by-hand.txt](5-end-by-hand.txt) | PASS, but for the Esc step below |
| `close` | [6-close.txt](6-close.txt) | PASS, exit 0 |

## Per check

- `seen` PASS: 0.0 m off, both ways.
- `wait`, host waits PASS (three times). The second player's world ran on.
- `wait`, second player waits: STOPPED twice, then PASS. **Copy 3 had the overlay's Timing feature off** (its first-open
  box was never answered: `Asked = false`, all six off), so nothing held him. Switching only Timing on
  (`_ctx.Features.Change Timing true`) made the same check pass whole: held 0.0 m, the killing hit took nothing (60 to 60),
  the host's world ran on, the first move started the clock.
- `replay` PASS: both worlds run on while it plays, the host's also paused; health 60 before and after. **The bar is
  whole and no game tips lie under it** ([replay-bar.jpg](replay-bar.jpg)), seen once, right after the replay starts. Live
  enemies: still not proved (none recorded).
- `title` PASS, by eye too ([title-row.jpg](title-row.jpg)).
- `look` PASS: `normCamX` -0.9232 / 0.65 in his own game and the same in the host's copy of him. Cannibals: host's
  `activeCannibals` 14; second game's `activeCannibals` 0, `activeNetCannibals` 14. So the second game's recorder, if it
  reads `activeCannibals`, sees none.
- `end`: the host's label text 1/2, his button still waits after 3 s. Then **FAIL twice, and once more by hand: after Esc
  his view is Pause, not World.** One frame of Esc (the bridge's own press) takes him off the button and the pause menu is
  open in the next frame read ([esc-opens-pause.jpg](esc-opens-pause.jpg)). Likely the game's own doing, both reading the
  same Esc; not proved from its code, nor with a real key. A second Esc gives World. The script expected World and stopped.
  By hand from there: taken again 1/2, then **2/2 on both, and `end-button-crash`, `end-button`, `game-end` once each in both
  logs.** That is T-0646's open question.

## Not shown by this

- The 1/2 and 2/2 were read as text, never seen on screen: the label's object was off, since the button was enabled from
  afar with nobody standing at it. The pictures after the end show sky and dark ground, not the real cutscene.
- A real Esc key; a replay with recorded enemies.

## For whoever mends the script (nothing was changed here)

1. The checks need the Timing feature on in both copies: set it or refuse with that reason.
2. `end`: after Esc accept Pause, and press Esc again before the second take.

## `close` and the settings file, first time on Windows

- Copy 3: the plugin had written its file anew (first line, Timing, `migratedDefaults`, a runner id, new keys);
  `close` put it back, **byte-equal** to the copy taken before (cmp and sha256).
- Copy 2: byte-equal too, but there was nothing to put back; the script said nothing about it. `death`, the check that
  changes a setting, is not played with two players.

## Left behind

- Both games closed, Steam running, locks free, `game-copy.py off`, window size back at 2560x1664.
- Saves equal to the start (backup `C:\ForestCopies\saves-backup-t2805c-start`). The second game had made an empty
  `Multiplayer\cs` folder in the account's folder; removed.
- Both copies hold the Dev build of 9b31922a9. Copy 3 keeps `com.deter.forestoverlay.cfg.coop-pair-replaced`.
- No exception line in either BepInEx log. Logs and pictures: `C:\ForestCopies\t2805c`.
