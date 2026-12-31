# Three copies of the game in one co-op game (T-2817), 2026-12-31, tester 2

Dev build of f61adcd11 (v0.24.538), both files, in `C:\ForestCopies\2` (host), `3` and `4` (teammates; copy 4 made today).
11:53 to 12:01 UTC, two starts. **Three players do not work on this PC: every copy has the one Steam account, and the host
lets only one of the two teammates in. So four was not tried, copy 5 was not made.** By what was seen it is no fault of the tool
(no error of its own in the logs), but the tool with three or four players stays unproved. No Windows question came, no crash.

| Step | Result | Seen |
|---|---|---|
| Copy 4 made, build in 2, 3, 4 | PASS | 6.0 GB; both plugin files the same in all three by SHA1 |
| 3, `try --players 3`, first | **FAIL** at `each sees the 2 other players: not in 60 s` | both teammates come into the lobby and a world loads for each, but the host's log has one `Connection:1` and `Total 2 player(s)`; each game counts 1 other ([try1](out/try1.txt)) |
| the same, once more | **FAIL** at the same step | host `Total 2 player(s)` again, then `Connection:1` five more times; at the end the host counts 0 others, the teammates 0 and 1 ([try2](out/try2.txt)) |
| 4, `check --players 3` | not played | needs all three in one world |
| 5, four players; T-2806 F1, F2, F3 | not played | three did not pass |
| F4 to F6 | not played | need three or four players |
| F7 | not played | needs a board run from the website; the copies have a dead website address |

## What the two teammates looked like

- First start: the host's one other player stood where both teammates stood. The first teammate saw the host at (0, 0, 0), the
  second at the host's real place ([look](out/try1-look.txt)). Moving the first teammate by 15 m changed nothing in the
  other two games. By the next look, after the second was moved, the first was gone to the title, the host counted 0 others and the
  second still counted 1 ([moves](out/try1-moves.txt), [after](out/try1-read-after.txt)). Whether the move had to do with it is not known.
- Second start: both teammates' moves changed nothing for anybody ([moves](out/try2-moves.txt)); the picture shows HOST NOT
  RESPONDING on both.
- Reading, not proved: both teammates come in under the same Steam account, the host takes them for one player, and they
  share one connection until it breaks. It fits what T-2817.md expected.

[pictures.jpg](pictures.jpg), host / first / second teammate: the first start, the same after the moves, the second start.

## Numbers

Memory 2.0 GB a game, 45 GB still free with three. Graphics card 3.4 of 16 GB used with three at 1280x720 and 30 frames a second
(1.7 GB before, with the main install running), load 24 to 31 %. **The PC could hold four; the one account is what stops it.**
Three or four players need a Steam account for each teammate.

## Left behind

All games closed, Steam running (never restarted), locks free, `game-copy.py off` here and in the finished tester's worktree
(jovial-shaw-50e7e6), window size back at 2560x1664. Saves: 0 of 48 files had changed. Settings of the copies back. Copy 4 (6 GB)
stays, safe to delete. Whole logs, the pictures and scripts: `C:\ForestCopies\t2817`.
