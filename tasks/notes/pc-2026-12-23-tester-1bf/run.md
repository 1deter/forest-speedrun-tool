# PC tester "tester-1", part 48, 2026-12-23

Goes on from `pc-2026-12-23-tester-1be/run.md`. Main install, Slot 1, 1920x1080 window. Dev build 589203dd (22153e96 + the RESTART picture fix), changed over before the first test. The local site ran from the site build of 22153e96 (the difference is plugin only).

## PR 159 on 589203dd
| Step | Result |
|---|---|
| 1 new TIMED spot | PASS. `start = event first-input`, no start zone; after RESTART 0.00 for 4.5 s, then runs from the first W (real key) |
| 2 ITEM at the E press | PASS. No stick owned, real E between clock 3.16 and 3.57, split 3.24, the stick goes to the hand (`shots/w_all.jpg`). Equip, swap with the axe, put away, equip again: no split. These were the game's own calls (`Inventory.Equip`, `StashEquipedWeapon`), not keys. Removing sticks splits, as decided |
| 3 axe + lighter start state | PASS, `shots/c_all.jpg`, `y_all.jpg`, `y3.jpg`. Zone, axe, lighter checkpoints: Quick load, Full load, resume in place (also with a stick in the hand before), resume by Full load, replay from the wait. Splits stay at 0 before the zone and 1 after it, sampled every 0.5 s |
| 4 old spots | NOT STARTED. The two files load as timed spots |
| 5 zone row | HALF. A Kind click on a checkpoint's zone asks "Replace this zone?", Esc keeps, Enter replaces (`shots/l_all.jpg`): PASS. NOT DONE: Backspace on the start zone |
| 6 rows against the mocks | NOT JUDGED. Seen so far, in `shots/`: the Clock's "STARTS ON FIRST INPUT" stands at the right, in the mock small beside the name; the open Clock row cuts its event to "FIRST INPUT - ANY KEY, BUTTON OR MOVEMENT, N..." |

Limits of step 3: with the replay, the hands held axe and lighter before it as well (the stick I tried to equip at time scale 0 did not come up), so a watcher with other things in the hands was not tested. In the Quick load runs the axe and the lighter were already held. One Quick load run used a state without the lighter and does not count.

Not PASS or FAIL: the first replay try was refused with "a run is going, finish or abort it first".

PR 158 (6), (7) and the website sign-in: NOT STARTED.

## Loads of Slot 1
2 starts and loads (22153e96, then 589203dd) plus 2 Full loads of states: no crash.

## Real input
At 00:33:59 the coordinator gave real keys and clicks to tester-3; none sent from here since. Steps that need them, for the turn:
- PR 159 (4): the start key of the manual spot; opening the item row (USE ANY CHANGE).
- PR 159 (5): the zone editor and Backspace. PR 159 (6): opening the rows.
- PR 158 (6), (7): clicks on DELETE ONLINE and the list, unless the module's methods are called over the bridge.
- Sign-in: OPEN.
All pictures of the real-input steps show the click landed; no try was lost to the focus.

## How
- Tools, backup, release files: `C:\Users\user\AppData\Local\Temp\claude\s\033181667231\scratchpad` (`t\tools`, `bak`, `rel`, `ldata`). Copy them, change the path in `back.py`.
- **No real input:** put an empty file `NOINPUT` beside `h.py`: every key, click and focus change then stops the script. It is not there now.
- **First input over the bridge:** `axis Vertical 1 <seconds>` ends the wait and walks. `hold Vertical` does not.
- `item5.py <n>` puts the spot `zz-st.txt` on the n-th nearest stick and presses E (real). `al0.py` captures axe + lighter and writes `zzal` (Quick) and `zzalf` (Full); `al1.py` samples, `al2.py res|fin` resumes / finishes. A second `capture` of a name writes `<name>-2.fosave`.
- Old spots for (4): `check = item 57 >= +1`, `start = zone x y z r` / `start = manual`, `end = zone ...`; reload with `call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload`.
- Practice at 1920x1080 in `ui.py` coordinates: NEW SPOT HERE 1165,691; TIMED 1161,199; Clock 847,240; + Checkpoint 873,299 (rows closed); ITEM of checkpoint 1 1061,299; its item 1114,327. An open list takes the first click to close.
- The mock: copy `docs/mocks/T-0712-practice.html` to an empty folder, serve it on 127.0.0.1, `show('edit')`, `show('cpitem')`, `show('online')`.

## End
Stopped at the 250k context cap. Game and local site closed, `game` lock free. Plugins (hashes equal SHA256SUMS), updater, config folder and log are the released v0.24.491 state, compared file by file. My Slot 1 copy is out of `0\SinglePlayer`. Not put back: the game's own settings in the registry and the window size, as another tester's game was open.
