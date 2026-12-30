# v0.24.531 tagged; smoke finished, all PASS. "tester-1", 2026-12-30, 16:13 to 16:21 UTC

| Step | State |
|---|---|
| Tag v0.24.531 | **PASS**, at b904ddda6 (main's head, its build, site and bot runs green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2163: PASS (b and c played 17:56 to 18:01 UTC by a second session, after denis answered the firewall question)

| Step | State |
|---|---|
| a. `e2e.py --main --smoke --release v0.24.531`, the tag's Dev build, exe start with Steam closed, `alone`, slot list ANONYMOUS seen before the load (`smoke531-slots.jpg`) | **PASS** 2/2, first try; no exception or error in that log but the known `SteamAPI_Init() failed` |
| b. Update from v0.24.530, RESTART TO INSTALL, did Steam start the game | **PASS**: offered at the first look, real Enter for both, both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.531)'. Steam started the game: old one gone 17:57:59, Steam's `Running` 0 at 17:58:01, new game under Steam's tracking 17:58:03; no line of the script's own start, no `SteamAPI_Init() failed`, no window of the script seen |
| c. Release files: a timed spot with real W and R, WATCH, ESC, the log | **PASS**: exe start with Steam closed, ANONYMOUS, real R and W, 0.880 s; F9 to the end, real ESC back at the result panel; the log's warnings are the same five kinds as v0.24.530's, no error or exception in the three logs |

## Why b and c waited (history)

A Windows Firewall question ("Do you want to allow public and private networks to access this app?", TheForest.exe, Allow / Cancel) lies over the main screen and holds the focus, so `sendinput.py` can't bring the game to the front. A release has no bridge: b and c need real input.

- Its process (PickerHost, FirewallNotificationDialogServer) started at 15:55:30, before my first start of the game (16:16).
- Read only: the main install's TheForest.exe has inbound Allow rules on every profile; `C:\ForestCopies\2` has Block rules on Public; `C:\ForestCopies\3` has none. So it is most likely copy 3's question. Not proved: SHOW MORE was not pressed.
- Either button writes firewall rules, a security setting, so it was not answered and its process not ended. denis was asked in the thread.

## How to go on (done)

1. denis's answer, then the question gone from the screen.
2. The installed files are v0.24.530's, on purpose: b starts from them. Tools: `C:/ForestCopies/t114/tools` (`prep_upd.py` for the update, `prep.py` for the spot, `watch.ps1` beside the restart, `seq.py` for real keys, `play.py` for Play!).
3. The slot list over the bridge, without real input: `tools/slots.py`. `tools/restore_all.py` puts config, plugins, patchers and saves back from `t114/start`. It deletes files newer than that copy: once denis has played, make a new `start` first. After the update, leave plugins and patchers out of it.

## The PC at the first session's end

- v0.24.530's released files, denis's config (117 files), updater and saves are byte-equal to the start; my slot 1 of folder 0 is gone.
- Window size 2560x1664. Game closed, Steam runs through explorer.exe, locks free, `game-copy.py off` run. Nothing was sent to speedrun.com or the live site.
- What `e2e.py --release` wrote on the released tasks was taken out again.
- `C:/ForestCopies/t114/start` holds a copy of denis's config: delete it when the smoke is finished.
