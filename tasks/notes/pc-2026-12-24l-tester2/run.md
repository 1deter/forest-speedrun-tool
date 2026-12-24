# PC tester-2, fourth session, 2026-12-24 from 10:20 UTC: reads for I-1206 and I-1197; ended at the context cap

f3e457d8e (calls itself v0.24.503), copy 2, build id 12345678, slot 5. Files: `C:\ForestCopies\t64`.

- **Done:** I-1206 part B (`I-1206-answers.md`), questions 15 and 16 and the house's size (`I-1197-answers.md`).
- **Not begun:** T-2153 3's rest (half and double pace, a pause while walking inside a bush) and 8. **v0.24.505's test: nothing begun, copy 2 still has the old build.**

## Next, in this order

1. Put 54f640de174853d5cc7830c115510305e525997e (claude/project-thread-fkgxi3; its Dev build calls itself v0.24.504) on copy 2. List: `tasks/notes/T-2096.md`, items 1 to 9 are the gates. For tester-2: the replay items (far plants and trees T-2010,
   the meat after a replay T-2290, a save right after ESC T-2291, the official run, what is not tester-1's). Tester-1 has item 9 (T-2199), T-2310, e2e and item 3 ALONE.
2. Then T-2153 3's rest and 8 (`bu.py`, `bw.py`, run `e2e-bush3`).

## Set up again

`python scripts/game-copy.py off` in the checkout `serene-volhard-3783c3`, then `use C:\ForestCopies\2 --slot 5` in the new one; copy `t64` and put the new checkout's name and folder into `tools\*.py` and `al.sh`;
`import g; g.e2e.ensure_cli()` once; take the game-2 lock; `python launch.py`, `python ld.py`.
Traps: `from c1 import *` and the like bring their own `ID` and `f`, so set your names after them. A probe DLL needs a new name for each change. A long reply is cut: let the probe write a file (`Fp8 To`).
A run file is unpacked with `t64\unp\out\unp.exe <fpk> <txt>`.

## End

Left in copy 2: runs `e2e-crow1`, `e2e-blueprints-103315`, `e2e-blueprints-103416`, and a second attempt in `e2e-burnA` (by mistake; the old one is still there). Uploads off, keys empty. Backups: `saves-backup-t64-start`, `t64\config-start`.
The window size (2560x1664) is still to be put back when the last tester ends.
