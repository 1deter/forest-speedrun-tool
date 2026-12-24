# PC tester "tester-1", 2026-12-24 12:10 to 13:35 UTC: v0.24.504's and v0.24.505's tags and smokes

Main install. Both are pre-releases; the stable release stays v0.24.441. Stopped at the 250k context cap.

| | v0.24.504 (T-2098) | v0.24.505 (T-2100) |
|---|---|---|
| Tag | on 389096399; already on origin when this session started | on 2c538a2fd, pushed here |
| Files up (UTC) | 12:15:27 | 13:28:27 |
| `e2e.py --smoke`, the tag's Dev build | 2/2, run by the session before (10:38) | **PASS** 2/2, 0 error lines |
| Update from the version before, game started through Steam | **PASS**: offered at the title, downloaded in about 3 s | **PASS**: the title's check, seconds after the files were up, still said up to date; Enter in Updates found it; downloaded in about 3 s |
| RESTART TO INSTALL, real Enter | **PASS** the second time (first time: see *Steam*): new game after 19 s, build id 20229486, both hashes equal the release's | **PASS**: 21 s, 20229486, hashes equal |
| Timed spot, WATCH (F9), real ESC; release files, exe start, folder 0 | **PASS**: 0.881 s, plays, back at the same place with the panel | **PASS**: 0.859 s, the same |
| Log | 0 exceptions | 0 exceptions |

The plugin's warnings in the spot sessions: `SteamAPI_Init() failed` (exe start), `FirstPersonCharacter not found yet` (at load); for v0.24.505 also two "Cannot connect", because my test config pointed the site address at nothing.

## NOT TESTED
- The restart script's route through a Steam launch. Both times Steam kept `Running` = 1 after the game closed, so the script started the exe itself. Log: "the restart started the game itself, not through Steam; Steam in the game: yes".
- An official run on the release files; the changelog's own items (only the smoke was asked).

## The held problem reports: cause found
All six of today's hold one problem, `[Steamworks.NET] SteamAPI_Init() failed`, fingerprint ff7eda2218d4298f. I read three; the three of v0.24.505's round carry the same fingerprint in their names. They came from starts with no Steam sign-in: exe starts, and one restart after my own mistake below. The starts signed in to Steam made none. Nothing was sent.

## Steam, for the next tester
- Start Steam with `explorer.exe "C:\Program Files (x86)\Steam\steam.exe"`, and the game with `explorer.exe steam://rungameid/242760`. A Steam started straight from this app's shell writes its sign-in to the app's private registry copy: the real `ActiveProcess\pid` stayed 0, and the first RESTART TO INSTALL came back without Steam. The plugin logged that correctly.
- "Game already running" (AppError_16) with no game up: Steam still counts an old one. Restart Steam. Read the real values over WMI (`StdRegProv`): `ActiveProcess\pid` = steam.exe's, `Apps\242760\Running` = 0.
- Build id 12345678 does not prove folder 0. In the state above the title showed it and the slot list showed denis's own saves. The list must say ANONYMOUS before a slot is loaded.
- denis's config has `TestBridge = false`: `e2e.py` then waits at the title without a word. `testcfg.py` turns it on.
- `Site.Token` emptied in the config is filled again from `runner.txt` at the next start. Turn the sends off and point `Site.Url` at `http://127.0.0.1:9`.

## End
Game closed, locks free. v0.24.505's release files installed, v0.24.504 as `.bak`. Config, saves, `steam_appid.txt` and runner.txt compared equal to the start; borrowed save out; 2560x1664 in the real registry. Steam restarted, signed in, `Running` 0.
Scratchpad `567602905652`, folder `r`: `t/tools` (`sts.sh` start through Steam, `rst.sh` restart, `exs.sh` exe start, `real.ps1.txt` Steam's real registry values), logs `log_50*.txt`.
