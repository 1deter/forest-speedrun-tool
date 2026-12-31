# v0.24.537 tagged and played after release. "tester-1", 2026-12-31, 09:01 to 09:12 UTC

| Step | State |
|---|---|
| Tag v0.24.537 | **PASS**, at f8d40c3b6 (main's head; its build and site runs green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2178: PASS

No `T-2178.md` in the tree; the steps are those of the task's own record.

| Step | State |
|---|---|
| Update from v0.24.536 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both (`update.jpg`), both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.537)' |
| Did Steam start the game | **PASS**: old one gone 09:08:45, Steam's `Running` 0 at 09:08:47, new game with `Running` 1 at 09:08:48; no `SteamAPI_Init() failed` in that log, no window of the script seen |
| Release files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start, ANONYMOUS, 0.217 s first try; F9 to the end, real ESC back at the result panel (`spot-watch-esc.jpg`: the finish, WATCH, after ESC) |
| The log | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` at the exe start, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |
| `e2e.py --main --smoke --release v0.24.537` on the tag's Dev build, exe start, slot list ANONYMOUS seen before the load (`slots.jpg`) | **PASS** 2/2, first try |

The run was only 0.2 s long because the end zone is close to the start; the replay is as short.
The smoke plays none of v0.24.537's own changes. No crash, no Windows Firewall question. Whole output: `output.txt`.
What `e2e.py --release` wrote on the released tasks was taken out again.

## T-2839 (f192ffb6c): NO RESULT, steps 1 to 5 open

The Dev build of that commit started and loaded clean (slot list ANONYMOUS), and the run without a kill was made (`e2e-deadA`, no start state). Then my set-up failed and the session was past its 250k context cap:
the cannibal called with `EnemyHealth.Hit 5000` did not die, in two tries (the second hit it again and again for 25 s; its health read 91 at the end). Why is not known. No replay was watched, so nothing is known of the bodies, for or against. An arm under the body or a root of its own: not seen.

For the next try:
- Kill as `b7.py` of `../pc-2026-12-31-tester-1-gate537/tools` does: `EnemyHealth.douseMult 2`, `EnemyHealth.Health 8`, `EnemyHealth.Burn`, then wait up to 25 s for the `..._Dummy(Clone)`. That gave a body there.
- An animal stood 18 m from the spot at the start.
- The cut: `DamageCorpse.CutDown()`, one of them for each part. By IL it makes a new object when `instantiateCutPrefab` is set, else it switches on `MyCut`, which is in the body already; not proved live.
- `t2839-scripts/`: `p1` (the run) worked, `p2` and the kill in `p3` did not; the rest of `p3` (cut, WATCH, pictures, places before and after) has never run. They go after `p0.py` and `q1.py` of the gate537 tools, through `play-hands.py do`.

## The PC afterwards

- v0.24.537's released files (byte-equal) are installed. The updater patcher beside them was last written by a start of mine; I did not compare it with the release's, the tool renews it at its next start.
- denis's config (117 files) and saves (48, the nested copy not counted) are byte-equal to the start; my spots, runs, logs and my slot 1 of folder 0 are gone. The nested `TheForest\TheForest` was not touched.
- Window size 2560x1664, read through WMI. Game closed by its own exit, Steam runs and was not restarted, all locks free, `game-copy.py off` run, `runner.txt` lists the live site alone.
- Nothing was sent to speedrun.com or the live site. No crash. My copy of the config is deleted; `C:/ForestCopies/t131` holds the kept saves, logs and pictures.
