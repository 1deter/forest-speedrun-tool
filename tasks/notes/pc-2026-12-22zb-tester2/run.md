# PC tester-2, 2026-12-22 from 10:13 UTC

Game copy 2, Slot 4, bridge and probe only, no keyboard or mouse. Follows `pc-2026-12-22za-tester2`. Uploads off, speedrun.com key empty.

## Handover (stopped at the session's context cap)
Unfinished, in this order (new heads from the coordinator first):
1. **PR 119 at c8de7b84** (its Dev build is in the copy). Done: animals once, a fight once, the first frame. Not done:
   - a second animal recording (`hopf.py 213 na2 animals`) and fights in which the regular cannibals run and stop (`hopf.py 213 nf2 fight`; in nf1 the two males stood still), then `jump.py ../out <tag> 0`; a picture series of a slide;
   - the boss moving (`bossrun.py`, `bosswatch.py`), a thrown cannibal (`Sl Boom` did not throw one);
   - T-1172 whole: a quick load, a checkpoint load and a savestate load during a WATCH; the panel of a cave loaded during it;
   - the full e2e.
2. **Skinny test:** fresh launch, `slot.py 4`, then FIRST `call player GameObject.SendMessage NotInACave` (Slot 4 is saved in the lab; without it only cave enemies are there, which is what my one try got), then `skinny.py <n> cap,restore,full 543 -240 46` (`full` = a full load, new).

State: game closed, lock game-2 free, the copy's config put back from the start's backup, my spots and start states out, uploads off, speedrun.com key empty. My 2.530 s run at t16 surf is deleted, two recordings of this session (20.783, 19.570) are still in the copy's `runs`, and the savestates t33a, t33b, skin1. Saves backup: `C:\ForestCopies\saves-backup-t25-start`. Checkout elastic-mclaren-5cdc9e is unbound from the copy.
Tools: `C:\ForestCopies\t25\tools`, probe `t25\rprobe\R.cs` (last number 213). Copy the folder and change the paths (`mcp.py`, `t1017.py`, `push.sh`, the probe). `setup.py on` with the game closed; e2e leaves the game open. New: `jump.py`, `t1139.py`, `w133.py`, `st33.py`, probe class `Lv` (leaves a replay at a clock time), `Tr Relist` (the enemy list is read once, so no more 105 to 190 ms frames from it).

## PR 133 at c348000e (main 7c61619f already in it; both DLLs carry `c348000e`)
- **T-1139: PASS with one gap.** Three loads from the title (Slot 4), every frame logged (`ld-pr133.txt`, `t1139.py`).
  - 0.1 s and 3 s after the player exists, loading screen up: refused 6 of 6, "the game's loading screen is still up". Each load ended as normal (screen gone 13.4 to 14.7 s on the log's clock, player at the slot's place), and a RESTART after it worked, 3 of 3.
  - During the load from the title with the scene load running: refused (1 of 1).
  - **GAP: right after the slot is picked, NOT refused, 2 of 2.** The loading screen is up from f1229, `LevelLoadingOperation` is null until f1236 (0.36 s; 0.37 s and 0.18 s in the other loads). The slot's first frame takes 1.85 s, so a key pressed in that freeze would land here too (not tried with a key). The RESTART is accepted: "restoring its start state in place", then `with load failed: the title screen's load buttons were not found`, and **START STATE NOT RESTORED, teleported only** stands over the loading screen (`pr133-title-gap.jpg`). The load itself still ended as normal and the player was NOT teleported.
- **T-1140: PASS.** Start holds the axe; spear in hand, inventory open, WATCH: inventory closed, axe in the replay, spear 3 s after leaving. Log: `hands put back - the right hand emptied, Spear (equipped)`.
- **T-1141: PASS, both ways.** Start with rebreather and suit in the bag, neither worn. Rebreather put on, WATCH 3.4 s, left: on, UseRebreather True. In the sea after it: rebreather air 296.1, 3 s later 293.0, lung air 25 throughout. Reverse, start with the suit worn, taken off, WATCH, left: off, ColdArmor 0, model off (in the replay ColdArmor 1).
  - Only a log wording: `taken off: taken off, not worn at the capture: item 299`.
- **T-1142: PASS.** Left by a probe on the replay's clock (`RD<n>Lv Arm`). At 0.20 s twice: the start's own axe equip was logged AFTER the replay was off, the spear came 0.31 s after leaving and stayed for the 5 s watched. At 0.51 s: the same. 0.20 s is the first frame the probe saw, earlier was not possible.
- `pr133-hands-worn.jpg`: spear | inventory | replay | after (1140); rebreather on | after | in the sea; suit after.
- **e2e --smoke: PASS, 2 of 2** (slot, config values and git unchanged).

## T-1017: the start dialog cannot be skipped by arguments
`t1017.py`, 9 s each: no arguments, `-screen-width 1920 -screen-height 1080 -screen-fullscreen 0`, and the same with `-popupwindow`. **'TheForest Configuration' came every time, at 3.1 to 3.2 s**, and stayed. BepInEx's log was not written while it was open, so the plugin is not running yet and cannot press Play itself.

## T-1048 on c348000e: PASS, a new best is saved at the finish
`t1048.py`, t16 surf, no new start. The log's finish line and the .run file (20261222_102443_2.530.run) are both there at once; 0.1 s after the finish the reference is 2.530 (was 12.583), the list 17 (was 16), status NEW BEST. TIMES shows it as the best and WATCH plays it (00:02.530).
- Seen beside it: in that WATCH of the new best the splits box says "VS PB ... END 12.58", the OLD best. The result card says "VS PREVIOUS PB" for the same number.

## T-1055: the game's sounds, measured (no ear heard them)
`FMOD_StudioSystem.PlayOneShot(path, player's place)` plays them. Length | loudest rms:
- `event:/ui/ingame/ui_upgrade_success` 0.80 s | 0.074: short, my pick for checkpoint and finish.
- `event:/ui/ingame/ui_complete` 3.33 s | 0.361, most of it in the first 0.7 s: my pick for a new best.
- `event:/ui/ingame/ui_find_body` 3.19 s | 0.328. `event:/ui/ingame/ui_remove` 2.54 s | 0.082. `event:/ui/ingame/pencil_tick` 1.14 s | 0.011 (one reading only).
- Played, loudness not measured (the meter gave nothing): `pencil_write` 1.25 s, `event:/items/coins` 0.76 s, `notebook_pageturn` 1.70 s, `event:/player/actions/pick_up` 1.19 s. `event:/ui/menu/menu_select` does not exist.

## PR 119 at c8de7b84 (main in; ForestOverlay.dll carries `c8de7b84`), new recordings, uneven frames made on purpose
One frame of about 26 ms a second and one of about 47 ms every 3.3 s, the rest 4 to 8 ms. `jump.py`: the copy's step over 33 ms against the live one's mean speed there; a jump = off by over 0.2 m. `hop.py` (frame by frame) misses most of it now, since a jump is spread over 4 to 5 frames.
1. **Deer and rabbits: still FAIL at slow frames, better than before.** At the 48 ms frame (3.02 s) three of four: deer 1.03 m, rabbits 0.87 and 0.81 m. The copy nearly stands for 55 ms (4 to 5 m/s, live 17), then goes 50 to 60 m/s for 30 ms (`na1-deer-3.02s.txt`). At 26 to 28 ms frames 0.24 to 0.43 m. With no slow frame 0.22 to 0.28 m at 9 to 18 m/s (live itself up to 0.13). The old head, whose recordings had frames of 140 to 190 ms, had 1.0 to 1.07 m and an error up to 2.7 m (now 0.66).
   - Lead, NOT proved: the deer's key at 3.023 s has the place of the frame BEFORE (x 634.867; live 634.384 at 3.023, about 634.92 at 2.975), so there the read was early after all; the next key (3.058 s) is about 25 ms ahead of the live Animator. The recorder reads the root, my log the Animator's object: whether the two differ on an animal was not looked at.
2. **Cannibals, one recording: no jump.** Creepy moving 41 % of the time, up to 0.26 m apart, one female running 16 %; the same slow frames. The old head's two had 0.32 to 0.83 m. The two males stood still, so sudden stops of a running male are NOT CHECKED, nor pictures.
3. Boss, thrown cannibal: NOT CHECKED.
4. **First frame: PASS, 3 of 3 replays.** Two frames at 0.000 (the second one 100 to 178 ms long), then 0.013 to 0.015: nothing skipped.
5. T-1172 and the full e2e: NOT RUN.
