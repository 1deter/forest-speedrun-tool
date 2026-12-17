# Post-release smoke v0.24.475 (T-0860), forest-tester, 2026-12-17

Tag cd625b92. Shots: tasks/notes/shots/smoke-475/. e2e `--smoke --release v0.24.475` PASS 2/2 (by the caller): tasks/notes/e2e-smoke-475-report.md (orig. tests/e2e/reports/20261217-150101.smoke.md).
Cfg, categories.txt, hud/ backed up (`*.deter-backup-475`), restored and removed (identical; only the first-run `Asked` flag had changed). Uploads were off (SendRuns false); no save loaded. Real input via sendinput at 1920x1080.

1. Edit HUD > Finish screen, no finished run, sample headline: Decimals 3 = 11:08.497 (smoke475-02-finish); Decimals 0 = 11:08.49 with split column whole seconds (smoke475-03-dec0, zoomed); Decimals 1 = 11:08.49 with split column 0:40.1 (smoke475-04-dec1, zoomed). PASS. Decimals set back to 3 by click (not re-shot; hud/ identical to backup afterwards).
2. Release DLLs from the asset URLs (ForestOverlay.dll 1567744 B, Practice 835584 B, HTTP 200), installed in place of the Dev pair, launched via Steam: `ForestOverlay v0.24.475 loading (net35 / Unity 5.6).`, `Modules: 35 registered.`, `Profile: Practice, 35 modules built, 0 skipped (none), 126 patched methods.`, 0 error/exception lines (only the info line "Unity errors: logged here..."), 2 warnings (HarmonyX isBatchMode, FirstPersonCharacter retry). PASS.
Note: I removed the stale plugins/ForestOverlay.dll.bak when installing; the Dev pair was redeployed afterwards (deploy.ps1 needs -ExecutionPolicy Bypass here).
