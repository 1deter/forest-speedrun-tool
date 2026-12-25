# v0.24.515: tagged; smoke T-2119 not started. "tester-1", 2026-12-25 13:13 to 13:21 UTC

denis paused all work at 13:19 UTC. Nothing was played.

- Tag v0.24.515 pushed at 13:15 on 7e9ff45d7 (its build and bot runs were green). At 13:20 its build was still running and the release was not out: files, SHA256SUMS and the pre-release mark are **not checked**.
- **Not played**: T-2119 whole; on the copy the short e2e suite (`play-round.py 52`), T-2514.md step 7 and step 8's Full load from the title.

## Did test runs of the cut-off round on game copy 2 reach the live site? No sign of it

Read only, nothing sent or deleted.

| Looked at | Found |
|---|---|
| The four kept logs from 12:07 to 12:26, the last log (from 13:11), and the logs of the 14 rounds from 12:06 to 13:16 | no `Upload:` line (the plugin writes one for every send, refusal or retry, docs/log-lines.md) and no mention of forest.deter.cloud |
| The same kept logs | sending was switched off over the bridge shortly after the start in three of the four sessions; the fourth (12:09:37, 149 lines) has no such line |
| `uploads/pending`, `uploads/attempts/open` | empty. `pending` was last changed at 12:43, during round 44; what was in it is not known |
| `uploads/attempts/sent.txt` | not changed today: 11 entries, all of 2026-12-24, the last at 18:36. Where those went was not looked into |
| The copy's config at 13:17 | SendRuns, SendRunAttempts, SendProblems false; address `http://127.0.0.1:9` (nothing listens there) |

The live site itself was not asked.

## The PC
Main install not touched: v0.24.514's release files, denis's own config (BorderlessWindowed true), window size 2560x1664. No game runs, Steam runs, all locks free.

## Set up again
Scratchpad `...\s\876688359630\scratchpad`, laid out as in smoke510.md: tools moved over, the tag's Dev build in `t/dll/tag515`; `restore515.py` needs `bak515`, not made yet. Next: download the release into `t/dll/rel515`, then `setup.sh`.
