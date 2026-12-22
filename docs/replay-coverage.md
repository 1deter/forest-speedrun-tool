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

Where it comes from: `savestates.md`, `run-audit-and-replays.md`, the
keepers in `src/Game/*Keeper.cs`, the recorder (`src/Data/RunRecorder.cs`,
`AttemptFormat.cs`), the replay (`src/Modules/PracticeRunModule.*`).

## The runner

| What | Replay | Quick load | Full load | Missing, and whose |
|---|---|---|---|---|
| Place, view, stance | yes | yes | yes | |
| Body and arm animation (swing, block, jump, swim, climb) | partly | yes | yes | an official run records no animation or look (T-1079, *Model*); a landing, hit or knockback in progress is ended by a load, not resumed |
| Clothes, armour, warm suit | partly | yes | yes | the ghost wears what the watcher wears now, not what the runner wore (*Model*) |
| Armour pieces breaking off | no | ? | ? | *Model* |
| Blood and mud on the body and weapon | no | partly | partly | a load always washes; a captured bloody or muddy state comes back clean. Replay: copied from the watcher (*Model*) |
| Wet, cold, shivering, burning body | partly | partly | partly | the shiver is in the animation; frost and fire on the body are not. A load sets warm and not burning, whatever was captured (**nobody**) |
| Health, stamina, energy, food, water | yes, as numbers | yes | yes | the game's own bars show the watcher's (**nobody**) |
| Air under water, rebreather air | as numbers | ? | ? | worn or not is right (T-1081); the air left is not checked (**nobody**) |
| Poison, infection, sickness | as numbers | ? | ? | **nobody** |
| Hanging in a cave, waking up, the drag by cannibals | partly | ended | ended | the cannibal and rope of those scenes are not in a replay (**nobody**) |

## In the hands

| What | Replay | Quick load | Full load | Missing, and whose |
|---|---|---|---|---|
| Which item each hand holds | yes | yes | yes | |
| Lighter flame, flashlight beam, torch and burning weapon | no | ? | ? | *Model* |
| Flashlight battery, chainsaw fuel | as numbers at most | ? | ? | *Model* for the look; the amount after a load is **nobody's** |
| Upgrades on a weapon (feathers, booze, teeth) | ? | yes | yes | saved by the game; whether the ghost's weapon shows them is not checked (*Model*) |
| Poison or fire on the arrow, which arrow is on the bow | no | ? | ? | **nobody** |
| Logs on the shoulder | ? | yes | yes | *Model* |
| A blueprint before it is placed | no | yes | yes | **nobody** |
| Map, compass, walkman, camcorder, photo in the hand | partly | yes | ? | the item shows; what is on its screen or page does not (**nobody**) |
| Quick select, crafting on the move | no | n/a | n/a | goes with the inventory panel (*Bombs*) |

## Thrown and shot

| What | Replay | Quick load | Full load | Missing, and whose |
|---|---|---|---|---|
| Timed and sticky bombs, dynamite, their blast | yes; a worm's, barrel's or trip wire's blast not seen in game yet (T-1195) | removed, blast cancelled | removed | *Bombs* (T-1190). One in the air at the capture does not come back (**nobody**) |
| Molotov, flare, flare gun | yes, not seen in game yet | removed | removed | the fire a molotov leaves: *World* (T-1195) |
| Arrows, bolts, slingshot stones, flintlock shot | yes, not seen in game yet | ? | removed | *Bombs* (T-1195) |
| Spear, rock, stick, any dropped item, logs put down or from a felled tree | yes, not seen in game yet | yes | yes | *Bombs* (T-1195); one that is only pushed is not followed (**nobody**) |

## Menus and prompts

| What | Replay | Quick load | Full load | Missing, and whose |
|---|---|---|---|---|
| Interaction prompts and the hold bar | in first person, not seen in game yet | n/a | n/a | those inside the game's HUD (build, repair) are not recorded (**nobody**); *Bombs* (T-1192) |
| The survival book: open, page | in first person with the runner's cursor, not seen in game yet; opening and closing it shows no book | closed, page kept | closed, page kept | *Bombs* (T-1193) |
| Found entries, ticks and numbers in the book | in first person, not seen in game yet | yes | yes | the bars and the map's cells are the watcher's (**nobody**) |
| Inventory: open, the mat, the item under the cursor | the game's own inventory with the runner's items, hovers, mat and cursor, and the card at the hovered item, in first person; the models match in game, the card not seen yet | closed | closed | *Bombs* (T-1277, T-1281) |
| Notes, pictures, tapes looked at | no | ? | ? | *World*; a 100% run is full of them |
| Pause menu | a marker; the cursor and clicks are recorded, not shown | closed | closed | |
| The game's messages (item taken, "can't carry any more", GATHER ...) | hidden | partly | yes | **nobody** |

## Living things

| What | Replay | Quick load | Full load | Missing, and whose |
|---|---|---|---|---|
| Cannibals, creepy mutants, babies | yes | yes | yes | carried items and weapon light: *Enemies* |
| Their bodies after the kill, cut limbs | yes, not seen in game yet | removed when made since | cleared | cut-off pieces and the bits of a blown-up one, not seen in game yet: *Bombs* (T-1195) |
| Deer, boar, rabbit and the other land animals | yes | yes | ? | *Enemies*; a restored animal's flight is not kept |
| An animal's body, skinning it | yes, not seen in game yet | removed when made since | cleared | the hide and the knife in the runner's hands (*Model*); burnt and blown-up animals, not seen in game yet: *Bombs* (T-1195) |
| Fish, sharks | no | no (T-0429) | respawn | *Enemies* (I-0370) |
| Birds, a bird on the hand, geese | no | no (T-0429) | respawn | *Enemies* (I-0370) |
| Worms | no | ? | ? | *Enemies* (I-0370) |
| Burning, poisoned or bloody enemies | partly | partly | partly | a burnt skin's material shows; flames, burnt shading and fresh blood do not (*Enemies*, T-0424, T-0426) |
| Megan: the girl, the change, the fight | yes | yes | yes | her body after the fight: *Enemies* |
| Timmy and the other people in cutscenes | no | cutscene replayed | cutscene replayed | *World* |

## The world

| What | Replay | Quick load | Full load | Missing, and whose |
|---|---|---|---|---|
| Buildings and blueprints, by the runner | yes | yes | yes | logs added one by one, damage, collapse (*World*) |
| Trees cut or half cut, stumps, logs on the ground | no | yes | yes | a marker only (*World*) |
| Bushes, saplings, plants cut | no | yes | yes | *World* |
| Pickups taken (stick, food, story items, axes) | no | yes | yes | in a replay the item stays where it was (*World*) |
| Suitcases, crates, boxes opened or broken | no | ? | ? | *World* |
| Cave panels | yes | yes | yes | |
| Stalagmites, other breakables | no | yes | yes | *Enemies* has the line format (`w`) |
| Doors: cave, keypad, sliding, vault | no | yes | yes | keypad and sliding doors stay as the watcher's world has them (*World*) |
| Elevators | no | yes | yes | *World* |
| The endgame: artifact, terminals, key cards used, power | no | partly | partly | *World* |
| Caves and lab loaded where the runner is | yes | yes | yes | |
| Fires: camp fire, bush, tree, effigy | no | yes | ? | *World* |
| Traps set and sprung | no | ? | ? | *World* |
| Garden, drying rack, water collector, storage shelves | no | ? | yes | *World* |
| Log sled, raft, houseboat, glider, zipline | partly | partly | partly | the runner moves, the thing they ride does not; a raft is not put back by a load either (*World*) |
| Ropes | ? | yes | yes | *World* |
| Time of day, sun and moon | partly | yes | yes | right at the start; then it follows the watcher's clock, not the replay's speed or a jump on the bar (*World*) |
| Rain, snow, clouds, fog, thunder | partly | yes | yes | right at the start, then rolls its own (*World*) |
| Sleeping: the black screen, the hours gone | no | n/a | n/a | *World* |
| Cutscenes: opening, waking, keycard walk, endings | partly | replayed | replayed | the body plays it; props, cuts and black screens do not (*World*) |

## On the screen

| What | Replay | Quick load | Full load | Missing, and whose |
|---|---|---|---|---|
| Red screen and shake of a hit | no | ended | ended | *Model* |
| Shake and blur of a blast | no | ended | ended | *Model*: `playerHitReactions.enableExplodeShake` plays `explodeShake` on the camera's animation, 1.2 s |
| Frost, water on the view, under-water look | no | ended | ended | *Model* |
| Blur and dark of the inventory and the book | no | n/a | n/a | *Bombs* |
| Camera sway, field of view | partly | yes | yes | the look is recorded, tilt and field of view are not (*Model*) |

## Sounds

A replay plays the sounds the watcher's world makes by itself (wind, sea,
birds), and every other sound the run recorded (T-1196: built, not heard in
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
| The loops of what the watcher holds (a burning torch) are paused meanwhile (T-1284, not heard in game yet) | on purpose |
| Music and stingers | **nobody** |
| Hidden live enemies are still heard | *Enemies* (I-0374) |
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
