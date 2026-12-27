# v0.24.520 tagged and played, then what the release owed. "tester-1", 2026-12-26 from 08:15 UTC

## v0.24.520: tag and smoke T-2130: PASS

Tagged at 1625e3730 (its build green). Release run 51920704132 green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version.

| T-2130 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed, local site | **PASS** 2/2, first try |
| Update from v0.24.519, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.520)" |
| Release files, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.347 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke520-watch.jpg`) |
| Exceptions in the logs | **PASS**: 0 in the Dev start, v0.24.519, v0.24.520's spot start |

- What `e2e.py --release` wrote on the released tasks was taken out again.

# What the release owed (T-2129.md session 2), the tag's Dev build, uploads off, saves folder 0

## T-2605, BACK's key cap: PASS

Round 49 `--only 3` at 1920x1080: 13 pass, ESC and BACK within 2 px of the mock, the cap's edge even. At 1366x768 by eye: the cap is whole, not cut.

## T-2601, fires after a paused jump: the plain case PASS, two cases FAIL

Script: `tools/92_fires.py` (copy into tests/rounds). "Particles" = living particles by the fire, read live.

| T-2600.md step | Result |
|---|---|
| 4, round 33 `--only 1` | **FAIL, 2 of 2**: the fire built and lit in the run has no Smoke, no P_FireMain, no P_FireMain_Horizontal and one more missing at the jump (its light, by the count of the run's list) |
| 5, one fire lit in the run, still standing at its end | **PASS**: 1.4 s after the lighting 30 particles (run 56), 20 s 62 and 64 (run 64), before it none. `fire-lit-in-run.jpg`, rows 1, 2 and 4 |
| 5, the same but broken later in the run | **PASS**: 38 (62), 62 and 67 (58), none before it, none after it broke |
| 5, a fire lit **where another one was broken earlier in the run** | **FAIL, 1 of 1 and round 33's 2**: no flames, paused (`effigy-and-same-place.jpg`, row 2) or played for 3 s (`same-place-played.jpg`) |
| 6, steps of 0.25 s, paused | Flames from +0.75 s of my clock; it was read just before the lighting call, and played at x0.5 the first ones come at about +0.5 s too. The script's FAIL is that offset, I think. They then grow in jumps, 3, 31, 50 particles |
| 7, played through at x1, x0.5, x2 | **PASS** by the particles: they grow, no drop to nothing. Not watched as a film |
| 8, an effigy lit in the run (head effigy) | **FAIL, 1 of 1**: 80 and 70 particles in the run, 0 in the replay after each paused jump (row 1). Lit by a direct call of `lightEffigyReal`, not as a player does; not tried played through |
| 8, a fire that burnt before the run, jump to 1 s | **PASS**: 65 (run 63), row 3 |
| 9, a fire of one's own, before WATCH and after ESC | **PASS**, 3 of 3: burning both times |

- So what round 33 still shows is not the paused jump: its third fire stands where its first was broken. A fire alone is right in every play.
- In the same-place case the read gives 52 particles at every jump, also before the lighting, while the picture has no flames: something there has particles but is not drawn. Why was not looked into; my numbers prove nothing for that row, the pictures do.
- I-1564 had the same missing parts in the same round before T-2601, so this is not new in v0.24.520. The same-place case and the effigy were not played on v0.24.519.
- Two void effigy plays before (small, head): the script's `receiveLightFire` did not light them in the run. So round 33's `1g` and `3` may never have had a burning effigy.
- One `ArgumentNullException` (`Dictionary<Mesh, Vector3[]>.ContainsKey`) each in at least three starts (round 33's second, 92's first and one of the later two), in one of them just after a building was removed. An older one is in `pc-2026-12-24-tester-1cp/run.md`. Our source has no such dictionary by a search.

## Not played: denis asked for a pause

- Item 4, the cost by the base on v0.24.519, two more starts, and with it the NullReferenceException in `FoundationArchitect.CreateStructure`. Nothing of it was started.
- The rest of session 2 (items 7 and 8) and session 3 of T-2129.md.

## The PC afterwards

v0.24.520's released files, denis's own config and patchers equal to the start (compared), saves the same, my `Slot1` removed after a compare; `runner.txt` lists the live site's line only; 2560x1664, BorderlessWindowed true; game closed, all locks free, Steam runs. Nothing was sent.
