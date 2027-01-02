# v0.24.555 tagged and played after release (T-2248). "tester-1", 2027-01-02, 04:54 to 05:11 UTC

| Step | State |
|---|---|
| Tag v0.24.555 | **PASS**, at 34572c577 (on main, its build green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |
| `e2e.py --main --smoke --release v0.24.555` on the tag's Dev build, exe start | **PASS** 2/2, first try, ANONYMOUS seen before the load |
| Update from v0.24.554 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both (`update.jpg`), both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.555)' |
| Did Steam start the game | **PASS**: old one gone 05:07:17, Steam's `Running` 0 at 05:07:19, one new game at 05:07:21, `Running` 1 in the same second; build id 20229486, no `SteamAPI_Init() failed` in that log |
| Released files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start, ANONYMOUS (`slots.jpg`), 1.000 s first try; F9 to the end, real ESC back at the result panel (`spot-watch-esc.jpg`) |
| The logs | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` at the exe starts, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |
| The air mark under water in a paused replay (T-2286) | **not played**: no spot under water at hand |

Seen on the way: with the replay at its end (1.00 s, standing) four looks at the dial in a row are alike (`dial.jpg`; mean difference about 1 of 255).
That is a look by eye and by pixels, not T-2286's reads; whether a low mark was on in this run was not read.

Save slot 5 of the anonymous folder, named in `.forest-root` (main folder, `slot=5`).
What `e2e.py --release` wrote on the released tasks was taken out again; T-2248's record holds the evidence.

## The PC afterwards

- v0.24.555's released files (byte-equal) are installed, with the updater patcher they wrote themselves.
- denis's config (117 files) and saves (0 of 48 changed) are as at the start; my spot, run and logs are gone.
- Window size 2560x1664, read again after the last close.
- Game closed by its own exit, Steam runs. Locks free, `game-copy.py off` run.
- Nothing was sent to speedrun.com or the live site. No crash, no Windows Firewall question seen. Pictures and logs: `C:/ForestCopies/t160`.
