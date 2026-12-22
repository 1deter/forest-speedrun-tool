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
