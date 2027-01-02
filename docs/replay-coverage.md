# What a replay, a quick load and a full load bring back

The author, 2026-12-22: "we want to preserve all of the relevant sound,
visual and animation effects - so that replays (and hence quickloads) are
as accurate as possible. i'm also looking towards 100%". This is the list
to check against: what a player can see, hear or do in a run, and whether
it comes back. Change a row in the pull request that changes it.

**How to read it.** `yes`: in the code, and seen in game where
`confirmed.md` or `savestates.md` says so. `partly`: what is missing is in
the last column. `no`: the code has nothing for it. `?`: neither the code nor the docs
settle it; it needs a look in the game (*The check at the end*). A
replay's column is for a run recorded with today's plugin; nothing can be
added to an older run. A full load rebuilds the scene from the game's own
save, so what it brings back is mostly the game's doing.

**Owners.** *Model* = thread "Show player model in replays". *Enemies* =
"Record enemies and breakables for replays". *Bombs* = "Show bombs,
prompts and menus in replays" (T-1190 to T-1196). *World* = "Show world
changes in replays" (T-1210 on). **nobody** = open.

Teammates in a co-op run (after 1.0): [`co-op-replays.md`](co-op-replays.md).

Where it comes from: `savestates.md`, `run-audit-and-replays.md`, the
keepers in `src/Game/*Keeper.cs`, the recorder (`src/Data/RunRecorder.cs`,
`AttemptFormat.cs`), the replay (`src/Modules/PracticeRunModule.*`).

## The runner

| What | Replay | Quick load | Full load | Missing, and whose |
|---|---|---|---|---|
| Place, view, stance | yes | yes | yes | replay: the body and the camera trail the player as in the run (T-1626, not yet seen in game); a run recorded before it shows them on the player's position, 0.15 m ahead walking, 0.8 m running |
| Body and arm animation (swing, block, jump, swim, climb) | yes | yes | yes | in an official run since T-1079, not seen in game yet; a landing, hit or knockback in progress is ended by a load, not resumed |
| The keys, the quick slots, and marks for deaths, pauses and events (the replay bar) | yes | n/a | n/a | in an official run since T-1690, not seen in game yet |
| Clothes, armour, warm suit | yes | yes | yes | T-1184; an older run's ghost wears what the watcher wears |
| Armour pieces breaking off | yes, not seen in game yet | ? | ? | T-1184 |
| Blood and mud on the body and weapon | no | partly | partly | a load always washes; a captured bloody or muddy state comes back clean. Replay: copied from the watcher (*Model*) |
| Wet, cold, shivering, burning body | partly | partly | partly | the shiver is in the animation; frost and fire on the body are not. A load sets warm and not burning, whatever was captured (**nobody**) |
| Health, stamina, energy, food, water, the game's dial | yes | yes | yes | the dial shows the runner's (T-1219, seen in game at 45c5a6e9); the crouch eye beside it was missing (T-1224, the fix is not yet seen in game); its red flash at a hunger or thirst hit is not shown; the low marks blinked on under a paused or finished replay until T-2286 (seen in game at 540652da9, but for the air mark) |
| Air under water, rebreather air | yes (dial, T-1219) | ? | ? | worn or not is right (T-1081); the air left is not checked (**nobody**) |
| Poison, infection, sickness | as numbers | ? | ? | **nobody** |
| Hanging in a cave, waking up, the drag by cannibals | partly | ended | ended | the cannibal and rope of those scenes are not in a replay (**nobody**) |

## In the hands

| What | Replay | Quick load | Full load | Missing, and whose |
|---|---|---|---|---|
| Which item each hand holds | yes | yes | yes | |
| Lighter flame, flashlight beam, torch and burning weapon | yes | ? | ? | T-1183 |
| Flashlight battery, chainsaw fuel | as numbers at most | ? | ? | *Model* for the look; the amount after a load is **nobody's** |
| Upgrades on a weapon (feathers, booze, teeth) | ? | yes | yes | saved by the game; whether the ghost's weapon shows them is not checked (*Model*) |
| Poison or fire on the arrow, which arrow is on the bow | no | ? | ? | **nobody** |
| Logs on the shoulder | ? | yes | yes | *Model* |
| A blueprint before it is placed | no | yes | yes | **nobody** |
| Map, compass, walkman, camcorder, photo in the hand | yes, not seen in game yet | yes | ? | the map as far as the runner had drawn it, their pin, the film (T-1218) |
| The held thing's own movement (the camcorder's lid, a bow) | yes, not seen in game yet | ? | ? | its first layer, not its blend values (T-1218) |
| Quick select, crafting on the move | no | n/a | n/a | goes with the inventory panel (*Bombs*) |

## Thrown and shot

| What | Replay | Quick load | Full load | Missing, and whose |
|---|---|---|---|---|
| Timed and sticky bombs, dynamite, their blast | yes; a worm's, barrel's or trip wire's blast not seen in game yet (T-1195) | removed, blast cancelled | removed | *Bombs* (T-1190). One in the air at the capture does not come back (**nobody**) |
| Molotov, flare, flare gun | flare gun yes; molotov and the fire it leaves too (T-2282, seen in game 2027-01-01; its flame after a jump into it while paused since T-2283; the broken bottle's pieces and their small flames where they flew since T-2285, new runs, seen in game 2027-01-01) | removed | removed | *Bombs* (T-1195) |
| Arrows, bolts, slingshot stones, flintlock shot, a multi-thrower's rock | stones and the thrower's since T-2282, seen in game 2027-01-01; the flintlock and the crossbow not yet | ? | removed | *Bombs* (T-1195) |
| Spear, rock, stick, any dropped item, logs put down or from a felled tree | yes, not seen in game yet | yes | yes | *Bombs* (T-1195); a broken rack's weapons since T-2607, not seen in game yet; one that is only pushed is not followed (**nobody**) |

## Menus and prompts

| What | Replay | Quick load | Full load | Missing, and whose |
|---|---|---|---|---|
| Interaction prompts and the hold bar | in first person, not seen in game yet | n/a | n/a | *Bombs* (T-1192) |
| At a building: a blueprint's count and what is missing, a trap's, the keys to place, turn, add, remove, repair, holders (logs, sticks, a cage), racks, gardens, stews, fires, the ring of a repair, the pictures at a shelter's keys, a trap's skull, and the HUD's other icons in the middle of the screen | in first person, new runs only, not seen in game yet | n/a | n/a | *Bombs* (T-1520) |
| The survival book: open, page | in first person with the runner's cursor; opening and closing it in the hand, on the runner's page, in first and third person, not seen in game yet; from outside no book while it is read | closed, page kept | closed, page kept | *Bombs* (T-1193) |
| Found entries, ticks and numbers in the book | in first person, not seen in game yet | yes | yes | the bars and the map's cells are the watcher's (**nobody**) |
| The book's tabs rising under the cursor, links and plans lit up | in first person, new runs, seen in game; the outline round a plan in its own colour not yet (T-2259) | n/a | n/a | *Bombs* (T-2256, T-2258) |
| The keys on the book's crafting page | in first person, new runs, with the watcher's own binding, not seen in game yet | n/a | n/a | *Bombs* (T-2260) |
| The options pages with the overlay's own rows | in first person, new runs, seen in game; the cubes of an open tint list are not in it (**nobody**) | n/a | n/a | *Bombs* (T-2256) |
| Inventory: open, the mat, the item under the cursor | the game's own inventory with the runner's items, hovers, mat and cursor, and the card at the hovered item, in first person; models, card, hints and cursor match in game; the card's exact height and the cog's turn fixed after it, not seen yet | closed | closed | *Bombs* (T-1291, T-1281) |
| Notes, pictures, tapes looked at | yes, not seen in game yet | ? | ? | which picture or drawing, the film from its start (T-1218); after a jump on the bar the film stands still |
| The game's icons over places: a building's white house, a blueprint's hammer, a flag | the runner's, in first person, new runs only, not seen in game yet; the watcher's own are held back meanwhile | yes | yes | *Bombs* (T-1551) |
| Pause menu | the game's own with the runner's options pages and cursor, the world blurred, in first person, new runs only, not seen in game yet; not the overlay's own window | closed | closed | *Bombs* (T-1670) |
| The game's messages (item taken, "can't carry any more", GATHER ...) | the runner's, at the game's place, in every view, new runs only, not seen in game yet; the watcher's own are hidden meanwhile | partly | yes | *Bombs* (T-1603) |

## Living things

| What | Replay | Quick load | Full load | Missing, and whose |
|---|---|---|---|---|
| Cannibals, creepy mutants, babies | yes | yes | yes | carried items and weapon light: *Enemies* |
| Their bodies after the kill, cut limbs | yes, not seen in game yet | removed when made since | cleared | cut-off pieces and the bits of a blown-up one, not seen in game yet: *Bombs* (T-1195) |
| Deer, boar, rabbit and the other land animals | yes | yes | ? | *Enemies*; a restored animal's flight is not kept |
| An animal's body, skinning it | yes, not seen in game yet | removed when made since | cleared | the hide and the knife in the runner's hands (*Model*); burnt and blown-up animals, not seen in game yet: *Bombs* (T-1195) |
| Fish, sharks | no | no (T-0429) | respawn | *Enemies* (I-0370) |
| Birds, geese | the 16 nearest within 40 m (8 up to v0.24.527, T-2644) | no (T-0429) | respawn | *Enemies* |
| A bird on the hand | no | no (T-0429) | respawn | *Enemies* (I-0370) |
| Worms | no | ? | ? | *Enemies* (I-0370) |
| Burning, poisoned or bloody enemies | partly | partly | partly | the burnt skin, its shading and fresh blood show (T-1352); the flames and their light on a burning cannibal or animal are recorded and shown (T-2270, seen in game 2026-12-24); the flames the game moves onto the body of one that dies burning are recorded and shown on the body's copy (T-2271, seen in game 2026-12-24); those it leaves standing beside the body, as the burn was over before the swap, since T-2287 (seen in game 2027-01-02); in v0.24.504 right in start, place and count but out too late, not there after a jump while paused, 10% too large on a body: fixed in T-2311, v0.24.506; the flames' sound is the game's `event:/fire/burn_flesh`, recorded and started in the replay as often as in the run (PC 2026-12-24, counted, not compared by ear; T-2272 closed with no build); the flames a bat's or bird's body lights by itself, and a burn already running in a spot's start state or before the run are not (*Enemies*, T-0424, T-0426) |
| Megan: the girl, the change, the fight | yes | yes | yes | her body after the fight: *Enemies* |
| Timmy and the other people in cutscenes | mostly | cutscene replayed | cutscene replayed | Timmy, Megan carried and at the machine, the two who drag the runner (T-1215, not yet seen in game); the red man and the opening's people missing (I-0424) |

## The world

| What | Replay | Quick load | Full load | Missing, and whose |
|---|---|---|---|---|
| Buildings and blueprints, by the runner | mostly | yes | yes | the outline of a reinforcement on a defensive wall since T-2893 (new runs, seen in game 2027-01-02); logs put in one by one, what flies off a broken one wears its own mesh and a sprung deadfall's third stick falls (T-1624, seen in game), a broken fire's flames and light go with it (T-1630; for one lit before the run T-1890, not yet seen in game), crooked logs after a hit (a heap of whole copies until T-1589, not yet seen in game; a raft that was steered in the run is shown unhit), collapse, also of what the run built (T-1213, not yet seen in game); a stick put in is brown (T-1585, seen in game) and a ghost before that, also when it is still in the live blueprint (T-1587, not yet seen in game); from T-1588 on every building near the runner is recorded mesh by mesh, whatever is done to it, and seen from any distance (seen in game 2026-12-23; the double sled, glider and stones it still had are T-1622, not yet seen in game) |
| Trees cut or half cut, stumps, logs on the ground | mostly | yes | yes | notches, the fall and the stump (T-1210, not yet seen in game); logs with the dropped things (T-1195), leaf burst missing |
| Far trees, bushes, rocks, small plants beside the runner | yes (seen in game 2026-12-24) | - | - | as up close, wherever the watcher stands (T-1226; that they are there and drawn at any distance: T-2010; waterfalls and the rocks that belong to them: T-2846, seen in game 2026-12-31; suitcases and flare cases: T-2847, seen in game 2026-12-31); loose stones and sticks on open ground: as the run had them, within 40 m of the runner (T-2612, new runs, not yet seen in game) |
| Bushes bending round the runner | yes (a sapling seen in game 2026-12-31; it bent less than in the run, and once instead of twice: mended in T-2859, seen in game 2027-01-01) | - | - | the game's own bend, old runs too (T-2153); after a short jump while paused the game's time runs half a second for it (T-2848) |
| Bushes, saplings, plants cut | mostly | yes | yes | gone when cut (T-1210), a green bush's cut pieces fly (T-1220); a fern's and sapling's did not until T-1228, not yet seen in game; leaf bursts and splinters missing (I-0423) |
| Pickups taken (stick, food, story items, axes) | mostly | yes | yes | gone when taken, their far view too (T-1210, T-1223: tester-2 saw the far view stay, the fix is not yet seen in game); mushrooms, berries and mud too (T-1220, not yet seen in game); the round picture at a plant goes with it (T-2261, seen in game 2026-12-30); of a bush's berries the one taken goes, not another (T-2262, new runs, not yet seen in game) |
| Heads on stakes broken | no (I-1682) | yes, with their loot (T-2173, not yet seen in game) | whole, by the code (not in the save) | |
| Suitcases, crates, boxes opened or broken | yes | a crate: yes (T-2631, not yet seen in game); else ? | a crate: whole, by the code (not in the save); else ? | lid, what falls out, the pieces' flight (T-1211); the padlock goes as it opens (T-2849), one pushed up to 4 m before it was opened opens where it lay then (T-2850): both seen in game 2026-12-31. The push itself is recorded by nothing. What the runner takes out goes as they take it (T-2853, seen in game 2026-12-31) |
| Cave panels | yes | yes | yes | |
| Stalagmites, other breakables | yes | yes | yes | with the pieces' flight (T-1211, not yet seen in game) |
| Doors: cave, keypad, sliding, vault, built ones and gates | yes | yes | yes | T-1211; a defensive wall's gate that stood before the run turns (T-1227, one leaf seen in game); one built in the run opens by itself too (T-1580, seen in game); a built door's leaf (T-1581, seen in game); a gate built and used in the run while it still stands, and a door left open in the watcher's world shut until the run opens it (T-1582, seen in game); an old gate that stands the other way here turns with all its logs (T-1585, not yet seen in game); one the run never touched stands as the watcher left it (I-0628) |
| Elevators | yes | yes | yes | the car and its doors (T-1211, not yet seen in game) |
| The endgame: artifact, terminals, key cards used, power | partly | partly | partly | Timmy's machine, the end screens, the plane, the artifact put down (T-1211, not yet seen in game); slide shows and card readers' lamps (T-1220, the same); the artifact's colour and light switches missing (I-0426) |
| Caves and lab loaded where the runner is | yes | yes | yes | |
| Fires: camp fire, bush, tree, effigy | partly | yes | ? | camp fires and effigies lit, burnt, gone (T-1213, not yet seen in game); the flame's size by its fuel, burning bodies missing (I-0427); burning bushes, saplings and trees with their flames, darkening, smoke and burnt pieces in new runs (T-2292, not yet seen in game) |
| Traps set and sprung | mostly | ? | ? | sprung as recorded, a spike trap built in the run also as it is set (T-1213, T-1580, not yet seen in game); trip wires (T-1220, the same); a trap set again stands sprung until then (I-0427) |
| Food on a fire: raw, cooked, burnt, how long it still takes | partly | yes | yes | the picture as any part of a building's; T-2296 (Game/FoodKeeper) puts its age back, seen in game; a pot's time too since T-2860, for states captured from then on, seen in game 2027-01-01 |
| Garden, drying rack, water collector, storage shelves | partly | racks: yes (T-2802, seen in game 2026-12-30), food dried since the capture raw again for states from then on (T-2888, seen in game 2027-01-02); else ? | yes | log, stick, rock and food holders (T-1213, not yet seen in game); rabbit cage too; water, sap (T-1220, the same); weapon racks (guns seen in game) and garden beds since T-1583, a bow and the food and drying racks since T-1584 (all seen in game), armour since T-1587 (not yet seen in game), new runs only; one that stood before the run is not drawn when the watcher stood about 25 m or more away (T-1226's gap by the look of it, not proved); on a raft that rides on, what hangs on its rack stays where the rack last stood still |
| Log sled, raft, houseboat, glider, zipline | mostly | partly | partly | a raft built in the run that floated on by itself and still stands is seen too early and twice; they go with the runner, crane too (T-1214, seen in game 2027-01-02); the zipline's handle, the crane's ropes, the rock thrower (T-1220, the same); its flying rocks, logs on a zipline or on a sled that has moved missing (I-0429); a quick load puts raft and sled back (T-1214, seen in game 2027-01-02), a full load has the save's place |
| Ropes | ? | yes | yes | *World* |
| Time of day, sun and moon | yes | yes | yes | as recorded, jumps on the bar too (T-1212, seen in game); past nightfall the moon, the night's brightness and sounds too (T-1221, not yet seen in game) |
| Rain, snow, clouds, fog, thunder | mostly | yes | yes | as recorded (T-1212, not yet seen in game); no rainbow |
| Sleeping: the black screen, the hours gone | yes | n/a | n/a | black in first person as recorded, knock-outs and deaths too (T-1215, not yet seen in game), the clock as recorded (T-1212) |
| Cutscenes: opening, waking, keycard walk, endings | mostly | replayed | replayed | the body plays it, props and black screens as recorded (T-1215, not yet seen in game); the opening in the plane missing (I-0424) |

## On the screen

| What | Replay | Quick load | Full load | Missing, and whose |
|---|---|---|---|---|
| Red screen and shake of a hit | no | ended | ended | *Model* |
| Shake and blur of a blast | no | ended | ended | *Model*: `playerHitReactions.enableExplodeShake` plays `explodeShake` on the camera's animation, 1.2 s |
| Frost, water on the view, under-water look | no | ended | ended | *Model* |
| Blur and dark of the inventory and the book | no | n/a | n/a | *Bombs* |
| Camera sway, field of view | yes, first person; the field of view not seen yet | yes | yes | sway T-1185 (*Model*), field of view T-1344 |

## Sounds

A replay plays the sounds the watcher's world makes by itself (wind, sea,
birds; round the replay's camera, T-2815), and every other sound the run recorded (T-1196: built, not heard in
game yet). Runs recorded before it are silent. A load starts the world's sounds fresh and has nothing to bring back
except one that was running (a cutscene's is kept in step).

All of the game's sounds start in one call, so one recorder keeps them all:
steps, swings, hits, voices, pickups, book, bag, skinning, doors, fires,
cannibals and animals. Measured 2026-12-22: 220 a minute in normal play
(half of them birds and wind, not kept), 1,800 among six cannibals; at about
28 bytes each that is 3 KB a minute, 50 KB in a fight.

| Still missing | Whose |
|---|---|
| How a sound was set (a step's depth in water, its speed, blood): played with the defaults | *Bombs* (T-1196) |
| Birds, wind, water: the watcher's own, not the run's | on purpose |
| What the runner's own body makes in the water (`on_ocean`, `underwater_ocean`): neither recorded nor made round the camera | **nobody** (I-1295) |
| The loops of what the watcher holds (a burning torch) are paused meanwhile (T-1296, not heard in game yet) | on purpose |
| Music and stingers | **nobody** |
| Hidden live enemies are still heard | *Enemies* (I-0374) |
| The watcher's own live animals are not drawn (T-2331: the first way made the game stop them and came out of v0.24.506; rebuilt so the game still counts them as seen, seen in game 2027-01-02), but are still heard and can be bumped into. The dead ones, cannibals too, are not drawn either (T-2839, steps 1 to 3 seen in game 2026-12-31), nor their clubs and teeth (T-2840, clubs seen in game 2026-12-31, teeth not proved), nor the feathers of their birds (T-2892, seen in game 2027-01-02); other loose items of the watcher are; the club of one that dies in the run is not in the replay (I-1700) | *Enemies* |
| The game's mark for where the runner's throw would land (pale shaft and ring, from their view). The watcher's own is hidden (T-2273) | **nobody** (I-1721) |
| The blast of a worm or barrel in a run that also threw a bomb | *Bombs* (T-1195) |

## The check at the end

One run that uses as much of this as it can, filmed live and then as a
replay, laid side by side. In a survival game (not Creative), with a saved
start at a camp near a cave, by day, uploads off:

1. Capture the start, start the recording of the run and of the screen.
2. Open the book, turn three pages, close. Open the inventory, rest the
   cursor on two items, craft a bomb, close.
3. Lighter on and off; flashlight on; a torch lit and swung.
4. Hold E on a pickup, let go half way, then hold it through.
5. Kill a deer or a rabbit, skin it. Shoot two arrows, throw a spear.
6. Cut a tree half, then another down; cut a bush; pick up a log; put a
   blueprint down and add the log.
7. Light a fire. Throw a molotov, a flare and a timed bomb; stand close
   enough to the bomb to be thrown.
8. Let a cannibal hit you, then kill it and cut it.
9. Swim and dive near a fish; come out wet.
10. Climb down a rope into the cave, break a panel, open a crate, take a
    story item. End the run.
11. WATCH it in FIRST PERSON with the same screen recording. Then THIRD
    PERSON for the body and the clothes. Scrub back to step 5 and to step
    7 and play them again; play step 7 at the slowest speed.
12. Quick load the start and look at every thing the run touched. Then the
    same with a full load.

Take a picture from both films every 2 s and at each of the acts above;
note every difference as a row here: seen, heard, late by how much. For
the sounds listen to the two films one after the other, act by act.

A second, shorter run for the endgame: keypad door, elevator, a sliding
door, the change of Megan, the fight, her end.
