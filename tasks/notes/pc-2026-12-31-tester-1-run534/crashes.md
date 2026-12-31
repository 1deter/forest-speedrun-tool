# The crash dumps read on the PC (T-0787.md, "What to read on the PC"), 2026-12-31

`crash-facts.py` read every real dump it was given, 4 of 4, no "NOT READ". It prints `PEB parsing error!` with a traceback for them (from the minidump package) and goes on. Its text: `../T-0787-dumps.md`.

**The two newest crashes and one of 19 December are all in mono's memory management:**

| Dump | What it shows |
|---|---|
| 2026-12-30 22:24 | The collector itself, in its marking or sweeping part (which was not told apart), reads 0x50 (a null pointer): a script's `Awake`, in an object just being cloned, asked for an array and that started a collection. No TheForest.exe clean-up directly below it: script code asked |
| 2026-12-22 23:59 | mono stopped the game by a check of its own: `GC_base (obj) == (char*)obj - offset` in `metadata/gc.c`, while a script's `Update` made a new object |
| 2026-12-19 14:11 (parity rig) | The same check, the same mono functions, under `LoadAssetAsync` in a script's `Update` |
| 2026-12-19 13:15 (parity rig) | Another place: `memmove` in `ReadFileCache`, Unity's loading thread, reading a scene file's header |

Which script was running can't be read from the dumps (code made at run time has no names).

1. **Command**: as in the note, with `C:/ForestCopies/t120/crash-222314` for 30 December. 22 December's dump was found in the old session's scratch folder (`.../004786461718/scratchpad/crash1`), not in the game folder.
2. **Are the three in the text?** 30 December yes, 22 December yes. 19 December 00:56 **no dump exists**: `DD-2026-12-19_005604` holds logs only. The two `D-2026-12-16_*` folders hold logs only too. The two dumps of 19 December 13:15 and 14:11 are others, from `parity-t0614`.
3. **Session logs**

| Crash | Build | Files | Allocation tracker installed | Continue to the end of the log |
|---|---|---|---|---|
| 30 Dec 22:24 | v0.24.532, Dev | both (17 modules in the practice file) | no line | no times in this log; the last line comes just after TitleScene was unloaded, `Resume` 1.99 s |
| 22 Dec 23:59 | v0.24.491, Dev | both (16 modules) | no line | no times; the last line is MainSceneGreebles loaded, after the player appeared; `Resume` 2.46 s |
| 19 Dec 00:56 | v0.24.476 | run file alone | no line | Continue 00:56:21.3, in game 00:56:25.9, the log's last line is that one: 4.6 s |

4. **Windows' logs** (kept since 30 November)
   - WHEA hardware errors: 0. "No events were found".
   - Application Error 1000, the newest 40 (20 to 30 December): **TheForest.exe 26**, AsusDownloadAgent.exe 11, cstrike_win64.exe 1, dotnet.exe 1, atieclxx.exe 1.
   - Of the 26, two are 30 December's crash in mono.dll (one crash, two entries).
   - **The other 24 are one and the same address, TheForest.exe+0x10b9060, c0000005, 20 to 27 December, none after 27 December 19:21.** The names around that address are Unity's clean-up functions that run when a program ends, so it is *probably* a crash on closing the game: a guess from the names, no dump of one was found. Not in T-0787's table.
   - 22 December's crash has no entry in the 40.
