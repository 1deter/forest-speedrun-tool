# v0.24.536's gate, the short session (T-2175). "tester-1", 2026-12-31, 06:12 to 06:33 UTC

Dev build of 04ddb744d (calls itself v0.24.535), main install, exe start, both files. Six game starts, no crash. The slot list was looked at before each load: ANONYMOUS, build id 12345678 each time; slot 1 a copy of slot 5. Uploads, reports and sends off, a dead site address, tokens and speedrun.com key empty. Whole output: `output.txt`; the script of step 1 and of the small window: `tools/81_gate536.py.txt` (put it in tests/rounds/ as `81_gate536.py`), played through `pc-2026-12-31-tester-2-abc/tools/round-looked.py`.
**Every step that decides passes. Nothing seen holds the release.**

| Step | Result |
|---|---|
| 1, start and loads (decides) | **PASS**: four Quick loads `in place` 163, 170, 170, 166 ms; the Full load, WATCH and ESC right; no new error, exception or `not found in this game`. First load: `the title's FocusLostAudio copy stays as the game keeps it.` The Full load after it: `removed 2 older FocusLostAudio copies` |
| 2, the hints, round 48 `--alone --only 1k` at 1920x1080 (decides) | **PASS** 6 of 6: 100 % of SURE? and 100 % of F5's reason free, the hint there each time |
| 2, the same in a window of 1280x720 (decides) | **PASS** 7 of 7, the size read from the game; by eye the hint is whole, inside the window and over neither (`hints-1280x720.jpg`) |
| 3, round 36 `--only 3` (T-1584, T-1587) | **PASS** 11 of 11, first try: weapon rack, mannequin, food holder, drying rack, garden: two things went on each, 0 meshes, flames or lights differ between run and replay at each moment (`rack-and-mannequin-run-over-replay.jpg`) |
| 3, round 16 `--alone --only 2k` (T-0957) | First try **FAIL** 20 of 22, the script's fault; mended, second try **PASS** 22 of 22 |
| 4, T-2806.md step 10 with two copies | not played: not in this brief |
| 5, what T-2172.md session 3 still has | not played: not in this brief |

## To know

- **Round 16 2k, what was wrong:** it clicked AVERAGE where AVERAGE was picked already, and read the clock's Kind, which is `Event` for FIRST INPUT too; the page did show EVENT picked after that click. It clicks BEST SEGMENTS and ITEM now (`tests/rounds/16_practice_spot.py`, two lines). The dry tests of the rounds: 32 of 33 pass; round 99 (`99_point_lists.py`, a missing `e2e-r99-taking.fosave`) fails, on this PC with the frozen commit's round 16 too, so not from this change.
- **The first try at 1280x720 does not count:** round 48 sets the window back to 1920x1080 itself. Lines 2a to 2g of the first part of `output.txt` are therefore at 1920x1080; the later part (`81b`) is the one at 1280x720.
- **The mannequin's armour is not made out in the pictures:** it stands in deep shade. The verdict rests on the lists of what is drawn: with the first piece `char_boneArmor_Lower_Arm_Right` and `char_LizardArmor_Main_003` come in the run, and the replay's list is the same. On the food holder the axe hides what was put on; the same holds there.
- Over the hovered word the hint covers the row above it (KEYS, part of "Only while pressed"), as T-2203.md says it does.
- Warnings in the logs, all in earlier notes: SteamAPI (exe start), the dead site address, `GameObjects can not be made active when they are being destroyed`, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`.
- The rounds' line "the game's saved window size was 1920x1080" is the known one: they read the app's own copy.

## The PC afterwards

- v0.24.535's released files, updater and denis's config (117 files) are byte-equal to the start; both DLLs byte-equal to the release's.
- `keep-saves.py back`: `put back: 0 of 48 files had changed; the save folder is as it was kept`; my slot 1 is gone. `TheForest\TheForest` not touched; `nested`: ONLY A COPY, 48 of 48.
- window-size.py: `the author's window size is kept: 2560x1664`, then `the author's window size is 2560x1664, as it was`.
- My game closed, Steam process running (never restarted, sign-in not checked), all locks free, `game-copy.py off` run, `runner.txt` lists the live site alone. No firewall question came up in what I saw.
- Nothing was sent to speedrun.com or the live site. `C:/ForestCopies/t127` holds the kept saves, the start's config and the logs.
