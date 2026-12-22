# PC tester-2, 2026-12-22 03:32 UTC on

Game copy 2 (C:\ForestCopies\2), slot 4, Dev build of PR 103 + 108 with main merged (local merge, not pushed). Bridge only, no real input, no plugin code changed.
Follows `pc-2026-12-22i-tester2`. Only T-0975 was done; the rest of the queue is under *Not started*.

## T-0975 the world around the ghost: finished

**1. Reloading the spot's start brings the right world back: yes, for one surface spot.** Player deep in cave state at Cave 5, `restart`, then WATCH: caves False, current
cave none, surface scenes back, log `Savestate areas after the restore: same as at capture`. The replay then played from 0:00 in daylight (`cave-switch.jpg`, top right).
- WATCH is refused while a timed run is going (`StartReplayCamera`). Seen after the cave entry had left the spot's clock running: no replay came on. The restart ended that run and WATCH then worked, so reload first, then start the camera.
- The restore's late steps (families, `areas after`) are logged after the replay camera came on; the camera survived them (Quick load). A Full load under the replay was not tried.

**2. The replay can switch the cave state itself: yes.** With the replay on and the player left at the spot, `SetCurrentCave` + `InACave`, later `NotInCaves` + `NotInACave`:
the cave scenes came in (one frame of 447 ms), the replay camera stayed on both ways, the player stayed put at (597, 69.66, 941.39) and did not fall.
- **Set the cave number first, then send `InACave`.** I sent them the other way round and the game loaded all 15 cave scenes; the real entry (number first) loaded `CaveProps` and `Cave_05_Props` only.
- **It raises the game's own events:** the switch logged `Game event: cave-enter-cave05` and `cave-enter`. The build must keep these out of runs, recordings and splits.
- The plugin has both parts: `PlayerTeleport.SetCurrentCave` and `ForceCaveState` (also switches the black cave mouths).
- Pictures: bottom left = ghost in the cave without the switch (rock lit too brightly), bottom right = after it (dark, as in the run).

**3. Recordings store most of it.** Recorded a real entry through Cave 5's door (`activateCave` + Take):
`e|1.759|cave-enter|603.568|68.616|939.458|Cave 5 - Submerged Cave`

| What | Stored? |
|---|---|
| Time and place of a cave entry / exit | Yes, `e|` line, when `ActiveAreaInfo._currentCave` changes |
| Which cave | As a label ("Cave 5 - Submerged Cave"), not an id: the replay has to map it back |
| The moment the world switches | No. The event is at the Take press; `InACave` follows on the entry animation's 2.5 s timer (game-notes, IL). Not timed here |
| Cave state as a value | No. None of the state channels is one (`enterCaveHash` and `CaveStartSwimmingTime` are not) |
| Entries with no cave number | No event expected from `CaveTriggers`: Geese Lake, Junk Boat, Island Cave 01 / 03, CaveEnd swim entrances and the sinkhole have `NotInCaves` both ways. Whether `activateCave.CaveNum` names one for the swim entrances was not read |
| State at time 0 | No, it comes from the spot's start state |

For the gaps, a fallback from the path (the game's own rule: more than 6 m under the terrain, 3 m if already in a cave) would also cover old runs. Not tried.

**4. Why riding along did not load caves (IL + the live flags):**
- `CaveTriggers.OnTriggerEnter` skips the player when `IsEntryControlled` is True: all 7 cave doors and all swim entrances. Only the Take action switches those.
- The sinkhole has `IsOutsideArea` True: it only turns the terrain collision off and never sends `InACave`.
- The 9 climb entrances have neither flag, so by IL a ride through one can fire. Not tried.

**5. The endgame trigger DOES fire when the player rides through** (`LoadEndgame`, box 60 x 30 x 12 m at (147, -405.5, 1290), `OnTriggerExit`):

| Ride | Result |
|---|---|
| Out of the lab side, 12 m/s | endgame flag off on leaving the box, the 10 numbered cave scenes load, one frame of 83 ms |
| Back in, `_canLoad` False (door never opened) | flag on, cave scenes out, **the lab does not load**; the trigger waits (`_runningAction` = DelayedLoad) |
| Back in, `_canLoad` True, 30 m/s | flag on, the lab loads: **one frame of 4,625 ms** + one of 249 ms, health 100 before and after |

- `_canLoad` is set by the vault door opening or by a save made in the lab, so a replay from an earlier start gets no lab by riding. `EndgameLoader.EnsureLoaded` sets it, forces the
  load and does it in the background (written for restores; not run from a replay here).
- The event track takes `endgame-enter` / `endgame-leave` and `keycard-door` (`ReplayMarks.KindFor`, code only: no endgame run was recorded).

**NOT CHECKED:** the player hidden and riding inside a real replay; seeking back and forth over a cave entry (each switch costs a long frame); a start state inside a cave or the lab;
putting the runner back where they stood after the replay; the spectator's cave light; enemies and sounds.

## Not started
- T-0974 (WATCH at the title): nothing done.
- **New from the coordinator (03:39), ahead of T-1055 and the PRs:** enemies in replays (T-1074, T-1075), steps 2 to 9 of docs/decisions.md *Replays: enemies, animals, the boss and
  breakables* on `claude/project-thread-8ylfrp` (bcd0f559). A probe DLL is enough. Order: 2 (live cannibal), 4 (stripped copy from the pool), 7 (the boss), 9 (`BreakWoodSimple.CutDown`
  with PanelKeeper), then 8, 3, 5, 6. Step 1 waits for a PR. Report after 2 + 4 and after 7 + 9. Not read or started here.
- T-1055 (sounds live): nothing done; the IL reading is in the 22i notes. The task is only on `claude/project-thread-dcydgl` (b3356fc6), with the author's decisions on replays and sounds in docs/decisions.md there.
- **PRs 103 + 108: no qa step checked, no e2e run on this build** (all journeys but runmode owed). Their tasks have an empty `qa` field: use `behavior` in tasks/tasks.jsonl on `claude/project-thread-mdd9px`.

## For the next tester
- Merge mdd9px + main: conflicts in docs/log-lines.md, docs/tasks.md, tasks/tasks.jsonl only; the 22i recipe works (branch's side for the two task files, main's log-lines.md, then `python scripts/log-catalogue.py`).
- C:\ForestCopies\t3\tools: `mcp.py <tool> [key=value]` (MCP `--call`; the checkout path is at its top), `pc.py` / `b.py` (bridge lines from stdin), `load.py 4`, `surf.py`, `ldr.py <n>` + `ride.py <tag> <speed> <path>` (the ride probe).
- `Program --call` through a bash function with `${2:-{\}}` is refused by the safety check: use `mcp.py`.
- A real cave entry: `tp 602.6 69.6 939.4 100 10`, `set <caveEnterTrigger at (604, 69.7, 939)> activateCave.enabled true`, `press Take`, wait 7 s.
- C:\ForestCopies\t3\keep has the test spot, its start state, the recording and the full-size shots, ready to put back for T-0974.
- The session starts with a large context: one item took it to the 250k cap.

## State left
- Game 2 closed. Test spot, savestates, recording and shots moved out of the copy to `t3\keep`. The copy still holds PR 103 + 108's Dev build. STOP SOON was not met.
- God mode put back to off. No game Options changed, uploads off throughout, nothing sent.
