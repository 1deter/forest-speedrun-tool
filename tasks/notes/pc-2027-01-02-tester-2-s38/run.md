# Buildings hit, a cabin afloat, a rabbit's cage; ModAPI stopped: tester-2, 2027-01-02

Test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`, one start, about 14:59 to 15:28. Dev build of cf1d5d912 (the coming v0.24.560, calls itself v0.24.559).
Pieces in `tools/` (`do.sh <piece>`), what they printed in `output.txt`. In each picture: the run above (or left), the replay below (or right).

| Step | Verdict | Seen |
|---|---|---|
| Sitting 27, all of it (T-0246 T-1280 T-0295 T-0308) | STOPPED, nothing started | see below |
| T-1589, an axe run, the save loaded anew, watched again | PASS | cross and bonfire put up in the run, a wall of before it, all hit by a real axe (the bonfire breaks at the second stroke). Before and after the load through the title the same picture, one building each, cross 0 differ. `axe-run.jpg`, `axe-after-reload.jpg`. The bonfire's place after it broke has no list, so the script reads "nothing came back": judged by the picture |
| The wall in it | known limit | its logs lie up to 4 cm off before the blow and 6 cm after it, 1 to 3 degrees: squeezed, slanted meshes, T-2501 (`T-2500.md`). Not seen by eye. The same after the load |
| T-1589, a raft hit, left still, then steered | PASS | 10 meshes crooked, 5 s still, rowed 49 m: 0 differ at five moments, at sail too. `raft-hit-steered.jpg`. The blows are the script's (four of 1): no axe stroke of the runner's reaches the raft he stands on, tried at ten angles, crouched and from a jump |
| T-1589, a lit fire hit that stands | PASS | bonfire (lit, 50 to 47) and fireplace (an axe stroke 250 to 226, then the script's), 8 meshes crooked each, the bonfire burns on. 0 differ but for the bonfire's embers, 5 cm off. The fireplace could not be lit by the script. `fires-hit.jpg` |
| T-2152, a cabin on a raft that floats | PASS | a house boat on the sea, 11 meshes crooked, the game's `Repair()` 495 to 500: 0 differ at three moments, 72 of 72 meshes in 26 looks and in 50 looks at 1x. `floating-cabin.jpg`. It has no `BuildingHealthChunk`, so no part of it can be knocked off |
| T-1213, a rabbit into a cage and out | PASS, one small fault | by the game's Craft and Take, pressed over the bridge: there and gone at its moment. In the replay it stands in another pose, ears up, 45 cm off by the list: I-1764. `rabbit-in-cage.jpg` |

**Confirmed:** T-1589, T-2152, T-1213 (the rest of its steps are seen in earlier notes, as the page says; not played again).
No error line of the plugin's. Three cannibals on a shore over 75 m off are in the run and not in its replay: by design, `ActorReader` keeps those within 60 to 75 m.

## Sitting 27: why not

`pc-2026-12-22zq-tester2/run.md` (at 877f8d4f6, not in this tree) pressed ModAPI's Start once: it put the mod in and started copy 2, which closed itself after Play!. Likely, not proved: started from ModAPI's folder the game finds no `steam_appid.txt` and hands over to Steam, and Steam starts the main install. It says not to press it again for a copy. So `UseSteam` unset and the path on copy 2, as s37 read them, are not enough.
Ways on, neither tried: a `steam_appid.txt` beside `ModAPI.exe`; or, for T-0295 and T-0308 only, ModAPI's modded files copied in and the copy's own exe started, as on 22 December.

## Left

Sitting 27; T-1210 / T-1220 (18); T-1179's zipline, elevator, keypad, cutscene and run file; T-2310's kill by hand (`--run-file`); T-2285 (two starts); T-1598, T-1258, T-1384, T-1626, T-1212, T-1218, T-1363, T-2296 9. Not played: time and context.

**Open checks of the plan: 81,** counted as every T-number in `final-test-plan.md` whose status is not confirmed or wontfix (533 in all). By its "Closes" lines alone: 55 of 437.

## The PC

Both plugin files of this build are in copy 2. Game closed by the script, Steam running. Saves kept in `C:/Users/user/Documents/Claude/saves-keep-2027-01-02-s38` and put back: none of 48 files had changed. Window size 2560x1664. No option of the game changed, ModAPI not run.
Spots `e2e-s38-*` are left in copy 2.
