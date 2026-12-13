# Game-testing pass 5 - hand-over (2026-12-12)

In the repo this time (`tasks/notes/`): pass 4's note sat in the app's
private session-notes folder, which a new session cannot read.

## Done (confirmed, Dev build of f6d1d5b = v0.24.460)

T-0253, T-0498, T-0495 (forest-ux reviews; findings I-0062..I-0066 in the
inbox), T-0302 (hand test by SendInput), T-0282, T-0254, T-0335, T-0245,
T-0274. Filed I-0067: overlay allocates ~170-270 KB/s in play on v0.24.460
(Release too), was 4.5-9.5 KB/s at T-0335's check.

The held-key start check (T-0536) was not needed: Loop run 2 re-checked it
3 of 3 before it finished.

## Left (27 released at hand-over)

- **Next, cheap:**
  - T-0212: lab half. The recipe below gets the endgame loaded. The
    elevator system is then live (`type ElevatorSystem` ->
    `Sections/HellCorridor/Elevator_01a/Trigger_Elevator`). Make a spot
    there, capture, copy the capture to `savestates/segments/<id>.fosave`,
    `set ..._selected.KeepLoaded true`, restart once, then
    `ElevatorSystem.MoveToDownPosition`. A second restart should log
    `elevators: 1 put back`.
  - T-0474 + T-0545: the run file alone (`deploy.ps1 -NoPractice`): no
    Practice tabs, the run file's Runs tab; a mismatched practice file is
    refused.
  - T-0475: deploy the Dev build of tag v0.24.459 (a worktree), then
    `update_game newest`: both files staged = hash accepted.
  - T-0557: Release build; seen through computer-use screenshots (no
    bridge).
  - T-0226: walk the former-settings table in tasks/notes/T-0226.md.
  - T-0340: find a readable mesh collider.
  - T-0306: spot-check its 8 items.
  - T-0500: the live-session guard on BepInEx_Manager.
  - T-0471: `e2e.py runmode --evidence`.
- **Parity drive, T-0551 / T-0611:** pass 4's P4 drive timed out because
  `BepInEx/config/ParitySampler/state.txt` was never written (the folder
  exists and is empty), so the sampler's `Update` never ran its
  `WriteState`. Check live whether the sampler's MonoBehaviour exists and
  ticks next to the run file alone.
- **Parked for the author (bridge can't drive an official run):**
  - T-0244: report with moves.
  - T-0262: run-mode refusal text.
  - T-0308: run-mode flag.
  - T-0552 / T-0554: the official-run half.
  - T-0268: a log boost by hand.
  - As briefed: T-0021 / T-0022, T-0606, T-0307, T-0246 / T-0295, T-0490.
  - Site-side: T-0194, T-0399.

## Recipes found this pass

- **Endgame from the surface:**
  - Load Slot 2 (Slot 1 and its 12-09 backup are surface saves; the
    LoadEndgame box is inactive in them). `tp 151 -407.2 1289 283`.
  - `call EndgameEntrance/LoadEndgame SceneLoadTrigger.SetCanLoad true`.
  - `python scripts/sendinput.py key 0.3 11 4`: a real walk through the
    box. A teleport across it loads nothing.
  - After ~12 s: `_loadedSceneRoot` = Sections, IsInEndgame true.
- **Counting game events with no log line (first-input):** read
  `BepInEx_Manager OverlayPlugin._host._modules[practicerun].Ctx.Events.Count`
  / `.Names` / `.Stamps`.
- **Backups:** `Slot1.deter-backup` (2026-12-09) is someone's older backup.
  It differs from today's Slot 1 and was left as is. Mine are
  `Slot1.deter-backup-pass5` and `Slot2.deter-backup-pass5`, both slots put
  back.

## State left

- Game closed; the install is the Dev build of main f6d1d5b, both files.
- Uploads off (as found). Input overlay off, god mode off.
- Test spot and savestate removed.
- Game lock free. Nothing pushed.
- Runs tab: "Send run mode attempts" is on, with 3 attempts waiting
  (a-8b1da9d4db6b2378, a-1ecab6bab3bf8a97, a-178abd3e3748f442), queued
  before this pass. Not touched.
