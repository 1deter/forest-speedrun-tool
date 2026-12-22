# PC tester part 13 (now "tester-1"), 2026-12-22 00:35 - 01:07 UTC - handover

Stopped at the 250k context cap (T-0319). PC: RTX 4080 SUPER, EXPO off.

**Never list environment variables** (`env`, `Get-ChildItem Env:`): I printed two tokens into my transcript that way. Only test
whether a named one is set. The repo's history holds neither (`tools/tokscan.py`: every object, 0 matches).

## Done
| Item | Result | Files |
|---|---|---|
| Second game (T-0641) | PASS: install + copy side by side, own folder, bridge, save; `--smoke` 2/2 in the copy; closing one leaves the other | `g2-smoke.txt`, `g2-fps.txt`, `two-games.jpg` |
| PR 107 at 88a778ee: bag counts | PASS, 38 of 38 (+ 2 clean): axe 1, lighter 1, stick 20 | `pr107-bag-88a778ee.txt` |
| frames | PASS: surface 7 / 522 / 4, 7 / 377 / 3, 6 / 365 / 3, cave 6 / 415 / 3 (count, sum of >= 10 ms, >= 50 ms) | `pr107-frames-88a778ee.txt` |
| cannibals | PASS: 10 restarts, 5 pairs 0.8 s apart: 17 counted 2 s later every time (the capture's 17); the log's "placed" is 17 of 17 wherever my reader caught the line. One ArgumentOutOfRangeException (List.get_Item) in the log, restart 1 | `pr107-cannibals.txt` |
| animals | PASS: killed rabbit back, moved one back near its spot, none doubled. A rabbit that was not in the capture is removed. The one brought back stands on the ground (59.2 m), the captured one hangs at 78.3 m | `pr107-animals.txt` |
| v0.24.487 (T-1062) | PASS: tag on 2ebd95db; Dev `--smoke` 2/2; run file alone `newrun e2e-new-game`: "plane axe given (item 80", axe 1; the release installed by the plugin's own update from v0.24.486, Slot 1 loaded, Modules + Profile lines, 0 errors, no runner registered | `smoke487.txt`, `v487-release-slot1.jpg` |
| IL for the stagger | 07cff52b | `il/` |

Two games, uncapped fps (install 2560x1664, copy 1920x1080): install alone 389, copy alone 259; both 338-342 and 261-264, GPU 97 %.

## Saves and registry: two layers (`saves-inside.txt`, `saves-outside.txt`, `tools/savecmp.py`)
- What this session sees is a private layer of the Claude app (Packages/Claude_.../LocalCache) over the real folder. Outside there are
  Slots 1-5 only (15 files); all the `*.deter-backup*` folders and `ds` exist only in the private layer.
- All five real slots have the same content as my starting backup (SHA-256).
- **My mistake:** I moved Slot 5 aside, which took the private copy away; my next copy then wrote to the *real* Slot 5 (Slot 1's files,
  00:42 - 00:48 UTC). It was put back: content equal, but its modified date is now 2026-12-19 20:57 instead of 2026-12-17 23:45.
- Private layer now: Slots 3 and 4 have a private copy, 1, 2 and 5 do not, so writing to 1, 2 or 5 reaches the real files.
- Registry: outside 2560x1440, inside 2560x1664. The install's game changed the inside value, so it too writes the private registry,
  although it was started through Steam. Which layer each game *reads* its saves from was not measured (contents are equal).
- Backup, keep: `C:\ForestCopies\saves-backup-2026-12-22c` (saves, sks.reg).

## Left (tester-1)
1. PR 107: endgame sliding door left in the other state; taken cave pickup + relaunch, and 10 s through sticks and rocks (Spikes);
   T-1046.md steps 4 and 7 (say plainly which suitcases and crates come back whole); e2e `launch restart restores`.
   E / R prompts beside a restored blueprint ghost: missing at 88a778ee (`pr107-book-blueprint-88a778ee.jpg`); compare with v0.24.486
   (`tools/bag2.py d`).
2. Join the runner ids: **not started**. The user's yes is on record: they chose "Join them once the fix is live" on the card
   cmsg_013N7TrK424zYE44Ueu3txuaSmPrFnRPpXEZRJttJQaMwE (choice recorded 2026-12-21 23:11 UTC, in the thread "Fix slower time replacing
   spot PB"). Step 2 done: their config holds r-f4d6f67f067a4ce7. Route `/runners/{id}/merge/{to}`: {id} joins {to} (Program.cs), read `Store.Merge` too.
3. The stagger that carries over a quick load (part B). 4. T-1036. 5. Timed checks, with the `alone` lock.

## State left
Game closed, both locks free. v0.24.487 Release pair installed by the update (its `.bak` / `.old` files stay). Config folder equal to the
starting copy, speedrun.com key and site token set, bridge off. runner.txt written by my test starts (dead address only) removed; it was absent
before. Worktrees: rel486 at v0.24.486, forest-game-2 (`game-copy.py off` done), copy kept in `C:\ForestCopies\2`.
`tools/` works beside t1046-tools (yvdg3l) and part 12's tools (sd04py); `QGAME=2` aims quick.py at the copy.
