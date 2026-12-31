# v0.24.533 tagged and played after release. "tester-1", 2026-12-30, 23:03 to 23:20 UTC

| Step | State |
|---|---|
| Tag v0.24.533 | **PASS**, at 9c5094545 (main's head, its build green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2169: PASS

There is no `T-2169.md` in the tree; the steps are those of the task's own record.

| Step | State |
|---|---|
| Update from v0.24.532 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both, both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.533)' |
| Did Steam start the game | **PASS**: old one gone 23:13:05, Steam's `Running` 0 at 23:13:07, new game with `Running` 1 at 23:13:08; no `SteamAPI_Init() failed`, no window of the script seen |
| Release files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start with Steam closed, ANONYMOUS, 0.983 s first try; F9 to the end, real ESC back at the result panel (`smoke533-watch.jpg`) |
| A category's RULES in RUN | **PASS** for 'Test: new game (e2e)': the same three lines as on its website page, none cut off (`rules-in-game.jpg`). How it was read: below |
| The log | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` with Steam closed, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |
| `e2e.py --main --smoke --release v0.24.533` on the tag's Dev build, exe start with Steam closed, slot list ANONYMOUS seen before the load (`smoke533-slots.jpg`) | **PASS** 2/2, first try |

**RULES, how it was read.** The test settings point the game at a dead site address, so the game did not fetch the list itself: the live
`/api/categories.txt` was fetched with curl and put in as the game's saved copy, which it reads when the site does not answer. The practice file was
moved out for this start (RUN is the run file alone), not switched with the Tool switch. The second category ('testing category - super cool
category') stands in the list as NOT IN THE TOOL YET; its rules were not opened.

No crash, no Windows Firewall question. The smoke plays none of v0.24.533's practice and replay changes.
Whole output: `output.txt`.

## The PC afterwards

- v0.24.533's released files (byte-equal) and its updater are installed.
- denis's config (117 files) and saves (96) are byte-equal to the start; my spot, its run, my logs and my slot 1 of folder 0 (a copy of slot 5) are gone.
- Window size 2560x1664, read through WMI. Game closed, Steam runs, all locks free, `game-copy.py off` run, `runner.txt` lists the live site alone.
- Nothing was sent to speedrun.com or the live site (its category list and one category page were read). My copies of the config and saves are deleted.
- What `e2e.py --release` wrote on the released tasks was taken out again; no evidence recorded in the task file.
