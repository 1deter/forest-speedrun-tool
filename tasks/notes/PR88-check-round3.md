# PR 88 check, round 3, head ac445313 (Dev builds, 1920x1080), v0.24.482 base

Shots in BepInEx/config/ForestOverlay/bridge/ (r3-*). Real keys / clicks via scripts/sendinput.py.

1 `setting` bare / `setting deaths.`: PASS in both builds. Run file alone (-NoPractice): both list rows (74 / 5), unreadable value
   shows "(cannot read now: NullReferenceException)" instead of throwing; `setting game.` 0 rows; `deaths.capture` refused as held (design).
   Practice build: `setting`, `deaths.`, `game.` (6 rows), `paint.size 20`, `game.godmode on`, `restore` (both back), log lines
   `Bridge: setting paint.size 10 -> 20.`, `... game.godmode off -> on.`, `... (restored).`, `Settings: god mode on (GAME).` all present.
2 Search menu (practice): PARTLY.
   - "fast bu": FAST BUILDING: OFF kind SETTING; Enter opens GAME with the row lit: PASS (r3-search-fastbu, r3-search-fastbu-enter).
   - "problem": PROBLEM REPORTS etc. SETTING rows (r3-search-probl).
   - "god" / "god mo" / "no bl": FAIL, no God mode / No blood row at all (r3-search-god-ingame2, r3-search-godmo2, r3-search-nobl), window open or
     closed, in game. The rows are on GAME and `setting` lists them as shown.
   - "hold ba" Runs OFF: not offered: PASS (r3-search-holdba-runsoff).
   - "hold ba" Runs ON (row drawn on GENERAL, r3-pr-general-1080-runson; `setting site.holdBack` shown): FAIL, NOTHING MATCHES
     (r3-search-holdba-runson3, r3-search-holdba-general-open). So Enter->GENERAL / HOLD BACK lit not reachable.
   Pattern: rows with .Off(RunHolds) (PLAYER group) or .Shown(..).Waiting(..) (Hold back) are missing; plain rows are offered.
   Look at SettingsModule.Pages.cs OffersSearchRow / AddSearchEntries and the Setting's Shown / Off handling.
3 Layout: GAME 1920x1080 no caps: PLAYER left, WORLD + ITEM CAPS right (r3-pr-game-1080-nocaps); with 1 cap same; with 4 caps PLAYER + WORLD left,
   ITEM CAPS right (r3-pr-game-1080-caps1, r3-pr-game-1080-caps4); 1024x768 one column (r3-pr-game-1024). GENERAL practice, Runs on:
   r3-pr-general-1080-runson; run file alone: r3-rf-general-1080, r3-rf-general-1024 (one column). Same as part 2.
   GAME in a run with a category forcing caps: NOT CHECKED (turn budget).
e2e --smoke on the PR build: 2/2 journeys PASS (tests/e2e/reports/20261219-205612.smoke.md); hygiene noted SendRunAttempts changed
   because I set row.general.runs on for the search test (e2e put it off).
Clean-up: shipped v0.24.482 pair back (sha c39d5a97 / cb6be746 verified from the release URLs), cfg + ForestOverlay folder + saves restored, game closed.
