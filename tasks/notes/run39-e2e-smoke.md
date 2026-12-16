# e2e 2026-12-16 03:21 - FAIL

Plugin expected v0.24.469; game C:\Program Files (x86)\Steam\steamapps\common\The Forest.

## launch - launch, version, no plugin errors, Slot 1 loaded: pass (34 s)
- note  bridge answering after 15 s, ForestOverlay v0.24.469
- ok    plugin loading line in LogOutput.log
- ok    plugin v0.24.469 (the csproj's)
- ok    slot 1 loaded in 34 s
- ok    no exception / error line since the launch
- ok    savestates idle

## restart - spot restart (F7) with a start state, in place: pass (8 s)
- ok    start state captured
- ok    spot listed
- ok    Restart 'e2e-restart': restoring its start state in place.
- ok    in-place restore lines logged
- ok    player at the spawn within 1.5 m (0.00 m)

## Hygiene
- slot Slot1 backed up (582010 bytes)
- uploads were True - off for the suite; god mode True, infinite energy True, window open True
- uploads, god mode, infinite energy and the window put back
- slot Slot1 unchanged (582010 bytes); backup removed
- git status unchanged
- **PROBLEM** the plugin's config changed: -SendRunAttempts = true; +SendRunAttempts = false
