# Gotchas learned the hard way

The full story behind each lesson; the one-line index is split by area (`docs/areas/*.md` *Gotchas*). Numbers are stable - commits and docs cite them ("gotcha 25").


1. **The game re-asserts state every frame — use its flags, don't fight it.**
   `timeScale` is overwritten by `InventoryItemView.Update`. The cursor is
   overwritten by `VirtualCursor.LateUpdate`, which *warps the pointer to
   screen centre*, so no later write can fix it. Both are solved by setting
   the game's own flag (`Input.IsMouseLocked`, `FirstPersonCharacter.LockView`).
   "Win the frame" is not a strategy; find the flag.

2. **`OnGUI` runs several times per frame.** Never allocate in it.

3. **A throwing `Awake` silently kills the plugin** while BepInEx still logs
   "loaded". Every lifecycle method is individually try/caught: the whole body
   in try, `catch (Exception ex) { Lifecycle.Fail("Class.Method", ex); }`
   (logged once per method), plain guards only before it. `lint.py`
   (`check_lifecycle`) fails an unwrapped Unity message method in `src/`.

4. **Don't trust assumed names.** Everything in `src/Game/` was confirmed from
   a dump or IL. `docs/game-notes.md` once contained a guess that was wrong
   (`VirtualCursor` filed as "gamepad-related"), and that guess cost a release.

5. **The F11 dump only sees reflection metadata.** For behavioural questions —
   what writes this field, what runs every frame, which method to hook — use
   `tools/ILScan`, which reads real IL offline:
   ```bash
   dotnet tools/ILScan/bin/Release/net8.0/ilscan.dll writes "UnityEngine.Cursor"
   ```
   `strings` finds `SendMessage("name")` callers, which `refs` cannot see.

6. **Cached component references go stale across a save load.** Unity's
   fake-null makes them look merely absent. Re-resolve, and prefer the game's
   statics (`LocalPlayer.Inventory`) over `FindObjectOfType`. **A stale one
   also holds memory**: a destroyed component keeps its managed fields, so
   `GameBridge`'s cached `LocalPlayer` (re-found only at the next cave
   switch) held the whole previous world after a Full load, ~126 MB
   (T-0056, v0.24.344: 440 -> 314 MB when cleared over the bridge). Don't
   keep a world object in a field across loads; find it per use.

7. **Edge semantics matter.** A start zone fires on *crossing* (you spawn
   inside it); checkpoints and ends fire on *entry*. Getting this wrong made
   the clock never start.

8. **Test against real payloads, not remembered ones.** GitHub's API
   pretty-prints (`"name": "x"`); the asset lookup matched only the compact
   form, so no update ever downloaded while the version check looked
   healthy. `tests/.../ReleaseJsonTests.cs` holds a trimmed real response.

9. **Never round-trip text through Windows PowerShell 5.1**
   (`Get-Content | Set-Content`). It reads BOM-less UTF-8 as cp1252 and turns
   every `—` into `â€”`. Edit with the editor tools, Python with an explicit
   encoding, or `sed`. Check: `git grep -n -I -P 'â€|Ã|Â' -- ':!CLAUDE.md'`.

10. **Anything that only reaches a machine via `deploy.ps1` is missing for
    runners.** The 100% list did exactly that. Ship data inside the DLL.

11. **`Resources.FindObjectsOfTypeAll` walks every loaded object.** Calling it
    on a 1 Hz refresh was a visible once-a-second stutter. Find a component
    once, keep it, re-search only when it goes fake-null, and rate-limit the
    search (there is nothing to find at the main menu). `ModuleHost` logs any
    module Tick over 5 ms as `Slow tick: '<id>'` — check the log for it before
    guessing at a hitch. Plain `FindObjectOfType` / `FindObjectsOfType`
    walk the scene too: **22-25 ms each in ForestMain** (measured
    2026-10-07, T-0150: one per run finish was most of a 26-33 ms
    `Slow tick: 'practicerun'`; the comment over it said "a few ms").
    Measure a suspect with the bridge (every reply ends in its own ms;
    `type <Type>` times the scan) and look for the game's static handle
    first (`TheForest.Utils.Scene.*`, ilscan `writes`). Six of them in one
    restore frame were a 216 ms hitch after every spot restart (T-0148);
    the restore keepers go through `Game/SceneCache`. To find which frame
    a hitch is, `get static:UnityEngine.Time realtimeSinceStartup` once a
    frame after a `call` that starts the action (one bridge line a frame);
    to find whose code, the game profiler with `*::Start` hooked.
    No static handle and objects that can appear without a scene event
    (the elevators): note them where the game starts what you look for -
    a postfix on the starter (`Game/ElevatorRides`, T-0184: every Go's
    24 ms scan for rides under way). A `Slow tick` names the module whose
    Tick ran the work, not its owner: the same Go logs as `bridge` over
    the bridge, `practicerun` on an auto-restart, nothing on F7 (the
    hotkeys run outside module ticks) - split a suspect by `call`ing its
    parts one by one over the bridge.

12. **`OnRenderObject` runs once per camera**, reflections and UI included.
    GL overlays check `DrawTarget.ShouldDraw()` so a long run line is drawn
    into the view only. The `Perf (30 s):` log line counts passes drawn and
    skipped.

13. **Search `strings` for every method of an action, not just its entry
    point.** Cutscenes are started by `SendMessage("routine")`, which `refs`
    cannot see. The red elevator sends `openDoorRoutine` directly, bypassing
    the `openKeypadDoor` that was hooked — found only from a real run's log.

14. **Labels from memory are guesses too.** game-notes had "Approaching
    Megan" and "Megan into artifact" swapped (inherited from an earlier
    session). A real endgame run caught it. Anything a runner will see by
    name — split labels especially — gets confirmed against a log.

15. **Unity 5.6's `UnityWebRequest` does not treat a 404 as an error.** Check
    `responseCode` yourself; a 404 body arrives as ordinary data.

16. **The runner's `LogOutput.log` is the test harness** - and since
    v0.24.13 the **live test bridge** is the other one (see *The live
    test bridge*): ask the running game directly instead of guessing
    from IL. There is no game
    here to run. The author tests in game and gives the path
    `G:\SteamLibrary\steamapps\common\The Forest\BepInEx\LogOutput.log` —
    read it directly. So every new mechanism logs one line when it acts
    (`Game event:`, `Death (...)`, `Teleport to ...`, `Perf (30 s):`), and
    that line is what gets asked for. Log what a hotkey **acted on**, not
    just that it ran: F7 restarted a different spot than the one the
    author had just set up, and only a `Restart '<id>'` line would have
    shown it. Every prefix, who writes it and what it means:
    `docs/log-lines.md` (`scripts/log-catalogue.py`; the lint keeps every
    call prefixed and the catalogue current, T-0012).

17. **A library method that "does X" may only do X in one mode.**
    UnitySerializer's `LoadNow` deletes objects missing from the save — but
    only for a partial save (`rootObject` set), never for a full level, so
    walls survived the first in-place restore. Read the whole method body
    (`ilscan body`) before building on what its name promises.

18. **Static or instance: check before binding.** `ItemDatabase.ItemById`
    is static; binding it with instance flags found nothing, and every held
    item read `item <id>` for months. `ilscan type` marks static methods
    (since 2026-09-23); pass `BindingFlags.Static` when it says so.

19. **Tooling: multi-line edits go through a script file.** Long
    `python - <<'EOF'` heredocs in the Bash tool failed with quoting
    errors; write the script to the scratchpad and run it. Inside a
    triple-quoted Python replacement, `\n` meant for C# becomes a real
    newline — use the Edit tool for C# string literals with escapes.
    Use raw strings (`r'''...'''`) in those scripts so C# escapes survive.

20. **A restore can bring back a flag without its effects.** The serializer
    restored `IsInCaves = false` while the cave's side effects (no terrain
    collision, cave streaming) stayed, and `GotoCave` does nothing when the
    flag already agrees — so a death in a cave restored "outside" and fell
    through the world. When restoring state, send the game's own message
    for the state you want (`InACave` / `NotInACave`), don't test the flag.

21. **Ids are per game, not per scene.** `UniqueIdentifier` ids (GUIDs)
    differ between saves for the player **and** for objects outside him
    (the inventory's item views). Anything cross-save — shared start
    states, cloud runs — must map ids, not assume them
    (`SavestateBridge.AdoptPlayer`). Look at the restore log's
    `adopted / left (n on the player)` counts before guessing.

22. **A hook runs mid-method; the caller carries on.** The practice revive
    happens inside `PlayerStats.Hit`, called from
    `FirstPersonCharacter.HandleLanded` — which then played the stagger,
    froze input and scheduled a 1 s recovery. Read the **caller's** body
    past the hooked call (`ilscan body`), and when cancelling a sequence,
    apply its **end state** (the delayed routine's last lines), not just
    stop its start.

23. **Whose lock is it?** Opening the window over the ESC menu found the
    player already locked by the game; releasing it on close called
    `UnLockView` under the menu and hid the cursor. Before taking over a
    game state, note whether the game already held it, and hand back only
    what you took.

---

24. **A static walk cannot see every root.** The v0.23.0 census walked
    every static of the game and found nothing growing while the heap grew
    ~120 MB a load. Threads, live `DontDestroyOnLoad` objects' fields and
    generic-type statics are invisible to it, and counting objects hides
    one huge array (v0.23.2 adds sizes, DDOL roots and a thread count).
    The pathfinding theory it led to was wrong (gotcha 25); the thread
    count found two leaked threads a load (v0.23.3). When a census comes up
    flat, count threads, then read the teardown code (`OnDestroy`) of
    anything that starts one (`ilscan refs "System.Threading.Thread::.ctor"`).
    A worker parked on a wait handle that only a frame callback signals
    never sees its "stop" flag once the object is destroyed. And **ask
    what the title screen clears that a reload does not** - a menu trip
    freeing the memory pointed at `TitleScreen.Awake` ->
    `EventRegistry.Clear()` all along (v0.23.4).

25. **A theory built from IL alone is still a guess.** v0.23.1 shipped a
    fix on the belief that a same-scene reload wakes the new scene before
    destroying the old one, so `AstarPath.OnDestroy`'s
    `if (active != this) return;` skipped the cleanup. In game it never
    acted once in 21 reloads. Before shipping a fix for an ordering or
    lifecycle theory, **ship the log line that proves the theory first**
    (or with it), and read the whole lifecycle: `OnApplicationQuit` calling
    `OnDestroy` itself made the only hit a false positive at quit.

26. **A restore runs frames - judge the "before" state before it.** The
    in-place restore is a coroutine: it puts the player back and physics
    steps run, so a trigger at the captured spot fires *during* it.
    v0.24.36 checked Megan's trigger after the restore, saw it spent (by
    the restore's own trigger enter) and rebuilt her under the cutscene
    that had just started. Read what a fix-up depends on when the restore
    starts (`MeganKeeper.LiveSeated`, v0.24.37).

27. **Read the whole "removed" line, not just the item you fixed.** A
    cleanup that removes things can remove the wrong ones. The cave 5 coin
    fix (v0.24.51-53) also removed a bottle, the modern axe, skulls, a
    Timmy drawing and a photo; the coins were gone, so the fix looked
    right. Twice a first theory was wrong, and only the log's full
    `removed N (...: Cash x4, Coins x6, Skull x5, ...)` showed it. Before
    a removal ships, check that every item it names was really taken.

28. **Match what you compare the same way on both sides.** The
    capture's pickup list is a `HashSet` of keys: one object with two
    `PickUp` components is one entry. The live side counted components,
    so one of each pair went "unmatched" and destroyed the object
    (v0.24.54). The capture also skips identifier pickups; the live side
    must skip them too (v0.24.53). Before pairing two lists, read how
    each is built (dedup, filters, active-only).

29. **A value the game fills in later reads as a default at first.**
    `mutantTypeSetup.storeSkinnyBool` / `storeMutantType` are stored by
    `initDefaultParams` a few fixed updates after a spawn. Read at once
    (v0.24.45's faster placement), every skinny cannibal looked plain
    and nothing matched (`0 of 12 placed`); regular ones matched only
    because their kind is the default. Wait for the value itself, not a
    count (v0.24.48), and test on more than one kind.

30. **Check when a file is created before planning to copy it.** The
    plan was "copy the previous `LogOutput.log` on startup"; BepInEx's
    preloader truncates it before any patcher or plugin runs, so there
    is no previous log to copy. `Core/LogKeeper` mirrors the running
    log instead (v0.24.55).

31. **The UiText rule covers the HUD and every fixed label, not only
    tabs.** The info box drew 18 px lines in a 330 px box: a wrapped
    update message showed half its second line (v0.24.58), a key name
    lost its ends in a fixed button (v0.24.57). The bridge sweep found
    both in minutes: after UI work, `OpenMyTab` on each module + `shot`
    and look, and push a long value through (`set ..._checker.Message
    "<long>"`) to see how a line wraps.

32. **Look for the game's reverse operation before writing one.** Trees
    had no "un-cut" in the save code, but `TreeLodGrid` has
    `RegisterTreeRegrowth` beside `RegisterCutDownTree`, and its one
    caller (`ShelterTrigger.CheckRegrowTrees`, sleep regrowth) is the
    exact recipe (v0.24.61). Search the counterpart's name (`Regrow`,
    `Respawn`, `Reset`, `Restore`) with `ilscan refs` / `type` first.

33. **Copying a scene object: local transform, woken state, copied
    flags.** `Instantiate(go)` with no parent copies the *local*
    position, so the copy landed ~450 m away; its `OnEnable` had already
    cached that position, so moving it later did nothing until it was
    re-enabled. Copy under an **inactive** holder, `SetActive(false)`,
    reparent with local values, then activate. A copy taken mid-action
    also carries the original's runtime flags (`LOD_Base.isSpawned`
    true with no view = destroys itself on its first refresh): reset
    them to what `OnDisable` leaves (`NatureKeeper`, `PanelKeeper`).

34. **One teleport, many callers.** Go ran `AreaKeeper.ForTeleport`;
    the bridge's `tp` never did, so it left the endgame flag set and the
    surface lit like a cave (v0.24.61). When a fix hangs off a teleport
    or restore, `grep MoveTo(` and cover every caller.

35. **"Parity with Full load" stops where the save stops.** A Full load
    regrows every bush because bushes are not in the save - a limit, not
    a goal. A Quick load can give back the capture exactly (a bush cut
    before it stays cut, v0.24.62), so it does - and the Full load was
    then fixed up after the game's load to match (v0.24.65). Decide
    against the capture, not against what a Full load happens to do.

36. **A diagnostic read mid-rebuild reports the rebuild.** The "not at
    capture" line counted `Axe Plane x2` after every Quick load for a
    session and was filed as a leak; the listing ran while the old and
    the re-created plane wreck both had their axe active, a second
    before the old one was cleared (v0.24.63). Before chasing what a
    check reports, re-read the world a few seconds later (`find ... all`
    in a timed bridge script); list after the restore's own clean-ups.

37. **"Left alone" is not "stopped".** `ElevatorKeeper` skipped an
    elevator that was `_moving` at restore time; the ride's coroutine
    kept its pending step and lifted the car and the player 3-7 s after
    the restore - a runner saw it "half the time" (v0.24.64). When a
    restore meets a game action in flight, stop it (its coroutine) and
    apply its end state (gotcha 22), then put back the captured state.
    A log word like `left moving` in a runner's failures is the lead.

38. **Bookkeeping must survive the restores it serves.** The cut-bush
    list (v0.24.65) was cleared by a Quick load from another world, and
    a listed bush already gone was not re-recorded, so the next capture
    wrote an empty list (v0.24.66). Remove only what a restore actually
    undid; "already gone" still counts as cut. Test the chain (Full load
    -> Quick load -> capture -> Full load), not one restore.

39. **A pool object carries its first user's state.** A greeble zone on a
    pooled tree kept the seed and taken flags of the first tree that
    object served, so the same tree showed other sticks whenever another
    pool object served it (fix list 3, v0.24.70). When something "moves"
    between visits, compare the object's handle / pool clone name across
    visits before blaming the restore - `(Clone)001` vs `(Clone)002` was
    the whole story.

40. **A cutscene can parent the player - the save then holds local
    numbers.** The keycard cutscene puts the player under the card
    reader's `playerPos`; the serializer wrote the offset from it
    (-0.03, 0.02, 0.63), so a Quick load dropped the player near the
    world's origin and a Full load on the surface, where the load chose
    the cave state (v0.24.79). F7 hid it for months: the restart's
    teleport moved the player back. Test restores through the bridge's
    `restore` (no teleport) too, and compare where the player lands
    with the header's `position`. And **set a test up the way a run
    reaches it**: teleporting to the vault door skipped the trigger
    crossing that loads the endgame, so the first test showed an empty
    corridor the game never would (author: "might not be a fair test").

41. **Where in the frame a call runs decides what the game does next.**
    A coroutine resumes after every `Update`; the game's own UI click
    comes before `Create.Update`. `CreateBuilding` sets `LockPlace`, so
    from a coroutine the generic build icons (`Grabber.ShowPlace`) came
    a frame late - after the wall architect's `DelayedAwake` had closed
    them - and stayed (v0.24.84). When a call into the game behaves
    differently from the same call made by the game, look for one-frame
    guards (`LockPlace`, `ShownPlace`, `yield null`) and compare where
    each side runs; the bridge's `call` runs in `Update` and can hide it.

42. **Measure the measurement.** Two readings in the performance work
    were the tool's own doing: the Perf line matched a GC seen in a
    frame to that frame's length, so collections set off in our own
    Tick read as 11 ms pauses (fixed v0.24.87 - the longer of that frame
    and the next); and hooking 1588 methods with Harmony nearly doubled
    the GC pause (90 -> 165 ms) through the patches' own objects. When a
    number surprises you, first ask what the instrument adds, and
    measure baselines on a fresh launch with the instrument off. The
    profiler's hooks also outlive it: after "Game profiler: off" the
    methods it hooked keep Harmony's rewritten copy, and its boxed
    `foreach` enumerators (~190/s each, ~60 KB/s) stayed in the
    allocation tracker's figures until the game restarted (T-0033,
    2026-10-08) - restart between a profiler session and a by-type
    measurement.

43. **A switch can be latched off before you arrive.** v0.24.90's
    allocation tracker installed Mono's profiler correctly and counted
    nothing: `mono_class_get_allocation_ftn` had cleared the allocators'
    `profile_allocs` flag for good the first time the JIT compiled an
    allocation, long before BepInEx loaded (read from the machine code;
    v0.24.91 sets it back). When a hook into the runtime is installed
    and silent, look for a once-only guard that ran at startup - and
    ship the "did it see anything" check with the first version (a
    count of 0 is an answer, not a quiet week).

44. **Measure before the changelog claims a number.** v0.24.92's
    changelog promised "about 60% less garbage" from an estimate; the
    in-game A/B said about half, and v0.24.93 had to correct it (CI
    publishes the section with the tag, so it reached runners). A
    runner-facing number comes from a measurement of the released build -
    or the notes say what changed without a figure.

45. **A timed wait during a load is not the time it says, and a
    diagnostic can be the hitch.** The game's "0.6 s" `WaitForSeconds`
    in `LoadSave.Activation` took 0.56-1.35 s real: load frames are long
    and each counts at most `maximumDeltaTime` of game time. Time waits
    in real seconds (`activation steps:`), not from the IL's constant.
    And the plugin's own "heap after GC" line forced a full collection
    at the moment a load handed over control (v0.24.97) - every
    diagnostic that runs on an event must be checked for what it costs
    there (gotcha 42).

46. **A symptom that appears later can be a coroutine finishing.** The
    vault door cave looked half drawn after a `tp` out of the red
    elevator; the first A/B (screenshots 5 s after the teleport) said
    "not reproduced" because the ride's end, ~30 s in, was what broke it
    (author spotted the timing). Gotcha 37 again, for teleports: an
    action the player leaves keeps running. When something "sometimes"
    looks wrong, look again after every pending game timer could have
    fired (`_duration`, `WaitForSeconds`), not just once (v0.24.100).

47. **A restore that throws the player: ask what held the body.** maks's
    cave 4 start state launched him ~48 m/s upwards. The capture was taken
    on a rope, where the body is kinematic and ignores the rock around
    the hole; the save has no climb, so the restore left a free body
    inside the rock. The clue was in the numbers: the spot's yaw equalled
    the rope's rotation (7.72), and a plain `tp` there shoved the player
    3 m sideways. The fix-ups that hang off one action (the load's
    per-frame pin) can undo another - a Full load's rope entry had to
    move after the hold (v0.24.104-105). Other kinematic modes (zipline,
    sled, wall / cliff climb, hang glider) are not covered yet.

48. **A frozen frame can count as game time.** The endgame's 5 s load
    freeze looked like 5 s of run time. v0.24.107 shipped a switch
    labelled "a run is ~5 s shorter"; timing the door's cutscene both
    ways showed the same end (17.3 vs 16.7 s). `Time.maximumDeltaTime`
    is 9 in a game loaded from a save (0.3333 before the process's first
    load: gotcha 131), so a long frame advances game time by its full
    length and cutscenes and timers run on "inside" it. Before claiming
    a freeze costs time, read `maximumDeltaTime` and time the event that
    ends it, not the freeze (v0.24.108 corrected the label).
    That correction went too far: with no save loaded since the game
    started the cap is 0.3333 and nearly the whole freeze is added (4.45 s,
    measured 2026-12-24; nothing after a save load). Time both states,
    several times each (T-0816).

49. **One heap reading after a load is not a trend.** "20 Quick loads
    then a Full load = +118 MB that stays" drove a day of theories
    (serializer caches, conservative roots, elevator physics). Read every
    few seconds for a minute and it falls back: every Full load holds
    the old world for 30-70 s, then frees it. Measure the live heap with
    `GC.GetTotalMemory(true)` over time, with a control (a Full load
    alone), before calling growth a leak; the bridge's reply time for
    that call is the full-GC pause (v0.24.108, game-notes *The heap
    across restores*). **And read it twice in a row** (T-0034,
    2026-10-18): the first forced collection after a load still keeps
    the old world (reached from objects waiting for their finalizer),
    the second frees it - 433 -> 316 MB one frame apart. A single read
    failed a working fix in QA.

50. **A camera costs its culling whatever it draws.** The game profiler
    said the game's scripts were 1.5 ms of a 5 ms frame and stopped
    there; timing each camera (`Frame (30 s):`, v0.24.114) showed six
    to eight auxiliary cameras at ~0.25 ms each - 2.3 ms - two of them
    drawing nothing anyone sees. Unity culls every active renderer
    (~20k on the surface) per camera: an empty culling mask still cost
    0.24 ms. Before optimising what a camera draws, count the cameras,
    and ask who reads each one's texture (`RenderProbe`, v0.24.116).

51. **The picture needs eyes.** Skipping the last screen camera
    mid-frame (disabled in an earlier camera's pre-cull) measured
    perfectly - 0 renders, 0.28 ms saved, normal bridge screenshots - and
    froze the author's screen: audio on, 230 fps in the log, the image
    moving only when they tabbed out. v0.24.119 shipped it; v0.24.120
    withdrew it. Anything that changes how or when the game draws gets
    the author's eyes (a notice: "does the picture move?") before a
    release, and a dev test that could freeze the screen runs for
    seconds, not minutes (the 100000-frame test ran ~7 min).

52. **A hook can run twice before the Destroy lands.** `PanelKeeper`
    copied a cave panel in a prefix on `CutDown` so a restore could put
    it back. A swing hits the panel's two colliders in one physics step,
    so `CutDown` ran twice; the second copy was taken after the game
    had pulled the pieces out, and the restore rebuilt that one - a
    panel that threw on every later hit and never broke (runner Tom,
    v0.24.112-123). A pair of identical log lines is the tell. Key a
    "do once" hook on the instance, and check a copy is whole before
    using it.

53. **A game's own database can be wrong - check it against the live
    objects.** `PassengerDatabase._passengers` lists every passenger
    with a scene path, and it looked like a ready-made "where is it"
    guide. Five `PassengerView`s in Cave 6's main cavern carried ids
    18, 14, 4, 20 and 6; the database put those in Caves 1 and 9
    (v0.24.130, bridge). Editor-generated data goes stale when scenes
    move on. Spot-check a few entries live before shipping anything
    built on it.

54. **Drive a UI the way the game does.** Switching the survival book
    to a nature page with `SetActive` on the page object left the main
    index drawn over it (the author spotted it in the screenshot,
    v0.24.132) - a link click (`SelectPageNumber.OnClick`) also turns
    off the other layers. Poking objects is fine for reading; for
    showing, go through the game's own path, and when a screenshot
    looks wrong, suspect the poke first.

55. **Read what the fallback changes, not only why it fires.** The
    plane axe message was chased as a race for days; the IL of the
    fallback (`AddItemNF` at the cap: HUD message, return false) showed
    it changed nothing - the message was the whole symptom, only our
    restores reach it, and hiding it in that window was the complete
    fix (v0.24.129). Before hunting the cause of a fallback, check
    whether its effect matters.

56. **`Camera.CopyFrom` copies the Camera only.** Freecam spawned its
    own camera with `CopyFrom` and looked darker, with no arms, for many
    versions: the game's look (Sunshine shadows, atmosphere / fog,
    post-processing, SSAO, clouds, water - ~20 components on
    `MainCamNew`) lives in sibling components, which stayed on the
    disabled original. v0.24.136 flies the game's own camera instead,
    parking its gameplay children (Grabber, hitTrigger, water sensor) on
    a stand-in and pausing `SimpleMouseRotator` / `PlayerCamLocation`.
    `inspect camera` before copying any game object's behaviour.

57. **The player's things are not all under the player.** The
    inventory's item views live under `PlayerInventory._inventoryGO`, a
    scene root of its own (`INVENTORY`, parent null), like held models
    unparented by `FakeParent`. A restore from another save deleted them
    as "not in the save"; their `InventoryItemViewsCache` lists were left
    empty, `CraftingCog.IngredientCleanUp` reads `[0]` of each, and
    `PlayerInventory.Close` threw before `timeScale 1` - the inventory
    could never close (runner Ruben, v0.24.134; fixed v0.24.137). Before
    deleting or resetting "everything outside the player", list the
    player's other roots.

58. **Switching a camera off changes which camera Unity calls
    "current".** Unity keeps the last camera drawn as its current camera
    into the next frame's `Update` (`Camera.current` reads it there). In
    Unity 5.6, setting `targetTexture` on the current camera outside
    rendering writes through a null render context: a native crash
    (`Camera::SetTargetTextureBuffers`, write to `0xf8`). The terrain
    grass camera patch switched a depth-0 camera off mid-load, leaving
    the grass controller's depth -1 camera last; the controller then
    rebuilt its texture and the game died after a death reload out of
    the Megan fight (v0.24.137). The current camera only changes at the
    next render: a guard that switches the camera back on earlier in the
    same frame does not make the rebuild safe, so the guard at the crash
    site must not depend on it (v0.24.138-139 still crashed; fixed
    v0.24.140). A native crash is
    readable: Unity's symbol server has the player PDB
    (`symbolserver.unity3d.com/player_win_x64.pdb/<guid><age>/player_win_x64.pd_`,
    `expand` it), and the PDB's public symbols plus a stack scan of
    `crash.dmp` name the function - no debugger needed
    (`scripts/symbolize-crash.py`; `scripts/sample-stacks.py` samples or
    stack-walks the live game's threads the same way).

59. **Log the work, not the queue.** A work queue shows what waits, not
    what runs: `graphUpdateQueue` held the same stale item through three
    restores (its `_version` never moved) while the real 16-60 s update
    ran on a thread. A read-only prefix on the enqueue (`AstarPath.UpdateGraphs`:
    bounds + caller) named it in one launch - one update of 1533 x 1407 m,
    a game merge across the map - after hours of live reads and IL
    theories (v0.24.141-143). Also: a game list that is appended to and
    merged each time must be checked for ever being cleared
    (`dummyNavBounds` never was).

60. **A config write saves the whole file.** Setting a BepInEx
    `ConfigEntry.Value` writes `com.deter.forestoverlay.cfg` at once: a
    bridge `set ..._panelOpacity.Value` took 86 ms. A slider or a text
    field that writes on every change hitches on every step / keystroke.
    Keep the value in the module while it changes and write once after it
    settles (the splits opacity slider and runner name write 0.5 s after
    the last change, v0.24.150); drags write on mouse release.

61. **A sentinel inside the value's range is reachable.** The splits
    panel's `PanelX = -1` means "against the right edge". Dragging past
    the left edge made the live x negative, which read as the sentinel,
    and the panel jumped to the right side (author, v0.24.151, windowed).
    Clamp live input to the real range, and apply a sentinel only to the
    saved setting, never to a value being edited (v0.24.152).

62. **A fixed list is a guess about what runners care about; the game already
    knows what changed.** v0.24.160 recorded 16 hand-picked items as 5 Hz
    channels; the author asked the next hour for *every* item (coins,
    tapes ...) and for reads only when the bag changes. v0.24.161 records
    changes only, and reads only after a game method that writes the value
    ran (ilscan `writes <Type>::<field>` lists them all; postfix each, plus
    a slow full read as a net). Before a per-sample reader of game state,
    ask: can the list be "whatever is there", and is there a write to hook?

63. **An image read at the same path can be the old picture.** Testing
    whether the ocean draws in the aerial capture, three captures of one
    tile written to the same `canopy/0_0.jpg` looked identical, and the
    session concluded "hiding the ocean changes nothing" (2026-09-28). The
    Read tool had shown a cached copy; a shot under a new name showed the
    difference at once. Give every test shot its own name before comparing.

64. **A Unity PPtr's file id is relative to the file holding it.** The
    offline world export keyed meshes by `(m_FileID, path_id)`: the same
    pair in another scene is another mesh, so cave pickups were drawn with
    an endgame mesh at 12x - 1.7 km planes across the map. Resolve the id
    through the referencing file's externals (`world-extract.py`
    `ref_key`), and note UnityPy's attribute is `pptr.assetsfile`, not
    `assets_file` (a `getattr` default hid the typo).

65. **A release chain must stop when a step fails.** A Python edit
    (heredoc) failed its assert, but the next `dotnet build && sed ... &&
    git tag` ran anyway: v0.24.172 shipped as a bare version bump with a
    changelog line for a fix it did not contain (v0.24.173 carried it; the
    .172 entry now says so). Join the edit to the release with `&&`, or
    check the edit's output before bumping.

66. **Uploaded files cached for a day need a version in their URL.** The
    photo map re-upload still showed black corners: browsers and
    Cloudflare kept day-old tiles (`max-age=86400`) from before. Every
    uploaded set (aerial tiles, 3D world) now carries a build stamp in its
    json (fetched `no-cache`) and every file URL `?v=<build>`.

67. **Scene files hold placeholders, not the world.** Trees, bushes,
    rocks and the caves' walls are spawned from pools near the player by
    LOD scripts (`LOD_Base.High/Mid/Low`, at `_position` and the
    placeholder's rotation, the prefab's own scale - checked live on
    trees and rocks; **not the caves**, gotcha 69); a
    scene read shows none of them. An in-game dump of the placeholders
    (`Game/WorldDump`) + the meshes read offline by name and vertex count
    gives the whole world. Also: a shader's look can come from more than
    `_MainTex` - the Lux rock shader lays snow / grass over faces that
    look up (`_WnAlbedoSmoothness`), and keeps smoothness, not a cut-out,
    in its alpha.

68. **A texture's size on screen is the mesh's UVs times the material's
    tiling - check both, and look before claiming a fix.** (2026-09-28, the
    3D world's Cave 6.) The cave shells' UVs span ~0.6 of one texture over
    200 m; the materials tile it 35-40x (`m_Scale` of `_MainTex`), which the
    export dropped - fixed in 2056f43. Two fixes were pushed as "fixed" on
    offline reasoning alone (back-face culling, then the tiling) and the
    author still saw the cave broken both times: render the local site at
    the spot and compare with a game `shot` before telling the author.

69. **A subclass can override the spawn's scale.** (2026-10-01, the 3D
    world's caves, the third try.) `LOD_Base.SetLOD` spawns the prefab at
    its own scale, but `LOD_Cave.SetLOD` (and `LOD_CaveEntrance`,
    `LOD_CaveMedium` / `Small`) then sets the piece's `localScale` to the
    placeholder's `lossyScale` - 0.2 to 50 in the caves. Gotcha 67 had
    checked the scale live on trees and rocks only, so every cave piece was
    exported at scale 1: walls 2-2.5x too big (the "big grey rock"), ledges
    tiny. Before trusting how a base class places things, list the
    overrides (`ilscan type <Base>` subclasses, `ilscan refs
    set_localScale`) and compare one spawned object of each kind live with
    its placeholder (`get #h LOD_Cave.CurrentLodTransform.lossyScale`).

70. **An object's origin is not where its mesh is.** (2026-10-01, the 3D
    world's cave floors.) The cave grounds (`Cave06_Ground_Collision`,
    `Cave0N_Ground_inside` ...), the mountains and the sinkhole sit at
    (0, 0, 0) with world-space vertices. The export filed instances into
    250 m chunks by their origin, so every one of them landed in the chunk
    at the world's centre, and the site (loading within 700 m of the view)
    never showed Cave 6's floor or collision 1.3 km away - "the floor still
    seems absent" after two fixes to the walls. Place by the mesh's world
    bounds and keep each chunk's real reach (`bb`); for a hole in a model,
    first ask `Physics.OverlapSphere` in game what is there (the bridge
    lists the colliders), then look for that object in the export.

71. **A `?v=` the server ignores protects nothing - and reproduce on a
    fresh load before blaming the data.** (2026-10-01, the 3D world.) The
    author saw Cave 6 full of leaves and big grey shards 3 minutes after a
    world upload; the handoff blamed the export's asset matching (name +
    vertex count). Wrong: every mesh / material near the spot had exactly
    one candidate, and a fresh load of the live site looked right. The
    author's tab had been open since before the upload: `world3d.js` read
    `world.json` once per page (the site navigates without reloading), the
    files are **named by index**, and the static server ignored `?v=` - so
    the old index got the new upload's files at those numbers (a tree's
    leaves where a cave wall was), cached a day under the old URL. Fixed
    (`MetaBuild`): another build's `?v=` - or any while an upload runs (the
    json goes last) - is a 404 with `no-store`, and the page re-reads the
    json on each 3D view and starts over on a refused file. Lessons: a
    version in the URL only helps if the server checks it whenever the
    content behind a name can change; and when a report shows what fresh
    renders do not, ask *when* and *how long the page was open* - the
    author's screenshot is in the previous session's transcript (`type:
    image` in its `.jsonl`) even when the handoff says it was not saved.

72. **A check per row is not a check per thing.** (2026-10-01, the
    website's security review.) The site let only a route's owner change
    its name - per row. But a spot is many routes under one segment id,
    and the spot page shows the labels of the route run most recently: a
    runner who took someone's id, moved a zone (a new route, their own
    row) and ran it, renamed the spot and became its "by". The fix put
    the check at the level of the thing people see: a copy takes the
    spot's labels and owner. Whenever rows are folded into one shown
    thing (newest wins, first wins, a join), ask who can create a row
    that wins - not only who can edit an existing one.

73. **Diff a switch's two outputs before shipping it.** (2026-10-01, the
    photo map's Water button.) v0.24.170 captured every coastal tile a
    second time with Ceto's ocean switched off, the bake made "-dry"
    layers of them and the site a Water button - which "did nothing"
    (author): the two pictures differed by JPEG noise, because the ocean
    never draws inside the capture at all. The same capture "switched
    off" eye adaptation, which the game turns back on from OnGUI (gotcha
    1 again), so every tile kept its own exposure - the map's brightness
    bands. Both were one numeric check away: the mean difference of the
    on / off outputs, and the setting read back a second later. When a
    feature is "the same thing with X off", compare the two results
    before building a layer, a button or a release on them.

74. **A check against a clamped result must clamp its input too.**
    (2026-10-01, the 3D map's white flicker.) The 3D view's detail patch
    follows the camera: "is the centre covered? if not, build a patch
    round it". The patch is clamped inside the map; the coverage test was
    not - so with the centre within ~500 m of the map's edge (the whole
    coast) or past it, the clamped patch never "covered" it and was
    rebuilt every 0.4 s, each time remaking both terrain photos (white
    while they uploaded). 28 rebuilds in 16 s, measured on the old code;
    once on the new. Whenever a target is clamped, test against the
    clamped target (or compare the new result with the current one),
    or the condition can never hold.

75. **Switch layers off before fixing what a symptom looks like.**
    (2026-10-01, the 3D map's "dark water over land".) The backlog blamed
    the lakes' models (larger than the lakes, over a coarse terrain) and
    a ground clip for them was written first. Turning the models off
    left every "lake" in place: they were the sea plane - one flat plane
    at sea level, filling every pit below it inland (the sinkhole and the
    dips round it). The fix was the photo bake's own rule (sea only where
    it is open to the map's edge). For a render artefact, hide each layer
    in turn (models, sea, patch, world group) and see which one takes it
    away; a raycast that hits nothing says it is not a model.
    **Correction (2026-10-03):** "sea only open to the edge" was too
    strict - the inland basins below sea level ARE water in the game
    (teleported into five: underwater); only the sinkhole is dry. The
    middle's lakes are also a model (`BigLake_v2`, y 48.4) the export files
    under "caves" (origin 0,0,0), so a surface-only filter missed it. Check
    a "dry" verdict in game before baking it in.

76. **A game can have more than one distance switch.** (2026-10-01, the
    photo map's black lakes.) The aerial capture raised LOD_Manager's
    ranges and called detail "even to the tile's corners" - but 963
    objects (every lake among them) switch by `LOD_GroupToggle`'s own
    distances, which LOD_Manager never touches. A lake 150 m from the
    tile's centre drew its black stand-in, cut at the tile's edge. Before
    scaling "the" LOD distance, list every type that compares something
    with the player's position (`ilscan refs PlayerCamLocation::PlayerLoc`);
    a shape cut exactly at a tile edge means a switch on the tile's
    centre.

77. **A scene object can be moved at run time.** (2026-10-01, the 3D
    yacht.) The scene file had the yacht 130 m from where it floats: the
    game reparents the scene's `Yacht` under a spawned prefab and moves
    it; the export placed it from the scene file, on the shore. The tell
    is a scene object (positive handle) under a spawned root (negative
    handle). Compare an exported object's position with the live one
    (`find`) before chasing its look; export moved objects from the live
    game (`WorldDump.Placed`).

78. **A folder read whole turns a diagnostic dump into data.** (2026-10-01,
    the 3D lab.) The export reads every `placed-*.txt` in the world dump
    folder; 28 `WorldDump.Placed` dumps made to diff the lab went into two
    exports as duplicate geometry, and the diff against those exports
    matched the dumps against themselves (5857 "matched", 5690 really).
    Write diagnostic dumps under a name the reader skips, or move them out
    before the next run; check an improvement against a clean input.
    Same session: key "the game lists this object" on its path, not its
    place - props physics nudged (whiteboards and their drawings) did not
    match by position.

79. **A component that sets itself up once misses an in-place load.**
    (2026-10-01, the Quick load audit.) TickOffSystem and SurvivalBookTodo
    apply their saved state in `DelayedAwake`, guarded by `_initialized`;
    LoadNow in place calls it again and it returns at once. The nature
    guide kept ticks found after the capture; the to-do list got new,
    never-prepared task objects and stopped updating. A save field coming
    back is not the state coming back: grep the component for
    `_initialized` / `DelayedAwake` and read what runs only the first time.

80. **Serializing has side effects.** (2026-10-01, the Quick load audit.)
    `OnSerializing` hooks write live fields: with the survival book open,
    PlayerInventory writes its stowed hands (`[0, 0]`) into
    `_equipmentSlotsIds`, so a capture then (or a JSON dump for a
    diagnostic) records nothing held. Take a diagnostic dump in the state
    you are not testing, and decide what a capture should record from the
    live objects, not from what the serializer wrote.

81. **A world object the player carries is saved where its parent puts
    it.** (2026-10-02, v0.24.201.) Pushing a log sled parents its root
    under the player (local (-1.32, -1.3, 3.155)) and destroys its
    Rigidbody; the save writes the local position, so a restore of a
    capture taken while pushing put the sled near the world origin,
    without a Rigidbody (seen only once a real sled was built). The same
    session: the capture copied the game's save order and dropped a held
    glider at its start - a capture in flight ended the flight. When an
    action holds something, read what it parents and destroys
    (`ilscan body` of its connect / exit), capture during it, and look at
    the object after the restore, not only at the player.

82. **An integrity check must know what the platform and the game do
    themselves.** (2026-10-02, v0.24.207-209.) Run mode's first report
    called BepInEx's own patches (Console.SetOut, Assembly.LoadFile /
    LoadFrom / get_Location / get_CodeBase, Trace.DoTrace - preloader and
    interop fixes, some under `harmony-auto-<guid>` ids) "another mod",
    and a Creative save's GodMode / InfiniteEnergy / NoSurvival (set by
    `GameMode_Creative`) "a game cheat". The checks also kept running
    after the attempt ended, so the save loaded after a reset was charged
    to it. Before trusting a "NOT OK", run the check on a clean install
    and in every game mode, and stop watching when the thing watched ends.
    (T-0112: the first fix skipped every patch on .NET, hiding a cheat's
    too; BepInEx's are now named by their patch method's file, since two
    of their owner ids are random `harmony-auto` guids.)

83. **A picture can depend on load order - test the old build the same
    way before blaming the new one.** (2026-10-02, the website's version 3
    world.) A phone shot of the tree spot differed in 8.5% of its pixels
    after the repack, and bisecting pointed at one dead body's LOD - which
    cannot touch maple leaves. Its file only changed when that model was
    built. Holding back random files on the *old* site flipped the same
    leaves between the same two looks: every InstancedMesh sits at the
    origin, so three.js's draw order is creation order, which is arrival
    order. Compare shots taken the same way (single views), and when a diff
    looks impossible, rerun the before build with delayed files
    (`site-measure.py` `DELAY`) - two stable looks = an existing ordering
    effect, not the change.

84. **The same game call can need setup only one entry path does.**
    (2026-10-02, v0.24.211-212.) `LoadSavedLevel` is a whole save load in
    game, so a restore from the title screen called it too - and hung on
    LOADING with no player: the menu's loader instantiates
    `PreloadingPrefabs` and calls `InitPrefabList` before it, and in game
    they were simply already there. When a call works from one place,
    read what the other path's caller does first (`ilscan body` of the
    menu's loader), and drive that path - its own buttons, with the one
    step that differs replaced - rather than the call alone.

85. **Count what a batch would merge before building it.**
    (2026-10-02, site, not shipped.) The 3D view's next speed-up was to be
    BatchedMesh by material; built, it was 2-4x slower to submit. Two
    things a count would have shown first: the view's 532 materials for
    1196 draw calls (623 distinct textures in the world - almost nothing
    shares a material, so per-material batches merge little), and that
    Chrome's ANGLE runs `WEBGL_multi_draw` as a loop, so each batch item
    costs about a draw call - a model's one instanced call became one item
    per instance. Before a batching change, count distinct materials (or
    textures) in view against draw calls, and time a multi-draw item
    against an instanced call on the real browser.

86. **A shadow with no object: the object is behind the camera's clip.**
    (v0.24.221, aerial capture.) The photo map showed a dark shape on the
    south snow with nothing casting it. The capture camera sat 400 m over
    the *terrain*, but the mountains past the terrain's edge are models up
    to y ~1100: the camera was inside them, the near plane cut their tops
    away, and the shadow pass (the light's own view) still drew those tops.
    Place a camera by the tallest renderer under it, not the heightmap;
    when something casts a shadow but is not drawn, check the clip planes
    and culling before the object's own state.

87. **An exit is an event, not a flag.** (v0.24.222.) Our teleport out of
    the endgame cleared `IsInEndgame` and nothing else; walking out fires
    the LoadEndgame trigger's backward-crossing event (`ExitEndgame`), whose
    listeners also switch the outdoor sun (`TimeAndWeather/R10`) back on.
    A save loaded in the lab and teleported out stayed lit like a cave
    (the photo capture came out 3-15x darker; the author: "cavestate
    lighting"). Like gotcha 20, but for a state the game changes through
    scene-wired UnityEvents: read the trigger's events (`fields ...
    m_PersistentCalls.m_Calls[i]`) and invoke them instead of setting the
    flag. A normal cave round trip was fine - test from a save loaded
    inside, not only from a walk in. Again in v0.24.260 (T-0222): the
    restore cleared `IsInOverlookArea` but not R10, which the overlook's
    enter event had switched on - Elevator Boost restarts went foggy-white;
    now the game's `ExitOverlookArea` is published. Every flag that
    `AreaReport` clears by hand: look for the event's other listeners.

88. **An image library's resize can read the alpha as coverage.**
    (2026-10-03, site.) Pillow's RGBA `thumbnail` premultiplies by alpha;
    the game's Standard-shader textures keep smoothness in the alpha (0 on
    the lab's concrete, metal, rubber), so the export wrote 19 of them
    solid black (the overlook, the boss room - the author noticed it after
    the cave work). Resize colour and alpha apart, and after an export
    count textures whose mean is ~0 (`world_pack.read_texture`) - 1 of 523
    is meant to be black (`BlackFadeIntoCaves`).

89. **Before calling something new tech, read what the runners already
    know.** (2026-10-03, overnight tech sweep.) The sweep's headline - the
    bomb boost scales with fps x time paused - was in the author's QA post
    and sxczurass's measurement table a week earlier; the "keyless red
    elevator" was in maks's save notes; a "water wall jump" read from code
    turned out impossible in play (author). Start a research pass with
    `qa_read` around the topic (search the QA history, `before` / `after`),
    `Downloads\qa-reports\`, the speedrun.com guides (videos; YouTube's
    transcript panel in the built-in browser gives the words), then build on
    their open questions. A code branch is not a mechanic until a real input
    reaches it. Bridge traps from the same night: our `tp` stops elevator
    rides (move the player with `set player Transform.position` in ride
    tests), and a test spawn must be clear of steep slopes (a capsule placed
    inside a 77° face fell under the map - our setup, not the game).

90. **A speed and a distance in the same window can belong to different
    things.** (2026-10-03, v0.24.227.) Huge-speed detection needed both
    the rigidbody's speed and the distance covered to pass 200 m/s - to
    rule out teleports and stale velocities - and still reported "509 m in
    0.1 s" when a `tp` landed on a frame where the body held 300 m/s from
    a forced velocity. A frame's step longer than its speed allows (a whole
    physics step, x2, + 2 m) is a teleport: restart the window. Test a
    detector with the instrument's own actions (tp, set) mixed in, not only
    the clean case.

91. **A world object can be a mover, and a teleport lands inside things.**
    (2026-10-03, v0.24.231.) The clip / lift detector's first live sweep
    flagged the yacht twice: its hull (`yacht_alec_collision/Object40`) is
    a MeshCollider on a **kinematic rigidbody that bobs** a few cm and
    tenths of a degree every frame, so the physics pushed the player
    around on it with no velocity - a "lift" and a centre "crossing" the
    hull. Every other flag came 0-0.3 s after a `tp`: the player set down
    overlapping geometry and pushed out. Before trusting a geometric
    detector, check whether the collider moves (pose over two reads) and
    give every teleport a settle time.

92. **The plugin's SDK project compiles every `.cs` under the repo.**
    (2026-10-03, the knowledge bot.) `ForestOverlay.csproj` sits at the repo
    root and globs `**/*.cs`; only the folders in its `Compile Remove` line
    are left out. The new `bot/` (net10.0) was not, so the net35 plugin
    build failed in CI the moment it was pushed. A new top-level project
    folder goes into the three `Remove` lines (`Compile`, `None`,
    `EmbeddedResource`) in the same commit - and build the plugin, not
    only the new project, before pushing.

93. **A Discord bot's first live run fails in ways no test sees.**
    (2026-10-03, forest-bot.) Three in a row: `InvariantGlobalization`
    (copied from the site) made Discord.Net throw on every server's locale
    (`CultureInfo("en-US")` in `GUILD_CREATE`), so the server never loaded
    and every message was an "Unknown Channel"; an install link with only
    `applications.commands` (no `bot` scope) added the command but not the
    bot user, so `SocketSlashCommand.Channel` was null and the handler
    threw ("the application did not respond"); and Gemini answered a 503
    "high demand" on the very first question. Go by interaction ids
    (`ChannelId`, `GuildId`), keep globalization on for Discord.Net, retry
    5xx, and read the container log after every first deploy.

94. **Tune for the model that actually answers, and grade only what was answered.**
    (2026-10-03, forest-bot eval.) The first eval scored 41%: Gemini 3.8
    Flash's free **daily** quota (`GenerateRequestsPerDayPerProjectPerModel`)
    ran out after one question - shared with the live bot, so Flash-Lite
    answers most of the day - and Flash-Lite's per-minute limit made half
    the questions "busy", scored as wrong; the judge hit the same 429s. The
    real score was 87%. The 429's `quotaId` (now in the log line) says which
    limit; the eval waits out short rests. Honesty fixes must hold on the
    weaker model: an inline `[inferred]` was skimmed past until `read_card`
    put a NOT CONFIRMED list on top.

95. **A process the MCP server starts inherits its stdin - the MCP pipe.**
    (2026-10-07, T-0007, `qa_todo from_tasks`.) The server ran `python
    scripts/tasks.py qa-todo`, which ran `git tag --list`; git blocked
    for good (0 CPU, parent gone), the 30 s limit fired and the server
    reported it as a bare "cancelled" (any `OperationCanceledException`
    in a tool call is). The same command ran in 118 ms from a shell and
    from a test program with a normal stdin. The MCP stdio pipe never
    closes, so a child that touches stdin waits forever. Fix: a child of
    the server gets `RedirectStandardInput` + `StandardInput.Close()`,
    `tasks.py`'s git calls `stdin=DEVNULL`, and a timeout kills the
    child and says so. A "cancelled" from a forest tool: look for a hung
    child of the `forest-bridge-mcp` process first.

96. **A "still gone" check needs a "there before" control - and the
    plugin's keepers hold inactive copies.** (2026-10-07, T-0010, the e2e
    restores journey.) The check "the cut bush is still cut after a Full
    load" was `find GreenBush_40 all` returning nothing. Run alone it
    passed; after a journey that had used savestates it failed right
    after the cut: NatureKeeper keeps each cut bush's copy under an
    inactive holder once savestates are armed, and `find ... all` sees
    inactive objects. Had the lookup been broken the other way, every
    "still cut" would have passed with nothing tested. Look for the live
    object at its scene path (`find <name>` without `all`, path
    `Nature_Spawned/<name>`), and assert it is found before the action
    that should remove it.

97. **A merged branch rides along with the next push to main - and a push
    to main deploys.** (2026-10-07, loop R-0001 round 2, T-0028.) main
    merged the maker's branch, the checker came back *revise*, and the next
    commit - only a task-file note - was pushed "to keep the repo in
    sync". The push carried the unchecked site and bot code with it, and
    both deployed (inert only because the new token was not set yet). Until
    the checker accepts, keep the merge local (or merge only after accept);
    the Stop hook's "commits not pushed" is answered with the reason, not
    with a push. A revise after a local merge: `git revert -m 1` the merge
    on main, and `git revert` that revert before merging the fixed branch.

98. **Commit the contract before spawning the maker.** (2026-10-07, loop
    R-0001 round 2.) `isolation: worktree` branches from HEAD: a contract
    written with `tasks.py start` but not committed is not in the
    worktree, and the maker reported "verify / scope are empty" and built
    from the prompt instead. Commit (and push) the task file after
    `tasks.py start`, then spawn.

99. **An agent that does not know where a file lives crawls the whole
    drive - and the crawl outlives it.** (2026-10-07, T-0150's in-game
    check.) The prompt named `BepInEx/config/.../my-segments.txt` as a
    relative path; forest-tester ran `tasks.py show ...; find / -path
    "*my-segments.txt"`, the call timed out into the background, the
    agent re-ran the `show` alone and finished - and the `find` kept
    walking every drive for 22 min until the author asked what was
    running ("noticed it a couple of times"). The transcripts held two
    more: `find /c/Users/deter -maxdepth 4` for a file in Temp. Prompts
    give absolute paths; the PreToolUse hook (`wide_search`) refuses a
    search from `/`, a drive root, the home folder or C:/Users deeper
    than 2 (find, ls -R, grep -r, rg, Get-ChildItem -Recurse, dir /s,
    where /r, a Python walk) and its reason lists the real paths: the
    game, the plugin's config folder, the log, the saves, the QA zips,
    the repo. Replayed over the 10,963 commands in the transcripts it
    refuses exactly those three.

100. **A crash dump's function name can be one of several, and Mono's
    frames are readable.** (2026-10-07, T-0143.) The dump said
    `Renderer_Set_Custom_PropEnabled`, and the task was filed as "a
    destroyed renderer"; the linker had folded six identical icalls
    (Behaviour, Cloth, Collider, LODGroup, ParticleEmitter, Renderer
    `.enabled` setters) into one address, so the name proved nothing - and
    a destroyed object cannot reach that crash (its `m_CachedPtr` is 0, an
    exception). The JIT frames, "nameless", still told the story: Mono's
    code keeps an RBP chain (`[rbp]` caller's rbp, `[rbp+8]` return), old
    JIT code can sit below 4 GB, the address mono's runtime invoke holds is
    the invoked method's start, and the floats left in a frame (a Vector3)
    matched one object's live position to 4 decimals - which named the
    component. `scripts/symbolize-crash.py` now prints the folded names,
    the registers and the rbp chain, and marks values below rsp as stale.

101. **A swallowed exception is garbage nobody sees.** (2026-10-08,
    T-0033.) The 100% tab's book reader bound every field whose type
    carries a `_done` - meant for the 21 to-do tasks (`bool _done`), but
    each task's `<name>GOs` sibling has a `GameObject _done` too. Reading
    those as bool threw `InvalidCastException` once a second each, and a
    `catch (Exception) { continue; }` hid it: the tab was right, the game
    carried 21 exception objects and stack traces a second (~3.4 KB/s,
    the overlay's biggest idle garbage). The allocation tracker showed it
    as `System.InvalidCastException` + `System.IntPtr[]` at the same rate;
    the title screen (no book) was the control. When binding by shape,
    check the member's type too; an exception type in an allocation report
    is a bug looking for its catch.

102. **A flag named for one thing is set by many, and a game move can look
    like a teleport.** (2026-10-09, T-0242.) The run report's "Rope / wall
    climb" read `playerAnimatorControl.onRope`; `ilscan writes` shows ten
    writers - every cave-mouth crawl, the keycard door, the red elevator,
    the artifact, Goodbye Timmy, the drag-away cutscene - so maks's run
    logged a "climb" at each. The same crawl sets the cave and snaps the
    player 9 m to the mouth in one frame, and WorldEvents' 2 m placement
    guard dropped the cave 6 enter as a teleport. A rope is now `onRope`
    plus the rope action's `_currentRopeRoot`; a cave change during
    `enteringACave` counts. Before reading a flag as "X happened", list its
    writers; a distance-based "placement" guard needs the game's own snaps
    excepted.

103. **A restore in place keeps everything outside the save - running
    code included.** (2026-10-09, T-0248.) A Full load builds new objects;
    a restore in place only overwrites `[SerializeThis]` fields of the live
    ones. The game's death chain (Invokes, coroutines, cutscene clones, the
    camera rig, the death count) ran on through every restart: the capture
    went ahead, `GameOver` still sent maks to the menu, the hanging rope
    stayed on his hips. To find what a restore misses, diff the player's
    components (`fields` over the bridge) after a Full load of the spot
    against after a restore in place of it; then check what the game's own
    timers (`IsInvoking`) and coroutines still have queued - a diff of
    fields cannot see those.

104. **A render-thread crash names the command, not who queued it.**
    (2026-10-10, T-0190.) The d3d11 crash's stack read as "a texture upload
    (`Texture2D.Apply`)" and pointed at the plugin's textures. Listing every
    `call [reg+0x3c0]` (the `UploadTextureSubData2D` vtable slot) in the
    player exe showed only fonts and video send it - the plugin's Apply
    calls cannot - and the command's own arguments on the worker stack
    (256 x 256, Alpha8, 65536 bytes at 0,0) matched a dynamic font's atlas
    reset. Find a native call's senders by vtable slot before suspecting
    callers by name (`scripts/native-callers.py --vtable`). And look for
    the engine's own error line first: here it is in no log we keep
    (BepInEx `WriteUnityLog = false`, no `output_log.txt`, render-thread
    messages only reach `logMessageReceivedThreaded`).

105. **A forced collection can be in the right place.** (2026-10-10,
    T-0202.) Every Quick load paid the game loader's `GC.Collect()`
    (~80 ms). Routing it through a budget halved the restores' pauses on
    paper, but Boehm's own trigger here is only ~63-78 MB of garbage -
    about two restores - so a skipped collection came back by itself, once
    4 s after a restore, in play. Before removing a forced collection,
    measure the collector's own trigger (skip it and watch
    `GC.CollectionCount` against the garbage since the last one) and ask
    where the pause lands instead; cutting garbage is the safe lever.

106. **Another mod's rebuilt Assembly-CSharp can kill Mono under our
    reflection.** (2026-10-10, T-0246, v0.24.277.) With ModAPI +
    UltimateCheatmenu the game died silently at launch (KERNELBASE
    c0000005, LogOutput empty because BepInEx's disk log is buffered).
    ModAPI's rebuild keeps `HasDefault` on the replacement
    `PlayerInventory.RemoveItem`'s 3 optional parameters but drops their
    Constant rows; Mono 2.0 asserts (`mono_class_from_mono_type: implement
    me 0x00`) as soon as reflection builds those `ParameterInfo`s - Harmony
    does while patching `PlayerInventory`. Found by bisecting plugins, a
    flushing log listener and Unity's stdout (the assert is in no log we
    keep). Fix: the preloader patcher `ModApiFix` copies each default from
    `__Name__Original` (else clears the flag) when Assembly-CSharp
    references `BaseModLib`; the plugin stays off on the one launch that
    first installs that patcher. A silent launch crash with another mod
    present: bisect, then flush the log before blaming the game.

107. **A dynamic font forgets glyphs it was not asked for lately.**
    (2026-10-11, T-0301, ui-redesign bdc83dd.) A small spike on every
    WASD press (author, RivaTuner) was the HUD's placed Speed value: its
    own dynamic Arial (T-0022) at 96 px bold rebuilt its whole texture
    (~20 ms) each time the value went 0.00 -> moving digits -> 0.00,
    because a rebuild keeps only recently asked glyphs. Found by A/B over
    the bridge (frame times one a frame + `axis Vertical`): UI off, HUD
    off, then one widget's `Free` off; GameProfiler showed nothing (the
    cost is native, in our OnGUI). Fix: ask `RequestCharactersInTexture`
    for every printable ASCII glyph at each size in use, every repaint.
    A spike tied to a value changing: suspect the font texture first.

108. **A stopwatch around a call misses the frames it sets off.**
    (2026-10-11, T-0072.) A checkpoint state's capture logged "~295 ms of
    frame work" (a Stopwatch around `SerializeLevel(bool)`), and it was
    taken as the hitch. Frame by frame (`FrameTimer.Spikes`) it was 156 +
    570 + 327 + 35 ms: the serialize's own `Resources.UnloadUnusedAssets`
    runs its walk in the frames after the call returns, and the streaming
    unload's queued `Invoke("DelayedCleanUp", 0.1)` lands 0.1 s later -
    neither inside any stopwatch. And the capture's first frame (the
    keepers' scene searches, ~140 ms) was outside it too. Time an action
    by the frames around it (every frame over a threshold, with its frame
    number), then split the long ones with stopwatches.

109. **A scaled `GUI.matrix` stretches text, it does not re-render it.**
    (2026-10-11, T-0333.) The HUD draws in a virtual screen through a
    scaled `GUI.matrix` (T-0318). IMGUI rasterises a glyph at the style's
    font size and the matrix stretches the bitmap: with a 1366x768
    reference at 2560x1440 (x1.88) the column, splits and results text was
    blurry, while a placed value - rendered large and scaled down - was
    crisp. Text under a scale goes through `Core/CrispText` (font size and
    padding x scale, inside a local 1/scale) for both drawing and
    measuring; `UiText.Draw` / `Height` already do.

110. **A collider is not the drawn shape.** (2026-10-15, T-0296.) Paint
    aimed by a crosshair raycast lands on the collider. A pool rock's
    collider is a sphere (`Pool_Rocks/*/collision`, radius ~2.6 m on
    Rock05): paint floated off the rock where the sphere stuck out and
    sank into it where the rock did. And the game draws a coarser cave
    mesh far off: a Cave 6 wall's far mesh lay 17 cm in front of its near
    mesh at 29 m, so dots painted from far broke up up close. Its mesh
    collider is closer to the near mesh but not on it: -10 to +3 cm at 3 m
    on the same wall, and snapping to it at every distance made a stroke
    painted at 3 m vanish at 3 m (the 2 % clear pass cut dots 9 cm in front
    of the wall). Fix: aim at what is drawn (`Game/SurfaceProbe` reads the
    camera's depth texture); snap to the terrain collider, or to a mesh
    collider only from 10 m, where it lies within max(0.3 m, 3 %) of the
    drawn surface; clear paint only 8 % in front of the scene (hide it 2 %
    behind). A fresh arrival in a cave shows the coarse mesh from far, a
    near visit the full one even from far (+-17 cm on the same rays).
    Known limits, shipped as such (author, 2026-10-15): (1) a pool rock's
    Mid view (~30 m) has only a trigger sphere, so paint aimed at it from
    far lands on whatever is behind it (T-0352; bushes carry trigger
    spheres too, so accepting triggers would paint bushes). (2) The 8 %
    cut band is a trade: a 30 cm disc on a thin trunk seen from under 1 m
    loses its rim (a flat disc on a curve floats ~4 cm; the band is 7 cm
    at 0.9 m, was 1.8 cm), and up to 2.4 m of overhang past an edge shows
    at 30 m. (3) Strokes saved before v0.24.298 that floated on a rock's
    collider sphere are now cut as overhang and vanish on load. (4) The
    probe costs ~2.2 ms a frame while the paint key is held (3.46 ->
    5.62 ms, the readback / late pass, not the copy); nothing when idle.

111. **D3D11 flips textures under you.** (2026-10-15, T-0296, all on the
    bridge.) `Graphics.DrawTexture` drew the paint layer mirrored about
    the crosshair; `Graphics.Blit` target to target keeps rows the right
    way up. `Blit` ignores the material's texture scale / offset (the
    probe's neighbours came from 3/7 of the screen away), so a sub-rect
    copy is a GL quad of our own. On D3D both the depth texture and the
    patch count rows from the top: unflipped the patch came a row off,
    flipping v alone mirrored it - flip both v ends when
    `SystemInfo.graphicsUVStartsAtTop`.

112. **Under a scaled `GUI.matrix`, a window's offsets are not where the
    API says.** (2026-10-15, T-0324, seen live at 1920x1080 with the F2
    window at x1.406.) The drawing scales point + every window / group /
    scroll offset, but `GUIUtility.GUIToScreenPoint` returned offset +
    k * point (the map's origin read 311 = the unscaled window + body
    offset): the map's GL spots and key symbols drew off the map. Use
    `UiKit.Unclip` (subtracts (k - 1) * point) for the tooltip anchor and
    the map's GL origin. Second trap: groups clip BEFORE the matrix, so
    `CrispText` (text enlarged by k inside a local 1/k scale) was cut at
    1/k of its width inside the window - window text is drawn plain
    (`CrispText.Plain`, slightly soft), CrispText stays for the HUD,
    which has no groups. No escape exists (T-0360, probe build at
    1920x1200, all live): the clip is the intersection of every
    window / group / scroll rect in pre-matrix GUI units, re-applied by
    the native draw itself - an absolute pivot (`GUIClip.Unclip(Rect)` =
    offsets + rect, unscaled) still cuts; overwriting the global
    `unity_GUIClipTextureMatrix`, or `GL.modelview` around the draw,
    changes nothing; `GUI.BeginClip(.., resetOffset)` false intersects
    with the parent, true draws nothing; `GUIUtility.pixelsPerPoint` has
    no setter. Crisp IMGUI text in a clipped window means drawing it at
    matrix identity in pixels (T-0360 plan).

113. **Per-point maths every frame is slow on the game's Mono.** (2026-10-15,
    T-0368, bridge, 1,491-point run line.) Vector3 operators, `List<T>.Add`
    and building 30 triangle indices a point cost 1.02 ms a frame (0.56 ms
    in the path alone); the same work on floats into arrays, each input
    point projected once, and a fixed index pattern uploaded only when the
    mesh changes size cost 0.30 ms. Each operator is a call and a struct
    copy on the old JIT. For a per-frame loop over hundreds of points:
    floats, arrays, nothing rebuilt that does not change; time it live
    with a Stopwatch per phase before guessing which part is slow.

114. **GL drawn from OnGUI is not in GUI space.** (2026-10-16, T-0363,
    in game.) The input overlay's mouse path took three tries: rotated
    `DrawTexture` quads (`GUIUtility.RotateAroundPivot`) under the HUD's
    scale came out as scattered dashes, some outside the box (v0.24.311,
    the author saw it); stamped squares stacked their alpha into beads;
    `GL.MultMatrix(GUI.matrix)` over whatever GL had drew nothing at all.
    What works (MapModule already did it): on `EventType.Repaint` only,
    `GL.PushMatrix(); mat.SetPass(0); GL.LoadPixelMatrix();`, then each
    point through `GUI.matrix.MultiplyPoint3x4` with y flipped to
    `Screen.height - y`. Look for working GL in the codebase before
    inventing a route.

115. **A background process cannot simply foreground the game.** (2026-10-16,
    T-0358, in game.) A tester asked the author to hold W because the
    bridge cannot press a key Unity's `Input.GetKey` sees; the author:
    tests are automatic, never ask. Windows SendInput reaches the game,
    but only while it has focus, and `SetForegroundWindow` from a
    background process is refused (and a title lookup can miss). What
    works: find the window by title or by the TheForest.exe pid,
    `AttachThreadInput` to the current foreground thread, an Alt tap,
    `BringWindowToTop` + `SetForegroundWindow`, then wait a few frames
    for the switch. The Alt tap is a key: an armed Add input took it
    as its key (T-0449), so the script sends nothing when the game already
    has focus and tries the plain switch first. `scripts/sendinput.py` does it; forest-tester's brief
    points at it.

116. **A view gathered around the player goes stale under a flown camera.** (2026-10-16,
    T-0389, in game.) The author reported the collision view missing the
    Labskip Jumping Section's invisible platforms "since the mesh
    wireframes" (T-0367); every mesh collider on the route drew. The cause
    was in his session log: `Replay camera: on`, then a constant 18,156
    verts/frame for ten minutes - the colliders were gathered within 30 m
    of the player, held at the spawn, while the replay camera (a second
    `FreeCamBehaviour`) flew the route; only Views' own freecam moved the
    origin. Anything placed around "where the runner is" follows
    `DrawTarget.FreeCam` (set by every flown camera), else the player. And
    a version named in a report is a guess until the log agrees: read what
    the runner had on before reproducing the named change.

117. **A worktree agent can start from origin/main, not local HEAD.** (2026-10-16,
    R-0013, T-0361.) forest-dev was spawned right after main committed the
    research merge (35a273a7, not pushed); its branch was cut from 1f87f367,
    the last pushed commit, so it read the old build plan in
    tasks/notes/T-0361.md and built the superseded design. Gotcha 98 (commit
    the contract first) is not enough: push main before spawning a worktree
    agent that must see local commits, and check the branch's base
    (`git merge-base main <branch>`) when its report looks off-plan.

118. **A piped merge hides its own failure.** (2026-10-16, R-0013, T-0389.)
    `git merge ... | tail -1` printed `Updating a..b` and nothing else: the
    merge had refused (uncommitted task files in the way) and v0.24.318 was
    tagged with only a CHANGELOG line; v0.24.319 carried the fix. After a
    merge, prove it: `git merge-base --is-ancestor <sha> HEAD` before
    `tasks.py set --status built` or a bump.

119. **A real mouse does not report every frame.** (2026-10-16, T-0383,
    in game.) Hiding the mouse box on every frame with a zero raw delta
    (v0.24.324) blinked it during slow and even fast SendInput moves, and
    cutting the trail on those frames meant no path ever built. Anything
    driven by "the mouse moved this frame" needs a hold-off or a smoothed
    velocity, not the per-frame delta.

120. **A screenshot that never appears may mean a GPU driver fault -
    hypothesis, until confirmed live.** (2026-10-16, T-0382, Windows
    event log, offline.) In T-0363's check the monitor went blank and the
    game "froze" after windowed `SetResolution` round trips. The System
    log has `nvlddmkm` Event 153 at 22:59:17.243 UTC, the moment the first
    screenshot failed. Every `CaptureScreenshot` failed after it, while
    the bridge still answered with frames advancing. What triggered the
    fault is open: the driver on its own, the new GL mouse path (its
    `mouse_event` circles had started 2.6 s earlier), a long-running GPU,
    or the resizes. The ranked list and a live repro plan are in
    tasks/notes/T-0382.md. Until it is settled, read the System log
    before retrying a screenshot that never appears; if it shows a fault,
    stop driving and close the game (author, 2026-10-16).

121. **`tasks.py set --notes` replaces the notes, it does not append.**
    (2026-10-18, R-0019, T-0405.) Closing T-0405 with a one-line `--notes`
    wiped the UX finding, its options and the author's answer; they came
    back from `git show HEAD:tasks/tasks.jsonl`. To add a line, pass the
    old notes plus the new line, or use `tasks.py note T-n` (the running
    note file).

122. **A Harmony prefix on a tiny getter misses callers compiled before
    the patch.** (2026-10-19, T-0431, bridge.) Logs in the inventory
    prefixed `LogControler.get_HasLogs` (10 bytes of IL) to answer "arms
    empty", and a reflection call answered patched. But Mono inlines a
    getter that small into each caller when the caller is JIT-compiled,
    and the detour only rewrites the getter's own code. `HideAllEquiped`,
    compiled before the switch-on, dropped both stored logs, while
    `HideRightHand`, with the same branch but first run after the patch,
    kept them. `Equip`, compiled at load, refused right-hand items. What a
    reader saw depended on what the game had run before. Transpile the
    readers that must see the patched answer (a fresh DMD), and test a
    getter patch with a caller the game already ran, never only by
    reflection.

123. **Dev tooling talks to the installed plugin, which is one release
    behind.** (2026-11-30, R-0034, T-0461.) The bridge learned
    `_modules[<Id>]` in v0.24.412, and BridgeMcp / e2e.py switched to it in
    the same commit. But `update_game` and the e2e start-up read modules
    (`_modules[update]`, `_modules[upload]`) BEFORE installing the new
    release, from a v0.24.411 game whose parser accepts only numbers, so
    the post-release smoke could not even start. A change to the bridge's
    syntax must keep the tooling working against the previous plugin
    (fall back, or install before any read) until that plugin is gone.

124. **A git hook's environment reaches every git its children run.** (2026-12-03,
    v0.24.435 push.) The pre-push hook runs with git's `GIT_DIR` set, and
    `prepush.py` passed it on to its steps. A script test that makes a temp
    repo (`git init` + commits with `cwd=` a temp folder) then worked on the
    pushing repo instead: `core.bare = true`, `user.name t`, local `main` and
    the worktree's HEAD moved onto test commits, the index emptied. Fixed by
    restoring them by hand (`update-ref`, `symbolic-ref`, `reset --mixed`)
    and stripping `GIT_*` from the steps' env (`prepush.py`) and from the
    temp-repo tests (`test_tasks`, `test_hooks`). A test's git runs with
    `GIT_*` removed, whatever `cwd` says.

125. **A practice-looking member can be the run file's.** (2026-12-08,
    T-0474, the practice file split.) The plan moved the teleport writes
    to the practice file, and `PlayerRef.MoveTo` looked like one: Go, tp
    and the restores call it. But `Game/EndgameLoader` (run file, the
    endgame's background load) pins the player in place with it every
    frame of its hold, so it stays. `Game/TransformPath` looked
    practice-only too (the keepers' scene paths), but the Dev run file's
    `ObjectProbe` uses it. A split goes by every caller in each
    configuration, not by what a member is for: build Release and Dev
    after each cut, and let `lint.py runfile` catch a run-file source
    naming a practice-file type.

126. **A checker given a worktree records its review there.** (2026-12-09,
    T-0595.) `Check T-n (branch ..., worktree ...)` made forest-checker run
    `tasks.py review` inside the worktree, so the accept sat uncommitted in
    the worktree's `tasks/tasks.jsonl` and `bump.py` on main refused with
    "no checker accept". Give the checker only `Check T-n` from main, or
    copy the task's line across before the bump.

127. **A process the game starts is still the game to Steam and to
    Doorstop.** (2026-12-09, T-0562 / T-0606, v0.24.448's tool switch.)
    The relaunch `.cmd` was started by the game (`cmd.exe`,
    `UseShellExecute = false`). Steam kept the app marked running while
    that cmd lived, so its `steam://rungameid/242760` started nothing; the
    20 s exe fallback then started the game with the environment the cmd
    inherited, `DOORSTOP_DISABLE=TRUE` (Doorstop sets it for children), so
    it came up without BepInEx. Both proved live (game-notes.md
    *Restarting the game from inside it*). Fixed by handing the file to
    `explorer.exe` (its own process tree and the user's environment),
    clearing `DOORSTOP_*` in the script anyway, waiting for Steam's
    `Running` flag to drop before asking, and the exe only when Steam
    never brings the game up.
128. **A `GUI.Window`'s function gets key events only while the window has
    focus.** (2026-12-12, T-0633, the fullscreen menu's Esc at the title
    screen.) IMGUI sends `KeyDown` / `KeyUp` to a window's function only
    when that window has IMGUI's focus, which a click inside gives and
    opening it does not. The menu's Esc read sat in its window function:
    F2 then Esc did nothing until something in the menu was clicked - and
    every check of it had clicked first, or ran in a game, where Esc comes
    through the patched `Input.GetButtonDown` instead. Proved live (F2,
    Esc: open; F2, click, Esc: closed). A key a window must answer from
    the moment it opens is read in the `OnGUI` that declares the window
    too (the event is `Use`d by whichever sees it), never only inside the
    window function. game-notes.md *Esc at the title screen*.
    The other side (2026-12-24, I-1172): a focused window gets the key
    *before* any `OnGUI`, so drawing order does not decide. With DELETE's
    box clicked open, the command line's ENTER went to the menu's window
    and deleted the spot. Whatever must have the keys first is asked in
    every window's function (`ModuleHost.InputTaken`), not only in `OnGUI`.
129. **An IMGUI window does not cover the game's menus.** (2026-12-12,
    T-0634, the fullscreen menu's BACK at the title screen.) The game's
    menus are NGUI: `UICamera.Update` reads `UnityEngine.Input`'s mouse
    buttons itself and raycasts its own colliders, whatever IMGUI draws on
    top - and it runs before the frame's IMGUI events. Every click in the
    open menu was also a click on the title button under that spot: BACK
    sat on EXIT TO WINDOWS and quit the game, a list row started a new
    game. It went unseen because in a game the pause list is slid out
    while the overlay is open (nothing under it), and the title checks
    had clicked where no title button is. A window over a game menu shuts
    that menu's input out for as long as it is open and until the closing
    click's button is up, or a closing Enter (T-2199; `Game/MenuShield`); "opaque" and "the cursor is
    ours" block nothing. game-notes.md *The game's menus read the mouse
    under an overlay window*.
130. **Overlay text never looks like the game's menu text.** (2026-12-12,
    T-0604, the version line beside the title's BUILD ID.) The game's
    menus are NGUI labels seen through a perspective UI camera: soft,
    with wider strokes. An IMGUI label in the same font (the label's own
    `trueTypeFont`), pixel size, colour and base line is crisp and thin
    beside it - same peak brightness, same rows, and the author still saw
    two different texts at once; synthetic bold did not match either.
    Text that has to look like the game's is drawn by the game: copy the
    game's label (`Object.Instantiate` under the same parent), strip what
    the clone brings along (children, every component but the label),
    set its text and move its anchors (`Game/TitleBuildLabel`). A copy
    showing the same text is the same pixels. game-notes.md *The title
    screen's build number*.
131. **A time-scale fast-forward multiplies the frame cap, and the cap
    is not a constant.** (2026-12-12, T-0623, the new-game start.) Unity
    caps a frame's real length at `Time.maximumDeltaTime` and scales it
    after: at `timeScale` 10 one long frame was 3.33 s of game time, every
    pending wait overshot by it, and the start reached control 7.5-11 s
    of game clock late - with the same place and stats, so nothing
    looked wrong until the clocks were compared with a 1x start. A
    fast-forward sets `maximumDeltaTime` to (the step it accepts) /
    `timeScale` for as long and puts back what it read, on every way out.
    Two limits, both found live: Unity keeps the value at or above
    `fixedDeltaTime` (1/60 here: no step under 0.167 s at x10), and the
    value before is 0.3333 only until the process's first save load -
    the game's loader sets `fixedDeltaTime` 9 for the load, which leaves
    `maximumDeltaTime` at 9 for good. Never write the "normal" value back
    from memory. game-notes.md *The clock at control*.

132. **A colour texture made for IMGUI must be created linear.** (2026-12-13,
    T-0735; first seen at `UiKit`'s skin, where yellow came out orange.)
    The game renders in linear colour space; a `Texture2D` made with the
    plain constructor is sRGB, so its texels are converted on the way in
    and come out squared on screen: the ghost tint list's cubes, written
    at 180 / (0, 89, 178), measured 118 / (0, 26, 114) - each value
    (v/255)^2.2. Build any texture whose colour matters with
    `new Texture2D(w, h, format, mipmaps, true)`; white-only icons (alpha
    masks tinted by `GUI.color`) are not affected.

133. **A load measured on one game mode says nothing about another, and a
    scaled wait is not its number.** (2026-12-17, T-0534.) The notes said
    `LoadSave.Activation`'s `WaitPointFiveSeconds` "is not hit in single
    player": measured on a Creative save, whose game mode has a prefab. A
    Standard save takes it, with `Time.timeScale` at 0.1 - `WaitForSeconds`
    counts scaled time, so the 0.5 s is 5.0 s of every Continue and death
    reload, half the load. Measure a load on the mode runners play
    (Standard, a normal save), read `Time.timeScale` during any
    `WaitForSeconds` you time, and check a branch's condition live before
    writing "not hit". game-notes.md *Loads and frame time for official
    runs: the profile*.

134. **An OnGUI with `useGUILayout` off draws under another script's IMGUI.**
    (2026-12-19, T-0949, tasks/notes/T-0949-gap.md.) The new-game start's
    cover went black for ~5 s on every start: the opening's black fade
    (PlayMaker `CameraFadeOut`, drawn in `PlayMakerGUI.OnGUI`) drew over it.
    Our OnGUI ran with `useGUILayout` off (PerfPatches fix 1); live, with
    the pass on the cover was on top, off it was under, and `GUI.depth`
    (-10000 to 100) changed nothing (Unity 5.6, native order, not
    determined). Anything of ours that must cover the game's IMGUI needs
    the layout pass on while it shows (`HudGate.NeedsLayout`).

135. **Measure pixels on a 1:1 game capture, never on a pasted screenshot.**
    (2026-12-19, T-0969.) The author's screenshots (a display-scaled
    desktop capture of a small window) seemed to show key-cap text 1 px
    below centre, so cap text was lifted 0.1 em; the tester's 1:1 bridge
    captures at 1080p and 1024x768 showed it was already centred within
    1 px and the lift put it 1-2 px high (tasks/notes/PR92-check.md). The
    lift was taken out. The same screenshots did show a real fault: Edit
    HUD's ESC cap without its bottom line, an 18-unit cap in a 14.2-unit
    foot cut by the list's group. A frame drawn at a group's edge needs the
    group to run past it.

136. **What proves who a runner is must not live only in the game folder.**
    (2026-12-21, T-1059.) The runner id is random since T-0478 and its token
    sat in `BepInEx/config` alone. The author reinstalled to test a fresh
    install: no token read as "never registered", so the first finished run
    registered a second "deter", and a slower time stood on the board as a
    new runner's PB. Nothing said so. Id and token are now also kept in
    `%APPDATA%\ForestOverlay\runner.txt` (`RunUploadModule.Kept`,
    `Data/KeptRunner`, one line per site address) and come back at startup.
    A tester who wants a truly new runner deletes the site's line there too.

137. **`GetMethod(name)` throws once a game method has two overloads, and a
    one-time bind that threw stays half bound.** (2026-12-21, T-1047.)
    `ItemUtils.ApplyEffectsToStats` has two; the bind threw
    `AmbiguousMatchException` inside a coroutine on the first Quick load,
    its "bound" flag was already set, and every later one took the fallback
    without a word. Bind a method with `Data/MethodPick.Find` (name and
    parameter type names) or typed `GetMethod`, and catch and log a throw in
    the bind.

138. **A hold at the title screen has no player to release.**
    (2026-12-22, T-1293.) `PlayerRef.Found` is true at the title (the menu's
    FakeCave), so a freecam there held "the player": the host locked the
    mouse to steer the view, and in play the player's own `UnLockView`
    settles the mouse at the end. The title has no `FirstPersonCharacter`,
    so nothing did, and the author's mouse stayed frozen. The host now hands
    back what it locked, however the view ended, by where the runner is at
    that moment (`Data/CursorHandback`), not by a memory of before: a load
    or a quit in between makes that memory wrong.

139. **A game control we draw over needs one of its own widgets left on.**
    (2026-12-22, T-1341.) The game's sliders stayed the input under our
    drawing, with every sprite of theirs switched off. NGUI takes a
    collider's depth from the enabled widgets under it; with none it is
    int.Max, and in the pause menu the pointer then hit nothing (the title
    still took it, and only the title had been tried with a real mouse).
    Make one sprite clear (alpha 0) instead of switching it off, and try a
    replaced control with a real mouse in both menus.

140. **A camera's `ViewportToWorldPoint` is some pixels off far from the
    origin.** (2026-12-22, T-1281.) The replay's copies of the item card,
    prompts and cursor stood 2000 to 2400 m below the world, out of every
    other camera's sight. The place that Unity 5.6 gave there was 4 to 8 px of
    1080 too low, and 0 off at y 0 (live, the same camera settings). A copy
    stands near the origin now, turned away from the game's interface
    (`GameHud.StandCopy`), and its place comes from the field of view in the
    camera's own frame (`GameHud.Before`).

141. **Never start a load inside a load.** (2026-12-23, T-1560.)
    `LevelLoader.Load` sets `Time.fixedDeltaTime` to 9 for the load and puts
    back the value it found (IL). F7 about 3 s into a death's reload began a
    second load; the game came up with the step at 9 (seen in game at
    e394938e), so the player could not walk, the attempt was flagged, and
    every later load found and kept the 9 until the game was restarted.
    `LevelSerializer.IsDeserializing` was false at that moment: it does not
    cover the whole load. `GameLoading.UnderWay` does; a run start waits for
    it (`Game/RunStartLoad`), a restore is refused, and a run start puts a
    left-over 9 back (`Data/NestedLoad`).

142. **The sinkhole takes the ground away without the cave flag.**
    (2026-12-23, T-1593.) Its trigger turns the player's terrain collision
    off and never sends `InACave` (IL), so `IsInCaves` read false, a restart
    at a surface spot had no cave state to switch, and the player fell
    through the ground there (live, 2 of 2). Unity 5.6 cannot read an
    ignored pair back, so a move to the surface asks for solid ground every
    time (`PlayerTeleport.SyncCaveState`). `NotInACave` would do it too, but
    sets the enemy families up again.

143. **A list of the game's coroutines keeps their worlds.** (2026-12-24,
    T-2540.) An iterator holds `$this`, that component's fields reach the
    whole scene it was in, and a destroyed component keeps its fields.
    `LoadStep` listed one per load and let go only on another path (a Quick
    load), so each Full load left about 120 MB and the next took longer. A
    static list of game objects needs its own way out on every load:
    dropped when done, and the dead ones dropped as the next world starts.
