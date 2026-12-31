# A teammate is told that the host left (T-2834), and T-2806's steps 10 and 11, 2026-12-31, tester 1

Dev build of b09e0f65a (shows v0.24.535), the run file alone, in `C:\ForestCopies\2` (host) and `3` (teammate), 04:27 to 04:47 UTC.
**All seven steps PASS.** Both copies ran on one Steam account, and the host's mark was still readable: `the host left the game` came each time.
No Windows question. Whole output: `out/`. Pictures: [crops.jpg](crops.jpg).

| Step | Result | Seen |
|---|---|---|
| T-2834.1 `lobby`, `start`, `next` | PASS | `next` ran through on its first use, 23 s: the teammate's log says `the host left the game`, no NOTE, the teammate left the old world and joined the new lobby ([next1](out/next1.txt)). `start` was run through `tools/go.py` of the last retest, which calls the same functions and skips the plane |
| T-2834.2 the look | PASS | HOST LEFT with *exit to the main menu to join the next run*, line 2.7 s after the host's F7, one line in 23 s; in the pictures at 4 s and 7 s, gone at 23 s. Clock ran on: 1:19, 1:21, 1:38 ([s2](out/s2.txt)) |
| T-2834.3 teammate leaves first | PASS | neither side has a line or a notice in 12 s ([s3](out/s3.txt)) |
| T-2834.4 host leaves, teammate in the plane | PASS | real F7. Nothing at 5 s and 10 s in the plane; HOST LEFT right after control, in one picture with ATTEMPT 4 STARTED ([s4](out/s4.txt)) |
| T-2834.5 both finish | PASS | 27.929 / 26.689; no HOST LEFT in the cutscene or the epilogue. The teammate's log has `the lobby's data is gone` once after it, as the note says is normal ([s5](out/s5.txt)) |
| T-2806.10 practice file | PASS | RUN NOT STARTED *the practice file is loaded*, no attempt; the host's attempt started and its clock ran. Played twice ([s10](out/s10.txt), [s10c](out/s10c.txt)) |
| T-2806.11 CONTINUE | PASS on the second way | RUN NOT STARTED *joined with a saved character, a run needs a new one*, no attempt; the host's attempt 9 started and ran ([s11c](out/s11c.txt)) |

## To know

- **Step 2's F7 was the bridge's call, not the key.** Two real F7 before it did nothing: `refused - Pick a spawn first`, because `newrun`
  remembers no spawn (known). `out/s2.txt` holds the third try only. Once the spawn was picked, F7 was the real key (steps 3 to 5, 10, 11).
- **HOST LEFT and the game's own text.** In the two pictures with the notice in step 2, HOST NOT RESPONDING was not there yet; at 23 s it was,
  half under the run code's box. In step 4 both were up at once: the code's box and ATTEMPT 4 STARTED covered most of the game's text.
  HOST LEFT itself was whole and readable each time.
- **Step 10's notice comes at START GAME**, over STARTING CLIENT and the start of the loading screen, for about 10 s. By the plane it is gone,
  so a player who looks away during the load sees only the yellow PRACTICE in the corner. A design question, not a fault of the step.
- **Step 11, the first way failed:** save, leave, CONTINUE into the same running game. The game could not enter the lobby again
  (`LobbyEnter`, `calling fail callback`) and showed its game browser. *Reading*: the teammate's leaving takes the one account out of the
  lobby for both copies. Two accounts would tell; F5 of *Four players* will meet the same.
  The second way: a new lobby by the host's F7, the test's own saved character copied to that lobby's guid, CONTINUE.
- **No save of denis's was loaded or written.** Co-op runs signed in, so its saves would go to the account's folder. Copy 3 was pointed at
  the anonymous folder 0 for that start (`SaveSlotUtils.SetUserId 0`; `ShouldUseCloud` False was read before each step). The saved character
  was made by the test (`JustSave`) and is gone again.
- **Seen beside it, not looked into:** after F7 in a run, the host's next attempt shows the last one's time and ABORTED (23.159) until the
  first input. After step 5 the results panel of that run still stood at the next attempt's start until the first input (the host had
  been taken to the title by a bridge scene load there, not by a player's way).
- The epilogue was left the same way (`LoadLevel TitleScene`), and copy 3 was started three times, copy 2 once.

## Left behind

Both games closed with `close`, Steam running (never restarted), locks free, `game-copy.py off`, window size back at 2560x1664. Saves: 0 of 48
files changed, the two test characters moved out by `keep-saves.py back`; the nested folder untouched. Plugin files, settings and category
lists of both copies byte-equal to the start. Sends off, no site address, tokens and speedrun.com key empty. Logs, pictures, scripts:
`C:\ForestCopies\t2834`. New runs and reports of the test categories stay in the two copies. The main install was not used.
