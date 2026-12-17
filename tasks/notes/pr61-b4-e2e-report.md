# e2e 2026-12-17 08:39 - PASS

Plugin expected v0.24.472; game C:\Program Files (x86)\Steam\steamapps\common\The Forest.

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
- ok    finished in 00:03.467
- ok    no upload of the test run
- ok    results panel shown

## tabs - tab sweep: each tab with a long message, shot: pass (27 s)
- ok    7 tabs found
- ok    shot e2e-tab-update.png
- ok    shot e2e-tab-settings.png
- ok    shot e2e-tab-collectibles.png
- ok    shot e2e-tab-debugview.png
- ok    shot e2e-tab-practice.png
- ok    shot e2e-tab-qa.png
- ok    shot e2e-tab-developer.png
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-update.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-settings.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-collectibles.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-debugview.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-practice.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-qa.png`
- shot `C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge\e2e-tab-developer.png`

## Hygiene
- slot Slot1 backed up (582010 bytes)
- uploads were False - off for the suite; god mode False, infinite energy False, window open False
- uploads, god mode, infinite energy and the window put back
- slot Slot1 unchanged (582010 bytes); backup removed
- config values unchanged (the file was rewritten)
- git status unchanged
