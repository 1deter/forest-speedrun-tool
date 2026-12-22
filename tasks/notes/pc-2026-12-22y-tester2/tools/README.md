All tools are in `C:\ForestCopies\t22\tools` (copies here only of new or changed ones). Probe: `t22\rprobe\R.cs` = `../probe-R.cs.txt`, last number 144 (`ldr.py <n>`, a new number after a change). It builds on main too: classes `Ew` and `Fz` (enemy hiding) compile only when the checkout has `src/Game/ReplayEnemies.cs`, the actor classes only when the deployed practice file has them.
- `rb2.py`, `rb3.py`, `rb5.py`: the rebreather steps. A second `capture` of the same name makes `<name>-2` and `restore <name>` still loads the first: use a new name each time.
- `prev.py`: the REPLAY preview, four cameras at two opacities. It opens the Views tab itself; crop is for 1920x1080.
- `dock2.py <n>`: a run with a finished dock and finished stairs. `runs\dockstairs.run` is it.
- `stuck.py <n>`: places now against the last `hide.py`.
