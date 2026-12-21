# The author shown as two runners on s-82bcc808d1c3 (read-only lookup on the PC, 2026-12-21)

**Cause, confirmed: a fresh install had no token, so the first finished run registered a new runner.** Tokens were only read as empty / set.

Timeline (UTC):
- to 2026-12-13 06:08: config copies have LocalRunnerId empty, Token empty. A test log of 12-13 (01:21, local test site) registers 'deter' as
  r-cb7b813a60a989f3; two later logs (02:38, 03:01) get 'r-cb7b813a60a989f3 is registered already (409); uploads paused'. Inferred, not
  proved: that is the Steam-id hash used before T-0478 (it was used while LocalRunnerId was empty).
- 12-13, log started 11:42: 'registered on https://forest.deter.cloud as deter (r-7c70907ec7db40d5)' - **a second live runner, before this one**.
  Every install / backup config from 12-13 12:56 to 12-20 17:46 has that id, Token set, RunnerIdMoved true.
- 12-20 18:02:37: the game's BepInEx folder was created anew; the old one is C:\Users\user\Desktop\BepInEx (config last written 17:46:39,
  r-7c70907ec7db40d5, Token set, SendRuns false, LinkedName empty). First launch 18:03:02 on v0.24.441, then updated to v0.24.486.
- First sight of **r-f4d6f67f067a4ce7**: the report config of 12-20 18:12:54. Registered on the live site at the first finish, 18:16:43 (11.766,
  '(best)'), log LogOutput-2026-12-20_18-13-19.log lines 384-386; then 18:18:37 (11.234, '(best)').
- Last config with Token empty: 12-13 15:03:45 (a test's fresh-config, local site); last for the live site: 12-13 06:08:00. The fresh install's
  config before 18:16 was not kept; report copies remove the token.

Live config (written 23:08 by the tester, game lock held): r-f4d6f67f067a4ce7, Url https://forest.deter.cloud, RunnerIdMoved true, LinkedName deter,
SendRuns false, Token set. The tester's copy of the author's own (22:58:24): the same but SendRuns true.

runs/s-82bcc808d1c3 now: 2 .run files, 12-20 18:16 to 18:23 folder dates, both 'runner|r-f4d6f67f067a4ce7|deter' (best 11.234), plus started.txt and
unfinished.txt. The Desktop copy has no .run for this spot (5 .run in all, r-7c70907ec7db40d5). The 11.197 recording is not on this PC in those folders.

Code: RunUploadModule.Initialise line 108 sets RunnerIdMoved true when the token is empty, and Register sends LocalRunnerId only, so nothing asks
whether this Steam user is a runner already. /api/runner/rekey needs the old token, which a fresh install lacks. The plugin also calls the slower
time '(best)' because the local runs folder is new.

No other install: only drive C: exists (no G:\); one Forest folder. Every other config is a backup or a test copy (Temp, scratchpads).
Not searched: other parts of C: than AppData Local / LocalLow, Documents, Downloads, Desktop and steamapps.

Before removing the slower entry: the author's install still holds r-f4d6f67f067a4ce7's token, so the next finish posts under it again, and
if the runner itself is deleted that token stops working. The lasting fix is to join the ids, r-7c70907ec7db40d5 included if it has rows.
