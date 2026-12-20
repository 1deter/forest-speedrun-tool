# PR 88 check, part 1 (items 1-9), head 25b2c003, Dev build vs v0.24.481 Dev build, 1600x900 and 1200x900

Shots in BepInEx/config/ForestOverlay/bridge/: b-* (v481), p-* (PR), pr88diff/ (diff masks).
Pixel diff (scripts in a temp dir): every DEATHS / PAINT / RUN LINES / REPLAY / narrow-page diff is a 1-px frame-line
difference (ESC badge, key caps, tick boxes, preview frame): the merged T-0962 corner fix. No row, text or order moved.
GAME and run-file GENERAL differ by the intended two-column split (T-0964).

1 DEATHS run file alone: PASS (bn-/pn-rf-deaths-*; frame lines only). Note: `setting` / `setting deaths.` throw NullReferenceException in the run-file-alone build (Dev bridge only).
2 DEATHS practice: PASS (p-deaths-1..5; greying follows on-death answer).
3 GAME no run: PASS on rows/behaviour (p-game-1..8); cap added: p-game-6cap, p-game-7capoff.
4 GAME in a run: PARTLY. Fake run (RunMode.Active + Defaults policies, no upload): PLAYER band note, WORLD band note / row notes, caps band note PASS (p-run-1..5, p-run-montage). Grey category cap LIST not shown (no category object reachable): NOT CHECKED.
5 PAINT: PASS (p-paint-1wide, 3narrow, 4marks-session, 5clear-ask, 6cleared, 7spot).
6 Log lines: PASS (Deaths:, Settings: ... (GAME), Paint: size/colour/cleared, Item caps:). LOGS FULL / PAINT FULL light their rows: PASS (p-notice-logsfull-1, p-notice-paintfull-1).
7 RUN LINES: PASS (p-runlines-1wide..5narrow, 6clicked, 7linesoff-hover). Next-seconds tick and label strip checked by pixel diff only.
8 REPLAY: PASS (p-replay-1wide, 2narrow, 3clicked, 4watch: no comparison run, so WATCH shows its note; STOP not reached).
9 Writes + tips + preview: PASS (Run lines: log lines, tip shown, preview follows). Replay ghost/opacity/buildings/events log nothing in v481 either.
