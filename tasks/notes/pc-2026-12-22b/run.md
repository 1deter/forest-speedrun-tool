# PC tester run sd04py (part 12), 2026-12-22 00:15 - 00:35 UTC - handover

Stopped at the 250k context cap (T-0319), after PR 109. Results: `pr107.md`, `pr109.md`.

## Left, in the coordinator's order
1. **Trial of a second game instance**: tasks/notes/T-0641.md on claude/project-thread-wtq0h8 (PR 110), *The trial*. Not started. Check free
   disk space, back up saves and the game's registry settings first; no timing check beside it; a step that prompts is skipped and
   listed; a failure is sent exactly. It goes before PR 107.
2. **PR 107, on the head with the lost-item fix** (not 6507a885; the coordinator sends it). Same spots as `pr107.md`:
   1. frames, 3 surface and 1 cave restart, three "in place: done" lines;
   2. animals: kill one, chase another off, restart twice: back, on the spot, none doubled; an endgame sliding door left in the other
      state comes back as captured;
   3. bag: stick at 0.1 s; **both failing cases at 0.3 s at least 5 times each**; 0.25, 0.35 and 0.4 s; a blueprint capture;
   4. taken cave pickup (coins), capture, relaunch, restart: gone within ~2 s; run through sticks and rocks for 10 s, nothing repeats in Spikes;
   5. 10 restarts and 5 pairs 0.8 s apart: all captured cannibals placed, the count 2 s later equals the capture; spawnDummy exception?
   6. T-1046.md steps 4 and 7. Step 7 decides whether the 0.25 s unload wait can go: say plainly which suitcases and crates come back whole;
   7. e2e `launch restart restores`.
   With v0.24.486 installed, at an easy moment: are the E / R prompts missing after a blueprint restore there too?
3. T-0451, PR 105, PR 106, PR 101 (dcydgl), PR 103 with 108, the replay research, T-1036: unchanged, see
   `../pc-2026-12-21b/run.md` on claude/project-thread-yvdg3l.

## How
- `tools/` works beside the scripts of t1046-tools (yvdg3l). Paths in them are this run's; `SURF` / `CAVE` hold spot ids that are gone.
- Capture the surface spot only once `Scene MutantControler.activeCannibals.Count` is up (setup.py): right after the load it holds none.
- 'andromeda bridge' is a Creative capture: restarting it turns the game Creative. Make a cave spot in the Hard game instead.
- RestoreMapAtOnce live: `call BepInEx_Manager OverlayPlugin._host._modules[gamefixes].Perf.Toggle 19` (index of that build).
- `back.py list` / `back.py do` compares and puts back config and plugins from a copy.

## State left
Game closed, v0.24.486 Release pair, config and saves equal to the starting copies (every hash), last start at 2560x1664, runner.txt folder
as before (absent), local site stopped, rel486 at 800cd099, game lock free.
