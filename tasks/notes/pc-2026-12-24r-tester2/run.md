# PC tester-2, 2026-12-24 13:15 UTC on: copy 2, 54f640de1 (Dev build, calls itself v0.24.504)

Folder 0 (slot list says ANONYMOUS), slot 5, sends off, keys empty, `RecordActors = true`. Files `C:\ForestCopies\t69`: `tools` (from t68), `old` (from t64, what `k4.py` and `h*.py` need), scripts in `tools/` here.

## I-1197: answered, `tasks/notes/I-1197-answers-2.md`

## T-2310
Two runs of spot `zzn`: 50.981 s (wall, log cabin, hits, a baby killed) and 27.071 s (a cannibal and a Virginia killed). Posted to a local site of the same commit.

| Step | Result |
|---|---|
| 5, the map | PASS. Hovering the wall: `3.9 s · Wall (built)`, the cabin: `7.6 s · Log cabin (built)`; their marks `Built: Wall` |
| 3, names from the site | The site's data for the two runs: `mutant_male_BASE` is `Enemy killed: Cannibal`, `baby_ANIM_base` and `female_creepy_BASE` as in the list below. Read as data; the kill marks were not hovered |
| 5, the kinds of a hit | **A practice run never has one**, below. The site says `Hit by an enemy` |
| 2, the same names in the replay's bar and list; 4, the game's own names | NOT done, need the game |

Kill names on the site: `Enemy killed: Cannibal`, `Enemy killed: Mutant baby`, `Enemy killed: Virginia`. No underscore in any.

**A hit without a kind: not the fault of a cannibal spawned by hand.** `AuditWatch.RaiseSegmentEvent` hands on a detail only for kills (`Param.Name`); `EnemyContact` is `Param.Enum`, so its type is dropped for every enemy.
Seen: 42 `hit` lines in the two runs, all empty, among them hits by a Virginia the game had placed itself.
The game does have the type (`enemyType.Type`, read live): `regularMale` (spawned by hand), `creepySpiderLady`, `creepyFat`, `creepyBaby` (placed by the game). A cannibal placed by the game was not met.
The official run's own audit goes another way (`Describe`) and keeps it, as in `4 hits (regularMale)`: from the code, not run.

Also seen: many `hit` lines come in pairs at the same time and place (15.105 twice). Whether the game reports one blow twice was not looked into.

## Not begun
T-2310 2 and 4 in the game, T-2153 3's rest and 8.

## To go on
1. `tools\*.py` in `t69` name the checkout keen-hofstadter-cf6476: put the new one in; there `game-copy.py off`, then `use C:\ForestCopies\2 --slot 5` in the new one. `ensure_cli`, lock, `old\rel`-style launch (`tools\rel.py`: close, launch, picture), `sl.py` (ANONYMOUS?), `z.load()`.
2. T-2310 2: WATCH the two newest runs of `zzn`, ACTIONS on, read the kills in the bar, the list and at the place. 4: hover the crafted axe and a leaf shelter in the bag and the book.
3. T-2153 3's rest (half and double pace, a pause while walking inside a bush) and 8: `old\bu.py`, `old\bw.py`, run `e2e-bush3`; the run's own numbers `ub_run.txt` and `atu.json` are in `C:\ForestCopies\t62\burn`.
4. Unpack a run: `dotnet C:\ForestCopies\t69\unpack\RunUnpack.dll <copy of the file>`. The older ones in t34 / t35 do not know the format and pack it once more. `post69.py zzn <unpacked>` posts it to a local site on 5086 (`t69\site\t\tools\lsite.py`).

## State
Game closed (coordinator's word, for the update check), lock game-2 free, slot 5 equal to the start, local site stopped. **Window size in the registry is 1920x1080, to be set to 2560x1664 at the end.**
New in copy 2: spot `e2e-blueprints-131835`, runs of it and of `zzn`. The bridge's `game launch` failed once with a NullReferenceException before it pressed Play; closing and launching again worked.
