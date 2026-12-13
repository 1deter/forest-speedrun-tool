# Confirmed in game

What has been confirmed in game, by version and by whom (moved out of CLAUDE.md, 2026-09-26). Add a few words per confirmation at the end.

Confirmed by the author: game-input block and freecam hold (v0.17.0), pitch
kept across teleport / window close (v0.17.1), every endgame split incl.
vault / gold door / red elevator (v0.18.x), quick-load and practice revive
(v0.19.2), cave teleport both ways (v0.19.1), Inventory tab item names
(v0.19.4), savestates in a cave in Creative (v0.20.1), quick-load without
the menu (v0.21.0), the self-updater end to end, segment start states on F7
both ways (v0.21.1); death at a start-state spot with practice mode off
restores it; a restore out of a cave sets the surface state; Go only
teleports and Restart restores; cross-save restores in place give **one
player and one inventory**; the ESC menu keeps its cursor when the window
closes over it; the fall revive has no stagger and **jump comes back at
once** (v0.22.6, author); text wraps and sits under its buttons; the
v0.23.0 census ran after every load without trouble (0.4-0.8 s); **the
load leak fixed** (v0.23.3-0.23.5: threads flat, heap flat, loads ~5 s;
building, chopping and killing across reloads fine); the menu route (exit
to title -> Continue) flat too, 10 trips (v0.23.7).

Confirmed by runners / the author on 2026-09-24 (v0.22.0-v0.24.30): the
retire warning on a new start state, the Practice list (unsaved reminder,
never sticks, "Save (n)"), no blood / no stagger, auto-restart (the flash
display to be improved), cannibals rebuilt as captured after a Quick load
(surface) and a Full load, cave panels healed and straightened, the
lighter, the book page, no landing damage / stagger after a mid-air
restore, checkpoints in order (keycard), Megan's cutscene fast-forward
after a Full load (held until she exists, player frozen, the spear back),
the endgame area and the lab floor after a Full load, the red elevator put
back by a Full load, pickups taken before a capture removed after a Full
load (surface), the Updates tab's "downloaded - restart to install";
the smash and swing cut on a reset, next swing at once (bridge,
v0.24.32-0.24.34); Megan after a Quick load - taken before, during or
after her transformation, babies and body cleared, the cutscene replayed
and fast-forwarded (bridge + author, v0.24.35), also straight after a
load from the title screen (v0.24.37); the fast-forwarded cutscene's
sounds put in step (log: `music_transformation` moved to 41.7 s; author:
"sounded perfect", v0.24.36); spears thrown since the capture removed
(v0.24.36); the red elevator after a Quick load (car back and ridable,
the hallway as at capture - `ElevatorKeeper`, `AreaKeeper`), a Go out of
the endgame after the ride (vault door cave and Sahara outside normal),
held axe / lighter usable after a Full load (v0.24.40-0.24.43, author
with the bridge; game-notes *The red elevator and the endgame areas*);
the survival book closed by a Quick load (v0.24.44, bridge); the
captured cannibals back at once after a Full load (v0.24.45, bridge);
the lighter kept through a Full load restart with swings (v0.24.46,
bridge, scripted swings); the swing / smash cut on a reset
(sxczurass, QA 1-5: Quick and Full load); a blueprint put away / brought back on Quick load,
Full load and F7 (v0.24.47, bridge); skinny families placed after a
Full load (v0.24.48, bridge); cave cannibals put back after Quick and
Full load, babies not doubled (v0.24.49-50, bridge, cave 6); cave 5's
coins / cash taken before a capture gone after a Full load, nothing
else removed, and back / gone as captured after a Quick load (v0.24.54,
bridge); every tab drawn in game, the Inventory tab filled on first open,
"What's new in v0.24.56 (installed)" in the Updates tab, the QA tab's
Mark / result / report zip (v0.24.56, bridge tab sweep: `OpenMyTab` on
each `_modules[i]` + `shot`); `capture` / `tp` refused at the title
screen (v0.24.59, `PlayerRef.AtTitleScreen`) and the notice drawn
over the main window (v0.24.59-60, bridge); trees chopped / half-chopped
since a capture regrown by a Quick load, their logs removed, bushes and
saplings cut after it back and their sticks removed, ones cut before it
left cut; a teleport from the lab to the surface clears the endgame
lighting (v0.24.61-62, bridge); no false "Axe Plane" pickups after Quick
loads (v0.24.63), a restore mid red-elevator ride keeps the car and
player down and the ride works again (v0.24.64), bushes cut at capture
stay cut after a Full load, also for a capture taken after restores
(v0.24.65-66), the plane axe taken before a capture not back after a
Quick load (v0.24.68) - all bridge. v0.24.129 (bridge): the post-restore
"can't carry any more" message hidden inside a restore, still shown
12 s after one; a hand-locked restore logs `hands still busy after 2 s`. v0.24.130-132
(bridge): passengers found / missing by seat, sorted; nature guide page
names from the book; no repeating title-screen Slow ticks. v0.24.133
(bridge): 43 nature guide entries named as printed in the book. maks: Quick load restarts in the
red elevator "tested and working" (v0.24.64 retest, 2026-09-26).
Bridge, v0.24.79-82: savestates 1.6 s and 4.6 s into the red elevator's
keycard cutscene, Quick / Full load / F7 / F7 mid-ride - ride replayed,
landed on the captured time, player free at the overlook; the vault
door (after a real trigger crossing; red corridor loaded after a Full
load) and the gold door the same, Quick and Full load.

Confirmed 2026-09-25/26 (bridge, the author's clicks where noted):
maks's vanished window was hide-all UI (author); sticks around a
pooled tree back as captured after a live Quick load, a later spawn and
a Full load (v0.24.70); Export 315 KB with all sections, Import of a new
id and a Replace (author's clicks), an imported start state restoring
under an id with `/` (v0.24.71); a community pack downloaded, not
re-downloaded, restarted from, and removed with its start state; the
demo pack fetched from GitHub at startup (v0.24.72, v0.24.76); a
title-screen restore refused (v0.24.73); new spots get `s-` ids and the
editor has no Id field (v0.24.74); a 45-degree box drawn diagonal
(v0.24.75); both coordinate fields drawn, no overlap (v0.24.77). The
author (2026-09-26): a Community entry's read-only view and its
Duplicate, typing into coordinate fields, the Import list's wrapped
rows - "all 3 seem fine"; letters refused in a coordinate box (v0.24.78),
no trailing spaces and no unsaved marker for them (v0.24.83) - author.
A custom wall blueprint brought back by a Quick load after a wall was
placed shows only its own icons (v0.24.84, bridge, maks's start state).
A Quick load in the red elevator car with the endgame unloaded loads it
first and keeps the player in the car (v0.24.85, bridge).
A reset 0.5-0.7 s into opening the book leaves the pitch free (v0.24.91,
bridge); the performance patches cut idle garbage to 216 KB/s with no
visible change, a cave entry runs one asset sweep (v0.24.92-94, bridge).
The endgame loaded in the background by a Full load and by a Quick load
that needs it - no frame over 100 ms, trigger / HUD / anim prefabs as
after the game's load, the red elevator rides after it (v0.24.99); a
teleport mid-ride stops the ride and the vault door cave stays whole
(v0.24.100) - both bridge, on the released builds. On a runner's machine
too (Cheesecake, v0.24.116, QA list item 2): two Quick loads of a
post-vault-door start state loaded the endgame in the background in
2.8 / 3.3 s (longest frame 25 ms), areas the same as at capture, nothing
missing; held ~4-5 s, camera free. The God mode toggle
keeps `Cheats.GodMode` on (re-set within a second when cleared), and
unticking clears it only when the toggle set it (v0.24.101, bridge).
With toggle crouch, Quick and Full loads put back the captured stance
both ways - crouched -> standing capture stands, standing -> crouched
capture crouches (v0.24.102, bridge, released build). The QA tab's note
box wraps a 234-character note over lines, and Write report puts it in
report.txt without a Mark (v0.24.103, bridge; the per-item boxes use the
same helper - the bridge cannot write an array element to test one).
v0.24.106 (bridge): no Savestates tab; Debug views ends with its toggles and
the Memory section; Deaths has no Clear blood button; `restore` still
works. A savestate taken on the cave 4 rope puts the player back on it - Quick
load from the surface and from inside the cave, Full load - no launch;
`tp` lets go of a climb (v0.24.104-105, bridge, released builds; maks's
own file reproduced the ~48 m/s launch first).

A Go / `tp` to the vault entrance keeps or sets the endgame flag, and the
door then loads the endgame; the surface and behind the `LoadEndgame` box
still clear it (v0.24.112, bridge, released build).

`Frame (30 s):` lines and `FrameTimer.Snapshot` report waiting / scripts /
each camera (v0.24.114-115, bridge). The two camera patches act and let go
live, 5.11 -> 4.5 ms/frame on the surface, and the endgame plane screen
shows the same picture rendered on demand (v0.24.116, bridge, released
build).
Sun shadows every second frame (`SunShadowsEveryOtherFrame`, v0.24.125):
no visible difference in play (author, 2026-09-26); 0.66 -> 0.32 ms a
frame (bridge). Caves: no grass bending (v0.24.128): off in the cave,
back on in the frame you leave, no hitch at the entry (bridge).

Logs in the inventory (v0.24.134-135, bridge, released builds): arm logs
move to the store on switching on, a real `PickUp.Collect` stores one, the
cap refuses with a notice, the axe equips with a full store (only with the axe already in hand or `Equip` compiled after the switch-on; fixed by T-0431),
`RemoveItem(78)` takes from the store, off puts 2 back in the arms and
drops the rest, Quick and Full load give back the captured count.

Logs in the inventory, real pickup after T-0431 (v0.24.364, T-0433, bridge 2026-10-19): FakeDrop 78 spawns a log pickup, `PickUp.Collect` stores it (stack PickUp.MainEffect -> AddItemNF -> Lift; 'stored 0 -> 1' ... '4 -> 5', HUD 2 / 5 and 5 / 5); at the cap 'stored full at 5, refused', notice 'Logs: the inventory holds 5 - full', the log stays on the ground (shot t0433-cap).

Freecam with the game's lighting (v0.24.136, bridge, released build):
the flown view keeps fog, shadows and post-processing (screenshots on /
flown / outside / off); `PlayerCamLocation.PlayerLoc` and the Grabber
stay at the player; off puts the camera's local pose, its 6 children and
both paused scripts back. WASD / mouse flying not driven by hand yet.

Cross-save restore keeps the inventory views (v0.24.137, bridge,
released build, Ruben's Megan-fight start state in Slot 2): `deleted 0`,
`kept 54 inventory view object(s)`, no duplicate views; the inventory
opens and closes (our close and the game's toggle), timeScale back to 1.

Death reload out of the Megan fight without the crash (v0.24.140: the
controller's Update skipped in the exact state that crashed v0.24.139,
reload carried on; earlier, v0.24.139,
bridge, released build, the author's switches, Ruben's `ruben-megan`
state in Slot 2): two BossWake reloads (one the author's own death) load
and play on; forcing the controller's camera to be drawn last (every
other camera off) puts the scene grass camera back - by the tick guard,
and with that blinded by the Update prefix (`its Update skipped once`) -
and a forced texture rebuild then runs safely.

- **Death reload freeze out of the Megan fight gone (v0.24.142-143,
  bridge, 2026-09-27, Slot 2 + `ruben-megan`):** graph updates after a
  Quick load 0.3-0.6 s (were one 16-60 s update), a repeat Quick load
  0.65 s (was 31.5 s), `Death (BossWake)` reload waits 116 ms in
  `AstarPath.OnDestroy` (was 28.6 s), no crash.
- **Mid-fight Megan Quick load leaves one Megan (v0.24.144, bridge,
  2026-09-27, Slot 2 + `ruben-megan`):** boss moved 116 m from her seat,
  then a Quick load: `removed girlMutant(Clone), girlSpawnGo`, one
  `girlMutant(Clone)` at the seat, transformation replayed (v0.24.143
  left two).
- **Endgame load trigger crossed outside the vault door's cutscene is the
  game's own load (v0.24.145, bridge, 2026-09-27, Slot 2):** `Performance:
  endgame load in play outside a cutscene ... no hold`, one 4610 ms frame,
  the player not pinned (maks was held for the whole load before).
- **Splits table (v0.24.146-147, bridge, 2026-09-27, Slot 2, `s-splitstest01`):**
  two teleport runs then a third mid-segment: panel + Runs tab showed PB
  splits, +0.50 on the first split, a live +5.04 on the current row, sum
  of best 7.11 and best possible 13.15 (all hand-checked); attempts saved
  with `2 split time(s) saved, runner 'deter' (r-...)`; the tab scrolls
  with the options open (v0.24.147).
- **Splits follow-ups (v0.24.149-151, bridge, 2026-09-27):** column titles
  on the panel, background opacity (30% shown), one runner field
  pre-filled `deter`, the finished run kept through an auto-restart
  (-1.11 gold / -0.52 / -0.53 still shown after it), times at 3 decimals.
  Dragging the panel: works (author, v0.24.151, windowed; log `Splits
  panel moved to (1066, 0)`); the left edge fixed in v0.24.152 and confirmed
  by the author (flush, no jump).
- **Run uploads (v0.24.153)**, over the bridge against a local copy of the
  site: first upload registers (`Upload: registered on ... as 'deter'`),
  "Upload this spot's saved runs" sent 6, a finished run uploaded by
  itself, and with the site down it waited ("retrying in 30 s") and was
  sent when the site came back.
- **Other runners' PBs as comparisons (v0.24.155)**, over the bridge
  against a local site with a fake second runner: `Site board ...: 1
  runner(s), 1 to compare with.`, the pick fetched their run (`Site run 1
  (...): 52 samples`), table titled "vs" them with split deltas, live HUD
  delta and ghost in a run, own sum of best / attempts unchanged, the
  cycle key Runner -> Best -> ... -> Runner.
- **v0.24.161 item track hooks** (bridge, 2026-09-27, Slot 2): `Run item
  track: 9 inventory methods watched.`; `ItemCounter.Version` 6 -> 8 on
  `AddItem`, -> 10 on `RemoveItem`, unchanged over 3 s idle. (v0.24.160's
  fixed channels had read 3 sodas as 3 the same way.) Not seen yet: the
  `i|` lines of a real finished run - the site's Carrying row was checked
  with a hand-made track on the local site.
- **v0.24.177 building removals by place** (bridge, 2026-10-01, Slot 2,
  installed through the updater): three removals at once, two 50 m apart
  and one 780 m away -> 2 graph updates (40 x 31 m and the lone one),
  done in 0.3 s; on v0.24.176 two of them made one 500 x 600 m update of
  6.8 s.
- **Site: another build's world files refused** (19b319b, 2026-10-01):
  live `?v=<other>` -> 404 `no-store`; local end-to-end: a page holding
  build A, `world.json` re-uploaded as B -> 44 refused, re-read, started
  over, Cave 6 drawn from B's files.
- **Map polish, the game items (bridge + headless, 2026-10-01, v0.24.180-
  181):** a lake's `LakeFake` switch follows its `LOD_GroupToggle`
  distance (raised: the real lake within a second, back: the stand-in);
  test tiles 10_2 / 11_2 without the black patch, 8_8 with the sinkhole's
  floor; the full recapture's 25 progress lines all `weather Idle / rain
  None, overcast 0.1` (v0.24.179's hold); the red-edge scan has 13_12 at
  the top of the old set (+8.6), gone from the new; the yacht dump 198
  parts, its 3D look against a game `shot` from the same camera; the 3D
  sinkhole open on the local and live site. Not yet seen by the author.
- **3D world caves (site, 86a9d87, 2026-10-01)** - the author on the live
  site: "looks good now" - cave pieces at their placeholder's scale and the
  underground cutaway. Still open: a couple of models missing and the cave
  floor (CLAUDE.md *Pick up here*).
- **Autosplitter events + `.lss` comparisons (v0.24.184-185, bridge,
  2026-10-01)** - cave enter / exit (cave-to-cave too), passenger count,
  clothing ("Bathrobe" named from the game's database), `moving` fired;
  teleports leave `_currentCave` alone (no fake cave splits). The author's
  Coop Any% `.lss` matched 4/4 by name; a run started on `moving` split on
  Cave 6 enter / exit with deltas against the file's PB. Not seen:
  `hold-interact` from a real hold; the author's eyes on the UI.

Checked over the bridge on 2026-10-01 night (v0.24.186-189, not yet by a
runner): the one-click LiveSplit import with the author's own `.lss`
(4 rows named and matched, velocity start, cave 6 enter / exit and a
rebreather pickup split, F12 finish, its PB picked as the comparison);
a velocity-start spot stays armed after a restart from a cave; a Quick
load un-ticks a nature guide entry found since the capture (its mark
back and hidden) and ticks one the capture had; the book's to-do tasks
set up again after a Quick load (GOs, status callback); a capture with
the book open restores with the axe and the lit lighter in the hands.

Checked over the bridge 2026-10-01 night (v0.24.190-193): an imported
runner's faster run is offered as "another runner (file)" and races in the
table while own attempts / sum of best leave it out; the 3D world's four
kind switches each hide their kind (local + live headless); spot pages'
link-preview tags live; a Quick load with the capture's items in hand
keeps the lighter lit (and a different hand still re-equips); practice
mode and run lines kept across a game restart; a Go to a spot with
`cave = cave06` sets the game's current cave, streams only Cave 6's
props (16 scenes before) and fires no cave event.

**2026-10-02, bridge (v0.24.201-202, Slot 1 Creative, rides built over
the bridge and entered by calls):** a capture on a zipline restores on
the line at the captured spot at its speed (21 m/s), Quick and Full
load; pushing a sled - back pushing it at its place, also from a
v0.24.200 capture whose sled had gone to the world origin; a capture in
flight keeps gliding, and its restore is back in the air gliding at the
captured velocity; a cliff climb with the climbing axe is back on the
cliff. The restore deletes a glider dropped since (not in the save).

**2026-10-02, bridge (v0.24.203, Slot 1 Creative, the Quick load audit's
last three cases):** blueprints placed, part-filled and built since the
capture are deleted and a blueprint finished since comes back (dump diff
clean); a blueprint given logs / sticks since is rebuilt from the save -
drawn as captured, build HUD 6 / 6 / 6 as a Full load gives, dump diff
clean; a drifted HUD tally is recounted (`item 57 0 -> 6`). A capture
with the inventory open and items on the crafting cog closes it first
(1.2 s, was 121 s), the items back in the inventory; a Quick load and a
Full load started with the inventory open (items on the cog) close it
and give back the captured counts, timeScale 1.

Confirmed over the bridge 2026-10-02 (v0.24.204-205): the splits table's
PB chance (no PB, Congrats, "< 0.01%", ~50 / 25 / 16.7% as computed by hand
from the pool) and total playtime (live while running) lines, panel and
Runs tab; unfinished runs written to unfinished.txt on abort / re-arm.

Confirmed over the bridge 2026-10-02 (v0.24.206-209): run mode - a Normal
and a Creative new game each start an attempt (log + HUD "RUN MODE -
attempt 1"); Go and F7 refused (the player did not move); god mode switched
on in Deaths stays off (Cheats.GodMode False) and comes back after End run
mode; F2 refused in play, opens over the pause menu and closes with it;
experimental perf patches suspended; the title screen ends the attempt as a
reset; loading Slot 1 ends run mode; the report file and Runs tab findings
(Steam build recognised, no other mods, BepInEx's patches not counted).

Confirmed over the bridge 2026-10-02 (v0.24.211-213): a start state from
the title screen (the menu's load, in game after 11 s, slot 1); Normal ->
Creative (GameSetup.Game Creative, GodMode / InfiniteEnergy / NoSurvival
on) and back (all off); a capture writes `basedifficulty`; a run spot's
Restart from the title screen starts attempt 1 (report names the spot),
another spot's Restart refused, the run spot's Restart = reset to attempt
2, End run mode unlocks.

Confirmed over the bridge 2026-10-02 (v0.24.216, live site): run mode codes
and receipts - Start run mode by hand in Slot 1 got the site's start code
after 142 ms; the code drawn top centre, changing each second, and still
drawn with the overlay hidden (F5); the checkpoint at step 61 taken; End run
mode sent the log, judged red for the bridge flag only (nonce + checkpoint
matched); `GET /api/attempts/<id>`, `/log` and `/code/<code>` (lower case
typed) answer; the Runs tab lists it with Copy link; the owner's DELETE
removes it. Not seen: a green attempt (needs the bridge off), a finished
timed run ending an attempt, an offline attempt sent later.

Confirmed 2026-10-02 (v0.24.217, local site + bridge): the attempt page (`/attempt/<id>`) for green / amber / red attempts, the check-a-code box (a real code found, a wrong one explained), the report's findings judged (another mod red, allowed on /admin/allowed -> allowed, taken off -> red), phone width without sideways scroll; `RunIntegrity.WriteTypeHashes` gives the same 3,682 type hashes twice and after a restart (289 ms, main thread); a clean install hashes no types at startup; a synthetic changed-game report is named by area with the parts behind the fold. Not seen by the author yet.

Confirmed 2026-10-02 (v0.24.218, bridge + local site): run categories - the first speedrun.com sync (24 drafts, one per category x difficulty), /admin's Categories tab (edit, save as a new version, published to `/api/categories.txt`); the plugin's startup fetch from the live site ("no published categories yet") and from the local one (2), Start run mode under a picked category: an allowed feature unlocked (`Locks godmode` false) while Go stays refused, a forced one on with the runner's own setting off (Manhunt: logs in the inventory + fast building, ON NOW on the HUD, off again after End run mode), no code on screen without anti-splice; the attempt page names the category version, its unlocked features, "set up as Manhunt asks", the forced features, and does not judge the recording's timing. Not seen: a run spot naming a category (no community run spot yet), a category with a locked Reload save on death, a difficulty mismatch in game (tested on the site only), the author's eyes on any of it.

Confirmed 2026-10-02 (v0.24.220, bridge + local site): category values and the automatic refresh - Manhunt saved on /admin with log cap 8, Rock 50, Stick 30 and an unknown item; in a run started by hand the HUD read `Logs 0 / 8`, the game's `GetMaxAmountOf` gave 60 / 30 (after v4), the Inventory tab showed the category's numbers greyed and "Not in the game's item list, so not capped: NotAnItem"; a second check answered 304 ("no change"); v4 published mid-run reached the game by the 2-minute check ("Changed: Manhunt v4 - from the next attempt") while the attempt kept v3; End run mode put the runner's own back (caps off, Rock 5, log cap 5), the next attempt ran v4. The live site sends the ETag and answers 304. Not seen: a run spot's start fetching first, the author's eyes on it.

Confirmed 2026-10-02 (site only, local site): /admin's item caps picker - hints from the game's 231 items (prefix first; listed items and Log left out), Enter / click add at the game's cap, cap edited, Remove, an old unknown name tagged "not a game item", Save wrote `cap Rock = 75` etc. as v5; no sideways scroll at 375 px. Live `items.json` served. Not seen by the author.

Confirmed 2026-10-02 (site, the author on the live site): the 2D map smooth at max zoom - the relief drawn only on screen (`reliefPart`; it was ~700,000 px wide at 200 px/m), one draw per frame (`draw()` asks, `drawNow()` draws), bilinear when enlarging, zoom out capped at the world x 1.5.

Confirmed 2026-10-02 (site, the author on the live site: "seems to work well"): the 3D world's far copies (build 1790961787) - each instance drawn with the lightest copy under a pixel of error at its distance; seen on a MacBook and an iPhone 13 mini (author, 2026-10-02).

Confirmed 2026-10-02 (site, the author on the live site, Follow in a cave): the 3D view's view-cone culling - "it's fine"; the wall over the right of the view was the Follow camera inside the cave rock, not culling.

Confirmed 2026-10-03 (site, the author on the live site): the photo map's lakes (BigLake_v2, the inland basins, the sinkhole's pool - "looks good now"); the 3D view's middle lake as surface water ("seems fine"); the south mountains' textures and the overlook / boss room no longer black; caves on the 2D map ("a little bit hard to read but it's fine"); Follow's camera kept out of cave rock ("works great now"); ground-level and per-instance culling (nothing odd seen); the long N-S snow shadow gone in the v0.24.222 recapture.

Confirmed 2026-10-03 (game, bridge, v0.24.230): fall damage cancel detection - an 82 m drop onto the ground silent (judged at 55 m/s), a drop into the big lake silent (swimming), a steep terrain slope silent (the game holds the player at ~3 m/s), the cancel's state faked (`prevVelocity` zeroed through an 82 m fall) reported with 55 m/s, judged 0, 100 damage; installed through the in-game updater.
Confirmed 2026-10-03 (game, bridge, v0.24.229): cave state force load detection - three normal Cave 1 entries silent (let go 12.6 m under the terrain), an entry cut short reported (let go at the mouth 1.9 m above, in cave state); every crawl / swim entrance's normal let-go is 7.5 m or more under the terrain.

Confirmed 2026-10-04 (game, the author by hand): the trap boost - the large swinging rock trap's knockback stacks in the pause menu like a bomb's (game-notes *Speedrun tech*); "cool i guess but longer to build and less versatile than a small bomb trap".

Confirmed 2026-10-03 (the author, live): the game-knowledge bot (`bot/`) runs on the VPS (`forest-bot` container, deployed by CI) and answers in the QA server - mentions and `/ask` work after v1daab00's fixes; first answers through Gemini 3.8 Flash were correct and sourced (bomb boost fps, max fall speed); the decompiled code (3,668 files) and the embedding model loaded there.

Confirmed 2026-10-04 (game, bridge, v0.24.235-236 installed through the in-game updater; not seen by the author): the info box settings (Settings -> Info box (HUD): compact "FO v0.24.236" and short values, text size 24 with the box grown to fit and nothing clipped, title line off, Reset the info box back to defaults); polygon zones (a `poly` checkpoint read from the file, the editor's p1-p5 rows with Here / x, Add point here and x recentre the zone, the prism drawn with the window closed and during a run); zone display during a run (All draws 2 zones, Next only 1, Off none); quitting to the title mid-run ("Run aborted: the game went back to the title screen. Kept as an unfinished attempt." on screen, `aborted - left the level` + `unfinished after` log lines, `runs/<id>/unfinished.txt` written); the Runs tab's dates (each attempt, the PB and every gold); a capture over a start state asks "Sure?" and names the one it replaces; Deaths' "When I die" (each of the five choices with its own description and Next death line; a death on Automatic restarted the spot with a start state - `Death (Capture, Automatic)`; on Revive at the current spot health came back and nothing was restored - `Death (Capture, ReviveAtSpot)`); weather in savestates (a Quick load of a clear capture during rain: `weather: Idle ... put back (was Raining (Heavy) ...)`, State Idle; a Full load of a rainy capture: `Savestate after the load: weather: Raining (Heavy) ... put back`, State Raining / Heavy). Shots `v236-*` in the bridge folder.

Confirmed 2026-10-04 (game, bridge, v0.24.237-241 installed through the in-game updater; not seen by the author): the results panel after a timed run (first run "NEW PB", the second's delta, segment and lost time, best possible, PB chance, attempts, playtime; `Results panel:` lines; in run mode also the attempt, its last code, report and receipt state); event checkpoints `tree-cut` (TreeHealth.Hit), `used` (a soda eaten, `Game event: used (Soda)` - one checkpoint, not two), `slept` (Stats.GoToSleep), each moving the run on once; a tp into the vault entrance (endgame flag set) and back out fired no `endgame-area-enter` / `-leave`; checkpoint states (Capture at checkpoints: `.cp1` / `.cp2` written, ~295 ms of frame work each; Restart from checkpoint 2 -> "resumed from checkpoint 2/2" at its clock, from checkpoint 1 too); Reload the save in place (a death at the vault door, save and player both in the endgame: `reloaded in place in 0.86 s`; a death on the surface: `in place cannot apply: the save is in the endgame and you are not` and the game's own load); a surface capture after a tp out of the lab restored with no endgame loading, Quick and Full (Full 5.9 s, `endgame no`); `tp 428 78 -4 90` faces 90 (player and camera); the trajectory preview (a fall from 115 m: predicted landing 0.0 m off, a running jump 0.1 m, the HUD's Flight line); TAS record and replay (651 frames with Run / Vertical / Jump, replay max drift 0.22 m, 0.00 m at the end, 1.896 vs 1.832 s); run mode timing a run spot's Restart with F9 off (`timed by run mode (practice mode is off)`), the audit's event lines (items, tree, used) in the attempt log. Shots `v241-*` in the bridge folder.

Confirmed 2026-10-04 (game, bridge, v0.24.242 installed through the in-game updater; not seen by the author): replay buildings and markers. A timed practice run in Creative recorded `b|placed|LeafShelter` (book -> `CreateBuilding` -> `press Build`; the Trigger-child test held) and `b|built|LeafShelter` (holding Build on it) with the same place, rotation (6.4, 0.6, 10.4) and box (6.1 x 5.7 x 8.4, centre -0.5 / 0.4 / -0.9) as the finished `LeafHutBuilt(Clone)` (same transform; its LOD mesh 6.0 x 5.4 x 8.4); a Shelter blueprint cancelled (`CancelPlace`) left no `b|` or `Replay:` line; `e|` lines for built, crafted (StickUpgraded via the crafting cog), used (Soda) and pause-open / pause-close ("open 2.5 s"); one `Replay:` line per structure. On the next run the comparison drew the placed box from 8 s and the finished one later, markers with labels, the end state while idle; Runs tab "Replay shows: buildings / interaction markers" each switch the drawing off and on, and "Comparison run: 5 interactions, 2 buildings". Seen, not fixed: every replay line draws pure white in game (day and night; the run lines' centres too - the colour shows only in the bloom), so blueprint vs finished and the group colours cannot be told apart; labels of interactions done in one spot print over each other. Shots `bw-*` in the bridge folder.

Confirmed 2026-10-04 (game, bridge, v0.24.244 installed through the in-game updater; not seen by the author): **idle garbage fixed (v0.24.244)** - window closed, standing still on Slot 1: five 30 s `Perf` lines in a row read `overlay +4.8 / 4.8 / 5.3 / 5.7 / 5.7 KB/s`, `GC x0`, heap +54-60 KB/s (before: ~150 KB/s), the `(most: ...)` list names `collectibles ~2.1`, `runinfo ~2.0-2.5` (+ `practicerun 0.3`, `runmode 0.1` once); no `Slow tick` in the idle stretch. During a timed run / replay camera with bridge commands the overlay read +67 to +233 KB/s (`practicerun` 12-119, `bridge` 51-110, `GC x1` once): the replay and run paths still allocate - not looked into. **Ghost figure (v0.24.243)**: with a comparison run the ghost is a white wire figure (head sphere, capsule body, arm ticks, legs), drawn at the comparison's position for the run time (checked at run 2.0 s and 3.3 s against the first run's tp points); the ghost look setting read `Figure`. **Replay camera (v0.24.243)**: `ToggleReplayCamera` is refused while a run is going ("A run is going - finish or abort it first.") and with auto-restart on a finished run re-arms and starts at once; with the run Armed it logs `Replay camera: on - ... 5.11 s, 140 look sample(s), 141 position(s), view chase`, shows the controls notice and the HUD line `Replay chase 00:01.965 / 00:05.110 x1`; chase = the camera behind the figure (through foliage here), `FirstPerson` = the run's own look through the zone shells, `Trajectory` = the figure with head and arms from outside; it plays to the end ("end - Space plays again"); toggled off the camera was back at the player (camera 1.96 m above the player, hands and held lighter / axe visible), log `Replay camera: off - turned off`. Shots `ghost-c`, `replay-chase5`, `replay-fp`, `replay-traj`, `replay-off` in the bridge folder.

Confirmed 2026-10-04 (game, bridge, v0.24.245 installed through the in-game updater; not seen by the author): the Map tab. First open logged `Map: relief made and cached as relief-3500x3500-1024.png in 0.35 s`; after a game restart `Map: relief read from relief-3500x3500-1024.png in 0.09 s` (the cache works). The tab shows the shaded island relief (water, sand, snow), the category legend, 17 spots (7 underground triangles, squares, hollow community ones), the white player arrow, the Fit / On me / zoom buttons and the help text, nothing clipped; `ZoomAt 4` zooms and `CentreOn` pans; a QuickSaveSpot appeared at the player with the white selection ring, its name / "My spots, on the surface at 428, 78, -4" under the map and Go / Centre / Edit in Practice enabled, spot count 18. Shots `map245-a/b/c` in the bridge folder.

Confirmed 2026-10-05 (game, bridge, v0.24.247 installed through the in-game updater; not seen by the author): **v0.24.247** - after a new Normal game, `restore <name> load` finishes in 10.7 s with `prefab list filled as the menu's load does (352 prefabs; empty after a new game this launch)` (no LOADING hang); in a new Hard game a Quick load of that Normal capture logs `restores with a Full load - captured in a Normal game, this one is Hard - the load sets the difficulty` and `difficulty Hard -> Normal for the load`; the death reload after a new game (`Death (Capture): quick-loading without the menu`, `Quick-load: loading slot 0 from in game (no menu)`) came back alive, no hang (the load logs no end line; the player was back at the plane intro). **v0.24.246** - a timed run across a Full load: log `load-removed 00:37.435 (1 load, 8.16 s)` and the results panel's "Load-removed time" line, `.run` carries `loads|1|8.159` (and `loads|0|0.000` for a run with none); the Perf line names `practicerun 37.9, runinfo 3.6` among the allocators; the run line draws yellow in game (shot `t246-run-colours2`; not white). Not checked: colours by night, the ghost and replay overlays.

Confirmed 2026-10-05 (game, bridge, v0.24.248 installed through the in-game updater; not seen by the author): **website spots in game (v0.24.248)** - Import's "Website spots" lists 4 (`Website spots: 4 listed.`, "1st logboost by maks - 16 runs, best 0:05.72"); Add logs `added 's-6a42bcf056fb'`, writes `segments/website.txt`, the entry shows under "Website" read-only ("Community spot (read-only)"), Go teleports; armed, the board reads `Other runners: 1 on this version of the spot` (maks, 5.721 s); Update logs `updated`, Remove logs `removed` and deletes website.txt. **Delete clears the armed spot (v0.24.248)** - `Run 's-594113f10bdf': disarmed - the spot was deleted.`, HUD "Run: no timed segment selected". **Delete comes off the site (v0.24.248; SUPERSEDED by T-0265, v0.24.272: Practice's Delete is local only, the site copy stays until "Delete from the website"; a leftover uploads/deletes.txt is removed once)** - a spot with an uploaded run: `Delete: ... on https://forest.deter.cloud - HTTP 200`, gone from /api/spots.txt; a never-uploaded one: `HTTP 404 (nothing on the site)`. Offline retry not checked. Shots `web-added`, `web-runs4`, `del-after1`.


Confirmed 2026-10-07 (game, bridge, v0.24.249): **unfinished run's red line (T-0119)** - restart mid-run keeps the line (`_failedLine` 5 points, red in shot `t119-failed-line-on`), the next unfinished run replaces it, Line options off draws none (`FailedCount 0`). **Run lines off with a marker up (T-0027, marker half)** - `WantsLateDraw` False, only the beacon drawn (shot `t27-lines-off-marker-up`); replay half not checked. **Run lines cleared on a plain spot (T-0049, half)** - counts 0 after Go. Not clean: Go from a running segment to another timed one leaves the first run's red line (ArmRun's KeepFailed after LoadAttemptsFor). **Build mission tally after an in-place restore (T-0052)** - `_amountNeeded` 16 -> 0, ghost gone; HUD text itself seen 2026-10-08 (v0.24.258, bridge): "GATHER STICKS 0/16" before, gone after the in-place restore. Bridge 2026-10-07 / 2026-10-08.
Confirmed 2026-10-07 (game, bridge, v0.24.250): **no stutter on a run finish (T-0150)** - 10 manual-spot finishes took 3 ms each (one 8 ms, one 85 ms with a GC; was 26-33), no "Slow tick: practicerun" on a finish frame, no "Plane site:" warning, `plane|355.700|66.275|1055.419|11.979` in the .run. bridge 2026-10-07.

Confirmed 2026-10-08 (game, bridge, v0.24.252): **no hitches after an in-place spot restart (T-0148)** - Labskip Jumping Section, restarts 2-6 no `Load timing: hitch` after `in place: done`, `Plane wreck:` line each time, `after the load: 36 ms, 0 scene search(es)` (was ~420 ms of two frames), post-restore frames 3-5 ms; wreck at a new place not checked. bridge 2026-10-08.

Confirmed 2026-10-08 (game, bridge, v0.24.253): **endgame sun post-process material leak stopped (T-0149)** - log "Performance patch 'SunPostProcessKeepMaterial': on."; Labskip spot, Material count 2321 -> 2321 over 5 s and blitMaterial id -59206 unchanged; switch off 2636 -> 4236 (+1600) and id changes; on again 5643 -> 5643, id -164704 steady; shots `t0149-on` / `t0149-off` look the same. bridge 2026-10-08.

Confirmed 2026-10-08 (game, bridge, v0.24.254): **a restart into the red elevator after its ride keeps the endgame loaded (T-0151)** - 5 restarts of Elevator Boost 6.5 s into the ride, player at (-712.17, -430.72, 968.85) each time, no ExitEndgame / endgame_streaming unload after; a tp lab to surface still sends ExitEndgame. bridge 2026-10-08.

Confirmed 2026-10-08 (game, bridge, v0.24.255): **aerial capture from the endgame leaves the area and returns home (T-0192)** - log "Aerial capture: endgame left as walking out does (ExitEndgame sent)", then "endgame flag set (vault entrance...)", player back at (44.52, -383.77, 1323.38); **log cap written once typing stops (T-0193)** - flush path driven by hand (typing not drivable): held until the deadline, cap 8 kept after a restart, no hitch line on the writes; **run mode refuses bridge go / restart with the refusal text (T-0110)** - "Go is locked during a run", player did not move, e2e runmode pass. bridge 2026-10-08.

Confirmed 2026-10-08 (game, bridge, v0.24.256): **the 100% tab no longer throws 21 errors a second (T-0033)** - 30 s idle and Run-held windows: no InvalidCastException / IntPtr[] / InjectedInputs.Entry in the report, collectibles 0.3 KB/s (was 3.4-3.6), _taskFields 21 ("1/21 tasks done"). bridge 2026-10-08.
Confirmed 2026-10-08 (game, bridge, v0.24.257): **another segment's Go leaves no run line (T-0049)** - A Running, Go to timed C: FailedCount 0 / `_failedLine` 0 (was 2); restart mid-run keeps the red line (2); Go to a plain spot hides lines. Bridge 2026-10-08.
Confirmed 2026-10-08 (game, bridge, v0.24.257): **weapon-upgrade receivers kept on a cross-save Quick load (T-0050)** - UpgradeViewReceiver 35 before / 35 after (Slot1 capture into Slot5), "deleted 0 not in the save, kept 33 weapon-upgrade receiver(s) the save lacks". bridge 2026-10-08.

Confirmed 2026-10-08 (game, bridge, v0.24.258): **a timed run logs what armed it (T-0051)** - "armed after F7 restart" (no start state), "armed after Go", once "armed after start-state restore" after F7 with a start state; moving then ran the timer. bridge 2026-10-08.
Confirmed 2026-10-08 (game, bridge, v0.24.260): **Elevator Boost restarts keep the endgame dark sky after the car reached the overlook (T-0222)** - R10 off right after the restart (x2), "overlook: left (... ExitOverlookArea sent, outdoor sky off)", dark cliffs; tp to the surface keeps R10 on and the surface lit. bridge 2026-10-08.
Confirmed 2026-10-09 (game, bridge, v0.24.261): **FSM export text unchanged after moving value formatting to Data/DumpText (T-0146)** - 6 player FSMs diffed against docs/fsm/, only runtime values differ. bridge 2026-10-09.

Confirmed 2026-10-09 (game, bridge, v0.24.262): **cave mouths log cave-enter / cave-exit (cave06), no rope-grab; real rope logs rope-grab / rope-leave; plain tp logs no cave event (T-0242)**. bridge 2026-10-09.
Confirmed 2026-10-09 (game, bridge, v0.24.262): **an attempt id the site answers 404 for drops from the Runs tab on opening, status "attempt <id> was deleted on the website" (T-0144)**. bridge 2026-10-09.
Confirmed 2026-10-09 (game, bridge, v0.24.265): **spot restart and death quick-load from the title after a return to the title (TitleScreen.Instance null) load the slot through TitleSceneMain/TitleScreen (T-0247)**. bridge 2026-10-09.
Confirmed 2026-10-09 (game, bridge, v0.24.266): **a Quick load during the game's own death ends it (drag-away, hanging in the cave: no rope, upsideDown False, walks; real death restore stays in ForestMain; death count N -> 0 as a load, next death is a Capture again; plain restore logs no "ended" line) (T-0248)**. bridge 2026-10-09.

Confirmed 2026-10-10 (game, e2e smoke, v0.24.267): **a savestate capture leaves the save slot's info file alone (smoke hygiene: Slot1 unchanged after the restart journey's start-state capture) (T-0214)**. tests/e2e/reports/20261010-002837.smoke.md.

Confirmed 2026-10-10 (game, bridge, v0.24.268): **a cave spot restarted in place from the endgame leaves it (ExitEndgame sent, IsInEndgame false, cave props/DeadBodyPile loaded); an in-cave restart sends nothing; the red elevator restart keeps the endgame (T-0075)**. bridge 2026-10-10.

Confirmed 2026-10-10 (game, bridge, v0.24.269): **a Go / auto-restart arm costs 0-1 ms (was 23-24 ms) with no practicerun slow tick; a Go from an elevator ride still logs "elevator ride stopped" (T-0184)**. bridge 2026-10-10.

Confirmed 2026-10-10 (game, bridge, v0.24.272): **spots autosave in ~1 s (rename, category, timed end kept across a close and a kill 3 s later, no .tmp/.bak, a radius drag writes sparsely, an invalid entry reported once) (T-0217); a local Delete leaves the site copy, the owner's Add puts it back editable, Update -> Replace? takes the website's and keeps the start state, a run after it uploads the new route under the same id, the old deletes.txt is removed once (T-0265 / T-0218)**. bridge 2026-10-10.
- T-0072: checkpoint capture lean (worst frame ~600 -> ~150-230 ms), restore from a lean state clean - v0.24.285, bridge 2026-10-11
- T-0266: Runs tab drops a deleted attempt via the light /api/attempts/exists call - v0.24.285, bridge 2026-10-11
Confirmed 2026-10-10 (game, bridge, ui-redesign f0e0707, banner v0.24.267): **the Practice start strip: Restart with practice mode off restores, logs "practice mode turned on by Restart" then armed, strip + Runs status say so, toggles agree (T-0256); the Runs tab Restart says "practice mode turned on - armed: <name>" (T-0270); Go on a row selects it, F7/RestartTarget/strip/SpotLabel agree (T-0271); a plain spot shows its name alone, no clipping (T-0272)**. bridge 2026-10-10.
- T-0257: Edit HUD window opens on the left; T-0327: profile made at another resolution lands pieces at the same places (halved at 2x ref); T-0318: pieces keep place across 1366x768 <-> 1024x576, sizes follow on/off; T-0255: key under category colours when narrow, hint only while pointer over map - v0.24.288, bridge 2026-10-11
- T-0336: Reset profile gives the lean labelled column (no Prac line), saved profiles keep switches; popped-out Run timer sits under the splits panel, 0.00 armed, runs when started - v0.24.290, bridge 2026-10-14
- T-0337: results panel at ResultsDecimals 3 (times, deltas, verdict) while splits panel stays 2; at 1 the table follows, headline stays 2 by design (picker click not driven) - v0.24.291, bridge 2026-10-14
- T-0036: auto-restart finish shows the results panel, no top toast, closes at the next clock start; run from a checkpoint shows "results from checkpoint 1" / "From checkpoint 1 - practice, not a PB.", only rows after it, no NEW PB; ResultsPanel off keeps the toast - v0.24.292, bridge 2026-10-15
- T-0302: input overlay - Edit HUD toggle (log "Inputs: on"), + Key E added, tiles drag / resize / hide / remove with log lines, W lights on real input, mouse box trail follows motion, nothing lights or grows with the window open, layout kept across profile switch and restart, no allocation (inputs absent from Perf alloc list), 190+ fps; NOT confirmed: default layout on a non-1080p screen (tiles stack at the bottom), hand test - v0.24.293, bridge 2026-10-15
- T-0302 (fixes): Default layout on 1366x768 puts all 10 tiles on screen, none overlapping; "+ Mouse box" label not clipped enabled or disabled; slow-move mouse trail shows a tail - v0.24.294, bridge 2026-10-15
- T-0316: When I die has no Automatic; default is the game's own death, stored Automatic reads as GameDeath, Restart the current spot still restarts - v0.24.295, bridge 2026-10-15
- T-0320: Settings > HUD Trend colours page says only values with Trend on use them (off by default, per value in Edit HUD); swatches bigger; current colour has a ring that moves when the colour changes (#3399FF moved it to the blue swatch, shot t0320-ring-blue and tour frame) - v0.24.296, bridge 2026-10-15
- T-0321: Reset profile - first click shows "Sure?" + two-line armed note (not clipped), double-click under 0.4 s does not reset, later click resets (log "HUD layout reset") and done line "Profile Default reset to the default HUD." goes after ~4 s; clicks sent as bridge calls of ResetProfile, not real mouse - v0.24.297, bridge 2026-10-15
- T-0296 / T-0299 / T-0351: paint on the drawn surface - Cave 6 wall painted from ~31 m and from 5 m whole at 5 m and ~30 m, ground painted from ~30 m whole at 5 / 2.5 m, stroke over Rock05's edge ends at the silhouette, near-face stroke intact after a far-face stroke; NOT checked: tree-trunk variant, pool rock at ~30 m (T-0352 known limit) - v0.24.298, bridge 2026-10-15
- T-0322: Developer > Experimental shows the trajectory preview's key row under its switch (F10 rebinds with a result line, Backspace unbinds), Keys fold no longer lists it; Settings > HUD and Edit HUD show the dim 'Blank while the trajectory preview is off' line under Trajectory preview / Bomb boost preview, gone with the preview on - v0.24.299, bridge 2026-10-15
- T-0324: F2 window scales with screen height (1080p ScreenRect 1068.75x871.88 on Map, x1 at 768p 760x620); body/hint/tooltip text body size, nothing clipped in Settings, Map, Edit HUD; map spots and key symbols on the map - v0.24.300, bridge 2026-10-15
- T-0325: always-on lines in the game's bottom-left grid (cog on ON NOW flags, Rewind marker lowest, orange while practice warns; shot t0325-v301-1b); sleep (HUD camera off) and inventory draw the same lines as overlay text in the same spot, back to the grid after (t0325-v301-sleep-a/-b, t0325-v301-inv-crop); run mode RUN MODE line in the grid, orange NOT VALID (t0325-v301-run-crop; long line runs under the input overlay keys at 1920x1200); lines readable over bright foliage/sky (t0325-v301-sky2-crop) - v0.24.301, bridge 2026-10-15
- T-0338: Speed and Position docked in the splits panel show as rows (live update, left the column, saved as docked=1/2 and still docked after a game restart, To column returns them; with the panel switched off they fall back to the column); placed value's In panel button on a second line sits ~2 px under Text; docking driven by Widgets.Dock calls, not real clicks, F5 not checked - v0.24.303, bridge 2026-10-15
- Collision view (T-0340, v0.24.304, bridge 2026-10-15): shipped MeshColliders sampled (14: cliff caps, cliffs, cave, plane hull) are all isReadable=false, so they draw as bounds boxes and the Views tab says so ("N mesh colliders shown as boxes (0 too large, N not readable)"); Hide behind walls visibly drops lines behind terrain / foliage (shots t340-off / t340-on); colliders + triggers cost 0.41 ms/frame GL, ~4600 verts, no hitches, same with Hide on or off. Real mesh wireframe not seen (no readable mesh found).
- T-0341: Map tab turned 180 (north down, east left): marker on the real spot and facing right (yaw 90 -> left, yaw 0 -> down; on the snow peak at 160,-1470), spots on land, Pan/ZoomAt keep the point under the pointer (called live, real mouse not injectable; spot click not clicked, picks the drawn projection) - v0.24.305, bridge 2026-10-15
- T-0368: run lines as ribbons - Cave 5 comparison line a solid band with a dark rim, depth-tested; turning on the spot (yaw 0/180/270) no sweeping; GL 0.02 ms/frame on the 11 s run (shots t0368-rel-crop, t0368-rel-turns); long-run perf not re-measured; selecting the segment needs a click, the test cleared the module link instead - v0.24.306, bridge 2026-10-15
- T-0353: Input overlay + Key waiting label 'Press a key...' shows in full, row stays laid out without overlap (shot t0353-i; capture set via _capturing, checked at 1920x1200 only, 1366x768 not run) - v0.24.307, bridge 2026-10-15
- T-0354: Input overlay add-result message ('Press the key to add. Esc cancels.') sits right under the add rows, above Default layout, no overlap (shot t0354-e; capture state set via _capturing + SetStatus, not a real click; 1920x1200 only) - v0.24.308, bridge 2026-10-15
- T-0355: Input overlay added tiles (E, F, Q via AddTile) land side by side in free bottom-right slots, clear of the Edit HUD window and health ring, none stacked (shot t0355-added; 1920x1200 only, called AddTile not clicked, + Wheel not added: already in default) - v0.24.309, bridge 2026-10-15
- v0.24.310: F2 window text sharp at 1080p-class (1920x1200) and 1440p, layout unchanged, scroll clips, map aligned; 768p unchanged (T-0360, bridge 2026-10-15)
- T-0358: Input overlay "Only while pressed": no key tile idle, held W (SendInput) = only W tile at Level 1, gone on release (Active False), Edit HUD shows all tiles (shots inputs-only-idle, inputs-held-auto3, inputs-released-auto3, inputs-only-edit) - v0.24.313, bridge 2026-10-16
- Map tab category colours by legend order: 8 categories, 8 distinct colours, dots match legend (v0.24.314, bridge 2026-10-16)
- Collision view mesh wireframes (T-0367, v0.24.315, bridge 2026-10-16): unreadable cave / plane-hull MeshColliders draw their real triangles (59.8k verts in Cave 6, 0 boxes), GL 0.05 ms/frame, 282 fps, GC x0.
- T-0371: run line checkpoint markers: dot with dark ring + split-time label at each split and the end, your delta added once past it (2.663 +24.508, same value as the splits panel), close labels stack without overlap, GL 0.03 ms, GC x0, no extra allocation vs lines off (shots t0371-e, t0371-g, t0371-zoom; only-next-seconds mode not checked) - v0.24.316, bridge 2026-10-16
- Replay bar while watching (bar, Space / Esc keys, timer + splits follow replay time and return to live, hidden with F2 open; ticks and mouse seek not checked) - v0.24.317, T-0369, bridge 2026-10-16
- Collision view follows the replay camera (Labskip invisible platforms drawn; origin back to player when off; Cave 6 wireframes kept), v0.24.319, T-0389, bridge 2026-10-16
- T-0335: overlay text has a dark outline like the bottom-left lines (column over sky, shots t335-col / t335-sky), 197 fps, GC x0, no extra alloc; trend colour, inventory fallback, placed value not checked - v0.24.320, bridge 2026-10-16
- T-0361: input overlay Game input / Raw input: W lit 'Forward' vs 'W', M1 tap Attack / held Heavy attack, Stand up on Ctrl tile, key with no action (F9) dimmed + reason in Edit HUD row; Esc tile has game action 'Esc', never lit; switch log line and Ctrl Crouch/Batch both ways not checked - v0.24.321, bridge 2026-10-16
- T-0375: + Key capture no longer fires the key's hotkey (F2 keeps the window open and adds a tile, F9 adds a tile without toggling, Esc cancels); R tile added with spot selected, no restart (uncaptured R restarts); F6 / F12 not pressed - v0.24.322, bridge 2026-10-16
- Input overlay mouse path split at the box edge on a wrap, reaches both edges (v0.24.323, bridge 2026-10-16)
- T-0370: run lines Behind things Hidden / Faint / Through - line, dot and time label all hide / dim / show behind a tree trunk (shots t0370-hidden-a, t0370-faint, t0370-through); perf within noise (177 fps, GL 0.03 ms) - v0.24.325, bridge 2026-10-16
- T-0372: run lines Comparison colour By speed - amber / green / red ramp along the comparison line (t0372-byspeed-4), current line stays one colour, One colour unchanged, Runs-tab legend with 5th-95th percentile speeds (t0372-legend); perf GL 0.03 ms both - v0.24.326, bridge 2026-10-16
- T-0381: Edit HUD input tile corner handle drag resizes in 0.25 steps (key tile 1 -> 2.25 -> 1 -> 1.5), tile does not move, saved in the layout file and kept over a game restart; - / + buttons agreement and on-screen size after restart not viewed - v0.24.327, bridge 2026-10-16
- v0.24.328 Input overlay Comet: fixed head, fading tail on real mouse moves, tail gone when still; Box framed as before (bridge 2026-10-16)
- T-0385 v0.24.329: Comet in Only while pressed shows the head on every shot while moving (t329-s1..s5), tail on a fast move (t329-g1, g2); Comet still and Box framed ok; fps 184.7 Comet vs 186.1 Box over 30 s (bridge 2026-10-16)
- T-0386 v0.24.330: replay bar line shows Health / Stamina / Speed at the playhead, changing with the scrub (t0386-b, -c, -d; bridge 2026-10-16)
- T-0397 v0.24.331: practice turned on and run armed in one call (Restart) saves a channels line; replay bar shows Health / Stamina / Speed (bridge 2026-10-16)
- T-0387 v0.24.332: a recorded run holds anim|, ak| (crossfades), af|, ay|, ah| lines (~46-54 KB/min measured); first-person replay builds the arms copy (0 components left) and shows the lighter hand and spear from its ah time; an older run without anim| hides the copy; spear swing pose not frame-matched to live, Runs tab "arms not recorded" line not viewed (bridge 2026-10-16)
- T-0400: checkpoint label picker is a short stat list (Health, Stamina, Energy, Fullness, Thirst, Body temp, Armor) + an Items fold ("N of M on the label"); old default time,delta moved once to time,delta,speed,Health,Stamina,Armor (RunLineCheckpointsMoved); the label drawn on the line not seen (no bridge spot select, T-0403) - v0.24.334, bridge 2026-10-16
- T-0388: run line checkpoint markers choice (Runs > Run options > Checkpoints): off / dots only / labels with time, delta, segment, speed, channels; unrecorded channel left out, next-few-seconds follows, survives restart (mode buttons and field toggles by clicks not driven) - v0.24.333, bridge 2026-10-16
- T-0390 v0.24.338: collision view draws real mesh wireframes at Labskip Jumping Section (22 colliders, shot t0390-338-labskip-r2 identical to branch t0390-new-labskip) and Cave 6 body slide (25 colliders, t0390-338-cave6b), MeshBoxesUndrawable 0 / Large 0 in both; view-on overlay tick 0.16 ms avg (bridge 2026-10-18)
- T-0393 v0.24.339: own run line hidden while a run is Running (currentLine.Count 0 with 106 samples recorded), drawn live with RunLineOwnLive on (Count 56 = lines.CurrentCount), hidden again on off; replay camera / post-run draw and the Runs checkbox click not driven (bridge 2026-10-18)
- T-0393 v0.24.339 (more): run going, setting off: comparison line drawn (_lines.ReferenceCount 25, _currentLine.Count 0, shot t0393-ref-ownoff shows the pink comparison line and no yellow own line); Run lines off + own-live on: _lines.ReferenceCount 0, CurrentCount 0 (bridge 2026-10-18)
- v0.24.340 input overlay mouse path (Comet 12, Box 11-21 verts/frame, off 0) counts in the Perf line's GL figures (T-0396) - bridge 2026-10-18
- T-0403 v0.24.341: bridge `select <spot id>` sets the selected entry, unknown id errors; select + restart on timed 'really orange tent' gives _lines.Show True, ReferenceCount 73 with no click (shot t0403-select-refline; line not in frame) (bridge 2026-10-18)
- T-0034 v0.24.343: pool clear + ForgetView hold the heap after Full loads: 4 loads (2nd GetTotalMemory) 291/302/303/305 MB vs 306/308/424/540 with the switch off; DrawingsReader._view never destroyed (bridge 2026-10-18)
- T-0053 v0.24.344: at 10 sticks two taken (fake drop) then in-place restore: 'pickups put back 2', no 'Pickup gone' line, both Stick_High back (the 2 Stick_Dynamic copies stay, T-0411); hand-empty restore then first stick picked up equipped (Equipment slot 0 = Stick, count 1) (bridge 2026-10-18)
- T-0055 v0.24.344: the three never-seen endgame events fire when their routine is started by hand (not by a real run): `timmy-goodbye` (PlayerGoodbyeTimmyAction.goodbyeTimmyRoutine via the bridge; 'Game event: endgame-cutscene' + 'timmy-goodbye' same frame 32350), `raft-out-of-world` (RaftBuilt prefab instantiated from Prefabs.Constructions blueprint 15, RaftPush.outOfWorldRoutine; same frame 48422; the routine then NREs on the null driver and leaves endGameCutScene true), `end-shutdown` (PlayerEndCrashAction.doShutDownRoutine(mark); frame 52747, then game-end); hook status 9/9 (bridge 2026-10-18)
- T-0056 v0.24.345: after Full loads with a Cave 6 tp between, heap (2nd GetTotalMemory, 15 s after) 299/308 MB vs 289 before; tp into Cave 6 and back still says entered cave / left cave (bridge 2026-10-18)
- Savestate rope restore (T-0065, v0.24.346): cave rope Quick/Full load at the captured y 35.0 and climbs; built rope captured 6 m above its bottom trigger restores at that height; with two built ropes the captured one - bridge 2026-10-18
- T-0067 v0.24.347: Full load re-drops a cut sapling's 2 sticks at captured spots (destroyed one -> 1 back); new sapling's sticks removed beside a greeble stick ('removed 0 log(s) and 2 sapling stick(s)'); half-chopped trees kept by Quick and Full load (Health/chunks/damage, Fake3 for damage 2; 2 trees: 'trees: 2 half-chopped as captured (0 waiting)'); fell on further hits (bridge 2026-10-18)
- v0.24.348 T-0109 run mode flags a changed game speed (time scale 2 / 0.5 / a 1.2 s freeze flagged once per episode with a "lasted" line; pause menu, inventory and the Reload-save-on-death load silent; bridge 2026-10-18). Run / swim speed is T-0413, not checked.
- v0.24.349 T-0112 run mode lists a foreign Harmony patch on a .NET method: clean launch ForeignPatches empty (100 patched methods); test plugin patching File.ReadAllText -> "File.ReadAllText (by com.test.t0112foreign)" + log "Mods: ... flagged (T0112 test, com.test.t0112foreign)"; test plugin removed (bridge 2026-10-18)
- v0.24.349 T-0115 first-input start: after F7 the run stayed Armed 5+ s with no input (log "armed after F7 restart (start: event first-input)"), a SendInput W press -> Running, Elapsed 0.49 s (bridge 2026-10-18)

- v0.24.349 T-0116 hold-interact start: after F7 the run stayed Armed (log "armed after F7 restart (start: event hold-interact)", timer 0.00); a real SendInput hold of E at a pond drink zone (CanDrink true) -> timer running 1.97 s, Attempts 1 (shot t0116-r); a tapped stick pickup (GetButtonDown) does not start it (bridge 2026-10-18)
Confirmed 2026-10-18 (game, bridge, v0.24.349): **a segment with check = event rope-grab / rope-leave splits once on each on the cave 4 rope, in order (checkpoint 1/2 at 3.0 s, 2/2 at 8.0 s; start zone must be entered first) (T-0117)**. bridge 2026-10-18.
- v0.24.349 T-0118 fast building hold (Normal game): switch off, 1 s Build hold adds 1 stick (0 -> 1); switch on, 0.3 s hold adds 4 (1 -> 5, ~0.065 s pace) and the bag drops 9 -> 5 (bridge 2026-10-18)
- T-0411 v0.24.350: Quick load removes drops made since the capture (Stick, Rock, Spear: "removed 3 item(s)", pre-capture rock kept, same handle); repeat restore removes 0; after a Full load a root drop goes (threshold 0). Side effect: "Rabbit Alive x1" also removed on each restore in the new world (bridge 2026-10-18)
- T-0415 v0.24.351: Quick load after a Full load keeps live rabbits/lizards (no 'Rabbit Alive' removed), post-capture Stick drops still removed (bridge 2026-10-18)

- v0.24.352 T-0366 HUD Passengers found / Loads: docked rows in the splits panel (shot t0366-c); Loads 2 -> 3 after a Full load = LevelLoader.loadingCount; FpCharacter.velocity equals Rigidbody.velocity, +0x168 field unsettled (bridge 2026-10-18)
- T-0410 v0.24.353: finished run's line kept (_doneLine 3, _lines.CurrentCount 3, shot t410-kept), gone after the next start (0/0), setting off: CurrentCount 0 at the finish, lines hidden + run started/aborted + lines shown: _doneLine 0, CurrentCount 0; the toggle click's log line not driven (bridge 2026-10-18)
- T-0416 v0.24.354: Quick load removes thrown things (bomb thrown 0.2 s before: no Explosion after 4 s, line "removed 2 thing(s) thrown (bomb x1, effect x1)"; lit flare: FlareSpawn gone, "flare x1"), moves a rolled rock back (same handle, "moved 1 copy(ies) back"), puts a rolled-and-taken rock back ("pickups put back 1"); QuickSelectViewPool, rabbits kept, repeat restore removes/moves 0 (bridge 2026-10-18)
- T-0416 v0.24.354 (more): thrown molotov with fire burning (Pool Fire(Clone)001 lit) then Quick load: bottle and fire gone, "removed 1 thing(s) thrown (molotov x1)"; pre-0.24.354 file axe-held.fosave (no dropped line) restores with no error, normal done line (Full load, mode switch) (bridge 2026-10-18)
- HUD values added in v0.24.352 (Passengers, Loads) get their default label in an old profile once; a cleared label stays cleared (T-0417, v0.24.355, bridge 2026-10-18)
- T-0409: Input overlay game input splits multi-action keys into one tile per action (Crouch/Batch, Equip/Attack, Alt fire/Combine), each lit by its own action; Raw shows one tile per key; old layout split once, survives restart (hide/move set via config + Commit, mouse drag not run) - v0.24.356, bridge 2026-10-18
- T-0418 v0.24.357: Quick load re-makes dropped Stick/Rock copies the game despawned (60 s, 28 m off): back within 0.01 m of capture ("re-made 2 copy(ies) gone since the capture (Stick x1, Rock x1)"), repeat restore removes/re-makes 0, taken stick put back ("pickups put back 1"); despawn timers resumed ("despawn timers set as at the capture 2-3"): put-back rock at 20 s age gone ~40 s after restore, re-made rock likewise; perf ~200 fps, no new spikes (bridge 2026-10-18)
- T-0419 v0.24.358: Quick load puts out fire lit since the capture (tree + bush "fire: 2 put out (tree x1, bush x1), 1 orphan bush view removed", bush back; built fire + effigy "fire: 2 put out"; cave fire; cave cannibal onFire False, no HitFire); a bush burning at capture and burnt out since comes back ("bushes: 1 back"), Full load leaves it standing; a tree burning at capture keeps burning (bridge 2026-10-18)
- T-0425 v0.24.359: Quick load puts a kept rabbit back: health 3->captured 4, hurt skin (_Damage1 0, _Damage2 0.5 from probe), poison stopped (IsInvoking HitPoison False, health 4 after 7 s), "animals: 1 put back (health x1, skin x1, poison stopped x1)"; captured-hurt health 2 restored, repeat restore has no animals part, animals kept (type animalHealth lists them); after a game restart + Slot 1 load the same file gives no animals part, no warning (bridge 2026-10-18)
- T-0421 v0.24.360: input overlay Remove on a key tile says 'Removed Ctrl and its 1 action tile.'; Add a tile on a key puts back its removed action tiles ('Put back 1 action tile of M2'), 'already there' when none missing; Raw shows key tiles only (W A S D Shift Space Ctrl M1 M2) while Game input draws one tile per action, shots t0421-game-input / t0421-raw-input (bridge 2026-10-18)
- T-0428 v0.24.361: Quick load brings back a killed rabbit (alive, health 4, captured spot to 0.01 m), moves a moved lizard back, removes an animal spawned since ('1 brought back, 1 removed (spawned since)'); repeat restore moves only wandering animals (bridge 2026-10-18)
- T-0066 v0.24.362: capture removes the story-spot tape the reload brought back ("removed 1 story-spot pickup(s) ... TapeSticky x1"), Quick load same; after a title load a Quick load logs "pickups - removed 2 ... (Pot x1, TapeSticky x1)", pot/tape gone from the world, left only Rock x1 (greeble noise) (bridge 2026-10-18)
- Run mode hashes the loaded Assembly-CSharp image (known Steam build 3fcb3958d5c6); file changed on disk leaves the loaded hash (v0.24.363, bridge 2026-10-19)
- T-0120 v0.24.363: poly checkpoint (L shape) fires only inside the outline (checkpoint 1/1 at both inside points), not in the bounding box's empty notch or outside it (bridge 2026-10-19)

Logs in the inventory, arm reads emptied (v0.24.364, T-0431, bridge 2026-10-19): mod switched on after load, 2 logs stored: axe and repair tool equip (True), HideAllEquiped keeps the store (no stored 2 -> 1 line), repair takes 2 -> 1 and CalcMissingRepairLogs 0, off gives 2 back and Equip 80 is False (vanilla); log line 'on, cap 5 ... 20 holder / repair reads redirected, 33 arm reads emptied', no warnings.

Confirmed 2026-10-19 (game, bridge, build 1a95cd78, v0.24.364 base, unreleased): **particles in the main camera (T-0198): ParticleCam off + layer 1 OR-ed into the mask only; flare, lighter, fire still draw; switch off restores the mask / ParticleCam / Sun+Moon shadows (logged before/after); Cave 6 keeps bit 26 off; Full load re-applies once; a Quick load during the drag-away puts the mask back (frame gain ~0.25-0.34 ms, noisy)**. bridge 2026-10-19.

Confirmed 2026-10-19 (game, bridge, release v0.24.365): **T-0198 particles in the main camera on the release: on by default, mask -134218019 -> -134218017, ParticleCam off, lighter flame draws; switch off -> component on, mask restored; back on**. bridge 2026-10-19.

Confirmed 2026-10-19 (game, bridge, main build 45d7d4e7, version still v0.24.365, unreleased): **T-0203 four garbage switches (OceanReuseConditionKey, CaveSpawnSortNoClosure, TerrainTextureCache, FishSpawnNoIdleCoroutine): each logs "on", toggles off/on live; 30 s on the surface 70 -> 42 KB/s total, UnifiedSpectrumConditionKey 3.5, Single[,,] 3.7, spawnFish iterator 2.2 + Coroutine 0.6 KB/s gone; cave sort Comparison 142/s gone (300 forced calls); ground texture at 10 places, cave spawn order (30 samples of 87), key hash / cache count and fish spawn/despawn near pondFishSpawner identical on vs off**. bridge 2026-10-19.

- T-0203 four garbage Performance switches load on in the released v0.24.366, terrain texture index unchanged (bridge 2026-10-19)
- Run mode HUD run line names the newest flag, then (+N more) (T-0323, v0.24.367, bridge 2026-10-19; ModAPI path unit tests only)
- Custom HUD / window fonts apply live from installed PC fonts, a missing name falls back to default with one warning (T-0339, v0.24.372, bridge 2026-10-19; survive a game restart; the < > / Enter clicks not driven)
- Extra game bindings (any action on a key / mouse button / wheel): wheel and J jump, Space and the HUD hint unchanged, survive LoadAllMaps / SaveAllMaps (registry diff clean), Mouse3 crouch, removal, restart, run mode, TAS replay exact (T-0343, v0.24.374, bridge 2026-10-19; the Options > Controls screen itself not opened)
- Gameplay recorder: Record / Done with no spot (21 s walk, sprint, jump), listed, Watch in the replay camera with keys (Forward / Run / Jump at the jump), bar values + 1-4 slot items, stamina drops while sprinting, free view on 4 (W flies), value pick kept in config over a restart, Remove, spot run still records and replays (T-0344, v0.24.375, bridge 2026-10-19; the Record button / rec.toggle hotkey click not driven, the module method was)
- Paint on a rock ~30 m away lands on the rock (7 of 7 dots on the drawn surface), a GreenBush still not painted (T-0352, v0.24.376, bridge 2026-10-19; PaintFrame driven by call, not a held key)
- T-0356 v0.24.377: Edit HUD input overlay Tiles fold closed by default, rows have no +/- (check, name, x), first click on x shows Sure? and removes nothing (reverts after 4 s), Add input adds a key (Alt), a mouse side button (M4) and the wheel (log 'Inputs: tile Mouse3 added.' / 'Wheel added.'), Mouse box add button hidden while present; second click on Sure? removes the tile (13 -> 12, status 'Removed W.', no log line); forest-ux review not run, 1366x768 only - bridge 2026-10-19
- Input overlay (Edit HUD) polish: 'Sure?' whole in the x button at 1366x768 and 2560x1417 (T-0442, v0.24.378), the Add input line for a key with no game action (M4 / Alt) says the tile stays dark under Game input and to use Raw input (T-0443, v0.24.379), M1 / M2 pressed while Add input waits get 'M1 is already a tile...' and capture keeps waiting, Esc cancels, M4 adds (T-0444, v0.24.379), the section's paragraphs are hover tips, Shows / Mouse / Only while pressed / Tiles fold in the first view at 1366x768 (T-0446, v0.24.379) - bridge 2026-10-21; the '+ M1 / + M2' text with the tile removed not driven
- Input overlay (Edit HUD) Add input at the top of the Tiles fold (above the first of 13 rows) at 1366x768, real click + key adds a tile, its status under the button, 'Removed Shift.' where the middle row was, 'Back to the default layout.' under Default layout (T-0447, v0.24.380) - bridge 2026-10-21
- Input overlay key labels 15 pt at 1x: Shift, Space, M4, ScrollLock, PageDown, LeftBracket, Bksp, Caps all inside their tiles at 1x, 1.5x, 2.25x (Raw source; shots s1, s1.5, s2.25, s2b), Game-source default layout fine (g1); 1366x768 only, ScrollLock margin at 1x is tight (T-0357, v0.24.381, bridge 2026-10-21)
- Edit HUD: a placed value's second-line 'In panel' has the same 26 px row pitch and right edge as the other buttons, not offset right; real click docks the value (T-0365, v0.24.382, bridge 2026-10-21; 1366x768 only)
- Always-on lines (ON NOW / practice marker / test bridge) sit above the game's pickup / todo messages in the bottom-left stack with the grid on; grid off: the fallback draws at the same spot (T-0438, v0.24.385; shots t0438-grid, t0438-grid2, t0438-fallback2; steady state only: with game messages up the grid block moves up, the fallback keeps the last measured spot) - bridge 2026-10-21
- Input overlay (Edit HUD) status line: 'Removed Q.' replaces 'Added Q ...', closing and reopening Edit HUD clears it, 'Press a key ...' line readable with the pointer on Add input (no tip over it, real click; shot t0376-waiting-hover); hide / move clear paths not run live (T-0376, v0.24.385) - bridge 2026-10-21
- Input overlay Add input waiting: a real wheel step over the Edit HUD window scrolls the list and adds no tile (still waiting); a wheel step over the game adds the Wheel tile (T-0445, v0.24.385, SendInput) - bridge 2026-10-21
- Run lines: several comparison lines at once (PB, best segments + the comparison) each in its own colour with a name tag; crosshair pick names the run and time ('Personal best  00:07.905'); a pick already drawn is skipped; site-run line not checked (T-0374, v0.24.386; shots t0374-c, t0374-d) - bridge 2026-10-21
- Input overlay Edit HUD: a held left press on the M1 tile does not light M1, a left press on empty game area does; right-press on the M2 tile does not light M2 (it also hides the tile, so weak), empty right-press does; Edit HUD off, click lights M1 (T-0378, v0.24.387, SendInput, Active read over the bridge) - bridge 2026-10-21
- Runs tab speed graph: live 'this run' curve steady every frame, comparison / unfinished curves, hover reads all three (T-0373, v0.24.388) - bridge 2026-10-21
- Run line checkpoint labels (T-0384, v0.24.390): ahead-only mode keeps the last passed checkpoint's label with its delta even 5.8 s late (+5.761, MarkerOn[0] true; shot t0384-ahead-late5); dot at opacity 0.5 is one even translucent disc, no ring / ribbon through it, opacity 1 solid with dark ring (t0384-op05, t0384-op1); Behind Hidden drops dot + label behind a test cube, Faint dims, Through shows (t0384-hidden / -faint / -through); replay labels ('Pause menu opened / closed') and checkpoint labels stack without overlap (t0384-replay-vs-cp3); at opacity 1 the disc centre reads a little more saturated than the old ribbon dot (minor) - bridge 2026-10-21
- Run mode line wraps to two cells at 1920x1200 and 1920x1080 with the input overlay's default tiles, clear of every tile (T-0362, v0.24.390; shots t0362-1200-crop, t0362-1080-crop) - bridge 2026-10-21
- Runs > Run options row reads 'Checkpoint dots' (off / dots only / dots and labels), 'Checkpoint states' unchanged, no clipping at 1920x1080 (T-0402, v0.24.391, shot t0406-before-label-row) - bridge 2026-10-21
- Run mode flags a raised run / swim speed: ~35 s of play plus ESC / I key presses (SendInput, menus not seen) gave no speed flag; runSpeed 60 flagged once ('the player's run speed was changed (run 60, swim 3.75 ...)'); on a new attempt swimmingSpeed 20 flagged ('run 13.5, swim 20'); speeds set back (T-0413, v0.24.392) - bridge 2026-10-21
- Full load re-makes dropped sticks / rocks at their captured poses (0.00 m), despawn timers resumed (gone ~50 s later when far), Quick load re-make unchanged, e2e restores PASS (T-0422, v0.24.393) - bridge 2026-10-21
- Item runner words: Items fold and drawn label read 'Survival book' / 'Walkie talkie', Inventory held rows too, filter 'walkie' finds the row held and not held (x0), config keeps item:SurvivalBook (T-0407, v0.24.395; shots t0407-items-on, t0407-label, t0407-inv, t0407-filter-held, t0407-filter-notheld) - bridge 2026-10-21
- Checkpoint label layout: single line / Wrap / Wrap with Stats joined, the delta glyphs sit 0 px off row-1 text (was 2 / 1 px), single line unchanged; 'Stats / Items join line above' toggles hidden when no stat / no item is picked (T-0406, v0.24.397; shots t0406c-single, t0406c-wrap, t0406c-wrapjoin, t0406c-layout-rows) - bridge 2026-10-21
- T-0423 v0.24.394: a put-back dropped copy from a capture with no drop age gets a fresh 60 s despawn timer (IsInvoking True, gone ~60 s later at 32 m); e2e restores PASS (bridge 2026-10-21, on v0.24.397)
- Run mode red team fixes (T-0414, v0.24.398): e2e runmode PASS (Normal + Creative, no flag but the bridge); a clean attempt with pause menu, inventory and a Full-load Restart shows only 'test bridge is on', no Mods; startup 'start state of ... named by SHA-256' lines; captureFramerate 30 -> capture-rate + clock flags; jumpHeight 40 / walkSpeed 20 / gravity 2 / Physics.gravity 0,-4,0 / fixedDeltaTime 0.00833 each named in the movement flag; a spot with startstate = 12345678 -> mismatch flag (loaded a36df585); Start run mode by hand after practice -> flag + HUD 'not from a category spot'; bridge tp refused in a run (moved 0.0 m); with tools/RedTeamProbe: timeScale flip -> clock flag, borrowed-prefix patch, MonoMod hook, Managed RedTeamExtra.dll and patchers/redteam/ForestOverlay.Updater.dll all listed. Open: timeScale 2 put back also flags the clock once; Assembly.Load(bytes) alone not flagged until the next load - bridge 2026-10-21
- Run mode red team recheck (T-0414, v0.24.399): timeScale 2 for 2 s then back to 1 gives only 'the game's speed was changed (time scale 2)', no clock flag; a clean ~3.5 min attempt (inventory, pause, Full-load Restart) shows only 'the test bridge is on', no 'other code loaded' line; a second DLL loaded mid-attempt (Assembly.LoadFile, count 51 to 52) lands in OtherCode + the flag within 4 s - bridge 2026-10-21

- Run mode red team F7 (T-0414, v0.24.401): one Assembly.Load(bytes) of the already-loaded RedTeamProbe mid-attempt lands as 'RedTeamProbe (loaded from memory)' in the flag + OtherCode within 5 s with a 'Run mode: other code loaded during the attempt' log line; a clean ~3 min attempt (inventory, Esc, Restart) has no 'other code' line and no new flag - bridge 2026-10-21

- Practice clock after a restart hold (T-0502, v0.24.408): F7 restart, real W via sendinput releases the hold ('hold ended (Input)'), clock counts 1.52 then 3.53 s, 'checkpoint 1/1 at 00:03.030' / '00:04.013' non-zero; checkpoint restart not checked (no captured state) - bridge 2026-11-30
- Practice golds kept across an unfinished attempt (T-0494, v0.24.408): split 1 at 3.030, restart, golds still 3.030 and a 4.013 second attempt is not a gold - bridge 2026-11-30
- Bridge setup commands (T-0500, v0.24.408): newspot, addcp, setend, golds, uploads, asked, tab, delspot make, time and remove a test spot with no click (live-session guard not tried) - bridge 2026-11-30
- Send question (T-0457, v0.24.408): fresh install shows 'Send runs to the website?' on opening the Runs tab, SendRuns / attempts / AskedToSend all False, uploads state 'off' - bridge 2026-11-30
- Practice new spot triggers (T-0486 part, v0.24.408): newspot start and end are Shape Box, Extents 3, facing the player (shape-button keep-place not checked) - bridge 2026-11-30
- No frame spike from W presses (T-0301 part, v0.24.408): 8 axis Vertical presses, FrameTimer Spikes 0 frames over 25 ms at default HUD scale (scale 6 not tried) - bridge 2026-11-30
- Live-session guard (T-0496, v0.24.408): get ...ActiveStateName.Length = 12, notice shows - bridge 2026-11-30
- Quick load keeps body temperature (T-0269, v0.24.408): restore line 'body temperature 38 -> 37 (as a load)', coldSwitch / coldFloatBlend back to false / 0 - bridge 2026-11-30
- Unity errors in the session log (T-0276, v0.24.408): Debug.LogError probe -> one 'Unity: [Error]' line in LogOutput + logs/unity.log; 8 identical calls -> 1 line - bridge 2026-11-30
- Config / startup (T-0305, T-0326, T-0485, v0.24.408): log 'CheckpointCaptureSpread': on; 'Network: check at startup on, refresh automatically on'; cfg CaveSurfaceHide = false, no CaveSurfaceOff (Cave 6 OOB not walked) - bridge 2026-11-30
- Restart hold (T-0497, v0.24.408): after F7 mouse look does not release the hold, real W does ('hold ended (Input)'); checkpoint restart / Esc / F2 / death not checked - bridge 2026-11-30
- Settings keys grouped (T-0263 keys part, T-0261 status line shown), send-question dialog compact in the UI style (T-0498, 1920x1200 yellow only) - bridge 2026-11-30 (shots mcp-180629-226, mcp-180643-339)
- Wreck navmesh skip on Quick load (T-0278, v0.24.408): 'plane wreck - the restore's new wreck / old wreck's removal skipped its navmesh update' every restore at (356,66,1055); one structure graph update per restore still queued; NodeHash not compared - bridge 2026-11-30
- Checkpoint edit mid-run (T-0501, v0.24.408): Add checkpoint here while timing -> 'checkpoints edited mid-run - attempt stopped, spot re-armed', no exception, re-armed run times again (checkpoint 1/1 at 00:01.019) - bridge 2026-11-30 (click)
- Shape buttons keep place (T-0486, v0.24.408): box -> zone -> poly -> box on a placed trigger: Position and Yaw unchanged - bridge 2026-11-30 (click)
- Share panel (T-0495, v0.24.408): no 'Submit to community'; Upload this spot's saved runs, Open on the website, Delete from the website and a status line ('has no start and end...' untimed, 'sending to the website is off' timed); nothing sent - bridge 2026-11-30 (shots t1-spot, t1-timed; forest-ux review not done)
- Settings resets (T-0260, v0.24.408): Reset all keys asks Sure? then 'Keys reset to defaults.' under the button + log line; config unchanged - bridge 2026-11-30 (click)
- Settings keys / HUD (T-0259, T-0261, T-0263, T-0264, v0.24.408): hover tip on a HUD value row; rebind message then 'Game input' status back after 6 s; key list and HUD values under headings, developer keys in Developer > Keys; 'ON NOW  always shown' dim and aligned - bridge 2026-11-30 (T-0262 HUD tip names the runner's key: F7 rebound to J -> 'The spot J restarts.'; run-mode refusal not tried)
- Edit HUD (T-0303, T-0020, T-0317, T-0019 part, T-0023, v0.24.408): Reset profile (Sure?) puts the splits panel back and logs; drag snaps to the screen centre with a 1 px guide; F2 alone drags nothing, Edit HUD drags panels; Duplicate / switch / Delete profile change the HUD at once; Speed Trend toggle saved in the profile and Speed drew green while moving (relaunch persistence not tried) - bridge 2026-11-30 (click, held-button drag)
- Inventory tab (T-0289, T-0398, v0.24.408): x0 rows listed, a click pins one to the HUD ('FlintLock part 1 x0') and unpins; Lighter shows [equipped] right after Equip with no save - bridge 2026-11-30 (click)
- Import view (T-0307 click part, v0.24.408): Import opens it, a click on the already selected row closes it (.foseg import not tried) - bridge 2026-11-30 (click)
- Run options > Checkpoints (T-0401, T-0404, T-0408, v0.24.408): untimed spot says 'This spot is not timed: no checkpoints to show.'; Items fold is a chevron header 'Items (0 of 151 on the label)' after a finished run held items; 'No Items fold: the comparison run held no items.' and per-stat tips (Armor left out at 0) - bridge 2026-11-30 (click)
- Map / Developer / cursor (T-0332, T-0255 look, T-0226 look, T-0024, v0.24.408): slate map with legend, Runner spot, short hint, no comparison line / cave toggle; Developer tab holds the tools in folds; closing F2 from Settings gives Cursor Locked / not visible - bridge 2026-11-30
- Quick load asset sweep (T-0504, v0.24.413): with RestoreSkipStreamingSweep on, 6 Quick loads incl. 2 restores 0.38 / 0.6 s after leaving a cave (the old race) log no DelayedCleanUp sweep and skip 2; switch off brings the 360-380 ms sweep + hitch back; cave entry's own sweep still runs - bridge 2026-11-30
- T-0505: an untimed spot's Run options > Checkpoints draws no Items fold (v0.24.414, bridge 2026-11-30)
- T-0505 control: timed spot keeps its Items line, untimed drops it on switch (v0.24.414, bridge 2026-11-30)
- Zone editor (T-0492, T-0521, v0.24.415/416): enter from Practice tab's Edit zones, three clicks made a snapped box (log 'the start ... is now box (823, 96, 293)'), Enter leaves with grid hidden (_draw.Show False), re-entry is a real editor (clicks counted, 'Set height' legend bottom-right, no top-left text) - bridge 2026-11-30
- Start strip (T-0272, v0.24.415): untimed spot without a start state reads "Restart: teleport only." - bridge 2026-11-30 (busy / run-mode lock texts only unit-tested, StartStripTests)
- Game controls (T-0462, v0.24.416): Left bound to W refused, on-screen 'W is already used for Up.' and log 'Game controls: refused Left = W ... the game has it on Up.' - bridge 2026-11-30
- Death reload in run mode (T-0463, v0.24.417): run mode reloads via the title screen even with QuickLoadSkipMenu true and hides the skip toggle; outside a run the toggle shows and the in-game (no menu) path is used - bridge 2026-12-01
- Live steps panel (T-0499, v0.24.423): 3 steps + Done/Can't/Help + 'Hold LeftAlt to click' under the banner (shot t0499-steps1), step 2 moves highlight (t0499-steps2), player moves with panel up (428,-4 -> 418.2,-5.61), Cursor lockState Locked, stepsoff and session end (log 'Live: session ended (test)') close it - bridge 2026-12-01 (local bridge; real Left Alt clicks / typing relied on the earlier session's evidence)
- Sweep window after restore (T-0509, v0.24.424): lean capture + in-place restore fine, no 'refused' DelayedCleanUp line, fix 19 Status plain 'on' (both hooks present); failure path / missing-hook text not triggerable live - bridge 2026-12-01
- T-0528: run-category feature 'perf' removed, no row in the feature list, site categories load (v0.24.425, bridge 2026-12-01)
- Comparison line + extra lines (Last run, Best segments) and crosshair name tag unchanged after the XMain aim-array refactor (T-0503, v0.24.426; shot t0503-b) - bridge 2026-12-01
- Death reload in game (`Resume`, QuickLoadSkipMenu) vs the menu path vs a manual exit -> Continue (T-0464, v0.24.426, Slot 1 Hard day 15): same player position, PlayerStats, inventory (169 items), ActiveAreaInfo (died in Cave 6, loaded NotInCaves), GameSetup, TimeOfDay, loaded scenes and every managed static (Assembly-CSharp 548 types, firstpass, PlayMaker, bolt); cannibals random per load both ways (6 pairs: 89 vs 90); only RainEffigy.RainAdd (console-only) survives the in-game path; shots t0464-menu / t0464-resume alike - bridge 2026-12-01/02
- Preset saves through the game's own load vs today's Full load (T-0468, v0.24.426): Slot 3 "Normal Any%" (a v3 save) and Slot 5 "Cave6 spawn Normal" (v4), both in the plane. A = title -> Continue (no plugin restore), loaded 3x each; B = `capture` taken right after an A, then `restore <it> load` (a run start's Full load + after-pass), 2x. JSON level dumps diffed: A vs A and A vs B differ only in stats drift over the seconds between dumps (and `LastStrengthUpdateDay`, set at load from DaySurvived, read by nothing) - player position / facing / health 28 / stamina 10 / energy 10, inventory, built leaf hut, time of day, weather Idle, Normal / Standard, 3 scenes, 18 PickUps within 60 m and 19 within 300 m the same on every load. What differs is what the save does not hold: A rolls the cannibal families again every load (Slot 5: 13 in 7 families, then 15 in 6), B rebuilds the captured ones (same 13 each time, asleep, 7 put down from mid-air); greebles (loose sticks / rocks, the plane's debris kinds) differ on every A and every B alike. B's after-pass once removed a "Rock taken before the capture" nobody took (pickups step after a greeble re-roll). Slot 2 (Creative preset) loads Creative / Peaceful from the save alone. A cheat static (GodMode) survives title -> Continue. Answer: the game's own load gives the saved state exactly; a run start can use it (TitleLoad's menu load of the preset's own SaveEntry, no after-pass); what it does not give is the same families each attempt, and it needs the cheat statics reset first - bridge 2026-12-02
- T-0477 (v0.24.427): src/Data as a project - plugin loads, collection/segment libraries log as before (bridge 2026-12-02)

- T-0487 (main 3b3866fe, labelled v0.24.427): restores of captures taken with the book open or mid-placement keep the axe raised and usable (stickAttack -> doCharge), lighter lit, clothes worn; book-open restore needs no Inventory-full message; after a mid-placement restore CancelPlace brings the axe back; plain capture still 'hands kept as captured' - bridge 2026-12-02
- Death reload enemies, in game vs the menu path (T-0531, v0.24.428, Slot 1 Hard day 15, 45 alternating reloads read 35 s after the death): in game 17.4 cannibals (n 22) vs menu 17.7 (n 22), p 0.79 - T-0464's 14.1 vs 15.5 was noise; one vanilla spawn exception (0 families) on each kind of load - bridge 2026-12-02
- Run mode death reload follows Skip the title screen (T-0531, v0.24.429, Slot 1, run spot): skip on = log 'rain bonus 3 reset to 0 before the in-game load' + 'loading slot 1 from in game (no menu)' + 'attempt 1 goes on after Reload save on death', RainAdd 0 after; skip off = 'via the title screen' + attempt goes on; attempt not sent (uploads off) - bridge 2026-12-02
- T-0535 run mode HUD line stays on one line ('RUN MODE #1 (Any%) - NOT VALID: test bridge'), v0.24.430, bridge 2026-12-02
- Game clock in run logs (T-0530, v0.24.431): step lines end with the game clock (+~45 ms offset, flat over 45 s); with timeScale 1.05 for 60 s the site's Implausibles gives one amber 'game's own clock ran 3 s ahead ... (63 s of game in 60 s)', the clean 45 s part gives none; attempt not sent (uploads off) - bridge 2026-12-02
- Run mode's game clock excuses the plugin's own cutscene fast-forward (T-0537): a 42.85 s fast-forward in 1.7 s real inside an attempt, steps' game clock 90 ms over 25.5 s real, no 'game clock ran ahead' - v0.24.432, bridge 2026-12-02
- Run spot starts through the game's own load (T-0469 branch build, bridge 2026-12-02): run presets made from Slot 3 (Normal) and Slot 2 (Creative) with `BridgePresetFromSlot` - the spot's `startstate` = sha256sum of the slot's `__RESUME__` (a0d06f37..., 1caf333c...); F7 from the title (fresh launch) and in game (also Creative -> Normal and Normal -> Creative): log `Run start: ... loading through the game's own load from the title screen | in game (Resume); cheats off first: GodMode, InfiniteEnergy`, `TitleLoad: done (1 Resume call(s), the preset's save read 1 time(s); slot set to none ...)`, `Run mode: attempt n started (... start state a0d06f37..., a preset save)`, the chain header `spot|<id>|a0d06f37...`; no `Savestate ...` line in the session; player at the save's spot and facing with its stats (28 / 10 / 10), GodMode set before is off, rain bonus reset in game, every save slot byte-identical after; first fix: the run's start finished on the frame run mode first saw the load and ended it (now two frames later). e2e `runmode` (capture run spots) passed on the same build
- Save game here and the run-spot rule (T-0469 round 2 branch build, bridge 2026-12-03, real mouse clicks / keys): a spot with `run = Any%` over a capture restarted as practice from the title and in game (`Restart 't469-run': restoring its start state in place.`, no `Run start` line, the strip without a run, the editor's `Not a run spot yet - it needs the game's save (Save game here). Restart is practice.`); with the category cleared the Run field took no typing (`abc` typed, RunCategory stayed empty) and said `A run needs the game's save first: Save game here.`; Save game here with no slot (after a practice title load) said `Not saved: this game has no save slot - load a save from the title screen.`; Slot 3 continued, first click `Saves the game into Slot 3 and makes that save the start state. This replaces its start state (...). Click again within 3 s.`, second click: `Game save: saving into Slot 3 the game's own way (as at a shelter).`, `Game save: saved Slot 3 in 1.0 s (374 KB).`, the slot's new `__RESUME__` (old one as `__RESUME__prev`, new thumb / info / difficulty) sha256 2e79563f... = the spot's `startstate` = the `.fosave`'s `resume` line; the game afterwards in World view, inventory on, save camera off, jump works; then typing Any% opened a run spot (strip `Restart starts a run (Any%, the game's own load).`), F7 in game and from the title: `Run start: ... (preset save Normal, 2e79563fe987)`, `TitleLoad: done (1 Resume call(s), the preset's save read 1 time(s) ...)`, attempts started, no `Savestate` line. e2e smoke + runmode passed on the same build. Slot 3 put back with a fresh creation time; all slots identical after a relaunch's Steam Cloud sync
- Save game here / run-spot start (T-0469, v0.24.433, bridge 2026-12-03): capture spot with no run shows `A run needs a game save first: Save game here.`; two clicks give the confirm line then `Saved.`, spot `startstate` 0a4615ac... = sha256 of Slot 3 `__RESUME__`; Any% -> strip `Restart starts a run (Any%).`; F7 in game and from the title: `Run start: ... (preset save Normal, 0a4615ac71a1) loading through the game's own load`, attempts 3 / 4 started, no `Savestate` line, GodMode off after; capture-only spot with a category restarts as practice (`Not a run spot yet`, no attempt). Run text set over the bridge, not typed

- Restart hold (v0.24.442/443, bridge 2026-12-09): a midair checkpoint holds still until the first input; the Esc menu has a free, clickable mouse while held and the hold stays after closing; a zone-start restart does not hold; a checkpoint restore turns the view back to the captured yaw (T-0568, T-0569, T-0570, T-0571; pitch and a first-input start not re-driven).
- Restart from water (v0.24.443, bridge 2026-12-09): after swimming, a checkpoint or start restore keeps the captured hands (lighter, blueprint out, no axe) (T-0572).
- New game plane site and opening (T-0547 research, v0.24.443 Dev, bridge 2026-12-09):
  - A vanilla Normal game picked `crashSite` 9.
  - `planeCrashHeight.overrideCrashSite` / `setCrashSite`, set during the load, pinned sites 5, 0, 7 and 4. Each time the player woke at that site's `HullRef` (shots `t0547-site5`, `t0547-site7-ff10`, `t0547-site4-ff10`).
  - The game's own skip (Jump) to control took 14.4-15.5 s.
  - At timeScale 10 through control, the site-4 position and yaw matched a vanilla 1x game to 0.01 m. Health and energy matched too: 28 / 10.
- Overlay redesign (T-0482, T-0575..T-0578, v0.24.444 Dev, real OS input, bridge 2026-12-09):
  - FOREST OVERLAY under OPTIONS in the pause list opens the overlay (`PauseEntry: opened`); Esc twice backs out to the game; F2 opens the window, one Esc closes it with no pause menu (timeScale 1, `PauseEntry: Esc closed the overlay`).
  - MODE cycles one window / panels / search menu, including from the search view (T-0575; shots `t444-mode-click`, `t444-mode-next`).
  - `/` opens the search (211 entries) after the Practice Find box was focused (T-0576; `UiMode: search opened`); Down x30 and the mouse wheel scroll the list, last row "174 MORE BELOW" (T-0577; `t444-search-wheel`, `t444-search-down`).
  - Edit HUD: Top right / Top left snap the HUD column (`t444-snap-right`); the Runs tab shows run mode and upload with the practice file loaded (`t444-pause-overlay-runs`). Run file alone and gamepad not re-driven here.
- New-game run spots (T-0595, maker's bridge runs on the branch Dev build with the PRACTICE FILE LOADED, so every start loaded as practice - an official run-mode attempt from the run file alone is forest-tester's, 2026-12-09):
  - 8 starts of `newgame = Normal planecrashPos14` / `planecrashPos2` from the title (5.6-6.0 s) and from in game through the pause menu's exit (7.3-7.5 s): `crashSite` 4 / 5 each time, the player at (891.74, 100.12, 349.76) yaw 290.18 / (239.74, 72.78, 851.18) on every start, Health 28, Energy 10, `muted ~1000 frames`; shots `t0595-b*`, `t0595-c*`: the title's loading screen or the black cover until control, no cutscene frame.
  - The clock primed at control: `armed after run start (start: event first-input)`; still Armed after 2 s idle and a 120-degree mouse turn, Running after a step or strafe.
  - A spot with no `start` / `spawn` line: started on the first input, spawn (893.66, 100.14, 349.33). `GameSetup.Slot` Slot1 before -> 0 after (`slot Slot1 -> none`); then the game's own save (`JustSave`) showed the slot screen and Slot 1 asked "OVERWRITE SAVE?" (shots `t0595-save1` / `save2`), Slot 1's files unchanged. With "Restart the current spot" the Deaths tab said `Next death: restarts 'T-0595 new game test' (Full load of its start state)` (the death itself was not driven: the first death is the capture).
  - Death on a new-game spot (v0.24.445, bridge 2026-12-09, Dev build, practice file loaded, so as practice): Deaths = Restart the current spot; `Stats.Hit 1000 true Physical` -> `Death (Capture, RestartSpot): restarts 'T-0595 official test' (Full load of its start state)`, then a new `New game start: Normal, site planecrashPos14 ... control after 7.0 s ... Health 28, Energy 10, at 891.7, 100.1, 349.8` (the same wreck). `KillPlayer` / `Health 0` do not reach the death hook (no Death line; the second KillPlayer went to the title). NOT checked: a new official attempt after a death - the run file alone has no spot library, no F7 / restart key (log Keys line; two F7 presses from the title wrote nothing), so no official attempt can start from a spot in this build.
- New-game category in the run file (T-0539, v0.24.445 Dev run file alone, hand-driven with sendinput + log, no bridge call, bridge 2026-12-09, forest-tester):
  - Runs tab: Start new game greyed with "Pick a spawn first." until a spawn is picked; difficulty pick (Peaceful..Hard Survival) and Spawn 1..12; picks log `new game pick - ..., Hard, no spawn` then `Hard, Spawn 3 (planecrashPos11)`.
  - Start button from the title: `New game start: Hard, site planecrashPos11 ... control after 6.1 s`, `armed after run start (start: event first-input)`, `attempt 1 started (... Hard, plane spawn planecrashPos11, start state 2048323266de...)`; clock 0.00 after a 20 px mouse look, 4.09 s after 1.5 s of W.
  - F7 mid-attempt: `attempt 1 ended - reset - F7 on a new-game start`, `new game start (F7) ... Spawn 3 (planecrashPos11)`, attempt 2 started with the same hash.
  - Not confirmed: a death ending the attempt (no bridge in the run file alone); each attempt is flagged "game's clock ran faster than real time" (see task evidence).

  - Second round (v0.24.445 + 8f0114c8 Dev run file alone, bridge 2026-12-09, forest-tester): attempts 1 and 2 (Start, then F7) log no clock flag - attempt 1 `ended - reset - F7 on a new-game start; clean (Steam game, no other mods, no cheats)`, no `faster` line; attempt 2's report (Runs tab) all OK, no NOT VALID on the HUD, timer running (shots `scratchpad/b3-b7.png`); Spawn 10 / 11 / 12 labels whole (`b1.png`). NOT checked: a death ending the attempt (no practical way to die by hand near the spawn; no bridge in the run file alone).
- Plane spawn names (T-0596, v0.24.447 Dev run file alone, hand-driven with sendinput + log + a screen grab, bridge 2026-12-09, forest-tester): the Runs tab's Plane spawn picker shows the 12 names in name order, none clipped incl. Main Village Southwest (1920x1080); the pick is kept across a tab switch; logs `new game pick - ..., Hard, Main Village Southwest (planecrashPos9)` and `new game start (button) - ..., Main Village Southwest (planecrashPos9), start state 53d9f877...`; the game-side start lines keep the marker only (`site planecrashPos9 (index 11 of 12)`).
- Tool switch (T-0562, v0.24.448 Dev, bridge 2026-12-09, forest-tester): Updates > Switch to the run tool > Restart now writes `Profile = Race`, logs `Profile switch: to Race; restarting the game through Steam.`, quits and a game comes back in ~20 s; a Race start (`Profile: Race, 15 modules built`) shows only Runs / Inventory / 100% / Deaths / Settings / Updates and the button reads Switch to the practice tool; with the practice file missing it reads Get the practice tool and a 404 shows `Could not download the practice file (not downloadable (HTTP 404)). Nothing changed.` Not confirmed: the relaunched game has no ForestOverlay (see T-0562 evidence), the download success path (v0.24.448 asset 404).
- Tool switch relaunch (T-0562, T-0606, v0.24.449 Dev, bridge 2026-12-09, forest-tester): Practice -> Race and Race -> Practice each start one game from steam.exe 5 s after Restart now, `Profile: Race, 15 modules built` (tabs Runs/Inventory/100%/Deaths/Settings/Updates) / `Profile: Practice` + `Practice pack: loaded`; with the practice file absent the button reads "Get the practice tool", confirm, "Downloading the practice file... 0%", file SHA-256 equals the release asset, restart into Practice. Not checked: Steam closed; pack loaded after the download (a Release practice file beside the Dev run file is refused as another build).

- Automatically restart attempt on death (T-0617, v0.24.451 Dev, bridge 2026-12-10, forest-tester): in a new-game run (practice pack lifted over the bridge, DeadTimes 1 then Stats.Fell = a Real death) `Death (Real, ReloadSave): ends the attempt and starts the next from a new game (Normal, Geese Lake)` -> `attempt 1 ended - death - the next attempt starts` -> `restart on death` -> `new game start (death)` -> `attempt 2 started`; the same with Hard Survival (attempt 3 -> 4, same start-state hash); option off (GameDeath): `Death (Real, GameDeath): the game's own death`, `attempt 4 ended - death - F7 starts the next`, no restart; the Race tab (run file alone, Profile = Race, screen grab) shows the 'Automatically restart attempt on death' toggle; attempts were not sent

- Practice spot editor without the Run row (T-0544, v0.24.452 Dev, bridge 2026-12-11, forest-tester): editor goes Notes -> Spawn, no Run row / Run category / Save game here (shot t0544-editor); BridgePresetFromSlot made the game-save start state, tab status "Saved." and log `start state of ... is now the slot's own save (a run preset, Hard...)`; the strip reads just the spot name, and Restart with a run category set logged `loads as practice - no official run while the practice pack is loaded`, `a Any% run - its start state (a preset save) through the game's own load`, no attempt id (shots t0544-preset, t0544-strip)

- Automatic problem reports (T-0549, v0.24.453 Dev, bridge 2026-12-11, forest-tester): `problems unasked` shows the "Send problem reports?" question in the F2 dialog (shot t0549-question); with reports on, a test problem spaced 8 s apart gives 3 reports in #problems (zip with problem.txt: plugin + practice file v0.24.453, fingerprint, count, install; config `Token = <removed>`) and the 4th is counted only (`problemcounts`: seen 4, made 3 of 3); off -> held, turning the Runs-tab switch on shows the offer between the folds (shot t0549-offer2), Send them reaches the channel (the site caps 5 reports/install/hour, HTTP 429 with 15 min backoff until a slot frees); a fake crash folder is reported once at the next launch (`native crash folder ... found`, 11-file zip with crash/error.log), not on the launch after; `built in 0-6 ms: 0-6 ms on the game thread`. Not checked: a real Site.Token (the install's is empty); a burst of 4 in one frame makes 2 reports, not 3 (one queued per problem)

- Problem report bundles (T-0619, v0.24.454 Dev, bridge 2026-12-11, forest-tester): 4 different test problems -> one open bundle of 4 (`problems`: due in 597 s); `problemsend` -> `4 problems in 1 zip (12 files, 584 KB, queued)` and `zip sent` (about 09:23:09); a problem then game close -> bundle written to pending in 12 ms at close, sent once at the next launch (`zip sent (1 problem: bundle-e)`); not read: the #problems posts; no explicit HTTP 200 in the plugin log
- T-0563 community packs gone, website spots list and Add work (v0.24.455, bridge 2026-12-11)
- Practice start-state row: the armed Capture / Delete 'Click again within 3 s' line clears when the button lapses (T-0540, v0.24.456, bridge 2026-12-11)
- T-0546 start editor research (v0.24.456 Dev, bridge 2026-12-11, forest-researcher): a new Normal game edited with the game's own calls (AddItem / RemoveItem, stats, day, time, place, facing), saved by the game through its slot screen from a game with no slot (Slot 4, 367,408 bytes), loaded from the title - every edit back, the view level (pitch not saved), the plane axe given by the load to a save that never had it, none given when the axe and lighter were removed first; slots' hashes identical before and after (docs/save-editor.md *Proofs*, game-notes *Editing a running game and saving it*)
- T-0622 fullscreen menu in a game (v0.24.456 Dev, branch ac7b840d, bridge 2026-12-12, forest-tester, real F2 / Esc / clicks by SendInput): F2 -> timeScale 0, view Pause, pause menu active with its list slid out (Panel - Main x -1204, alpha 0), menu open; Esc and BACK -> timeScale 1, World, pause menu off; a later Esc pause shows the list in place; pause entry -> menu -> BACK -> list (still paused) -> CONTINUE resumes; EDIT HUD -> HUD editor paused, Done -> menu; click / mouse move in the menu leave camera and menu unchanged; title screen: F2 opens and closes (Esc does NOT close it there - failed); T-0631 right edge fixed (Inventory / QA scroll bars end at x 1822 like EDIT HUD)
- T-0622 / T-0633 second live check (v0.24.456 Dev ac e4e668ba, Dev build with practice file - the run-file-alone build has no bridge, bridge 2026-12-12, forest-tester, real SendInput): in a game F2 -> one Esc closes and resumes (timeScale 1, World, no list reappearing), pause entry -> Esc -> list still paused, Esc resumes; open menu hides the overlay HUD (shots t0633-hud-closed / t0633-hud-open); a dropdown open: first Esc closes the list, menu stays, second Esc closes the menu and resumes; T-0632 MY RUNS best row highlighted as YOU with DELTA blank (fixture board with this install's runner id, shot t0632-myruns). NOT confirmed: title-screen Esc (T-0633) still fails - menu stays open, no 'UiMode: Esc closed the menu' line (shots t0633-title-after-esc)
- T-0633 Esc closes the fullscreen menu at the title screen (v0.24.456 Dev, branch worktree-agent-ad64a75d968983909 on top of e543061e, bridge 2026-12-12, forest-researcher, real F2 / Esc / clicks by SendInput; the maker's own proof - forest-tester re-checks): cause shown on e4e668ba first: F2, Esc leaves the menu open; F2, one click on an empty part of the menu, Esc closes it with 'UiMode: Esc closed the menu (read as a key event)' - the window's function gets key events only with IMGUI focus (gotcha 128). With the fix: title F2 -> one Esc, no click -> closed (log line), the title's list unchanged (shot t0633-title-after-fix); Find box focused -> Esc leaves the box only ('UiMode: focus released (control 22'), menu open; Compare to list open (shot t0633-title-dropdown-open) -> Esc closes the list only, the next closes the menu; the title's own menu has no Esc (SINGLE PLAYER's sub-menu unchanged by Esc, shots t0633-title-sub-before-esc / -after-esc). In a game unchanged: F2 -> timeScale 0, view Pause -> Esc -> timeScale 1, World, pause menu off ('PauseEntry: back to the game', no UiMode line); pause entry -> Esc -> list, still paused ('PauseEntry: back') -> Esc resumes; menu over the open inventory (F2 cannot pause there) -> one Esc closes the menu, the inventory stays open. Not checked: the run file alone (no bridge), Panels / Search modes and the HUD editor at the title
- T-0633 / T-0622 third live check (v0.24.456 Dev, branch 52a97170, code d0fb98b3, bridge 2026-12-12, forest-tester, real SendInput, no click into the menu first): title: F2 then one Esc closes the menu (log 'UiMode: Esc closed the menu (read as a key event)', title list unchanged); a focused text box takes the first Esc, the second closes; a Compare to dropdown open: first Esc closes the list only, second closes the menu; EDIT HUD is offered at the title, Done returns to the menu, Esc closes; in game F2 -> one Esc closes and resumes (timeScale 1, World), pause entry -> Esc -> list still paused -> Esc resumes; inventory open -> F2 -> Esc closes the menu and the inventory stays (view Inventory); CompareTo still Best. Note: the title Esc logs both the UiMode line and 'PauseEntry: Esc closed the overlay'
- T-0622 fourth live check (v0.24.456 Dev, branch 04b579b8 / code ea7cf86e, bridge 2026-12-12, forest-tester, real SendInput): title F2 + one Esc closes the menu with ONE log line ('PauseEntry: Esc closed the overlay', no UiMode line); in game F2 -> Esc closes and resumes (one line 'PauseEntry: back to the game'); Panels mode (UI.Mode, put back to Window): F2 opens the panel list unpaused, Input state Menu true and a real mouse move leaves the camera at euler (0,50,0) while with the overlay closed the same move turns it to (6.9,78) - player held; Explorer (F10) 'Lock player while open' unticked and closed leaves Menu false; Inventory list keeps its margin in the old window; 1024x768 Runs tab (handover): greyed START RUN with its reason on one line, nothing overlaps; T-0627 sliders readable with a visible track in the HUD editor (t0627-hud2) and the spot editor zone radius (t0627-zone). NOT confirmed: Deaths tab left edge in the old window (heading 395, first checkbox group 407, second group 405 in 1280-wide shot units; in the menu text 97 / checkbox 101 px) - not one edge
- T-0622 / T-0626 fifth live check (v0.24.456 Dev, branch 0c607a1e / code 754db9e0, bridge 2026-12-12, forest-tester, real SendInput): Deaths tab heading, hint text and checkbox borders start on one x in the menu (97-98 px at 1920) and in Panels mode (559 px); title log lines name the key: 'PauseEntry: Esc closed the overlay' (F2 then Esc, one line) and 'PauseEntry: BACK closed the overlay' (one line); QA tab in Panels mode has its right margin back (list ends 28 px inside the panel) and in the menu the list ends on the shared right edge (1822); the greyed START RUN reason shows beside the row in full at 1920x1200, 1024x768 and with a 38-letter board run in Compare to at 1024x768 (resolution restored). NOT confirmed: a reason that has to wrap under the row (never needed); FAILED: a real click on BACK at the title screen also reaches the title list under it and presses EXIT TO WINDOWS (the game quit, twice)
- T-0634 no click in an overlay window reaches the game's menus (v0.24.456 Dev, branch worktree-agent-ad64a75d968983909 on top of f19c4b25, bridge 2026-12-12, forest-researcher, real F2 / Esc / clicks by SendInput; the maker's own proof - forest-tester re-checks): cause shown on 754db9e0 first: title F2, one click in the open menu at 300,486 started a new game under it ('Load 1 finished (from the title screen)', shot t0622-click-leak-title); the title camera's UICamera.useMouse false -> a click on SINGLE PLAYER does nothing, true -> it opens (shots t0634-usemouse-off-click / -on-click). With the fix: title F2 -> click over SINGLE PLAYER's spot (MenuShield.Blocked true) -> BACK click -> game running, main list unchanged (shot t0634-title-after-back); again with a 0.4 s click; then the title's own SINGLE PLAYER click opens its sub-menu (t0634-title-own-click-works); from the sub-menu F2 -> BACK leaves it on NEW GAME / CONTINUE (the title's own BACK under the spot not clicked); a button held over NEW GAME while Esc closes the menu, then released: nothing clicked (t0634-title-held-esc). In a game: Esc -> FOREST OVERLAY entry click -> BACK click -> list, view Pause, timeScale 0, nothing clicked ('PauseEntry: back', NGUI hover on Button - Exit To Windows, shot t0634-entry-back-list) -> CONTINUE click resumes; F2 -> BACK click -> timeScale 1, World ('PauseEntry: back to the game'); F2 -> Esc and entry -> Esc -> list -> Esc unchanged. Not checked: the run file alone (no bridge), Panels / Search modes and the HUD editor at the title, the two switches and EDIT HUD by click (the same skipped UICamera.Update covers them), a gamepad, multiplayer
- T-0634 / T-0622 click-through sixth live check (v0.24.456 Dev, branch d0d5efce / code 43aef346, bridge 2026-12-12, forest-tester, real SendInput, Slot1 backed up and unchanged): title: F2, click on empty menu space over SINGLE PLAYER, then BACK -> game stays up, title list unchanged, title SINGLE PLAYER then opens NEW GAME / CONTINUE (t0634-title-sp); sub-menu open: F2 -> BACK stays on NEW GAME / CONTINUE; mouse held, Esc closes the menu, released over NEW GAME: nothing clicked; in game: pause entry -> BACK -> list still paused (timeScale 0) with nothing clicked, CONTINUE resumes, F2 -> BACK resumes, F2 -> Esc resumes; EDIT HUD and Done by click at the title; UPLOAD switch off then back ON, SEND PROBLEM REPORTS on (held-reports offer shown, not answered) then off; Panels mode: click in the panel list's padding over the title's CONTINUE row did nothing, after closing the panels the title's NEW GAME opened its difficulty list. NOT proved: that a click through a Panels window would have hit a title button without the fix (the title buttons were only partly under the panel list; the panel could not be dragged by sendinput)

- T-0622 sixth live check (v0.24.456 Dev, code 53a4b827, bridge 2026-12-12, forest-tester, real SendInput): Panels mode with Runs + Settings open: the Settings Runner name box is drawn and keeps focus (typed x -> "deterx", backspace -> "deter", t0622-panels-3/4), mode put back to Window; in game F2 opens (timeScale 0) and F2 closes (1), F2 then Esc closes (1), each logs only "PauseEntry: back to the game" (the log does NOT name F2 / Esc in game, only at the title: "Esc closed the overlay"); pause entry -> BACK -> list (t0622-pause-3) -> the game's Esc resumes (timeScale 1), no "BACK closed" line; hosted private co-op (Peaceful new game): F2 shows "MULTIPLAYER: THE GAME IS NOT PAUSED" in the title row (t0622-mp-9), timeScale stays 1, Esc closes with "PauseEntry: Esc closed the overlay"; SinglePlayer Slot1 unchanged, left the co-op game with no MP save.

- Runs tab (T-0622, f4f0ff6f, bridge 2026-12-12): category row beside START RUN never reaches it (7 categories: one line at 1920x1080 / 2 lines at 1024x768; 10: 2 lines / 3 lines; text right edge 1458 / 757 vs START RUN left 1616 / 804), wrapped first line level with START RUN centre (199 vs 196.5; 142 vs 139.5), wrapped lines evenly spaced (49 px at 1920, 35 at 1024), board and picked run move down without overlap, a click on START RUN left edge picks no category; vertical divider meets the line above as a T (full board, picked and default, 1920 and 1024, 7 and 10 categories); empty board shows only NO RUNS YET. level with the right side NO RUN TO SHOW. (no headings, no bottom line); shots t0622-cat*, t0622-empty-recent-* under tasks/notes/shots/. Not confirmed: even gaps (see task evidence).

- Runs tab re-check (T-0622, 8e511e18 / branch 77390e26, bridge 2026-12-12): even gaps to cap height, tab text bottom to first category line top / last line bottom to dropdown top: 1920 7 cats 73/73, 1920 10 cats 72/73, 1024 10 cats 52/51, 1024 7 cats 52/51 (a bracket name is 1-2 px taller: 72/70, 71/73, 51); tab row, START RUN box (170-223 / 121-158) and first category line did not move against the earlier shots, divider T holds (vertical starts on the line at 341 / 390 / 312 / 277) with no overlap below; MY RUNS with Upload off at 1024: hint "MY RUNS needs Upload on (below): it lists your runs on the website." one line, rows 626-637, fully visible above BACK; shots t0622-r2-* under tasks/notes/shots/.

- T-0604 the HUD hides while the world is not on screen, the title keeps the version line (v0.24.456 Dev, branch worktree-agent-ac7e7a0fae5553eb7, bridge 2026-12-12, forest-researcher: the maker's own proof - forest-tester re-checks): title 1920x1080 and 1024x768 (`Screen.SetResolution`): no HUD piece (before: title line, `no timed segment selected`, the 0.00 timer, `test bridge`), `FOREST OVERLAY V0.24.456` left of `BUILD ID: 20229486`, version rect (1545, 1063, 169x15) vs build line from x 1750.69 / (715, 754, 154x14) vs 902.68, 12 px / 11 px, capitals on the same pixel rows (1066-1074 / ours 757-764, the game's 758-764), log `TitleLine: beside the game's build number (12 px at 1920x1080)`; F2 menu at the title and during a load (`FinishGameLoad` False before and after the shot) draws and covers the line; EDIT HUD at the title shows the HUD and its drag targets, not the title line; loading screen of the title's Continue (Slot 1): no HUD, no version line (the build labels are destroyed); HUD back in the world (`WorldHidden` False); the new-game cover forced on in the world (`_runStart._newGame._covering` true -> `CoverNow` True, `WorldHidden` True): the screenshot is black in every pixel (max 0), HUD back when cleared - a real new-game run start was not driven; after `LoadScene TitleScene` the line is back beside the new labels. Shots `t0604-*` in the bridge folder. Slot 1 unchanged, uploads back on.
- T-0574, T-0635, T-0636, T-0637, T-0558, T-0604 (title / new-game cover), T-0622 Runs tab: v0.24.456 Dev branch bf660b60, bridge 2026-12-12
- T-0604 follow-up, the title's version line is a copy of the game's BUILD ID label (v0.24.456 Dev, branch worktree-agent-a2648c8366898ef07, bridge 2026-12-12, forest-researcher: the maker's own proof - forest-tester re-checks): one `Label - ForestOverlay Version` under `Early Access Blurb` (Transform + UILabel, no child), `TitleLine: ... (title visit 1)`; showing "BUILD ID:" 76 units left it equals the caption pixel for pixel but for the background (differences 0-10 of 255 at 1920x1080, 0-4 at 1024x768); with its own text the final `6` correlates 0.995 with the build number's `6` (the old overlay label: 0.92); follows `Screen.SetResolution` 1024x768 and back by itself (right anchor -174 / -173); F5 and the HUD editor turn its GameObject off, back on after; none 3 s into a slot 1 load and in the world, one again after `LoadScene TitleScene` (`title visit 2`). Shots `t0604-ngui-*` in the bridge folder, crops in `bridge/t0604-proof/`. Slot 1 unchanged, uploads back on.
- T-0622 fullscreen menu and fixes T-0624..T-0637 (Runs board name cut, board-run splits, START RUN reason, slider track, one left/right edge, MY RUNS DELTA, title Esc, click shield, no status lines), T-0574, T-0558 (both Reload spot paths), T-0604 (title line, loading screen): released code v0.24.457 Dev build, bridge + SendInput 2026-12-12 (not re-seen: 1024x768, multiplayer note, new-game cover)
- Game-testing pass 2026-12-12 (Dev build of 55bef949 = v0.24.457, bridge, forest-tester role): ON NOW lists names only, one per line (no blood / no stagger), and empties when off (T-0074); a DLL loaded from outside the game's folders flags the session - log 'Mods: ...', orange HUD line, a finished practice run's .run carries 'Mods Detected:' (T-0308; the run mode attempt flag not drivable with the practice file loaded); restart from checkpoint holds the clock at the captured time until the first input, then counts (T-0497, T-0502); a replay lasts the run's time (4.5568 s for a 4.557 run, T-0297) and its bar shows the checkpoint tick (T-0369); in-game resets and Reload save on death with Skip the title screen leave the event registry as a title load does (EnemyContact 15, Achievements 9, Endgame 1, Game 3, Player 22; T-0551, T-0611); a death in a run spot's practice load (slot none) is the game's own death, no slot loaded (T-0552); the Core Deaths module reloads a real slot on death (T-0554).
- T-0623 new-game start reaches control on vanilla's clock (v0.24.458 Dev, bridge 2026-12-12, forest-tester): 5 starts clock 16.32-16.54 s, time of day 303.42-303.43, title starts 6.1-6.3 s; maximumDeltaTime (9 after a save load) and timeScale 1 back after control and after an abort to the title mid-fast-forward

- Game-testing pass 2 2026-12-12 (Dev build of 0a937a8b = v0.24.458 code, bridge + SendInput, forest-tester role): e2e smoke 2/2 (T-0459, T-0470, T-0472; the attempt log's run-mode append not drivable with the practice file loaded); both Network switches off -> no update / category / website-spot request at startup or on tab open, Check now answers (T-0326); a forced 12 s stall logs 'Stall:' and 'back after', naming the module with Diagnostics.MeasureModules on (T-0284); a crash folder gets its session's log and unity.log at the next launch (T-0276); a new HUD profile is the default column (title, Speed, Vel, Pos, spot; a value off closes the gap), before/after text and the active profile survive a relaunch (T-0018, T-0019); the splits panel moves / resizes by body, edges and corner and the results panel moves, saved on release (T-0257); placed pieces keep their relative place across 1080p / 720p, pixel sizes with Sizes follow off (T-0318); a profile tagged 2560x1600 applies at 0.75 (T-0327); column and panel text crisp at 2560x1440 with a 1366x768 reference (T-0333); input overlay Only while pressed hides the still mouse tile and shows it while moving (T-0383).
- Game-testing pass 3 2026-12-12 (Dev build of c925e3cc = v0.24.458 code, bridge, forest-tester role): broken stalagmites stay as captured through Quick and Full loads, no stray empty pool root (T-0273); the cave surface switch (now CaveSurfaceHide, off by default) cuts terrain + 25 tree billboards only when on, puts them back on leaving / a load / switch-off, MainCamNew 0.63 vs 0.76 ms in Cave 6 (T-0277), and with it off the terrain stays in the camera mask in the cave state above ground (T-0485); PlayerStats bind 1 ms instead of a 28 ms scan (T-0275); 10 warm Quick loads at the plane wreck: no asset-sweep hitch (322-346 ms each with the switch off, T-0279), 10.4-11 MB garbage vs 23.6-30.6 MB with the restore switches off (T-0202), no wreck navmesh update and identical NodeHash on / off / after a Full load (T-0278).

- T-0536 (v0.24.459, bridge + SendInput, forest-tester, 2026-12-12): an untouched official new-game start stays primed until the first input; F12 and a second `[` neither start nor finish an official run, abort is not armed again; `Game event: end-button (crash)` in the BeginEndCrashSequence call frame (15946, game-end 15948). Not confirmed: a key held through the start (no `clock primed`, no start), the run finishing at the end button.
- Shipped Release v0.24.459 (both DLLs from the release URLs, SHA-256 match SHA256SUMS.txt; update_game said up to date on a Dev v0.24.459, so installed by hand): loads Slot 1 by SendInput, `ForestOverlay v0.24.459`, `Modules: 26 registered`, `Profile: Practice, 26 modules built, 0 skipped`, no Error / Exception (bridge 2026-12-12).
- Game-testing pass 4 2026-12-12 (Dev build of 95d49bcb = v0.24.459, bridge + SendInput, forest-tester role): no `Lifecycle:` line and the overlay draws after a launch (T-0122); a spot's paint survives a game relaunch - `Paint: loaded 34 dot(s) for spot ...` (T-0219); the input overlay's Esc tile lights 'Menu' on a real Esc that opens the pause menu (T-0391), raw source lights 'W' and game source 'Forward' (T-0361), tiles / mouse box scale alike with crisp corners and a thin mouse path at 2560x1440, a resized tile keeps its proportions (T-0363); 8 W presses at a 10 ms threshold: no frame of 10 ms or more near a press (T-0301); a checkpoint restart's hold survives a real Esc (pause menu) and F2 (window open / closed) and ends on a death, `hold ended (Died)` (T-0497). Found: a lit input tile's label is an unreadable black blob (T-0649).
- T-0536 held key through a new-game start (v0.24.459, run file alone, SendInput W held 75 / 20 / 12 s, bridge-less, forest-tester, bridge 2026-12-12): 3/3 'clock primed - a key held now starts it' then 'clock started on event first-input' at control (frames 3214 / 24196 / 36555), no release needed.
- T-0649 (v0.24.460, bridge + SendInput, forest-tester, bridge 2026-12-12): a fully lit input tile reads - 'Forward' (W held 4 s) and 'Menu' (Esc held 5 s, Esc tile added then removed) in dark text on yellow (shots t460-w-held, t460-menu-held); idle tiles unchanged (t460-idle).
- Shipped Release v0.24.460 (both DLLs from the release URLs, SHA-256 match SHA256SUMS.txt; update_game said up to date on a Dev v0.24.460, so installed by hand): loads Slot 1 by SendInput, `ForestOverlay v0.24.460`, `Modules: 26 registered`, `Profile: Practice, 26 modules built, 0 skipped`, no Error / Exception (bridge 2026-12-12).
- Game-testing pass 5 2026-12-12 (Dev build of f6d1d5b = v0.24.460, bridge + SendInput, forest-tester role; forest-ux for the reviews): Runs tab run lines / ghost split and Settings > HUD general options (T-0253), the one-time send question as a compact dialog at 768p-1440p (T-0498) and the Share panel (T-0495) reviewed by forest-ux; input overlay hand test - W held lights Forward with the 1.1x pop, a real flick draws the comet tail, nothing shows with the menu open (T-0302); first-input fires on a real W tap, not on mouse look or Esc (T-0282); a list file dropped in collectibles/ reloads the 100% list within 3.5 s and the Runs tab re-checks categories on open (T-0254); HUD text reads on bright sky (T-0335); a real walk through LoadEndgame (Slot 2) logs one endgame-area-enter and one leave (T-0245); 10 Go's inside the endgame 28 ms then 1 ms x9 (T-0274).

Pass 6 (v0.24.460, bridge 2026-12-12): Keep loaded in the endgame lab - first restart loads, the next is cheap (0.02 s) and puts the elevator and doors back (T-0212); a readable mesh collider draws its real wireframe, the game's own are unreadable and stay boxes (T-0340); former settings reachable in Developer / Settings folds / Deaths / Views (T-0226); updater checks SHA256SUMS: run file swapped to .460 and the practice file fetched at .460, hashes equal the release's (T-0475); Release build lists no Flight / Boost HUD lines (T-0557); run file alone has no Practice tabs and says "not installed", a mismatched practice file is refused with a message, the Race profile skips Practice and Dev modules (T-0474); the run file's Runs tab has board, picked run and compare (T-0545).
Pass 6 parity: after an in-game Reload save on death (run file alone + sampler) the event registry at load+5 reads Game 3, Player 89, Enemy 18, Endgame 1, Achievements 9, the same as the menu load (T-0551, T-0611; one sample).

PR 13 head 84d87108 (v0.24.461 Dev, run file alone, bridge 2026-12-13): official abort `[` held after a finished run or a second abort shows "The run is over. The next run starts with a new game." and logs "abort key with no run going - nothing aborted" (T-0647); `newrun <cat> <difficulty> <spawn>` starts a new game with no Runs-tab pick, and after a finish or an official abort a new run starts with no Ctx.Run.End (Run.Active stays True, not blocking); the run's end event gets `mark|` lines with its timer on the site log and a `marks|` line in the .run (T-0644). Practice file window: Runs tab Category dropdown takes Down / Enter after one click. Not confirmed: Creative start (refused, T-0695), list keys after a dropdown closes (needs a click), marks.txt for a green attempt, spot-category judging (T-0453).
