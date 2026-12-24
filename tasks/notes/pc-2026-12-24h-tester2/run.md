# PC tester-2, 2026-12-24 07:58 to 08:12 UTC: v0.24.504, T-2095 item 10; item 6 only prepared

f3e457d8e, Dev build (calls itself v0.24.503), copy 2, build id 12345678 (saves folder 0). Stopped at the session's context cap. Pictures, texts, tools: `C:\ForestCopies\t60`. The replay watched was an older one of 77 s (`e2e-hold-054256`, made with v0.24.503).

## Results

| Step | State |
|---|---|
| T-2154 1 | **PASS**: neither line in the log |
| T-2154 3, Quick load | **PASS**, twice (WATCH about 1 s and 0.6 s after the load), pot with one ingredient in the save: the log says 44 foods, 2 effigies. `find` just before: 14 switched on; all with the switched-off ones, counted after it: 44 |
| T-2154 3, Full load | **PASS**: one more food on a fire, one more effigy: 44 and 3; all in the world just before: 44 and 3 |
| T-2154 3, the spot's own run | **PASS**: 43 and 2; the food on the rack in the start state came back and stood still. The start state has no pot |
| T-2154 4 | **PASS**, with other steps than written (below): a turtle spawner's `setSpawnDelay` 113.4 s left at the start and the end of 30 s of replay; 102.4 s over 12 s right after a Quick load |
| T-2154 2 | **NOT DONE** (ALONE) |
| T-2151 6 | **PASS**: 8 s of replay, ESC, saved, title, loaded: fuel, the rack's fish (done 12.05 + 23.6 s, then 35.65), effigies, bag meat go on from where they were. A save made in the replay passed with v0.24.503 already |

In every replay the ages, fuel and meat moved only by the seconds not under it.

- **Step 4's text is wrong about fish**: a dead fish does not touch `setSpawnDelay`, only `animalHealth.Die` does (a turtle). A fish puts its return into `animalController.FishSpawnBackCounter`, on `Clock.ElapsedGameTime`. That stood still too (4.99730 before and during). I called `addToSpawnDelay 120` on a turtle spawner and `Fish.Die` on a fish.
- **Food lying on a fire is not in the save**: gone after a load, also in a control without any replay. A pot is saved, food on a rack too. A Quick load keeps such food only while its object is still in the world.
- Exceptions: I-0667's (Mesh key), and two of my own bridge calls. No new id used.

## T-2270 / T-2271: only a trial, nothing judged

Seen live, not recorded in a run: `Burn` sent to a `mutant_male` makes `EnemyFireBody(Clone)`, `EnemyFireArms(Clone)` and others, parentless, scale 1.10, no light on them that is on; `EnemyFireBody` has Transform, ParticleSystem, its renderer, `enemyParticleFireController` and more (the bridge cut the list: write it to a file). A rabbit gets `AnimalFire1(Clone)`.
Not killed: one `Hit` of 5000 took 200 health of 100000. Set health to 1 first (`Fp1 Hp a 1`), then `Fp1 Kill a`.

`tools/ba.py` + `tools/Fp1.cs.txt` (built in `t60\probe\out\Fp1.dll`): `Enemy <name> amount_male=1 x z` (there over 1.5 s later), `Animal <name> rabbitGo|lizardGo x z`, `Hp`, `Burn`, `Kill`, `St`, `Parts`, `Flames`, `Rec <file> <seconds>` (every flame with the run's or the replay's clock, parent, place, scales, particles, lights), `Place`, `Clear`. `Rec` and the flames' names in a replay are untried. Before spawning: `set static:Cheats NoEnemies false`.
650, -700 stands in a bush: look from another place.

## Go on from here, in this order

1. **T-2095 item 6**, NEW RUN A: T-2270 1 to 6, T-2271 1 to 5 with 1b, then Part B of `T-2271-questions.md` (B1 to B5, B4 is the crackle).
2. **Item 5**, NEW RUN B: `T-2153.md` 1, 2, 5, 6; then 3, 4, 7, 8.
3. **Item 7**, NEW RUN C: `T-2252.md` 1 to 6, `T-2251.md` 1 to 4; part F, questions 15 to 17, of `I-1196-questions.md`; the three additions on the house's size at the end of `T-2252.md`.
4. **Item 9**, the seams with NEW RUN E, if it is yours. After ESC the own fire and food go on from run E's start state.
5. Item 2's log lines after a run's start (`Replay actors: reading fire ...`): not looked at, no run was started for recording.

Set up in a fresh checkout: `game-copy.py use C:\ForestCopies\2 --slot 5`, `import e2e; e2e.ensure_cli()` (builds `bin/cli`), the checkout's path in `t60\tools\g.py` line 3 and `t60\al.sh`, `deploy.ps1`. Do not launch while the other tester launches: my first start met it and stayed at Unity's start window (`game` threw a NullReferenceException).

## End

Game closed, locks free, copy unbound from this checkout. Copy 2: frozen build with the practice file, main config file as at my start, uploads off, both keys empty. Slot5 unchanged; my Slot2 deleted; Slot1 (07:59) is not mine. Left: savestates `e2e-own60`, `e2e-own61`, `e2e-pond60`, `e2e-pond60-2`, one held problem report.
Not put back, as before: copy 2's config against `t56\config-start`, and the window size (2560x1664 at the very end).
