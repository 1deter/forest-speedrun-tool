# T-2265, T-2266, T-2263 on 5659bfbba, before v0.24.534. "tester-1", 2026-12-30, 22:20 to 23:05 UTC

Dev build of 5659bfbba (it calls itself v0.24.532), main install, started from the exe with Steam closed, ANONYMOUS seen before each load, slot 1 a copy of slot 5.
Cave steps beside tester-2's game, over the bridge alone; the mushroom steps under the `alone` lock with real E. Whole output: `output.txt`; scripts: `tools/`; `s2`, `p0`, `q1`, `q5` are the gate533 folder's.
**One deciding step fails: T-2266.3. The rest passes.**

| Step | Result |
|---|---|
| T-2265.1, jump into the dynamite cave | **PASS**. Live 6.3 and 5.8. Replay played on from before the jump and paused about 5 s after it: `IsInCaves` True, **6.2** (was False and 40). Outside again: False, 196 against 194 live. Log: `cave switch at ... to in a cave`, then `to surface`. File: one `cave-enter`, one `cave-exit`, both "unnamed cave" |
| T-2265.1, does the flag alone make it dark? | **YES**, live, same place, only `ActiveAreaInfo._isInCaves` set: 5.7, off **37.6**, on 7.2. After `NotInACave` (37.3) only the flag on: **6.9** |
| T-2265.2 (read on the way) | after ESC his own place, flag False, he walks on the ground |
| T-2265.3, door (Cave 5) | **PASS**: one `cave-enter`, one `cave-exit`, both with the cave's name, none unnamed. Live 5.6, replay 7.4; out 86 and 90 |
| T-2265.3, rope (Cave 4) | **PASS**: the same, plus `rope-grab` and `rope-leave`. Live 7.8, replay 10.2; out 149 and 157. The climb was begun with the game's own `enterClimbRopeTop`, not by Take: `press Take` beside the rope did nothing where I stood |
| T-2265.3, a run that starts on entering a cave | **PASS**: one `cave-enter` with the name, at 8.03 s, when he stands inside. The crawl takes about 6 s, so 2 s after it by the usual length; its end was not timed. Dark in the replay at 13 s (13.7, 1.5 s after a jump there; live 5.5) |
| T-2266.1 | **PASS**: Full load 0, five Quick loads 0 at once, 2 s, 11 s. `TwinPickups: ... is away again, gone at the capture` each time |
| T-2266.2 | **PASS**: three Quick loads (not five), 0 each time; 11 s looked at after the first and third |
| **T-2266.3** | **FAIL, both times**. Finding 1 |
| T-2266.4 | **PASS**: a new one stood after 100 m and 8 s away; two Quick loads: 0 at once, 2 s, 11 s |
| T-2263.1 | **PASS**: 1 at once, 2 s and 4 s after the first move, `TwinPickups:` line |
| T-2263.4 | **PASS on the counts**: mushroom 1 and 1, stick 1 and 1 (14 to 15 each take), berries 3 and 3, each can be taken again. As in 533's gate the mushroom gives a `TwinPickups:` line where the note expects none |

## Findings

1. **After an earlier state, the later one leaves the mushroom standing.** Same session, no Full load between: earlier state (it stands), take it, later state (it is gone), then Quick load the earlier: 1, right. **Quick load the later: 1, wanted 0**, the same clone, still there 11 s on, and again on a second earlier / later pair. No `TwinPickups` or `removed` line for it; the restore says `pickups put back 0`.
   Seen in two makings (`a3` part A, `a3r`), 3 of 3 such loads. In a third (`b5`) it stood too, drawn by its renderer, and could be taken; after that take the later state gave 0.
   `b5` is weaker proof: the game had put a new one up within about 1.2 s of a 2 m `tp`, right after that state was made.
   What differs from steps 1 and 4: here the standing one was put up in the EARLIER state's load, before the later state's load began. That this is the cause is a guess.
   Second half, after a Full load of the earlier state: earlier 1; later **1 at once, 0 after 2 s** (`removed 1 that appeared late`); later again 0; earlier 1.
   Whether v0.24.532 does the same was not played.
2. **A replay jumped to while paused is lighter than one played there**: 16 in the dynamite cave (3 s, and again after another jump), against 6.2 when it was played for some seconds. The flag is True in both. Likely the eye's slow getting used to the dark, which stands still in a pause: a guess.
3. **The game crashed once in the first load of the first start**, 22:24:08: access violation, mono.dll+0x158ccc. Exe start by the bridge's harness, Steam closed; tester-2's game was started at 22:24:27, after it. Nothing of the test had been played. Not again in the second start (26 min). The dump is kept on the PC.

## Not played

T-2265.4 to 6, T-2266.5 to 7, T-2263's other steps: not in the brief. Pictures: `cave-sheet.jpg` (top: live 5 s, live 10 s, paused jump; below: paused jump, played there, after ESC), `walk-sheet.jpg` (door above, rope below: live in, live out, replay in, replay out).

## The PC afterwards

v0.24.532's released files and updater, config (117 files) and saves (48) byte-equal to the start; my slot 1 gone; window 2560x1664; game closed, Steam process running (started through explorer.exe, sign-in not checked); locks free; `game-copy.py off` run. `runner.txt` lists the live site alone.
Nothing sent: sends were off, the site address a dead one. No firewall question seen.
