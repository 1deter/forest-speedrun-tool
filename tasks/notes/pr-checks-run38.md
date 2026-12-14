# Run 38: PR 41 recheck at 8b3ea19b (Dev build v0.24.469), cut short (usage limit)

Shots: tasks/notes/shots/run38-*. Site Url on localhost:5085, DELETE not pressed, token not read. Backup/restore (config, plugins, saves, SKS reg): diff -rq clean. Temp worktree removed, game lock released.

## Result
- F1 hold slider plain click: PASS (1.4, not 0) run38-f1-click-1080
- F5 reset mark on a changed hold number: PASS (same shot, 1.4 and 2.5 show the mark; run38-runfile-keys-1366)
- F2 typing replaces the old text: PASS (typed 2 . 5 over 1.4 gave 2.5) run38-f2-typing-1080
- F4 MY RUNS tick: PASS, HOLD BACK MY RUNS row styled like the page, note under it, no default-skin widgets, no overlap: run38-general-myruns-1080, run38-general-holdback-1080
- F3 (1024 tab row): with the run file alone the tab row is NOT cut at 1024 (run38-runfile-keys-1024); not tested with the practice file at 1024; window closed on each resolution change (tab reopened each time).
- Merge notice on screen: NOT SEEN. Log line present. Notice is shown from RunUploadModule init (src/Modules/RunUploadModule.cs ~line 129, 10 s) during the game's load; a 1.5 s desktop capture from launch (run38-merge-notice-capture-montage) showed nothing on the black splash frames and the bridge answers only at ~14 s. Likely it expires before the title screen: a possible fault (runner never sees it).
- Free timer (practice file, 1366, Slot 1): PASS. Keys bound in Settings > Keys (run38-keys-bound-1366: H show/hide, J split, K undo, changed keys yellow with reset mark). H runs from 0, J twice, K undo, H stops (grey), H hides: log "started / split 1 at 3.68 / split 2 at 6.35 / last split taken back / stopped at 12.71 / hidden", look in run38-ft-montage.
- Spot armed while free timer runs: log "Free timer: hidden, a run or spot is timed now." PASS; shots run38-ft-before-spot, run38-ft-spot-armed not inspected. The key toggling the splits panel after that: NOT CHECKED.
- Resolutions, run file alone: KEYS and GENERAL render fine at 1680x1050, 1366x768, 1024x768 (run38-runfile-keys/general-1680/1366/1024); KEYS at 1024 is one column and scrolls (…-1024-scrolled). Practice file, GENERAL at 1366: PASS (run38-practice-general-1366); KEYS 1366 top fits (run38-practice-keys-1366-top).
- Side-by-side mock render: NOT DONE.
- e2e --smoke with the practice file: NOT RUN.

## Left
Merge notice visually; splits-panel toggle after a spot is armed; mock comparison; e2e smoke; 1024 with the practice file.
