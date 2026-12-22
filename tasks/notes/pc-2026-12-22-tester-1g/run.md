# PC tester "tester-1", part 23, 2026-12-22

Goes on from `pc-2026-12-22-tester-1f/run.md` (branch claude/project-thread-42t5lw; the other tools are there). Main install, Slot 1. Real clicks and keys unless a row says bridge.

## Release build 0fe5eb12 (PRs 105, 106, 115, 118, 120)
| Step | Result |
|---|---|
| e2e with the practice file | 6 of 7; only runmode fails, expected there (part 21) |
| e2e runmode, run file alone, e2e-new-game | PASS 1/1, no NOT OK but the bridge flag, not on the site |
| T-0971 FREE view, paused on recorded S + D, live W, A, Shift+S, Tab, Ctrl, D, M1, M2 | PASS: nothing changes in the overlay, the camera flies (`t0971-paused-live-keys.jpg`) |
| T-0971 playing, Tab + Ctrl held live | PASS: the same keys light as with none held; after ESC live W, Shift, Ctrl, M1 light |
| T-0971 Edit HUD over a replay; a run without inputs | NOT CHECKED |
| restart key (moved to F7) during a replay | PASS: replay off, start state restored, armed once, he walks |
| Go to on the Practice tab | no such button found on the page. Bridge `go` during a replay: replay off, on the spot, armed once |
| Practice LOCAL / TIMES / EDIT at 2560x1664 | look right |
| Views WORLD, Practice TIMES, Settings KEYS, timer at 1920x1080 and 1366x768 | look right; other sub-pages not opened at those sizes |
| frame time, `alone`, 1080p, no vsync, one forest spot, 4 x 4 s: release / main 77fa6be6 / release | closed 2.45 / 2.31 / 2.32 ms, Practice tab open 2.37 / 2.24 / 2.22 ms (means only) |

## PR 106 step 10 (same build, run file alone, stand-in site `tools/stub.py`)
| Step | Result |
|---|---|
| Compare to: AVERAGE to BEST | PASS, no line |
| COMPARE on a rival's run | the run's name in Compare to, "THE NEXT RUN RACES RIVAL." |
| board link | PASS, opens the page, no line |
| rejection reason, about 220 characters plus "SEND AGAIN: ..." | PASS, three lines, just inside the pane (`pr106-10-board-rejection-compare.jpg`); a longer one not tried |
| COMPARE during a run | refused, greyed. "Compare and Watch: after this run." stands twice, at the top right and under the table; WATCH stays white (`pr106-10-refusal.jpg`) |

## Small, not compared with main
1. The HUD's item line ("GATHER ROPES 0/1", where this config has it) is drawn through the replay bar's key row.
2. At 1366x768 "WAITING FOR THE FIRST MOVE" touches the SETTINGS tab when the overlay is open (`release-1366x768.jpg`).

## Tools
- A resize does not take while `[Display] BorderlessWindowed` is true (it is in this config): `cfg.py set Display.BorderlessWindowed=false` first. This is why part 22 saw nothing at 1080p.
- `[RunMode] Category` is e2e-new-game here and `categories.txt` holds it, so runmode needs no site.
