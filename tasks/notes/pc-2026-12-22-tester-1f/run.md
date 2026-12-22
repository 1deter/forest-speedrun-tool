# PC tester "tester-1", part 22, 2026-12-22

Goes on from `pc-2026-12-22-tester-1e/run.md`. Main install, Slot 1, 2560x1664 windowed. Stopped at the 250k context cap. Real clicks and keys unless a row says bridge.

## PR 105 / T-0451, qa 16 and 18 to 21, on cf0804a8
| Step | Result |
|---|---|
| 18 ESC over noclip, freecam, a replay, the zone editor (overlay opened with F2) | PASS, all four: the first ESC closes only the overlay, the next ends the flight / replay / editor |
| 19 ESC while typing: Go to, Draw distance, runner's name, the "Delete the runs from the website?" box, a waiting key on KEYS, the CLEAR TIMES box | PASS, old text back, overlay stays, the next ESC closes it. Name and DELETE needed a dummy token and an empty linked name (bridge), site address dead; nothing deleted |
| 19b from the pause list, noclip then freecam | PASS, three ESCs for three things |
| 19c inventory open, overlay on top, nothing open | PASS: ESC closes the overlay, the inventory stays, the next ESC closes that |
| 19c with a dropdown open | the dropdown alone closed, but only in an artificial order (dropdown first, inventory opened under it by the bridge; the overlay's ESC then showed the pause list). In the real order the page takes no clicks, see faults |
| 20 deep sea, own god mode off | PASS: 100 s with it off (health 100, air 25), about 2 min in all. God mode true in flight, log line there; false after ESC, a quick load, a load of the slot, the title; stays on with the runner's own |
| 21 a run started from flight | NOT REACHABLE: `newrun` is "refused: the practice file is loaded (no official run)"; the run file alone has no noclip |
| 16 keys page | PASS: Noclip KEYPAD -, Fullbright unbound |
| 15 fullbright 20 / 60 / 100 at night, day, cave, lab | works, off gives the old light back at once, gamma options unchanged. 60 reads well at night, in cave and lab; 100 is burnt out; 20 is dim in a cave |

A quick load into the author's own spot `test` leaves god mode on. An own spot captured with it off comes back off, so I take it to be the state's saved cheat, not the flight (the state file itself was not read).

## On the combined release build 0fe5eb12
| Step | Result |
|---|---|
| 22 WATCH from noclip 2 m up / inside a big rock (453.57, 74.5, -9.71) / 20 m up | PASS: "Noclip: off (a replay)" comes before "restoring the start state"; after it he stands on the ground below / on the ground over the rock (lifted 5.7 m) / where noclip began. Health 100, walks |
| 23 typed Go to during a replay | PASS: "off - Go to", he stays at the new place |
| 23 Go to on the Practice tab | NOT CHECKED |
| 24 RESTART button during a replay | PASS: replay off, spot armed once |
| 24 the restart KEY during a replay | with the default keys R is also "Replay: from the start", and that wins: the replay starts again and goes on (seen at 4.5 s about 7.5 s after WATCH; no log line). A restart on another key was not tried |
| FREE view replay, recorded keys against live keys | NOT CHECKED |

## Faults and doubts (none compared with main in game)
1. **Overlay over the inventory takes no mouse clicks**: `Cursor.lockState` stays Locked, tabs and rows do nothing. The inventory was opened by the bridge (`ToggleInventory`; the I key did nothing here). PR 105 does not change `CursorController.cs`, so probably older.
2. **Hovering the Fullbright row shows the colliders' tooltip** ("Boxes, spheres, capsules..."). Seen with real clicks; cause not read out.
3. **Fullbright at 20 in daylight makes the shadows darker than off**: it replaces the game's light instead of adding to it.
4. **ENTER for WATCH did nothing** when the overlay was opened again with the run still picked (3 of 3, also 2 s after F2), though the footer shows ENTER WATCH. ENTER right after clicking the row works, and so does clicking WATCH.
5. Small: the freecam's title and key row are drawn over the pause list, noclip's are not.

## Not done, in order
1. On 0fe5eb12: the three open rows above; frame time (`tools/ft.py`, under `alone`); 1080p and 1366x768 (`res.py 1920 1080 false` left the window at 2560x1664 here, so nothing was seen at 1080p: check the size after it); Practice EDIT / LOCAL (both looked right at 2560x1664 on cf0804a8); e2e with the practice file, then `runmode` with `-NoPractice`.
2. If there is room: Save game here in flight, a real cutscene, one-sided roof, built house.
3. PR 106 step 10; PR 119 at 8926862a; main's T-1038, T-1042, T-1045; PR 121 at 042f2c64; PR 112; Trees pool, T-1036.

- **Tools** (`tools/`, all in one folder): new `z.py` (state line and shot per step), `w22.py`, `w24.py`, `w25.py` (WATCH from flight), `fb.py` (fullbright), `ft.py` (frame time, never run). `cfg.py` is fixed: the old one emptied the config when a key was missing (it happened to the test config; restored from the copy). `back.py` and the backup are in this session's scratchpad: make a new copy and change its path. Send `swap.sh` output to a file, not a pipe: the pipe hung for minutes.
- **alone lock:** a background `lock take alone --wait` held it from 05:12 without my noticing; read its output or `lock status`.
- **State:** game closed, config and plugins equal to the copies from the start, `runner.txt` removed (there was none), saves equal to the backup, `game` and `alone` freed. Nothing went to the live site.
- `tester1-105` is on 0fe5eb12, built.
