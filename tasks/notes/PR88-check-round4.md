# PR 88 check, round 4, head d5a45184 (Dev build, 1920x1080, Practice profile), v0.24.482 base

Shots: BepInEx/config/ForestOverlay/bridge/r4-* (removed at clean-up; r4-g-cap1 and r4-g-cap5-typed2 kept in tasks/notes/PR88-round4-shots/). Real keys / clicks via sendinput (typing drops some letters after the first one; retried).
(Note: the cfg shipped with Profile = Race; set to Practice for the test, put back.)

1 Search menu (`/`):
 - "god": GOD MODE: OFF is the top row (r4-search-god); "god mo": GOD MODE first (r4-search-godmo); "no bl": NO BLOOD ON THE SCREEN (r4-search-nobl). PASS
 - "hold ba", Runs OFF: NOTHING MATCHES (r4-search-holdba-runsoff). PASS
 - "hold ba", Runs ON: HOLD BACK RUNS: OFF, SETTING (r4-search-holdba-runson3); Enter opens SETTINGS > GENERAL with Hold back runs lit (r4-search-holdba-enter2, 0.3 s after Enter; the lit fades). PASS
   Caveat: the search list is built when the search opens; toggling Runs while the search is open did not add the row until search was reopened (r4-search-holdba-runson, -runson2). Not a claim of the PR.
 - "fast bu": Enter opens GAME with Fast building lit (r4-search-fastbu-enter). PASS
 - Practice spot search (ONLINE list, where the 7 spots are; LOCAL was empty): "bridg" -> andromeda bridge (mid-name word); "j" -> Labskip Jumping Section; "k" -> same only; "e" -> the 3 names with an e (not logboost / L1 / L2); "lab j" -> Labskip Jumping Section; empty -> all 7 (r4-po-*, r4-pg-k). PASS, no junk from a single letter.
   Observation: "lab" also lists Elevator Boost (l-e-v-a-tor b: scattered letters inside the gaps rule) - same as before the PR (greedy from the first l), not a regression. "z", "o", "q": NOT CHECKED (the key never registered in the Practice find box in 2 tries). The spot matcher is SpotFind -> FuzzyFind.Score, so it carries the PR's change.
2 Column split decided at page open, GAME 1920x1080 (r4-g-*; bands read by script from the pixels, WORLD / ITEM CAPS header x 822..1480 and the left column x 98 in every frame):
 - no caps (r4-search-fastbu-enter), caps on, + Item list open (r4-g-listopen), cap 1 (r4-g-cap1), 2, 3, 4, 5 (r4-g-cap2..cap5): ITEM CAPS header y 436 at 1-4 caps, WORLD / ITEM CAPS stayed in the right column, PLAYER left, never moved. PASS
 - 5th cap with the list open (r4-g-cap5-listopen) and a typed "1" in the list (r4-g-cap5-typed2): same columns; the page got taller than the window, a scrollbar appeared and the view scrolled 72 px (ITEM CAPS header y 364), columns unchanged. This is scrolling, not a split change; worth a look if "must not move" is meant strictly.
 - Close and reopen with 5 caps: PLAYER + WORLD left, ITEM CAPS right (the split changes at reopen, as allowed). Removing the 5 caps while open: split kept (r4-g-reopen-capsremoved). PASS
 - GENERAL, Runs toggled on / off / on with real clicks while open (r4-gen-1..3, montage): groups stay in their columns; only the rows under Runs (Hold back, Performance data, ...) appear / disappear in the right column; nothing jumps between columns. PASS
 - 1024x768: GENERAL one column (r4-1024-general), GAME one column (r4-1024-game). PASS
3 Regression list docs/tests/2026-12-19-author-v0.24.482.md: no row about Settings search or the GAME / GENERAL column split; Settings rows T-1009 (Paint marks), T-1011 (General columns, run file) concern other branches: NOT CHECKED here.
4 e2e --smoke on the PR build: 2/2 journeys PASS; hygiene reports SendRunAttempts true -> false (set on by my Runs toggling, same as round 3).
Clean-up: shipped v0.24.482 pair back (sha c39d5a97 / cb6be746 from the release URLs), cfg, ForestOverlay folder and Slot1-5 restored, game closed, resolution left 1920x1080 windowed.
