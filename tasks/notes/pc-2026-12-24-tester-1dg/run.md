# PC tester "tester-1", 2026-12-24 11:00 to 11:55 UTC: v0.24.505 (Dev build of 54f640de1)

Stopped past the 250k context cap. Main install, folder 0, borrowed Slot 1, local site only, key and token empty.

| What | Result |
|---|---|
| 0 buildings on the site for the official run | Expected, the same in v0.24.504: the site's boxes come from `b\|` lines, written by `BuildWatch` (practice file) only; the run was made with the run file alone. The shelter is in the run as its `built` event and in the run file's own recorder. From the code and the file, not re-run |
| T-2199 1 to 5, 7 | PASS, real keys and clicks. Not shown: "the next ENTER is the row's" on the game's Options page; ENTER does nothing on a mouse-lit row there without the line either, my arrow keys lit no row |
| T-2096 item 3 (T-2010 step 2), frames ALONE | PASS: no frame over 22 ms that v0.24.504 has not. `frames-505.txt`, `frames-504.txt`: three rounds each, each build freshly started |
| T-2310 a cannibal's and a baby's name, 4, 5 | NOT done |
| Tag v0.24.504 | not touched, waits for denis |

## The frames
`fr1.py rec` (needs `Zp1`, which only moves the player over the ground), then `fr1.py round <tag> 3`: 1,100 m on foot, 15 s at 1,600 m, ESC, 60 s of walking.
- Beside the gate: the start of WATCH took 473 / 259 / 420 ms in v0.24.505, 367 / 250 / 253 in v0.24.504. Not looked into.
- `frames-505-old-session.txt`: the same in the game that had run the key tests before: about 12 % fewer frames, and one of 117 ms after ESC in round 1. Not seen again after a fresh start; its log is gone, so the cause is not proven.
- Three problem reports were held on disk, one at each game start (nothing sent). Removed with the clean-up without being read: look at one next time.

## To go on with T-2310
- Scratchpad `866294764734`, folder `r`: copy without `bak` and `ldata`, replace the number and `nostalgic-hawking-bccafc`. `setup.sh` (backup, Slot 1 in), `lsite.py <checkout> 5085`, `testcfg.py http://127.0.0.1:5085`,
  `cfg.py set Site.SpeedrunKey= Site.Token= Display.BorderlessWindowed=false Runs.RecordActors=true`, `dep.sh d505`, `load.py 1`.
- One practice run (practice file in) can do both: `scripts/all-blueprints.py`'s `Make` / `Place` / `Build` for a wall and a log cabin, `ks.py`'s spawner for `male` and `baby`, let them hit, then kill them. Post the run file to the local site
  (`other.py`'s way) and hover the buildings on its map. That also shows whether buildings made over the bridge reach the site.
- `fl.sh` deletes LogOutput.log at each start: copy the log first.

## End
Game and local site closed, locks free. Config, plugins (v0.24.503's release files), patchers, `steam_appid.txt`, runner.txt equal to the start; borrowed save out; 2560x1664 set in the real registry; Steam running.
Folder 0's Slot 5 differs from my copy of 11:03: not by me, I loaded Slot 1 only; left alone. denis's own saves equal. Nothing sent to the live site or speedrun.com.
