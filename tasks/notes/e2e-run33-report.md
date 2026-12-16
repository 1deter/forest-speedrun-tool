# e2e 2026-12-13 23:05 - FAIL

Plugin expected v0.24.468; game C:\Program Files (x86)\Steam\steamapps\common\The Forest.

## launch - launch, version, no plugin errors, Slot 1 loaded: pass (16 s)
- ok    plugin loading line in LogOutput.log
- ok    plugin v0.24.468 (the csproj's)
- ok    slot 1 loaded in 15 s
- ok    no exception / error line since the launch
- ok    savestates idle

## restart - spot restart (F7) with a start state, in place: pass (8 s)
- ok    start state captured
- ok    spot listed
- ok    Restart 'e2e-restart': restoring its start state in place.
- ok    in-place restore lines logged
- ok    player at the spawn within 1.5 m (0.00 m)

## timed - timed segment: start, checkpoint, finish, uploads off: pass (9 s)
- ok    uploads are off
- ok    practice mode on (the practice file is loaded)
- ok    player at the spawn after Go within 1.5 m (0.00 m)
- ok    checkpoint 1/1 split
- ok    finished in 00:03.453
- ok    no upload of the test run
- ok    results panel shown

## restores - restores: landing position, cut bush kept through the chain: pass (47 s)
- ok    bush GreenBush_40 standing before the cut
- ok    bush GreenBush_40 cut
- ok    e2e-a lists GreenBush_40 as cut
- ok    Full load of e2e-a: player at the header's position within 1.0 m (0.00 m)
- ok    after the Full load: GreenBush_40 still cut
- ok    Quick load of e2e-a: player at the header's position within 1.0 m (0.00 m)
- ok    after the Quick load: GreenBush_40 still cut
- ok    e2e-b (captured after the chain) lists GreenBush_40 as cut
- ok    Full load of e2e-b: player at the header's position within 1.0 m (0.00 m)
- ok    after the last Full load: GreenBush_40 still cut

## tabs - tab sweep: each tab with a long message, shot: pass (36 s)
- ok    11 tabs found
- ok    shot e2e-tab-update.png
- ok    shot e2e-tab-settings.png
- ok    shot e2e-tab-inventory.png
- ok    shot e2e-tab-collectibles.png
- ok    shot e2e-tab-debugview.png
- ok    shot e2e-tab-practice.png
- ok    shot e2e-tab-practicerun.png
- ok    shot e2e-tab-deaths.png
- ok    shot e2e-tab-qa.png
- ok    shot e2e-tab-map.png
- ok    shot e2e-tab-developer.png
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-update.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-settings.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-inventory.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-collectibles.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-debugview.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-practice.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-practicerun.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-deaths.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-qa.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-map.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-developer.png`

## runmode - run mode integrity: runs from a Normal and a Creative start state: FAIL (147 s)
- **run: not delivered: the game is running but did not read in.txt - still loading, frozen, or the bridge is off (Developer -> Test bridge).**

## inventory_fps - inventory at the runner's frame rate, no 60 fps cap: skipped (0 s)
- **after an abort: run: not delivered: the game is running but did not read in.txt - still loading, frozen, or the bridge is off (Developer -> Test bridge).**

## Hygiene
- slot Slot1 backed up (582010 bytes)
- uploads were True - off for the suite; god mode False, infinite energy False, window open False
- slot Slot1 unchanged (582010 bytes); backup removed
- git status unchanged
- **PROBLEM** could not put the game settings back: run: not delivered: the game is running but did not read in.txt - still loading, frozen, or the bridge is off (Developer -> Test bridge).
- **PROBLEM** the plugin's config changed: -SendRuns = true; +SendRuns = false
