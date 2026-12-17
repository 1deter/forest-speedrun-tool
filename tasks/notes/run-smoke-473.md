# Post-release smoke v0.24.473 (T-0834), forest-tester, 2026-12-17

Tag 60b5bf7a. Shots: tasks/notes/shots/smoke-473/.

1. Dev build of the tag deployed (scripts/deploy.ps1); `e2e.py --smoke --release v0.24.473`: PASS 2/2 (launch 33 s, restart 8 s; Slot1 unchanged 582010 bytes; uploads were already off).
2. Settings > GENERAL > PERFORMANCE ("Use 4 processor cores", own heading below UPDATES; shot 3). On: log `Performance: the game uses 4 of 8 cores (affinity 0x55, was 0xFFFF).`, process affinity 85, label "4 of 8 cores." (shot 4). Off: log `the game uses all its cores again (affinity 0xFFFF)`, affinity 65535 (shot 5). Left OFF.
3. Release DLLs from the release asset URLs (ForestOverlay.dll 1562624 B, Practice 833536 B, HTTP 200, no api.github.com): log `v0.24.473 loading`, `Modules: 28 registered`, `Profile: Practice, 28 modules built, 0 skipped (none), 123 patched methods`, 0 error/exception lines (the only match is the info line "Unity errors: logged here..."), 2 warnings (HarmonyX isBatchMode, FirstPersonCharacter retry), no panels.txt under config/ForestOverlay. The default window was not looked at (a Release has no bridge to take a shot).
Note: the first Dev launch showed the "Overlay features" first-run dialog (dismissed with Enter); the Settings shots are after it.
