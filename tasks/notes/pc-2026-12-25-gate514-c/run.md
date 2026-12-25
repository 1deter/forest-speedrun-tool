# The gate of v0.24.514 on the PC, 25 December 2026, third session (tester-1)

Candidate 338f6e68, Dev build deployed 08:55 UTC, both files, the game copy, slot 5 (folder 0), 1920x1080. God mode and no enemies on unless said.

## `T-2512.md`, session 0

"read" = `_logs`, the two shoulder models, the animator's `logHeld`, the right hand, about 4 s after, with a picture.

**Step 1: PASS, twice.** Own game: no logs, the axe in the hand; WATCH `e2e-g-suit` (two logs seen in the replay), left by the switch and by the real ESC key:
0 logs, both models off, `logHeld` off, axe in the hand and seen. Back after 0.46 and 0.54 s. Log: `carried before the load: logs 2 -> 0`.

**Step 2: PASS.** Own game: two logs; WATCH `e2e-g-axr` (`e2e-g-ax3` has no run, so a copy of it was run once), ESC key: two logs, both models, `logHeld` on.
Both dropped: hands free, the axe back in the hand. In the picture after the replay the left hand is a little lower than after a plain RESTART.

**Step 3: PASS.** RESTART, no replay: 2 to 0, 0 to 2, 2 to 2, 1 to 2, 2 to 1: count, models and `logHeld` right each time (one log: one model).
Two to two: no change of the models in the 30 frames read after the load reported done (the frames of the load itself were not read). Sound: not listened to.

**Step 4: from empty hands PASS, from swimming FAIL (3 of 3).** Empty hands for 3 s, RESTART to the start with two logs: two logs, carrying pose.
Swimming (`FpCharacter.swimming` true) at 620, 40.5, -150, RESTART to the same start: 0 logs, no models, both hands empty. Log of it, the logs part missing
(on land it says `logs 2 -> 0, logs 0 -> 2`):

    Savestate restore start state of 'e2e-g-log2': held at capture: SnowShoes (kept), Warmsuit (equipped past its cap), 0 ms after the load, worn, ...

**Step 5: a Full load to no logs PASS, to two logs FAIL (3 of 3).** `restore NAME load`: from two logs to none: 0 logs, axe in the hand.
From none (twice) and from swimming to `e2e-g-log2`: 0 logs, empty hands, still so 5 s later. No line of the load names logs in the hands, only
`pickups - removed 3 the scene load since the capture brought back (taken before the capture: Log x2, Small Rock x1)`.

**Step 6: PASS.** Suit, lighter and two logs (`e2e-g-sl`), RESTART from two logs and from none: two logs, `logHeld`, lighter in the left hand, suit worn and shown.

**Step 7: PASS.** *Logs in the inventory* on: 3 stored, RESTART to 3, to 2, back to 3: stored 3, 2, 3, none on the shoulder, axe in the hand.

**Step 8, what concerns logs: PASS.** The whole list compared, ESC key, about 4 s after:
- `e2e-g-own1` (modern axe, rebreather, three bone pieces), WATCH `e2e-g-suit`: no logs left, the modern axe in the hand. Back in 0.51 s. Differences only energy, stamina, fullness, thirst, clock.
- suit and two own logs, WATCH `e2e-g-arm`: two logs, both models, `logHeld`. Back in 0.48 s. The same differences, and the axe's `damageAmount` 6 -> 5 (I-1530).

## The two FAILs above on v0.24.513 (Dev build of its tag, same files): the same

Swimming, then RESTART to two logs: 0 logs, 2 of 2, the log line without its logs part as here. Full load to `e2e-g-log2`: 0 logs, 1 of 1.
So both are older than this release, by `T-2116.md`'s rule no stop.

## Three feathers on the cog: 2 or 3 count, on v0.24.513 too

Three feathers and three sap put on the cog, all six used up each time, the counter read right after the craft and with the axe out.

| | counter | damage / speed |
|---|---|---|
| candidate, 2 crafts after a RESTART to the plain axe | 3, 3 | 4.8507 / 6.7986 |
| v0.24.513, 3 crafts, each after a Full load to the plain axe | 3, 2, 2 | 4.8507 / 6.7986 and 4.9001 / 6.6997 |

The pieces on the axe match the counter. So the 2 of the first session is not the candidate's; why it is 2 at times was not looked at.

## RESTART with three cannibals at 4.2 to 5.5 m, four bone pieces, god mode off

The pieces read one line a frame from the moment the RESTART reports done, until the wait has held for over 3 s.

| | from the wait, standing | after about 1.5 s of play among them |
|---|---|---|
| candidate | 0 of 4 lose any | 6 of 7: by 0.2 to 0.7 s, worst 0, 0, 12, 40 |
| v0.24.513 | 0 of 2 | 7 of 7: by 0.13 to 0.6 s, worst 0, 0, 12, 40 |

The start has 40 on each. Health stayed 100. It comes before WAITING FOR THE FIRST MOVE holds the world, equally on both; nothing is lost once it holds.

## `T-2510.md` step 12, the rest: PASS

Two new games (Normal) on the candidate, never loaded, the axe given, 3 feathers and 3 sap put on by the crafting cog.

| | damage | speed | counter | pieces |
|---|---|---|---|---|
| upgraded before it was ever held | 4.8507 | 6.7986 | 3 | 3 everywhere |
| after each of RESTART 1 to 5 | 4.8507 | 6.7986 | 3 | 3 |
| held first (plain: 5 / 6.5, none), then upgraded | 4.8507 | 6.7986 | 3 | 3 |
| after each of RESTART 1 to 5 | 4.8507 | 6.7986 | 3 | 3 |
| taken apart (real C key, DISASSEMBLE), in both games | 5 | 6.5 | none | 0 |
| RESTART to the upgraded state, twice, in both games | 4.8507 | 6.7986 | 3 | 3 |

`blockStaminaDrain` 10 and `baseWeaponDamage` 5 throughout. Told only (I-1530): `animSpeed` 0.8399 in the hand after the craft, 0.825 after taking apart and the RESTART after it.

## `T-2116.md` item 6 (T-2559, T-2560): FAIL at 1920x1080, the rest passes

Settings > KEYS, one notch at a time by the page's own wheel call (`BlockScroll.Wheel`), each step read from what was drawn (`Core/TextProbe`).
- **1920x1080: at the end (step 25 of 25) `Undo split` stands at the top of the left column with no TIMER title** (`item6-end-1080.jpg`), read in both frames taken there.
  At steps 20 to 24 the title is there. `First` 25, `MaxFirst` 25, `Offset` 675, `LiftLoneRows` True, `Total` 1188, `View` 533.3.
  By the code the column is moved down at the end only when it has room below (`BlockScroll.cs`, the test beside `_colShift`); here the left column reaches the bottom.
  This is a Dev build: the four `Live:` keys at the end of that column are the Dev build's by a comment in `SettingsPages.cs`, and it has a Developer tab key. **The Release build's column is shorter and was not looked at**, so runners may not see this.
- 1024x768 (one column), 0 to the end, 67 rows: every row under its own title, nothing cut. PASS.
- Every notch moved something, no text cut, at both sizes.
- A real click on the stuck PRACTICE AND RUNS title, left and right end, at 1920x1080: the page reads the same after, no key waits. Not clicked at 1024x768.
- `play-round.py 53 --only 1` not run.

## Not played: the session's size limit

Items 7, 8 and 9; item 6's click at 1024x768 and its end in a Release build.

## The PC after it

Game closed, saved window size 2560x1664, copy and locks free, Steam running, slot 5 byte for byte as at the start. The copy holds this candidate's Dev build. The test spots are out of the copy's
config and all in `C:\ForestCopies\gate514-spots`, with new ones: `e2e-g-log1`, `-log2`, `-axr` (no logs, with a run), `-sl` (suit, lighter, two logs), `-lb2`, `-lb3` (stored logs), `-ng1`, `-ng2` (new games).
Two lines with "Exception" in the last game's log, neither names a class of the release list; not looked into. The v0.24.513 log was not read for them.
