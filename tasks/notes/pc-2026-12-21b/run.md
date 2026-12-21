# PC tester run yvdg3l, 2026-12-21 (23:20 - 23:53 UTC) - handover

Stopped at the PC session's 250k context cap (T-0319), during PR 107. Results: `pr107.md`.

## Left, in the coordinator's order
1. **PR 107**: the rest of its list (tasks/notes/T-1046.md on its branch): 2 mid-blueprint capture, 3 enemies on (Hard),
   4 plane axe / spear / tree at the wreck, 7 streaming kept with suitcases and crates. Build its newest head.
2. **PR 104 recheck**, Dev build of b1489b4f (claude/project-thread-v5siix), run tool alone (`-NoPractice`; keep a copy of the config):
   (1) first new-game start after a launch, and a second: the line at control says `plane axe given (... the game's
   collected line hidden)`; `not raised in the call` is a fail; (2) no `Hundred pickup: found Plane axe`, no "PLANE AXE +1" /
   "COLLECTED" in shots over the first 8 s; (3) axe count, quick-select slot and hands equal the Slot 3 save load;
   (4) a real pick-up later shows the game's line and the 100% notice.
3. **PR 109** claude/project-thread-bxd3se, Dev build, `[Site] Url` on a **local site**. Back up all of BepInEx/config and
   %APPDATA%/ForestOverlay/runner.txt first; never print a token. (1) uploads on, local only: finish a timed spot, log
   "Upload: runner r-... kept outside the game folder", note the id; (2) game closed, delete only
   com.deter.forestoverlay.cfg, new cfg with bridge + same Url: "Upload: this PC's runner r-... is back", same id, the
   first-open question still shows; (3) yes, finish slower: no new "registered", one row on the local board with the faster
   time; (4) whole config back, start once with sending off: runner.txt gains the forest.deter.cloud line with
   r-f4d6f67f067a4ce7, the local line stays; then remove the local line. Say in which real folder runner.txt ends up:
   if %APPDATA% is redirected for programs the Claude app starts, step 4 does not count for the author's install.
4. T-0451 live, section 5 of `../T-0451.md`: N2, N2b, N5 with N5b, F2, N4, N6, F5, F6, then the rest.
   N5b: N5 on the surface, real mouse sideways then up and down, reading Transform.eulerAngles and the camera's pitch:
   Menu on only; with FirstPersonCharacter.LockView(true) too; then UnLockView.
   N2b: body kinematic ~20 m above open ground for 6 s, shots at 1 s and 6 s, falling animation / arms / shake / wind,
   Stats.Health before and after; `tp` to the ground before releasing the body.
5. PR 105, PR 106, the dcydgl checks (PR 101): steps in `../pc-2026-12-21/run.md`.
6. PR 103 with PR 108 (head of claude/project-thread-mdd9px): the steps there, plus `scripts/e2e.py` in full on the
   practice deploy (7/7 expected), `timed` 5 times in a row (a miss names its step), and `deploy.ps1 -NoPractice` +
   `e2e.py launch runmode`. **First check which site and runner that last one uses**: if it would register a runner on the live
   site or leave anything under the author's name, skip it and tell the coordinator.
7. Replay research T-0974, T-0975, T-0979, T-0980, T-1055 members. 8. T-1036, nothing submitted.

## How
- `../t1046-tools/testcfg.py` turns every send off, sets `[Site] Url` to a dead address and the bridge on. Back the config up first.
- `load.py 1` loads a slot from the title; `mk.py <name> <bridge line>...` makes a test spot with a start state
  (`base` / `SP` in mk.py, hands2.py and juggle.py is this run's removed spot: make a new one and set it).
- deploy.ps1 runs from the PowerShell tool, not from Bash (`powershell -File` is refused by the PC's policy).
- `Spikes` read over the bridge comes back cut; read the log line, which lands up to a few seconds late.

## State left (23:53 UTC)
Game closed, v0.24.486 Release pair back (hashes as found), config byte for byte as found, spots, runs and start states as
found, Slot 1 and 3 unchanged, game lock free. This run's two held problem zips deleted. Worktree rel486 at v0.24.486, clean.
`problems/pending` holds one zip from 22:53 (before this run; "GameObjects can not be made active when they are being
destroyed"): it goes out at the author's next launch. Left alone.
