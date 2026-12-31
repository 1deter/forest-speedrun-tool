# Round 44: problem reports held on the copy, set aside and put back

Round 44's step 4k clicks DELETE and SEND of the held reports' row, so whatever is held on that copy would be gone: with
reports there it stops before it clicks anything. They are not a tester's to delete, nor to send. Tester-2 did this on
31 December with 42 files (`pc-2026-12-31-tester-2-defn`): moved away, played, back, each the same by its sum.

1. The copy's game is closed (while it runs, the tool writes to that folder). Only that copy's own folder, never the other's.
2. The folder is `<that copy's game folder>\BepInEx\config\ForestOverlay\problems\held`: a `.zip` for each report, most with a
   `.zip.meta`. Write down each file's name and SHA-256 in a file of your own outside the repository
   (`Get-FileHash`): the zips hold logs, so none of it, no list of names either, goes into the notes. How many is enough there.
3. Move the files, not the folder, to a new empty folder outside the game's and the repository's.
4. Play: `python scripts/play-round.py 44 --alone --only 4k --by <tester>`.
5. The game is closed again. What lies in `held` now is the round's own: move it out to a folder of its own first, as the tool
   keeps 20 held reports at most and drops the oldest beyond that. Then move each file back. A name that is there already is
   not overwritten: stop and say so. Then compare the sums with the list, and only then take the
   empty folder away.

`pending`, `refused` and the other files of `problems` stay as they are.
