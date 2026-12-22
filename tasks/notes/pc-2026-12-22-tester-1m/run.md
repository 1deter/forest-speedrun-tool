# PC tester "tester-1", part 29, 2026-12-22

Goes on from `pc-2026-12-22-tester-1l/run.md` (branch claude/project-thread-mlh8dk).

## Fight recordings for PR 119 (made on 765a07b4 by part 28, `RecordActors = true`)
Gzipped copies in `recordings/`; the runner line is blanked, nothing else changed.

| File | Length | Enemies | Recording full |
|---|---|---|---|
| `fight-6-full-at-71.978.run.gz` | 80.2 s, 1.53 MB | the busiest long one | 71.978 |
| `fight-full-at-73.978.run.gz` | 78.6 s, 1.53 MB | 4 to 6 cannibals | 73.978 |
| `fight-10-31s.run.gz` | 31.6 s, 0.81 MB | about 10 at once, 17 copies in the replay | no |

## PR 130 (d71eef61) + PR 132 (adfb6db1), local merge 8422482c, Dev build, real keys and mouse
| Check | Result |
|---|---|
| T-1105 KEY REMAPS: ENTER picks and waits, K binds, a second ENTER is read as the key, click picks, ESC cancels | PASS |
| T-1106 pressed key's name, Red and Blue, opacity 80 | PASS; "FORWARD" is a little wider than its key |
| WATCH over the inventory and the book: no start state, start state, Developer recording | PASS, closed and stays closed |
| Hands after WATCH, spear held, start holds the lighter (world, book) | PASS; not when the start's inventory has no spear ("Equip refused", spot 'test') |
| Cut split names, timer 300 / 260 / 220 px and finish panel | PASS; at 160 px with the delta column, Checkpoint 2 and 13 both show "C..." |
| ONLINE, own spot (stand-in site): UPDATE, deleted here: DOWNLOAD, added back | PASS |
| Edit HUD profile actions with the list open: first click acts, RESET / DELETE ask SURE? | PASS |
| **Typing a name after RENAME (2 of 2) or NEW (1 of 1) with the list open** | **FAIL**: letters do nothing, ESC works. With the list closed RENAME works. Likely the window has no keyboard focus (not proved) |

## Handover, unfinished, in this order (stopped at the 250k context cap)
1. **PR 132, T-1138**: when a fix comes, Edit HUD's foot > profile with the list open: RENAME, NEW and DUPLICATE, type a name, ENTER saves it. RESET / DELETE again.
2. **PR 119's new head**, when the coordinator names it: the CIE_LowerRoom panels, the hitch on a surface quick load, worst frames in the replay, garbage with against without the recorder, a long fight keeping its enemies past 72 s, then e2e. Timed parts under `alone`. Details: part 28's run.md (branch claude/project-thread-mlh8dk), item 1 and its tool notes.
3. **Main**: T-1038, T-1042, T-1045; PR 112's plain `game launch` while the copy runs; T-0978, T-1016; the 'Trees' pool error; T-1036. Steps: `pc-2026-12-22-tester-1i/run.md`, handover items 3 to 6 (branch claude/project-thread-b3dcdn). None started here.
4. **After the coordinator says the v0.24.489 tag is there**: the release's own files, WATCH from the title on them; leave the install on v0.24.489.

- **Tools**: part 28's `tools/` and `tools/keep` (branch claude/project-thread-mlh8dk) plus the new ones in this folder: `w132.py inv|book|none:zz|test` WATCH from a view with the hands read, `recw.py` a Developer recording from the inventory, `nar.py` / `nar2.py` narrow timer, `sp132.py` a start that holds the lighter with spears in the inventory, `crops.py`. The session number is in `back.py` and `e2e.sh`.
- `restart` or WATCH of spot 'test' swaps the inventory for its own (no spear); reload Slot 1 to get the full one back.
- `w132.py`'s WATCH click needs the run picked; clicking a picked row unpicks it (`has_watch()` checks).
- `testcfg.py http://127.0.0.1:5084` with `stub.py` running is the stand-in site; the plain `testcfg.py` puts the dead address back.

## End
- **e2e, full suite, PR 130 (d71eef61) + PR 132 (adfb6db1)**: PASS 7/7, 3 min.
- Game closed, config and plugins equal to the copies from the start (not v0.24.489), Slot 1 equal to its copy, the `runner.txt` my game made (dead test address only, none before) removed, `game` free, `alone` never taken. No upload or submission. Tag v0.24.489 not touched.
- `tester1-107` still holds the merge 8422482c, built (Dev).
