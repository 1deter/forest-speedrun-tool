# PC tester-2, 2026-12-22: results so far and the handover (second part, from 08:30 UTC)

Results: `t1081.md` (rebreather), `pr129.md` (preview hand, dock name, e2e), and T-1152 at c1dbc961 below. Stopped at the session's context cap.

## Unfinished queue, in this order
1. **PR 119 at 765a07b4** (T-1152; main v0.24.489 is in it). Deploy its Dev build. Coordinator's order:
   1. Step 3 first: `hide.py <n> surf RESPAWN row`, 0 frames with a live enemy. The probe's `Ew` already reads after `WaitForEndOfFrame`, as asked (the hiding runs again just before the cameras cull). At c1dbc961 it was 719 of 1799 frames.
   2. The cave creepy after a STAY DEAD replay against a plain STAY DEAD restart: 30 s each, `Ew Tag` / `Diff`, a player near it at the end. At c1dbc961 it moved 0.00 m for at least 14 s after the replay by the key; no plain control yet.
   3. Steps 2, 4, 5, 7, 8 and the sounds in 6 (PR body under T-1152). Tool hints: the earlier `run.md` of pc-2026-12-22x-tester2, item 1. The runner being hit (step 6, god mode off) is not run either.
   4. A short look that enemy copies still pose right in a replay (one shared pose routine now): `fall.py`, `fallc.py`, `bosswatch.py` made the last pictures. Then e2e.
2. **The skinny test**, **T-1055**, **T-1048**, **T-1017**: not started; steps in the earlier `run.md`, items 2 to 5.

## State left
- Game closed, lock game-2 free, `.forest-root` of checkout xenodochial-lewin-1fbb86 names the copy. The copy holds PR 129's Dev build (3a0cface). Spots and start states out (`setup.py on` puts them back, game closed), `RecordActors` false, uploads off. My test savestates are deleted; my runs are still in the copy's `runs`.
- Start: `git checkout --detach 765a07b4`, `scripts/deploy.ps1` (PowerShell tool), `setup.py on`, `mcp.py game action=launch`, `slot.py 4`, `ldr.py 145`, `hide.py 145 ...`.
- origin has no tag v0.24.489 (looked at 08:46 UTC), though main's version is 0.24.489. Not this thread's release.

---

# First part: PC tester-2, 2026-12-22 from 07:25 UTC: T-1152 at c1dbc961 (cave hides, surface FAILS), handover

Game copy 2, Slot 4, bridge and probe only, god mode on. Follows `pc-2026-12-22x-tester2/run.md` (branch claude/project-thread-1c5q8s), which has the longer tool notes. Stopped by the account's usage limit after three cases.

## T-1152 at c1dbc961
- **Cave (t17, 11 enemies), RESPAWN, WATCH as a TIMES row calls it: hiding PASSES.** 0 of 2225 replay frames had a live enemy's renderer on. Log: 11 hidden, 11 switched back on.
- **Cave, STAY DEAD, replay key: hiding PASSES.** 0 of 2557 frames. The key played the comparison run (the 7.07 s PB); it has recorded enemies (8 copies).
- Both: `Diff mid end` 0.00 m, so the freeze now holds; same 11 objects, all in the game's lists. Against a plain RESTART the still males are within 0.01 m. The creepy (1.63 and 9.55 m) and in the first case a baby (1.16 m) are not, but two plain RESTARTs differ by 9.75 and 10.68 m for the creepy, 0.57 m for the baby: no verdict on the 0.3 m rule for those two.
- **OPEN: the creepy after the STAY DEAD case.** It moved 0.00 m in the 8 s after the replay, then 0.00 m up to `stuck.py` and 0.00 m in 6 s more. After the RESPAWN case it moved 10.83 m in 8 s. No plain STAY DEAD RESTART was watched for the same time, so this is either its normal rest or a creepy left stuck. Check that first.
- **Surface (t16 surf, 5 enemies), RESPAWN, TIMES row: FAIL.** 719 of 1799 replay frames had live enemies shown, most at once 7 (`hide-frames-c1dbc961.txt`, last block). They are hidden at 0.530 s, shown from 0.560 s to 5.144 s, all while `EnemyKeeper.Restoring` is true, hidden for good from 5.152 s (one frame after Restoring ends). The object ids change (-71084 to -73828): the restore makes new enemies. Likely cause, not proved: the ones made or switched on during the restore are not caught by the hiding until the freeze.
- After the surface replay the 5 stayed the same objects; the creepy walked 18.1 m in 8 s, the rest up to 0.35 m. Their places against a plain RESTART: NOT COMPARED (`Diff plain2 end` pairs by name, and the names change with each spawn).
- In all three cases one frame about 1 s after the replay's end has fewer renderers on (0 of 8, 0 of 8, 4 of 5), next frame back. Cause not looked at; it may be the probe's own screenshot at that moment.
- `surf-replay.jpg` (start, 10 s, after the end) was made but NOT LOOKED AT. The cave montage was looked at: runner and copy shown, creepy visible after the end.
- NOT RUN: surface with STAY DEAD or the key, `away` (step 2), steps 4 to 8, god mode off (is the runner hit), sounds.

## Unfinished queue as of the first part (replaced by the one at the top)
1. T-1152: a plain STAY DEAD RESTART in the cave with `Ew Tag` / `Diff` over 15 s against the same after a replay (the open creepy); then the NOT RUN list. The surface needs a fix first.
2. T-1081, asked by the coordinator, not started. IL: full `PlayerInventory::UnequipItemAtSlot` with parameter names; full `HideAllEquiped` (Chest, Feet?); every caller that equips into Chest or reads / writes `UseRebreather` (what puts it on in water, does anything take it off on land). Live, rebreather owned and worn: read `Inventory._equipmentSlots`, `AmountOf(id, false)`, `Owns(id)`, `UseRebreather` on the stats' air object; call `Inventory.UnequipItemAtSlot Chest false true false`; read again, a shot before and after.
3. The skinny test, T-1055, T-1048, T-1017: not started, steps in the earlier run.md (items 2 to 5).

## Tools and state
- `C:\ForestCopies\t22\tools` (from t21, paths changed; checkout xenodochial-lewin-1fbb86 at c1dbc961), probe `t22\rprobe\R.cs`, number 140 built. New: `stuck.py <n>`.
- `python setup.py on`, `python mcp.py game action=launch`, `python slot.py 4`, `python ldr.py 140`, then `hide.py 140 cave|surf RESPAWN|"STAY DEAD" row|key [away s] [play s]`.
- Left: game closed, spots out, RecordActors false, uploads off, speedrun.com key empty, lock game-2 free. The copy still has c1dbc961's Dev build and is bound to this checkout (`.forest-root`).
