# PC tester "tester-1", part 34, 2026-12-22

Goes on from `pc-2026-12-22-tester-1q/run.md` (branch claude/project-thread-rkws94, b619bfc2). Main install, Slot 1, 1920x1080 window, Dev builds. Stopped at the 250k context cap.

## PR 139 at 8ea751b2f: bombs and explosions
Spot zzbm at (534, 83.4, 85.6), no saved start. The run: `bombs.run.gz` (runner line blanked). Real clicks for the throws, equipping over the bridge, god mode on.

| Check | Result |
|---|---|
| Recording | PASS: 4 thrown, 4 blasts, 502 keys, every fuse 3.0 s: far, down the slope, sticky, one at the feet (it boosted the player about 30 m) |
| Copies | `'Bomb_Timed'`: 7 renderers, 0 particle systems, 1 light, 10 components removed, `event:/combat/bombs/tick`. Its explosion: 5 renderers, 5 particle systems, 0 lights, 3 components removed, `event:/combat/bombs/explosion` |
| WATCH in FIRST PERSON beside the live run | PASS by eye: same place, turn and size in the air, on the ground, and the blast at about 0.1, 0.5 s (`shots/cmp.jpg`, `shots/zoom.jpg`; left live `m3`, right replay `fp`). Frame times agree to about 0.05 s. 2 s after a blast not compared closely |
| After the replay | Health 100, same place, no error line. Weak: god mode was on and the player stood about 140 m away |

Not done: step 4 (health with god mode off, a cave panel and a building within 5 m), leftovers in `roots` (my count read 0 during the replay too, so it proves nothing), step 5 (clock), step 6 (no bomb in the bag, old run, 1 and 5 lit bombs timed), the multi-thrower's bomb, whether fuse and blast are heard.
- **Dynamite: open.** Two tries, neither recorded. In the first it was thrown without a flame, in the second (Fire1 held 1.6 s) it stayed in the hand. How it is lit is not known, so this is no finding on the PR.
- A replay's own blast near a panel or building: the `ob` line's place in the `.run` can be edited.
- `Ghost = false` in the config: CHASE shows no runner. Not looked into.
- SoundProbe on that head, 45 s: 195 starts (259 a minute), 0 unreadable, 0.027 ms mean, 0.90 worst. The bridge cuts the report's list of paths off.

## Clicks outside the game (seen by denis)
The game does not put the pointer back while turning, and Windows makes 60 px into 90. A 12-step turn took it from x 1279 to 199, past the window's left edge (320), onto LibreWolf; the next click landed there. The second throw of the first two recordings was lost to it. `tools/h.py` now keeps the pointer in the middle and refuses a click unless this game has the focus and is under the pointer. Use its `move`, `click`, `fire`; never a bare `I.mouse`.

## v0.24.490 (T-1217)
- Tag pushed on 6ee48a6b after its `build` check passed (`bot` and `site` were still running). 
- e2e `--smoke` on the tag's Dev build: PASS 2/2, 10 checks.
- Live site: home, 9 spots and the boards load, spot page s-82bcc808d1c3 draws its map and lines, no console error. The 3D view was not opened.
- e2e `launch runmode`, run file alone, throwaway local site: PASS 2/2 on the second start. The first start did not get as far as the game: the launch tool answered `NullReferenceException` with the launcher's window (TheForest Configuration) still open. Seen once, in our tool, not in the plugin; not looked into.
- That runmode did not send: "not sent - sending attempts is off". The local site had to say the test attempt "was not on the site", so an upload is NOT covered.
- **To do:** the release's own files (it had none yet when I stopped), and the rest of T-1217.

## Handover, in this order
1. T-1217: DLLs against SHA256SUMS.txt, start them, "Replay actors: recording is on", Updates names v0.24.490, the timed spot with enemies, quick load and ESC, the sounds row. Leave the install on these files.
2. PR 139 on its newest head (b3fbd565a or later; `tester1-110` has it merged with main locally and built Dev): the bomb steps not done above and `tasks/notes/T-1196.md`, step 5 first (which object holds the sound listener, does it follow the camera).
3. PR 142 (4945ce5c or later), steps in the PR.
4. denis: the keycaps R and F3 on the finish screen have no top edge. Wanted: resolution, window size, UI scale setting and one full-size screenshot. Known so far: 1920x1080 client window on a 2560x1664 screen; the scale setting was not read.
5. The speed checks and leftovers, `pc-2026-12-22-tester-1q/run.md` handover items 1 to 3.

- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\749752229049\scratchpad\t` (all of part 33's, with this part's on top; the new ones are in `tools/` here). `bm2.py <tag>` records the bomb run, `fpw.py` watches it in first person, `cmp.py` sets the two side by side. Change the session number in `back.py` and `e2e.sh`.
- `won()` starts a WATCH by a toggle: look that none is on first (it checks `_camOn`). An ESC too many opens the pause menu.
- Checkouts: `tester1-106` = the tag, its site built; `tester1-110` = PR 139 with sounds.

## End
Game closed at the coordinator's request, for tester-3's copy: do not start or deploy on the install until the coordinator says the copy is made. It holds v0.24.489's own two files; config and saves equal to the copies from my start (checked). `runner.txt` from my game removed (local addresses only; a look at it printed cut-off pieces of its two local-only tokens into my session, nothing of them is here). Local site stopped. `game` and `alone` free: `e2e.sh` frees the game lock and e2e does not take it back for you, so take it again after every e2e run, or it reads "free" with the game open. No upload or submission.
