# Changelog

Newest first, one short section per release, written for runners. CI puts
the section for a tag into its GitHub release, and the in-game **Updates**
tab shows it: what an update brings, and what the installed version
changed. A tag without a section here fails the release build.

Each pre-release bullet starts with New:, Changed: or Fixed:. A stable
release (a milestone) has one section grouped under those three headings,
covering every pre-release since the last stable one.

## v0.24.560 - 2027-01-02

- Fixed: RESTART or a Quick load with an unfinished wall reinforcement in the start state no longer doubles what it costs or leaves its white outline on the wall. With an unfinished platform bridge it no longer causes an error inside the game.

## v0.24.559 - 2027-01-02

- Fixed: In a replay, the white outline of a reinforcement put on a defensive wall shows until it is finished (new runs).
- Fixed: In RUNS, only one category is lit at a time, the one ENTER or A opens.

## v0.24.558 - 2027-01-02

- Changed: Recording a run costs less: the search for buildings near you took up to 0.9 ms of a frame every 1.5 seconds and now takes at most 0.1 ms at a time.
- Fixed: Feathers of your own birds no longer fall through the picture of a replay.

## v0.24.557 - 2027-01-02

- Fixed: RESTART, a Quick load or Go at the crane or at the rock thrower's seat puts you back at the spot, free to walk. A chair you were taken out of takes the next E.

## v0.24.556 - 2027-01-02

- Fixed: Jumping in a replay no longer starts an animal's call from earlier in the run.
- Fixed: Raw food on a drying rack that dried since your start state was taken is raw again after RESTART or a Quick load. Needs a new start state.
- Fixed: Replays: an enemy that dies while burning goes on burning on the ground as it did in the run, also when its burn was nearly over. Runs recorded before this version stay without those flames.
- Fixed: RESTART, a Quick load or Go while rowing a raft or houseboat, or sitting in a chair, puts you back at the spot, free to walk.

## v0.24.555 - 2027-01-02

- Fixed: Replays: the game's health dial no longer blinks while a replay is paused or finished, and blinks at the replay's speed while it plays.

## v0.24.554 - 2027-01-01

- Fixed: An open list's scroll bar can be dragged, it no longer closes the list.
- Fixed: In an open list a row in view is always lit after the mouse wheel, so ENTER picks what you see.
- Changed: Long event names are shorter, so they fit their row.
- Fixed: The arrow on a closed list grows with the screen above 1920x1080, as its text does.

## v0.24.553 - 2027-01-01

- Fixed: Practice: one click on a spot while typing in Find picks it.
- Fixed: After a new best the labels on the run line show what you gained, not 0.000.
- Fixed: The run lines' labels and dots no longer lie over the game's pause menu and Options.
- Fixed: A letter typed in a list or a number on the game's Options pages no longer fires the hotkey bound to it.
- Fixed: Live session: the last line of the steps, how to click, is no longer cut off.

## v0.24.552 - 2027-01-01

- Fixed: Alt+Enter twice from BORDERLESS is BORDERLESS again, and the game's WINDOW MODE row says what is on.
- Fixed: Replays: a paused replay stands still about 2.5 seconds after a jump into a cave, no longer 6.
- Fixed: Practice: letters left in Find no longer come back and hide a downloaded spot picked by name.
- Fixed: Practice: an own spot picked by name while ONLINE shows opens on LOCAL.

## v0.24.551 - 2027-01-01

- Fixed: A captured cave cannibal that was the only one of its family comes back with a quick load, and the family beside it stays whole.
- Fixed: In a replay the pieces of a broken molotov lie and burn where they flew (new runs).
- Fixed: The timer's panel, the results and the line labels show the same differences as the Practice page, also at 3 decimals.
- Fixed: Practice: a downloaded spot picked by name or on the map opens on ONLINE, where the right side used to stay empty.

## v0.24.550 - 2027-01-01

- Fixed: In a cave, cannibals face the way they did when you made the savestate, sleeping ones too, and awake ones no longer run off in the moment before a start waits for your first move.
- Fixed: A cave cannibal that died since you made the savestate comes back with a quick load too, not only with a full load. One that was alone in its group next to another group is the exception for now.
- Fixed: Replays show the rock and the molotov a multi-thrower shoots, the stone of a slingshot and the fire a molotov leaves on the ground (new runs).
- Fixed: A paused replay shows the flames of a fire at once when you jump into it, as they were in the run.

## v0.24.549 - 2027-01-01

- Fixed: Cannibals stand where they were captured right after a load, no longer at their camp for the first moment.
- Fixed: Your own pot of stew on a fire is no longer thrown down beside it by a restart, a replay or a load, and the stew goes on cooking from where it was (savestates made from this version on).

## v0.24.548 - 2027-01-01

- Fixed: Cannibals asleep when you made a savestate lie asleep right after a restart or a load, also while a spot waits for your first move. None of them stands awake now and then any more. Savestates made before this version still show them on their feet at first.
- Fixed: In a replay, bushes and saplings bend as far round the runner as they did in the run. How far depends on the frame rate, so it can differ if you watch at another one than you ran at.
- Fixed: Cannibals awake when you made a savestate face the way they did after a restart or a load (savestates made from this version on).

## v0.24.547 - 2027-01-01

- Fixed: Replays: a fire no longer burns before the runner lights it, in runs already recorded too.
- Fixed: Replays: with your own field of view the picture goes straight to the runner's book and back.
- Fixed: Replays: words in the world, such as Bomb went off, no longer lie over the runner's open bag.
- Fixed: Replays: no white box as a building breaks in a run recorded with RecordBuildings off.

## v0.24.546 - 2027-01-01

- Fixed: Savestates: what you took at the snow camp stays taken after you make or load a savestate, after a Quick load and after you leave a replay. Savestates made before this version can still bring it back.

## v0.24.545 - 2027-01-01

- Fixed: Savestates: one made on the surface no longer leaves you stuck in the ground when you load it in a cave, or while a replay shows a cave.
- Fixed: Replays: what you took from a camp stays taken after you watch a run that goes into a cave.

## v0.24.544 - 2027-01-01

- Fixed: Suitcases near you no longer vanish at every second Quick load.
- Fixed: Replays: what the runner takes out of a suitcase or flare case goes in the replay too.
- Fixed: Replays: your own burning weapon no longer lights the picture, and the mark for where your own throw lands is not in it.
- Fixed: 100%: every group keeps its heading while a long own list scrolls.
- Fixed: Edit HUD > Inputs: SURE? stands level with ADD KEY.

## v0.24.543 - 2026-12-31

- Fixed: Replays: suitcases and flare cases stand where the run was, also when you are far away from it.
- Fixed: Replays: a suitcase the runner pushed before opening it opens in the replay too, and the padlock goes as it is opened.
- Fixed: Replays: after a jump while paused, bushes and saplings beside the runner lie as in the run.
- Fixed: Replays: a run that starts in a cave is as dark as it was, also when its replay is paused at once.

## v0.24.542 - 2026-12-31

- Fixed: Replays: waterfalls and their rocks stand where the run was, also when you are far away from it.
- Fixed: Replays: a replay paused inside a cave gets as dark as the run was there.
- Changed: Runs: when the website doesn't have a category's run spot, RUN NOT STARTED says to tell the moderators.

## v0.24.541 - 2026-12-31

- New: Options > CONTROLS: SENSITIVITY UNIT shows the mouse sensitivity as CM or IN, the distance your mouse travels for a full turn. Type your mouse's DPI in the MOUSE DPI row under it. GAME is the game's own number, as before.
- Changed: Options > CONTROLS: the overlay's rows look like the game's own.
- Fixed: Runs: after a stopped run of a run spot the notice says that the next run starts at the spot again, not with a new game.

## v0.24.540 - 2026-12-31

- New: Options > CONTROLS: one MOUSE SENSITIVITY row for both directions. Tick SEPARATE X AND Y to set them apart; if yours differ already, they stay as they are and the tick is on.
- Fixed: Practice: the small hitch shortly after a finish, from the ghost's clothes, is gone.

## v0.24.539 - 2026-12-31

- Fixed: Practice: a club, stick or rock that belongs to a start state no longer vanishes on a restart after that state was fully loaded, or after the game was started again.
- Fixed: Replays: clubs dropped by your own cannibals are no longer in the picture.

## v0.24.538 - 2026-12-31

- Fixed: Replays: the bodies of your own dead cannibals and animals, and pieces cut off them, are no longer in the picture.
- Fixed: Notices: a short notice no longer has empty space behind its text.
- Fixed: Updates: the grey line under the version and the Tool row stand where they belong.

## v0.24.537 - 2026-12-31

- Changed: Replays: your own living enemies and animals are hidden in every replay, also when the run recorded none, and carry on afterwards.
- Changed: Command line: terrainpixelerror is no longer offered, because it does nothing that lasts.
- Fixed: Replays: the flames of your own burning cannibals no longer show in a replay, and after a jump a burning cannibal's flames are where its body is.
- Fixed: Practice: the first finish on a spot no longer hitches from setting up the ghost.
- Fixed: Runs: HOST LEFT waits until a teammate has control, also when their own tool made no attempt.

## v0.24.536 - 2026-12-31

- New: Runs: a teammate in a co-op run is told when the host has left (HOST LEFT).
- Fixed: Runs: RUN NOT STARTED is said once more as a teammate gets control.
- Fixed: Practice: a head on a stake broken since a state was made is back after a RESTART, and its loot is gone from the ground.
- Fixed: Replays: watching a replay of the boss fight no longer shows your own living boss beside the recorded one. She stands still meanwhile and carries on afterwards.
- Fixed: Edit HUD > Inputs: the hints of ADD KEY and DEFAULT KEYS no longer cover SURE? or the reason a key can't be shown.

## v0.24.535 - 2026-12-31

- New: Runs: official co-op runs. HOST on a co-op category opens the game's own HOST GAME screen, and your teammates' tools join the run by themselves. Every player has their own clock, and the run ends when everybody is at the end panel. Tried with two players so far.
- New: Website: a co-op team is one row, timed by its slowest player.
- New: Replays: a replay far from where you stand has the sound of water and of wind in the trees.
- Changed: The first load after a game start no longer stops a background thread of the title screen, as a precaution against a rare crash.
- Fixed: Replays: the last short blips of sound around a paused replay, as the free camera stops and on the way out.
- Fixed: Runs: the comparison key waits until an official run is over, and 100% stands under FULL GAME.
- Fixed: Runs: a run's log that was sent twice keeps its verdict, and a long log gets more time to be sent.
- Fixed: Practice: a finish that couldn't be saved no longer costs the old best its replay, and the checkpoint key no longer restarts over a loading screen.
- Fixed: Times just under a whole minute no longer read 00:60.000.
- Fixed: Website: a run is judged by the category it was started in, and a category isn't saved over somebody else's newer version.

## v0.24.534 - 2026-12-31

- Fixed: Practice: a mushroom or berry you had taken before saving a state no longer comes back when you quick load it. Right after a full load it can still stand there for a moment.
- Fixed: Replays: a cave a runner got into without using its entrance was shown lit in the replay (new runs).
- Fixed: Replays: a run that starts inside a cave is dark in its replay from the first second (new runs).
- Fixed: Replays: the short sounds that slip through around a paused replay (a free camera flight, RESTART, ESC) are shorter and fainter. Known: a sound of about 0.1 s can still be heard.

## v0.24.533 - 2026-12-30

- Fixed: Practice: loading a state no longer removes berries, plants or mushrooms nobody took. After a Quick load of an older state they could be gone until the next Full load.
- Fixed: Practice: a mushroom or stick you took no longer stands there twice after a restart or in a replay. Known: a mushroom you took before saving a state can still be back after the first Quick load of that state.
- Fixed: Replays: in a paused replay the glint on pickups stands still and nothing is heard, also just after WATCH or a jump on the bar. A burning torch or a bomb's fuse goes on after the pause instead of starting over. Known: a very short sound can slip through after a long free camera flight.
- Changed: Runs: a category's rules in the game are the same lines the website shows.

## v0.24.532 - 2026-12-30

- Fixed: Replays: when a berry was taken, the replay hides that berry and leaves the others on the bush. New runs only. Known: a plant that stands twice in your own world (after a teleport away from it) can leave one standing in the replay, and a berry can be missing from its bush after a replay there. A Full load puts both right.
- New: Runs: a category can be played on Normal or Hard, as 100% is. Both are offered to start on.
- Fixed: Runs: a banned move that the category's own rules already name is no longer listed twice.

## v0.24.531 - 2026-12-30

- Fixed: Practice: after a Full load, a pickup you already own was counted as taken over and over. That made Quick loads slower and slower, up to several seconds, and filled run files. They now stay as quick as before.
- Fixed: Practice: things on weapon racks, explosives holders, food racks and rock throwers are there once after a Quick load, a restart or a replay. Each load used to add another copy that couldn't be taken.
- Fixed: Replays: the round picture at a taken plant or berry goes away with it, in old runs too. Known: berries you left on a bush can be missing in a replay when another one on that bush was taken.
- New: Replays: the keys on the book's crafting page are shown. New runs only.
- Fixed: Replays: the outline round a building plan in the book has the game's own colour. New runs only.

## v0.24.530 - 2026-12-30

- Fixed: Lakes no longer go missing in a replay, or after a restart out of the water.
- Fixed: Practice: a half-cut tree goes down when you Quick load a state in which it is felled, and stumps no longer pile up inside each other.
- New: A replay of an online run lists that run's own splits, also for a spot you don't have or have in another version.
- New: WATCH loads the start of an online spot you haven't downloaded.
- Changed: A finished run is sent a second after the finish, so sending adds nothing to the finish's own frame. A game closed before that sends it at its next start.
- Changed: Recording with the survival book open costs less.
- Fixed: Replays: a link under the cursor in the book has the game's own faint colour, not white. New runs only. Known: the outline round a building plan is light blue in a replay, and the keys on the crafting page are missing.

## v0.24.529 - 2026-12-30

- Fixed: Practice: saved states no longer double in size with every replay where a defensive gate stands. That made a replay take 20 seconds and more to start. A state you saved while it was swollen stays slow until you save it anew.
- Fixed: Practice: trees felled by a bomb stand again after a load, and are there at a replay's start. Known: a half-cut tree stays standing after a Quick load of a state in which it is felled.
- Fixed: The timer shows the running time while you watch a replay.
- Fixed: Replays: the first picture no longer shows the runner's body from behind.
- New: Replays: the book's tabs rise under the runner's cursor, and the options pages show the overlay's own rows. New runs only. Known: a link in the book lights up white all over, in the game only its outline does.
- Changed: Replays: the timeline spans the full width again. The game's stat dial moves up while the replay bar shows.
- Changed: Practice: old runs are packed in a pause before the first move too.

## v0.24.528 - 2026-12-30

- Fixed: Replays: the whole flock of geese is there. Up to 16 birds and geese are recorded at once, before it was 8. New runs only.
- Fixed: After an update, a restart no longer opens the game without Steam and without your saves. If Steam can't be reached, a window says what to do. This works from the next update on, because the restart to this one is still done by the old version.
- Changed: The first finish after a game start no longer builds its screen in that moment. In one test the finish took 23 ms, before it was 44 to 60 ms.

## v0.24.527 - 2026-12-28

- Fixed: 100%: in the held Missing list each group's heading stands right over its own items, with the space above it.
- Fixed: Practice and Edit HUD: the hint over a grey TIMES or DELETE stands beside the word at every window size and covers no row.
- Fixed: Replays: a bird that dies beside a wall as it breaks is meant to show once, not twice. This one has not been seen in game yet. New runs only.

## v0.24.526 - 2026-12-28

- Fixed: Replays: enemies and animals move at the speed they had in the run. Their moves ran ahead a little and were set back again, most of all on fast ones. New runs only.
- Fixed: Practice: the hint over the grey TIMES stands beside EDIT, no longer over the Name row. Known: at 2560x1664 it doesn't fit there yet.

## v0.24.525 - 2026-12-28

- Changed: A Quick load covers more ways a pickup you took can be hidden or moved, such as the bottles that lie scattered in caves.
- Fixed: The game's Options: an open list no longer cuts a row of the page in half at its lower edge.

## v0.24.524 - 2026-12-27

- New: A category can ban moves. A banned one stands in its rules, such as "No bomb boosts".
- Fixed: A crate or cave panel you broke since a capture is whole again after its Quick load, and what fell out of it is gone. One broken before the capture stays broken. Known: loose things from a break are gone if you load an older capture in between.
- Changed: The log's line for each WATCH also says what the frame did before the click and whether a memory clean-up fell in it. The stop when WATCH starts is still about 0.3 seconds in a large base.

## v0.24.523 - 2026-12-27

- Changed: The short stop when WATCH starts is about half as long in a large base: 0.2 to 0.3 seconds, it was 0.4 to 0.5. At a spot without a start state it changes little so far.
- Fixed: Replays: an error in the log when a replay hid your own buildings while the game looked for paths.
- Fixed: Starting the game without Steam no longer makes a problem report.

## v0.24.522 - 2026-12-27

- Fixed: Typed line: a key you type out whole is the one you get. `rebind replay pause p` binds P; it used to take PAUSE.
- Fixed: Typed line: over a menu page its panel is solid, so the page's words no longer show through it.
- Changed: The log has one line for each WATCH that names what its longest frames were made of, to find where the short stop at its start comes from.

## v0.24.521 - 2026-12-27

- Fixed: After you cut a sapling at a spot, every RESTART puts its loose sticks back where they lay in the start, also after a new game start. Capture an older start anew for this.
- Fixed: Replays: a fire lit in the run no longer shows its unlit sticks among the burning ones. New runs only.
- Fixed: Replays: a fire lit where another one broke earlier in the run has its flames. New runs only.
- Fixed: Replays: the loose stones and sticks on the ground are the run's, not yours. Yours are back when you leave. New runs only; a run's file grows by about a tenth.
- Changed: What recording a run's first broken building needs is made ready before the run, so that it should cost less time in the run.

## v0.24.520 - 2026-12-26

- Fixed: A RESTART in a cave: the cannibals stay where they were in the start. Some used to end up on the land above the cave. The same after you leave a replay.
- Fixed: Replays: after a jump, a bush the runner walked into leans about as it did in the run.
- Fixed: Replays: after a jump while paused, a fire lit in the run has its flames and smoke.
- Fixed: Replays: the loose sticks of a cut sapling lie there, and go when they went in the run. New runs only.
- Fixed: Replays: what falls from a broken weapon rack lies there as in the run. New runs only.
- Fixed: The menu's ESC key beside BACK has its right size.

## v0.24.519 - 2026-12-26

- Fixed: Replays: the sun and the shadows stand where they stood in the run. New runs only.
- Fixed: Replays: a building or an armour mannequin some metres away has the near or far look that the run showed. New runs only.

## v0.24.518 - 2026-12-26

- Fixed: Leaving a replay with ESC while it loads, near or in a cave: your own cannibals come back and the replay's no longer stay in your game. This was the known fault of the last two versions. Known: cannibal babies aren't put back, and in a cave it can take up to 10 seconds, with some of them at other places than before.
- Fixed: Settings > KEY REMAPS has plain words for the game's attack, block and look actions (it said FIRE1, ALTFIRE and MOUSE_X). Typing the old names still finds them.
- Fixed: Edit HUD: the timer's sample shows as many decimals as you chose, in its split times and deltas too.

## v0.24.517 - 2026-12-25

- Fixed: A Quick load now ends the game's `cavelight` lamp and a typed `speed`, as a Full load already did. If you light the lamp and watch a replay, it's lit again when you leave the replay.
- Fixed: The game's Options > DISPLAY and CONTROLS: the sliders' numbers stand in line with the other values.
- Fixed: Edit HUD no longer opens with one of the game's Options pages showing under it.
- Fixed: Command line: `open settings key remaps` works before you have opened Settings once.
- Fixed: 100% list: ALL and MISSING stand at the same height as the other pages' words.

## v0.24.516 - 2026-12-25

- Fixed: When you press ESC while a replay is still loading, your own game and what you held come back a little sooner. Known: if you or the replay's start is in a cave, that ESC can leave you with other cannibals than before. That was so already and gets its own fix.
- Fixed: Command line: the key names are easier to read on small screens.
- Fixed: Views > RUN LINES: in the preview, a mark's name no longer lies over the ghost's marker.
- Changed: When a practice spot has an end but no start, the log now says that this is why it can't be timed.

## v0.24.515 - 2026-12-25

- Fixed: A start with carried logs now has them on your shoulder after a restart from swimming and with a Full load.
- Fixed: Settings > KEYS: at the end of the list the last keys keep their title.
- Fixed: Small screens: no list in Settings ends on a title alone, and Practice > TIMES shows the names of your splits. Known: at 1024x768 long names are cut to a few letters.
- Fixed: Views > RUN LINES: in the preview, a mark's name no longer lies over the figure.

## v0.24.514 - 2026-12-25

- Fixed: Watching a replay no longer costs you anything of your own: armour, suit, rebreather, clothes, weapon upgrades, quick slots, carried logs and battery are back when you leave it. WATCH takes about half a second longer to start.
- New: The game can't be saved while a replay is on or your own game is still coming back after it. It says GAME NOT SAVED and why.
- Fixed: Quick loads no longer change an upgraded weapon. Each one used to add its feathers again, so it got weaker and faster every time.
- Fixed: Logs you carry no longer stay on your shoulder after a Quick load to a start without any. Known: a start with two carried logs still loads without them after a restart from swimming or with a Full load.
- Fixed: Nothing hurts you or your armour while a load runs or a practice spot waits for your first move.
- Fixed: Settings > KEYS: the last key of a group keeps its title above it, and a click on a title no longer changes a key hidden under it.
- Fixed: In a replay, names of marks in the world no longer show over the input overlay.
- Fixed: Key names in the F2 menu are easier to read on small screens.
- New: Command line: `open views world`, `open views run lines` and `open views replay` open those pages (practice tools).
- Changed: RUN NOT STARTED says so when the site doesn't have a category's save, instead of "try again".

## v0.24.513 - 2026-12-25

- Fixed: A saved run that was cut short, by a crash for example, no longer counts as a finished run.
- Fixed: Runs tab: your best time stays the same before, during and after a run. Runs from an older version of a category show as OLDER VERSION and don't count.
- Fixed: Runs tab: categories that start from the site's own save show your best time, not NO RUN YET.
- Fixed: Loading a save during an official run now ends the run.
- Fixed: Runs page: next to another runner's run, your best time stands in the TOTAL row, not beside a split.
- Changed: RUN NOT STARTED says in plain words what is wrong. Known: if the site doesn't have a category's save, it still says "try again".
- Fixed: Notices no longer cover the timer with splits.

## v0.24.512 - 2026-12-25

- Fixed: Full loads no longer get slower the longer you play. The game kept every earlier world in memory.
- Fixed: After a restart with a Full load, a lighter that was lit lights again at its first strike. Known: with the lighter or a blueprint in hand, a spot that waits for your first move is ready up to half a second later than with the axe.
- Fixed: Notices no longer cover the run code. The code also stays in view over the F2 menu, wherever you put it.
- Fixed: Runs tab: a saved run that can't be read shows as NOT READ, not as NO RUN YET. Known: a best time from an older version of a category goes away once you play that category.
- Changed: The timer has a thin line between the splits and the clock.

## v0.24.511 - 2026-12-24

- Fixed: After a restart with a Full load in snowshoes or a warmsuit, a spot that waits for your first move is ready about 2 s sooner. Known: with the lighter it takes about half a second longer than with the axe.
- Fixed: Runs tab: a new best shows right after the run, not one run later.
- Fixed: Runs tab: the spawn map follows the arrow keys, and "Back to Best: the category changed." is gone when you open the menu again.
- Changed: Runs page: every setting stands the same small gap after its name, and the tables line up. WATCH is grey, it does nothing yet.
- Fixed: Finish screen: Decimals and Load-removed time change a finished run at once.
- Fixed: A time difference that rounds to zero shows no plus or minus. Its colour still says faster or slower.
- Fixed: In a replay the flames of your own burning animal are hidden with it.

## v0.24.510 - 2026-12-24

- Fixed: In a replay a building goes out of sight at the distance where the game stops drawing it. Older runs too. Known: it goes at the exact distance, the game a few metres or a moment later.
- Fixed: In a replay the ropes of a large raft should lie where they did in the run. For runs recorded from this version on.
- Fixed: While a replay hides your own animals, they have their own look back at the end of every frame. Known: the flames of your own burning animal still show.

## v0.24.509 - 2026-12-24

- New: A run's own page on the website shows its buildings and markers, as the spot's page does. Older runs too.
- Changed: The website calls a wall's piece Wall, and each piece shows as a blueprint until it is finished. The pale boxes are for runs recorded from this version on.
- Fixed: A floor's box on the website covers the whole floor. Older runs too.
- Fixed: Blood, rain and smoke look as in the original game again, the dark patches around blood are gone. This costs about 0.3 to 0.4 ms a frame.
- Fixed: The first building of a run no longer takes longer to record than the others.

## v0.24.508 - 2026-12-24

- New: Save loads are about 4 seconds shorter in the practice tool.
- New: Settings > PERFORMANCE > Load times as in official runs, to practise with the game's own loads.
- Changed: Official runs have the game's own load at the vault door again; the practice tool keeps the smooth one.
- Fixed: Your own live birds, fish and animals no longer show in a replay beside the run's. They are there again after it. Known: with many of them near, a replay takes about 0.2 ms more a frame.
- Fixed: In a replay the eat picture no longer floats over a fire once the runner has eaten the food.
- Fixed: RESTART, Quick load and Full load put food back on a fire where it lay, no longer a bit too low.
- Fixed: A Quick load right after a capture keeps tapes and other story items away that you had taken. Known: one can show for a moment after a Quick load.

## v0.24.507 - 2026-12-24

- New: The buildings of official runs show as boxes on the website's map, on the spot's page. For runs recorded from this version on. Known: a floor's box is too small.
- New: The replay bar, the event list, the replay's labels and the website say what hit you, such as Hit by cannibal. For runs recorded from this version on.
- Fixed: A run whose first death takes you to Cave 2 replays on the surface until you wake up there, and in the cave until you walk out. Older runs too, if your death is in them.
- Fixed: In a replay the house and flag pictures at a building are as large as in the run, at every screen size. Older runs too.

## v0.24.506 - 2026-12-24

- New: Replays show bushes, saplings and trees that burn. For runs recorded from this version on. Known, in replays: your own live birds and animals show beside the run's, and an eaten piece of food can leave its icon over the fire. Hits by enemies do not say who hit.
- Changed: A capture or a new spot is refused while a cave door moves you, with a word why. A checkpoint reached in that moment is captured right after it.
- Fixed: RESTART, Quick load and Full load put the food on a fire back as it was, raw, cooked or burnt. Known: a piece put back can lie about 0.3 metres too low.
- Fixed: In a replay the flames on a burning cannibal or animal go out when they did in the run, and show at once after a jump while paused. For runs recorded from this version on.
- Fixed: In a replay a bush you jump back into lies down at once and stays so.
- Fixed: In a replay the open bag is red after a hit as it was in the run. For runs recorded from this version on.
- Fixed: In a replay a broken building should no longer throw white boxes, and a wall should no longer vanish for a moment as the runner walks away from it. For runs recorded from this version on.

## v0.24.505 - 2026-12-24

- New: In a replay the small plants, trees and rocks near the runner are there however far away from you the runner is. Known: starting WATCH can take about 0.1 seconds longer, and after a replay that began about 500 metres away from you the first picture has no large trees near you. The flames on a burning cannibal can last a few seconds too long, and a run in which you were captured at your first death shows its start with cave lighting and no trees.
- Changed: The replay bar, the event list and the website name what was crafted, killed and built in plain words, such as Crafted axe or Leaf shelter. Older runs too.
- Fixed: While you type in the search menu no key or click reaches a box behind it, so ENTER no longer deletes a spot whose DELETE box was still open.
- Fixed: After a replay the meat in your bag has as long left as it had before. Known: a restart does not set back food on a fire.
- Fixed: Saving within a few seconds after a replay keeps the small plants around you.

## v0.24.504 - 2026-12-24

- New: The search menu (/) does more by typing: change a practice spot (edit, renamespot, duplicatespot, starthere, cleartimes, deletespot), its online copy (downloadspot, sendspot, removespot, deleteonline), values on the HUD, features and keys (hud, set feature, rebind), a run's difficulty and plane spawn, and it opens Updates, problem reports and the 100% list. What deletes or sends asks for ENTER twice. Known: ENTER typed while a DELETE box is open behind the menu answers the box and deletes the spot.
- New: Replays show the flames on burning cannibals and animals, also while one dies and on its body. For runs recorded from this version on. Known: the flames can last a few seconds too long, and after a jump while paused they show only once it plays.
- Fixed: In a replay a bush the runner stands in lies flat as it did in the run. Known: after a jump within the same bush it can stand up for a few seconds.
- Fixed: The red edge after a hit follows the run also when the replay is paused or you jump in it. Known: the open bag can miss it.
- Fixed: Cannibals and thirst no longer leave blood on your own character or screen while you watch a replay or fly in noclip.
- Fixed: A Quick load, restart, Go or WATCH within a few seconds of going through a cave door puts you at the spot, no longer far away from it.
- Fixed: WATCH no longer takes the short extra moment to start that v0.24.503 brought.

## v0.24.503 - 2026-12-24

- New: The search menu (/) can do much more by typing: do and an action's name does what its key does, open goes to a page of Settings or Practice, savespot saves a spot, watch starts a replay, compare picks what you run against.
- New: Official runs record your keys, quick slots, deaths and pauses, so their replay shows them as a practice run's does. For runs recorded from this version on.
- Changed: While you watch a replay your own fires, food, effigies and rain collectors stand still and go on afterwards. Known: after some replays the meat in your bag can have up to about 30 seconds more or less left.
- Changed: The MODE button is gone. There is one menu now, with the search menu on top of it; your settings are kept.
- Fixed: With your own Esc menu open during a replay, the runner's menu and the replay bar no longer lie over it.
- Fixed: In a replay a building that is repaired no longer loses pieces for a moment.
- Fixed: In the game's Options the first step with the gamepad or the arrow keys after the mouse has moved lights its row too.

## v0.24.502 - 2026-12-24

- New: Replays show the two colours of Ghost building tint as the runner had them in the Options. For runs recorded from this version on.
- Changed: With your own Esc menu open during a replay, no run lines, markers or names are drawn over it.
- Fixed: Entering a cave on foot now freezes the game once instead of twice. Known: a Quick load within about a second of going through a cave door can put you far from the spot; load again.
- Fixed: In a replay a fire that was already burning before the run burns, and goes out when it is broken as it did in the run. For runs recorded from this version on.
- Fixed: In a replay a broken building stays broken until a load brings it back, and a log that comes off is no longer drawn twice. Known: a damaged building that is repaired can lose some of its pieces for a moment.
- Fixed: In the game's Options, a step with the gamepad or the arrow keys lights the row you are on, and only that one. Known: the first step after the mouse has moved lights nothing.
- Fixed: Edit HUD > Values > Corner marks TOP LEFT on every screen size while the values are at their usual place.

## v0.24.501 - 2026-12-24

- New: Replays show the runner's pause menu and Options in first person, with the pointer and the values they changed. For runs recorded from this version on. Known: the two colours of Ghost building tint are missing.
- New: Replays show the game's icons over buildings (house, hammer) as the runner saw them, in first person. For runs recorded from this version on.
- Changed: In a replay, trees, bushes and small plants near the runner look as they do up close, also away from where you stand. Turn it off with ReplayFarViews in the config file. Known: more than about 400 metres away from you, small plants and some large trees can still be missing.
- Fixed: After a replay your bombs and arrows have their own upgrades again, not those of the spot's start.
- Fixed: Entering a cave on foot often freezes the game once instead of twice.
- Fixed: Taking out an item for the first time in an official run no longer costs a small hitch.

## v0.24.500 - 2026-12-24

- New: Official runs record how you look and move, so their replay shows the clothes, the item in your hands, jumps, crouches and swings, and the lighter's flame. For runs recorded from this version on.
- New: A gamepad moves the category list and page on the Runs tab and the lists in the game's Options: up, down, A and B. Known: not yet tried with a real gamepad.
- Changed: The sliders in the game's Options look like the ones in Settings, and the row you are on has a yellow thumb.
- Changed: On screens above 1080p, the names and times shown in the world grow with the screen, and a new install starts with a HUD of the right size. An existing layout stays as it is.
- Changed: RESTART TO INSTALL comes back in about 20 seconds with your own saves when Steam still thinks the game is running. This works from the next update on, because the restart to this one is still done by the old version.
- Fixed: Entering or leaving a cave with the map no longer freezes the game several times in a row. One freeze as you enter is left.
- Fixed: A small hitch every two seconds is gone.
- Fixed: In a replay the camera stands where the runner's was. It ran ahead of it before. For runs recorded from this version on.
- Fixed: In a replay flames, light and smoke go out when the fire breaks. Known: a fire that was already burning before the run can stay dark or go out too early, and a broken building can show again before a load brings it back.
- Fixed: With the freecam on at the title, a click on a slider's number no longer starts typing.

## v0.24.499 - 2026-12-23

- New: Replays show every building near the runner as it stood in the run, piece by piece: put up, hit, opened, rowed or falling apart. For runs recorded from this version on. Known: when a lit fire is broken, its flames and light burn on in the replay.
- Changed: On a screen of another shape than the one you made your layout on, the timer, the input overlay and single values keep their distance to the nearest side or the middle. One you placed there before may sit a little differently and need one more drag.
- Changed: The notes in Edit HUD are a little smaller than the rows they belong to.
- Fixed: In a replay the pieces that fly off a broken building keep the shape and size they had, and all sticks of a sprung deadfall trap fall.
- Fixed: In a replay the label of a mark on the timeline no longer covers the keys, and the count under a mark no longer touches one.
- Fixed: The page titles in Edit HUD no longer lose the foot of their letters.

## v0.24.498 - 2026-12-23

- Changed: In a replay the bar's timeline and its keys end before the game's stat dial, and a key turns gold together with its word under the mouse.
- Changed: The first-start box can no longer be dragged, and the game darkens behind it.
- Changed: The actions on the Runs tab are white, and gold under the mouse, like on every other tab.
- Fixed: CHECK NOW on the Runs tab says when a check failed, and keeps the time of the last one that worked.
- Fixed: The finish screen keeps its place on every screen shape. One you dragged on a screen of another shape than the layout was made on may need to be dragged once more.
- Fixed: The notes in Edit HUD use the same font as the rows.
- Fixed: Updating no longer turns off the Run timer value when your HUD profile file has no line for it. If v0.24.497 turned yours off, tick it again in Edit HUD > VALUES.

## v0.24.497 - 2026-12-23

- New: Replays show the game's lines at the bottom left (GATHER LOGS, items taken, tutorials) as the runner saw them, for runs recorded from this version on. Known: paused at exactly 0.000 they are missing.
- New: Replays show armour on a mannequin as it was in the run, for runs recorded from this version on.
- Changed: The replay bar hides itself while the run plays and comes back with a pause, a key or a right click. Turn it off with Views > REPLAY > Auto-hide bar.
- Changed: Times on the Practice page follow the timer's Decimals setting, and a difference that rounds to zero is grey without a sign.
- Changed: Key hints are white, and gold only under the mouse. On narrower screens a row of them gets smaller before it wraps. Known: on the replay bar the key itself stays white under the mouse.
- Changed: The Speed value shows the bare number, and a fresh install shows no HUD values until you tick them.
- Changed: Edit HUD's headings and sliders look like the ones in Settings.
- Fixed: Restarting a spot after a shark's kill or a drowning no longer ends at the title screen.
- Fixed: One drowning counts as one death.
- Fixed: In a replay a building that was hit is no longer a heap of copies of itself. Known: a raft that was hit and then steered shows unhit.
- Fixed: A stick or a log put into an old blueprint during the run appears in the replay at its moment, also while it is still in there.
- Fixed: In Edit HUD the Run timer value is greyed while the timer panel already shows the clock.
- Fixed: The first-start box no longer covers the title menu on 16:10 screens.

## v0.24.496 - 2026-12-23

- Fixed: Replays show bows on a weapon rack, food on a food holder, and meat or fish on a drying rack as they were in the run. Known: some buildings far from where you stand can be missing.
- Fixed: A shark's kill ends the run's time, like any other death. Known: a restart in the first seconds after a shark's kill or a drowning can still end at the title screen.
- Fixed: The pointer no longer jumps to the middle of the screen when you die behind an open window.
- Fixed: The mouse works on the title screen when a window you opened in the game is closed there.
- Fixed: In a replay all logs of an old gate move with it, and a stick put into a blueprint has its own colour. Known: a stick that is still in the blueprint when you watch shows from the start.
- Fixed: Plants in a garden, unchecked in v0.24.495, are now checked in the game.

## v0.24.495 - 2026-12-23

- Changed: The run timer keeps exact time on long runs, at any frame rate. Runs over about 30 minutes read slightly differently from before; saved times stay as they are. Known: no long run has been timed in the game yet.
- Changed: "set" in the command line answers with the new value.
- Fixed: Watching a replay no longer marks the session as modded. The website leaves that mark out for runs made in v0.24.492 to v0.24.494.
- Fixed: Restarting a spot from inside the sinkhole no longer drops you through the ground.
- Fixed: A gate built and used in the run moves in the replay at the right moments, also while it still stands. Doors from before the run start as the run found them. Known: a gate from before the run that you have shut since keeps its two outer logs in the shut place.
- Fixed: Replays show weapons on a rack and plants in a garden as they were in the run. Known: a bow on a rack is missing, a stick put into a blueprint is drawn black, and plants have not been checked in the game yet.
- Fixed: A slowed-down replay of a run over an hour should play at the right speed and keep its sounds. Not checked in the game yet.

## v0.24.494 - 2026-12-23

- New: Press / to type a command: open a tab, change a setting, start a run. In the practice file also go to a place or a spot, restart, noclip, the freecam, give items, heal, spawn creatures, and set the time of day or the game's speed.
- New: The practice file's command line also lists the game's own console commands. Known: only some of them have been tried so far.
- New: Put a command on a key with "bind", or give it a name with "alias". Both are kept, and the keys are listed in Settings > KEYS.
- New: A run you sent to speedrun.com can be deleted from the game, or sent again with another video link, until a moderator has checked it.
- New: The title screen tells you when a run you sent was verified or rejected on speedrun.com.
- New: Replays show the icons at drying racks, weapon racks, gardens, stews and fires. Known: the ones at a stew have not been checked in the game yet.
- Changed: The speedrun.com box shows the difficulty a run was played on.
- Changed: The website asks "Sign in as" with your name before a sign-in link from the game signs you in.
- Fixed: Gates, doors and traps built during a run look and move in a replay as they did in the run, and no longer show before they were built. Known: a gate built and used in the run shows too early and stands still if you watch while it is still there; after a load it is right.
- Fixed: The defensive wall's gate, the clean cannibal and the runner's map in replays, listed as unchecked in v0.24.493, are now checked in the game. Known: a door from before the run that stands open when you press WATCH shows open until the run first uses it.
- Fixed: Esc closes the search again after it has let go of the text box.
- Fixed: Saving or deleting a spot no longer loses or brings back spots after a crash left a spare copy behind.

## v0.24.493 - 2026-12-23

- New: Replays show the icons at buildings: how many logs are in, a building's progress, what a holder or a trap takes, and its keys. Known: the house over a building the run itself built is missing, and so are the icons at drying racks and other racks.
- New: Replays show the survival book opening and closing in the runner's hand.
- New: Replays use the field of view the run was played with.
- New: A spot's ALL list shows its unfinished runs, folded into one line.
- Changed: Checkpoints and the end no longer offer a key as their trigger. Old spots with one keep working, and the free timer keeps its split key.
- Changed: Views > RUN LINES off hides the watched run's line too, and the runner's figure keeps its own colours at any opacity.
- Changed: Recording a run asks for less memory.
- Changed: The replay key says why it can't play, and a replay that ends by itself says so.
- Fixed: After a replay you have your carried logs and bag upgrades back, also after a Go or a savestate taken right after it.
- Fixed: Dynamite in a replayed inventory has its own colour, and the runner's dive lamp shines.
- Fixed: Replays should now show a defensive wall's gate moving, a clean cannibal without blood, and the runner's map while you hold your own. These three have not been checked in the game yet.
- Fixed: After a Full load the lit lighter shows at once while the spot waits for the first move.
- Fixed: Pressing the start key while a death's reload is running no longer leaves you unable to walk. The run waits for the load.
- Fixed: A run that ends in a death or a reset stops its clock there, not after the next load.
- Fixed: A restart soon after a load ends at the right spot and difficulty.
- Fixed: Spots, times and HUD profiles survive a busy, read-only or damaged file. A delete that can't be saved changes nothing.
- Fixed: The restart key takes the spot you picked while another one was loading.
- Fixed: Cleared times stay cleared, and a spot you untick as timed stops at once.
- Fixed: Runs count for their own category, and a category this version can't read says so instead of starting.
- Fixed: The Updates tab no longer stays at CHECKING, a slow download finishes, and the restart is offered once both files are in.
- Fixed: The pause menu is no longer empty after SAVE HERE, F2 and BACK.
- Fixed: Settings > KEYS labels fit at small window sizes, and typed values and HUD changes are kept when you switch page or profile.
- Fixed: A click while you fly the freecam at the title no longer presses the game's buttons.

## v0.24.492 - 2026-12-23

- New: Replays show the game's own inventory, survival book and key prompts as the runner had them, with their mouse.
- New: Replays show trees, bushes and pickups as they were cut or taken, doors, elevators and crates as they moved, fires, traps and building damage. Known: a defensive wall's gate does not move yet.
- New: Replays show fish, sharks and birds, arrows, spears and other thrown or dropped things, and the sled, raft and glider.
- New: Replays show the runner's own clothes, armour, blood and weapon upgrades, the blood and frost on their screen, and their health dial. Known: a clean cannibal can look bloody, and the runner's dive lamp stays dark.
- New: Replays show maps, drawings and tapes the runner looked at. Known: a map stays hidden while you hold your own.
- New: The finish screen has a WATCH key (F9) that plays the run you just finished.
- New: A spot's start can be the first input: the clock starts when you move, look or act. New timed spots start this way.
- New: In noclip or the freecam with colliders shown, aim at a shape to see its name, and hide it with a click. Known: a hidden shape that moves comes back.
- New: Practice > ONLINE sends the edits of your own spots by itself, can delete them, and shows your last attempts beside the top times.
- New: Everyone who uploads runs can open them on the website from Settings > General, with no speedrun.com account needed.
- Changed: A replay has two views, PLAYER and FREE CAM. PLAYER starts in first person, and the mouse wheel zooms out to third person.
- Changed: While you watch a run the timer shows that run's time and splits.
- Changed: WATCH during a timed run ends that run and plays the other one.
- Changed: An item split fires on any change of that item, at the moment you take or use it. Equipping it does not split.
- Changed: Zones fire as soon as any part of your body touches them, so a finish can come up to 0.1 s earlier than before.
- Changed: Your best time on the website counts as your personal best.
- Changed: A spot with no checkpoints shows its time once on the finish screen.
- Changed: Runs of up to two hours can be saved and uploaded.
- Fixed: After a replay you have your own inventory back, also when WATCH loaded the spot's start. Known: carried logs and bag upgrades are not given back yet.
- Fixed: Watching a cave run from the surface shows the cave's walls.
- Fixed: The game no longer freezes for 0.1 to 0.3 s after the finish of a run.
- Fixed: A replayed night is as bright as the run's.
- Fixed: A key held or let go at a restart starts the clock with your first movement, and never moves you with the clock at zero.
- Fixed: The first move at a spot no longer starts with a short fall.
- Fixed: RESTART shows the spot at once instead of the old place until the first key.
- Fixed: The mouse works again after the freecam at the title screen.
- Fixed: The game's settings sliders take a click anywhere on the bar, also in the pause menu.
- Fixed: Thin lines of the HUD no longer go missing at small HUD sizes.
- Fixed: Installing next to ModAPI needs no extra restart of the game.

## v0.24.491 - 2026-12-22

- New: Replays show thrown bombs and their explosions, the bodies of killed animals and cannibals, and play the run's sounds. Bombs shot from the multi-thrower do not show yet.
- New: Replays follow the run's time of day, sun, clouds, rain and fog. Known: a replayed night is darker than the run was.
- New: While a replay is paused or finished the whole world stands still, and it runs at the replay's speed.
- New: Replays show the runner's lighter, flashlight and burning torches as they were in the run, and your own lights stay out.
- New: While a practice spot waits for the first move, cannibals and animals wait too, and hits before the first move cost no health. Known: after a Full load a lit lighter shows late.
- Changed: A replay has three views: FIRST PERSON, THIRD PERSON, which only you turn and zoom, and FREE. Known: a cave run watched from the surface can play without the cave's walls when its spot has no start state.
- Changed: Run lines are drawn at the feet, out of the way of the camera.
- Changed: Saved and uploaded runs are packed, a fight to about a fourteenth of its size. Known: after a run with several cannibals the game can hitch for 0.1 to 0.3 s at the finish.
- Changed: A feature switched off under OVERLAY FEATURES no longer shows in the search, Edit HUD, Views or in the game.
- Changed: Space at the end of a replay plays it again. The restart key does nothing in a replay.
- Fixed: Noclip and replays leave your health as it was.
- Fixed: Enemies in a replay no longer run on and snap back where the run had a freeze.
- Fixed: Watching an older run shows that run's time and splits.
- Fixed: The finish card no longer covers the game's Options page.
- Fixed: The lines of key caps and frames no longer go missing at some HUD sizes, and the finish screen has its SPLIT heading.
- Fixed: The last checkpoint and the finish no longer play both sounds on top of each other.

## v0.24.490 - 2026-12-22

- New: Runs record the cannibals, animals and the endgame boss near you, and a replay shows them where they were. Runs from before this version have none.
- New: A replay breaks the cave panels the run broke, and hides the live enemies while you watch.
- New: Timed spot sounds, off by default (Edit HUD > Timer): a sound at a checkpoint, at the finish and for a new best.
- Changed: Watching a run closes the inventory and the book first, and Esc cancels it while the start still loads.
- Changed: Loading a state during a replay ends the replay.
- Changed: After a new best the timer says VS PREVIOUS PB.
- Changed: Building events carry the building's name, such as Dock.
- Fixed: After a replay you hold and wear what you had before it.
- Fixed: A Quick load puts back every broken cave panel, and leaves the rebreather as it was at the capture.
- Fixed: A restart right after another keeps the enemies and adds no extra babies.
- Fixed: A restart under the game's loading screen no longer leaves that screen up.
- Fixed: In KEY REMAPS, the Enter that picks an action is no longer taken as its new key.
- Fixed: Edit HUD's profile buttons act on the first click, and long names end in dots.

## v0.24.489 - 2026-12-22

- New: The ghost and a replay show the player's own model, moving and holding items as the runner did.
- New: A replay shows the run's buildings as the game's own models, blueprints included.
- New: Watching a run works from the title screen: the game loads through the spot's start first.
- New: Nothing can hurt you while you watch a replay, and the game's own keys do nothing until it ends.
- Changed: The game's bottom-left lines are off the screen during a replay, and notices stay clear of the menu's tabs.
- Changed: Notices from the game's start wait for the title screen.
- Changed: Fullbright adds to the game's light, so it is never darker than off.
- Changed: The 100% list names each Timmy drawing.
- Fixed: The menu is no longer empty after Edit HUD.
- Fixed: The overlay takes the mouse over the open inventory.
- Fixed: Long split names are cut before the times instead of running into them.
- Fixed: A blocked connection no longer removes a good speedrun.com key.

## v0.24.488 - 2026-12-22

- New: Noclip (Views > WORLD, Keypad -): fly your player through everything with the freecam keys. Leaving it puts you down on free ground.
- New: Fullbright (Views > WORLD): an even light at night, in the caves and in the lab, with a brightness slider.
- New: Go to (Views > WORLD): type or paste coordinates and teleport there.
- New: Watching a practice spot's run loads the spot's start first, and the caves and the lab follow the run. Afterwards you are back where you stood.
- New: The scroll wheel sets the flying speed in freecam and noclip.
- Changed: The timer has no dark boxes behind its deltas. The Transparent look is now the Backdrop slider at 0.
- Changed: Shorter confirmations: a line that only repeats what the screen already shows is gone.
- Changed: Esc closes one thing at a time: the box you type in, then the overlay, then noclip, freecam or a replay.
- Fixed: A Quick load no longer hitches for seconds after a restart, and held items are in your hands at once.
- Fixed: A stagger, knockback or hard landing no longer carries over a restart or a teleport.
- Fixed: The place and rotate prompts show again beside a blueprint after a restart.
- Fixed: The input overlay shows the replay's keys during a replay, not yours.
- Fixed: Esc while typing a number in the game's Options no longer closes the page.

## v0.24.487 - 2026-12-22

- New: A run started as a new game gives you the plane axe at spawn, as loading a category save does. The axe in the plane stays where it is.
- New: Runner entries linked to the same speedrun.com account count as one runner on the site's boards.
- Fixed: Reinstalling the plugin or losing its config no longer makes you a second runner on the site: your runner is also kept outside the game folder.

## v0.24.486 - 2026-12-20

- Changed: The ghost building tint list shows both of a choice's cubes, as the closed row does.

## v0.24.485 - 2026-12-20

- New: Send a finished run to speedrun.com from the game (opt-in): paste your speedrun.com key in Settings > GENERAL, then F8 on the finish screen opens the send box.
- Changed: The game's own settings sliders are drawn in the overlay's slider style, with a typed number; the game's slider still takes the input.
- Changed: The ghost building tint list shows the game's own tint picture beside each choice.

## v0.24.484 - 2026-12-20

- New: The title screen names the overlay key once, so a first-time runner knows how to open it.
- New: An opt-in Settings row keeps the world camera from redrawing while the inventory is open, to cut the hitch on closing it, using meds or equipping.
- Changed: F7 (restart spot) and the Practice RESTART close the overlay window and go straight to the game.
- Changed: WATCH closes the overlay to the replay; Esc then closes only the window, never the replay. Watching starts from the Practice tab only.
- Changed: Online lists refresh, and downloaded online spots update, by themselves; the Refresh lists row and the UPDATE button are gone.
- Changed: Key remaps use plain action names, leave out actions nobody remaps, scroll like the other lists, and accept mouse buttons and the wheel; a remapped key lights its action on the input overlay.
- Changed: Ctrl+A selects a typed field's text, and the caret blinks.
- Changed: The finish screen's saved / lost column shows the amount in its colour only, and its text has one outline weight.
- Changed: The ghost building tint list is a plain pick list with no typing.
- Changed: Views run-line previews follow a slider while you drag it, and the Live line tip says what it does.
- Changed: PAINT marks no longer lists a spot with no dots.
- Changed: Practice, Runs, RULES, the spawn picker and the switch-to-run window match their mocks: even dividers, padding, one font, PLAY at the bottom right.
- Fixed: A refused replay key shows a REPLAY NOT STARTED notice with the reason.
- Fixed: Loading another spot puts away the schematic the previous spot had in hand.
- Fixed: Esc in RULES closes RULES only, not the category.
- Fixed: Restarting into the run file opens no console window.
- Fixed: Edit HUD's finish screen preview scrolls with the wheel.
- Fixed: After a settings search result, '/' and Esc work at once.
- Fixed: A pause that ends under the overlay no longer leaves an empty pause menu.
- Fixed: Replay events sit along the run instead of bunching at the start.
- Fixed: Input overlay key box edges are all one width.

## v0.24.483 - 2026-12-20

- Changed: Settings > Game splits its groups into two columns by itself, so the page scrolls less.
- Changed: Settings search finds every setting by name; Enter opens its page with the row lit.
- Changed: The performance summary a run carries now says whether each area and each hitch was slowed by the CPU (scripts, physics) or by graphics.
- Fixed: Edit HUD: the ESC cap at the bottom left is drawn whole at every window size.

## v0.24.482 - 2026-12-19

- New: Runs and run-mode attempts you send can carry a small performance summary (frame times by area, hitches with their place and cause, loads, hardware; no serials or machine name), so stutters can be found across runners. One "Performance data" tick in the first-start box and Settings > General, on only while sending runs is on.
- Changed: Settings > General with the practice file loaded is two columns (overlay features and key hints left, runner, sends, updates and performance right) instead of one list that scrolls.
- Changed: A thin line separates the two columns in Settings > General and Keys.
- Changed: A new game's start shows the game's own loading screen under the cover until control, instead of going black.
- Fixed: A Full load no longer removes loose rocks you never picked up.
- Fixed: Key caps and framed boxes no longer show brighter dots at their corners.

## v0.24.481 - 2026-12-19

- Fixed: A new game's start: moving the mouse while the screen is black no longer turns the camera, so you face the usual way when control starts.

## v0.24.480 - 2026-12-18

- New: Settings > General: with your speedrun.com account linked on the site, the runner name comes from it (SPEEDRUN.COM before the name, OPEN); not linked, your typed name stays and SIGN IN links it.
- Changed: Practice keeps the recordings of your best, last five and pinned attempts and drops the rest after a finish; times stay.
- Fixed: Practice: a long spot, checkpoint or end name is cut with '...' instead of running over the buttons, tags and times beside it, on LOCAL (title, list, EDIT) and ONLINE (list, head, SPLITS, TOP TIMES).

## v0.24.479 - 2026-12-18

- Fixed: Practice: with the menu open in play, F6 or a click on NEW SPOT HERE makes a spot where you stand and picks it (grey at the title screen and while typing).

## v0.24.478 - 2026-12-18

- Changed: Every tab's title, tab row, BACK line and page bodies sit at their design heights; Settings and Views rows sit inside their bands, and scrolled pages no longer stack empty bands.
- Changed: Edit HUD matches its design: it hides the game's title menu, Esc steps back one page at a time, Values lists only the design's values with a simpler item page, and the key row reads DRAG, DRAG AN EDGE, RIGHT-CLICK, ALT.
- Changed: Practice matches its design: LOCAL / ONLINE at the design's size, TIMES | EDIT pages, SPLITS beside ATTEMPTS with ALL | KEPT, and a plain empty screen with F6 NEW SPOT HERE.
- New: Practice: pick an attempt and press ENTER to watch its replay or P to pin it; on ONLINE, pick a top time to WATCH that runner's run.
- Changed: Practice ONLINE shows a picked spot as its title and the SPLIT / BEST and RUNNER / TIME tables only; DUPLICATE and REMOVE are held for after 1.0.
- Changed: Views: REPLAY has one camera row and no extra values block, RUN LINES shows the speed colours and three Label ticks, WORLD puts the unit on the value (60 m).
- Changed: The 100% tab keeps a group's header at the top of every column it runs into; the held-key list names drawings "Drawing N" and to-do items in the book's words.
- Changed: The timer backdrop is 86% by default (a saved 62% moves to 86% once).
- Fixed: Esc closes an open dropdown or box first, then the menu; Esc on the game's Options page goes back to the pause menu.
- Fixed: The game's Controls and Gameplay options no longer draw their values twice.
- Fixed: The 100% peek key no longer crashes.
- Fixed: "Deleted." leaves after about 8 s without cutting a waiting group prompt.

## v0.24.477 - 2026-12-17

- Changed: Settings > Game > Item caps > + Item lists the shorter name first on a tie (MODERN BOW before MODERN BOW FLASHLIGHT), as Values + does.

## v0.24.476 - 2026-12-17

- Changed: The finish screen widens with its columns, so split names keep their room; a very long name ends in "...".
- Changed: Edit HUD > Inputs: the key legend no longer covers the picked element, and the action names are readable at the default size.
- Changed: The item pickers (Values +, Item caps + Item) show runner names and list whole-word matches first.
- Changed: Settings > General matches its design: no OPEN row and a plain greyed DELETE before you have a website account; KEYS lists its rows in the design's order.
- Changed: A NOT VALID run's reasons read in sentence case, and between attempts the code box names the restart key and what it does (F7 STARTS A NEW RUN).
- Fixed: The Runs tab's CHECK NOW row is no longer cut off by BACK.

## v0.24.475 - 2026-12-17

- Fixed: Edit HUD's finish-screen sample now matches the real finish screen: the headline keeps at least 2 decimals, and the Load-removed time line shows when ticked.

## v0.24.474 - 2026-12-17

- Changed: A new game runs at normal speed until the plane is down and half a second after, then x3, so the world spawns as in the game's own new game (site 5's ferns, bushes and cliffs, and the trees after a save load). Control comes about 2.5 s later. The new-game start hash changed (start mechanism 6): new-game attempts from v0.24.473 or earlier count as a different start.
- Fixed: The collectibles counts no longer cause a 20-60 ms hitch while a save loads.
- Changed: Load and start times in this release were measured on a test PC with its RAM profile (EXPO) off since 2026-12-16, so they read slower than earlier releases' numbers.
- Fixed: Practice > ONLINE: DUPLICATE, RESTART and F7 work on the copy right after DOWNLOAD or UPDATE, and the SPLITS table heads SPLIT.
- Fixed: Esc > OPTIONS shows the overlay title once.
- Changed: The zone editor's key row names SCROLL / R / SHIFT + R for turning.
- Changed: Edit HUD matches its design: no Show tick on the pages (the list's tick switches each), an x on each Inputs key removes it, Values text size is S / M / L, and Live delta sits under COLUMNS.
- Changed: Edit HUD's Timer and Finish pages are trimmed to the design: the Clock row, coloured clock, delta decimals, the extra columns and the finish Golds line are gone for now.
- Changed: Practice DELETE also removes the spot's attempts and golds; CLEAR TIMES also clears its golds and unfinished runs.
- Fixed: Practice TIMES lists a spot's golds when it has no attempts, and CLEAR TIMES is live then.
- Fixed: A click on the right of DELETE in a confirm box no longer reaches the row under it.
- Fixed: The Views WORLD trigger sample stays inside the preview.

## v0.24.473 - 2026-12-17

- New: Settings > General has an opt-in switch to run the game on 4 processor cores, which can raise the frame rate.
- Changed: A new game starts at x3 fast-forward instead of x10, so its world spawns as in the game's own new game; control comes about 3 s later. New-game attempts from v0.24.472 or earlier no longer count as the game's own new game.
- Changed: Every overlay page has one look: band headings, plain values, lists that open in place and whole-row scrolling.
- New: Practice is one tab: a spot list with Find or create, the picked spot's times and an edit frame side by side, and an ONLINE page for the website's shared spots. The Runs tab is gone.
- New: Views has WORLD, RUN LINES and REPLAY pages, each with a live preview.
- New: Every key the tool reads can be rebound on Settings > KEYS, including a held key + key.
- New: First open asks which features you want (Timing, Views, 100%, Paint, Game, Online); the rest stay hidden.
- Changed: Edit HUD no longer darkens or blurs the game, and lists only your values.
- Changed: The zone editor, freecam and replay draw no background blocks and hide the HUD; TAB switches zones in the zone editor.
- Changed: The game's own settings use the overlay's rows and lists.
- Changed: A notice about a setting has a key that opens the menu on that row.
- Fixed: Esc that ends the zone editor, freecam or a replay no longer opens the game's pause menu.
- Fixed: Long key names on Settings > KEYS no longer run under their key.

## v0.24.472 - 2026-12-16

- Changed: Groundwork for after 1.0: the hidden panels layout keeps its places between sessions. The default overlay is unchanged.

## v0.24.471 - 2026-12-16

- Changed: Deaths is a page of Settings: pick what a death does, and the rows that do not apply to your pick are greyed.
- Fixed: The held missing list for 100% keeps clear of the splits panel on smaller screens.

## v0.24.470 - 2026-12-16

- New: Edit HUD is a list at the left: pick the timer, the finish screen, inputs or values and change them while you watch.
- New: The inputs display shows a keyboard block of the keys you press, with the action on each key if you like.
- Changed: Settings is pages: keys in two columns, key remaps, and General with everything that sends data to the website.
- New: A free timer for untimed play on the show / hide key, with its own keys under Settings > Keys.
- New: The 100% tab shows what you found and what is missing; hold a key to see the missing list over the game, and a pick-up shows a short notice.
- New: Item counts (rope, sticks and more) can be placed on the HUD as values.
- New: The Updates tab shows your version, the tool you run and the changelog.
- Changed: On-screen notices are one short line with a coloured edge, stay longer, and name the key that takes you to the right tab.
- Changed: After this update the HUD, timer and keys reset once to the new defaults; your old HUD is kept in the hud-before-fresh-slate folder.
- Changed: A placed value is a small heading over a large number, and the live delta shows a dash when you are off the recorded path.
- Fixed: The menu fits a 1024x768 screen and stays open when the resolution changes.

## v0.24.469 - 2026-12-13

- Changed: The HUD is lean by default: just the title line until you add values in Edit HUD, and practice shows PRACTICE in the title.
- New: A run that is not valid says why under the run code, PLAY warns you first when something would invalidate the run, and the results list every reason.
- Changed: The timer is leaner by default and has looks (panel, transparent, compact, clock only); the finish screen names its comparison and scrolls with the arrow keys.
- New: The current split's delta moves as you run: ahead or behind right now against the comparison's recorded path, blank when you leave it.
- New: Hold back runs can be switched on from the default menu.
- Fixed: Boards of speedrun.com-linked categories with several difficulties show their speedrun.com rows again.
- Fixed: The Deaths tab and Practice Share explain greyed choices.

## v0.24.468 - 2026-12-13

- Fixed: Closing the overlay with F2 while the game's Options page is open no longer draws the pause menu over it.

## v0.24.467 - 2026-12-13

- Fixed: The Ghost building tint list and its header show each tint at the same brightness as the closed row, no longer washed out or too loud.

## v0.24.466 - 2026-12-13

- Changed: The game's option menus use crisp arrows, no white outline, and a WINDOW MODE row (Fullscreen / Windowed / Borderless); Language and Ghost building tint are dropdowns too, each tint shown large and bright.
- Changed: Window tab close, link and check icons are sharp at any screen size.
- Fixed: Overlay widgets such as Speed no longer draw over the game's Options page.
- Fixed: The Updates tab no longer offers a release older than the one installed.
- Fixed: Practice Share says when sending is off, and a website spot says why it cannot be removed.
- Fixed: Problem reports no longer make garbage while the game is idle.

## v0.24.465 - 2026-12-13

- New: Category boards, on the site and in game, list speedrun.com's verified runs ranked in with tool runs, one row per runner, marked SRC when the time comes from speedrun.com alone.
- New: A Creative run's report says whether the game's Allow enemies option was on, and Play allows Creative before the story is finished.
- Changed: The in-game title line reads FOREST OVERLAY at the menu title's size, with a clean outline that no theme or text size changes.

## v0.24.464 - 2026-12-13

- New: With only the run file, Play on a run-spot category loads the category's official save from the site and times the run from the spot's start. Without the site it uses the copy kept on this PC.

## v0.24.463 - 2026-12-13

- New: The settings in the game's own option menus are dropdowns: a click opens the list, two-choice settings flip on one click, and long lists have a filter line. Ghost building tint and Language stay as the game has them.
- New: Bathrobe% and Shark% start a Creative new game from the Runs tab's Play, and those categories default to Creative.
- Changed: A Creative run's report says the game's cheats were off apart from the ones Creative turns on itself.

## v0.24.462 - 2026-12-13

- New: The Runs tab starts a run in a few clicks: a list of categories with each one's record, your best and rank, then the category's page with its rules and a Play button.
- New: Bathrobe%, Shark% and 100% official runs end on their own events. 100% needs the community ruling's list, all of it held, and ends at the plane.
- Changed: In game the tool is called Overlay, and the window uses the new mockup look: square corners and capital headers.
- Changed: The Runs tab picks a category from a dropdown and shows a small island map beside the spawn list.
- Changed: The search menu lists every command with one line each and shows your key names.
- Changed: New panels open on screen, clear of open ones, and Edit HUD's corner buttons show their state.
- Changed: A valid official run no longer shows a run line in the game's message list. A run that is not valid says NOT VALID in red.
- Changed: Death reload and restart lines and run start errors say what happens and what to do. The details go to the log.
- Fixed: Dropdowns in the window take the arrow keys and Enter, also after Esc from another list.
- Fixed: A new run starts again after an official run was aborted or finished.

## v0.24.461 - 2026-12-13

- New: Borderless Windowed is a third choice in the game's Options > Display mode. It applies at once and is kept across restarts.
- New: Past 30 s into a timed attempt, the restart key and Abort run need a short hold, with a ring round the key that fills while you hold. Both times are in Settings > Keys.
- Changed: Long lists (practice caves and events, the Runs tab's category, runner and LiveSplit lists) open as one dropdown you can type into to filter.
- Changed: The inventory runs at your own Max FPS instead of the game's 60 fps cap.
- New: Official runs record run marks, the game events with the timer at that moment, so any split list can be compared.
- New: Settings > Network > Sign in on the website lets your browser open your own unfinished attempts, which are now private.
- New: You can hold back your runs from the site's public lists and Discord until you choose to show them (Runs tab > Upload).
- Changed: Your runner id on the website is random and no longer tied to your Steam account. An older install moves its runs to the new id once.
- Changed: Personal bests go to Discord only if you turn on Post my personal bests to Discord in Settings > Network. Attempt codes are six characters.
- Changed: The empty community spots file is gone from your config folder (kept if you added spots to it).
- Fixed: Pressing Abort run after a finished official run no longer says the run was aborted.
- Fixed: A large problem report is no longer lost when the game closes between its parts.

## v0.24.460 - 2026-12-12

- Fixed: Lit input-overlay tiles (a held W, Esc and so on) show their label readably again instead of a black smudge.

## v0.24.459 - 2026-12-12

- Fixed: A key held through a new-game load now starts the run clock the moment you get control.
- Changed: Official runs end the moment the end button is pressed, as the speedrun.com rules say.
- Changed: In an official run, the manual split key no longer starts or finishes the run, and aborting ends the run until the next new game.
- Changed: A category this version cannot read does not start; it asks you to update first.

## v0.24.458 - 2026-12-12

- Fixed: New-game start: the game clock and time of day at control are now within 0.5 s of a normal New Game (they were 7.5-11 s ahead).
- Fixed: A new-game start sent back to the title before you get control no longer leaves a black, sped-up title screen.

## v0.24.457 - 2026-12-12

- The overlay is now a fullscreen menu: F2 pauses the game and opens it, Esc or BACK returns. It also opens from FOREST OVERLAY in the game's pause menu, and F2 works on the title screen.
- Runs tab redesigned: the board and a run's splits side by side, compare against any run on the board.
- Clicks in the menu no longer reach the game's buttons behind it.
- The HUD hides on loading screens, the new-game black screen and the title screen; the title shows the tool's version beside the game's build number.
- No run mode switch: the run file alone runs official runs, with the practice file loaded it is practice. F9 is gone.
- Practice: Reload save on death is now Reload spot on death.

## v0.24.456 - 2026-12-11

- The 'click again within 3 s' line under Capture here, Delete and Delete from the website now goes away when the button stops asking Sure?.

## v0.24.455 - 2026-12-11

- Practice: the Import view no longer lists the community spot packs; spots other runners shared on the website still show there.
- An old community.txt in your segments folder is no longer read (it stays on disk).

## v0.24.454 - 2026-12-11

- Problem reports now go together: problems are collected for 10 minutes (or until you close the game) and sent as one report, so a burst of errors is one message, not many. Anything not sent - after a crash, say - goes the next time you start the game.

## v0.24.453 - 2026-12-11

- Problem reports: the F2 window asks a second question - send problem reports? With yes, when the tool hits a problem (a crash, an error, a failed restore or load) it sends a report with your logs, settings and runner name - never your saves - so it can be fixed. Off until you answer; change it in the Runs tab, Problem reports.
- Problems that happened while reports were off are kept on your PC for up to 30 days and offered once when you turn reports on.

## v0.24.452 - 2026-12-11

- Practice tool: the spot editor no longer has the Run row or Save game here - official run spots are set up in the run version.
- Practice tool: the start strip no longer says Restart starts a run; a spot with a game save loads it for practice.

## v0.24.451 - 2026-12-10

- 'Reset run on death' is now 'Automatically restart attempt on death': a death in a new-game run ends the attempt as a death and starts the same new game again.

## v0.24.450 - 2026-12-10

- Achievements keep counting after a reload on death that skips the menu (they stopped until the next trip to the title screen).

## v0.24.449 - 2026-12-09

- Switching between the run tool and the practice tool now brings the game back with ForestOverlay loaded, started through Steam.
- The switch no longer starts the game twice or downloads the practice tool twice.

## v0.24.448 - 2026-12-09

- The Updates tab has a button to switch between the run tool and the practice tool. It restarts the game for you and keeps your settings.
- If the practice tool isn't installed, the same button downloads it first.

## v0.24.447 - 2026-12-09

- The plane spawn picker for new-game runs shows where each spawn is (Geese Lake, Yacht, Sinkhole, ...) instead of Spawn 1-12, listed by name.
- Run pages on the website name the spawn the same way.

## v0.24.446 - 2026-12-09

- Runs tab: a category that starts as a new game shows a difficulty pick (when it allows more than one) and a plane spawn pick, Spawn 1 to Spawn 12. Start new game (or F7) begins the run in the run file alone; the clock starts on your first move, not on looking around.
- F7 during such a run resets it at the same spawn; dying ends the attempt and F7 starts the next.
- Fixed: an attempt starting right after a run start's load is no longer flagged for the game clock running fast on its first frame.

## v0.24.445 - 2026-12-09

- A run spot can now start as a new game: the game's own New Game at your plane spawn, with the crash skipped behind a black screen in about 6 s.
- On these spots the run timer waits for your first move; looking around is free.

## v0.24.444 - 2026-12-09

- FOREST OVERLAY in the pause menu, under OPTIONS: opens the overlay in the game's own style; Esc goes back one level, and the pause menu reopens where you left it.
- Pick how the overlay looks: one window, separate panels, or a search menu (press / to find any setting, tab or key).
- The HUD snaps to the top-left or top-right corner, or drag it anywhere.
- Run mode and uploads have their own Runs tab, with or without the practice file.
- The search list scrolls with the arrow keys and the mouse wheel and says how many more are below; Esc leaves a text box first, then closes the overlay.

## v0.24.443 - 2026-12-09

- Restarting or restoring while swimming no longer puts your axe in your hand beside the spot's blueprint.

## v0.24.442 - 2026-12-09

- Practice restart: the wait for your first move only happens when the clock is running or starts on your first move, not before a start zone you walk into.
- While waiting for your first move you no longer fall from a checkpoint in the air, and the Esc menu's mouse works.
- Restoring a checkpoint or savestate turns you back to where you were looking (checkpoint states captured from now on).

## v0.24.441 - 2026-12-09

- Updates now offer only versions marked stable. Testers can get each new version early with Settings > Network > Test versions.
- Every update download is checked against the release before it is installed; one that does not match is not installed.

## v0.24.440 - 2026-12-08

- The practice tools are now a separate file, ForestOverlay.Practice.dll. The overlay alone is the run tool; the practice file adds the practice tools.
- Updating keeps your practice tools: the updater fetches the practice file for you.
- Official runs need the run tool alone: while the practice tools are loaded, no official run starts.
- The website installer asks whether to add the practice tools.

## v0.24.439 - 2026-12-04

- Race build: the Deaths tab has Reset run on death - a death ends the attempt and loads your save at once, the boss fight included - and Reset on the second death instead of the first.
- Race build: during a run whose category decides it, Reset run on death is greyed out with the reason.

## v0.24.438 - 2026-12-04

- Settings > HUD and Edit HUD no longer list the trajectory, bomb boost and dump values, which never show in this build.

## v0.24.437 - 2026-12-04

- The release no longer contains the developer tools (test bridge, probes, dumpers, QA tools): a smaller, cleaner download.
- The Developer tab, TAS and the trajectory preview are left out of the release for now; they come back once rebuilt properly.
- Logs keep the System, Perf and Stall lines, so problem reports stay easy to read.

## v0.24.436 - 2026-12-03

- Behind the scenes: the run tools no longer depend on the practice tools - a step toward a separate run file.
- New config setting [General] Profile: Race loads only the run tools (no practice or developer tools); Practice, the default, loads everything as before.

## v0.24.435 - 2026-12-03

- In a run started from a run spot, Reload save on death now starts the run again from the spot (a new attempt) instead of healing you in place or loading another save.

## v0.24.434 - 2026-12-03

- Resetting a run in game (F7) now starts as clean as a load from the title: the previous game's leftover task listeners are cleared first.
- Reload save on death with Skip the title screen got the same fix.

## v0.24.433 - 2026-12-03

- A run spot now starts its run through the game's own load, exactly as the game loads a save.
- Spot editor: Save game here saves the game and makes that save the spot's start state; a spot is a run spot only once it has one.

## v0.24.432 - 2026-12-02

- Run mode's game-clock check is now tested to ignore the tool's own fast-forwarded cutscenes and loads.

## v0.24.431 - 2026-12-02

- The site now flags a run whose game clock ran faster than real time, such as a game sped up by about 5%.
- Run logs now carry the game's own clock; older runs are judged as before.

## v0.24.430 - 2026-12-02

- Run mode's status line now stays on one line.
- The reason a run is not valid is shortened on screen; the full list is still in the Runs tab and the run report.

## v0.24.429 - 2026-12-02

- Run mode: Reload save on death follows Skip the title screen again, so a run reloads straight from in game (proved equal to the menu reload over 45 test reloads).
- The Skip the title screen setting shows in run mode again.

## v0.24.428 - 2026-12-02

- Restarting a spot right after closing the book or putting away a blueprint no longer leaves the axe lowered and unusable.
- A start state captured with the survival book open gives back the axe and the lit lighter, also when wearing clothes.
- After restoring a start state captured while placing a blueprint, putting the blueprint away brings your axe back.

## v0.24.427 - 2026-12-02

- Behind the scenes only: the tool's data code is now one shared piece with the website. Nothing changes in game.

## v0.24.426 - 2026-12-01

- Code tidy-up in the comparison lines; nothing you see changes.

## v0.24.425 - 2026-12-01

- Run categories no longer list the 'Experimental performance patches' switch: those patches are gone, so it guarded nothing. Categories saved with it still load.

## v0.24.424 - 2026-12-01

- A savestate restore or checkpoint capture that fails partway no longer holds back the game's own cave clean-up for a few seconds.
- Settings > Performance now says when the restore clean-up skip cannot cover a load in flight (after a game update).

## v0.24.423 - 2026-12-01

- Live steps: hold Left Alt (rebindable) to free the mouse and click Done / Can't / Help or the reply box; you play normally the rest of the time.

## v0.24.422 - 2026-12-01

- The results panel after a run is now part of the timer, ready for the run-only build. Practice works as before.

## v0.24.421 - 2026-12-01

- Removed the font picker from Settings; the overlay always uses the default font.
- Removed three experimental performance switches (fast save loads, half-rate shadows, no grass bending in caves) and the empty Experimental heading they left.

## v0.24.420 - 2026-12-01

- Groundwork for the race build: the run timer and splits are now their own part of the tool, with their own tests. Timed runs, settings and hotkeys work as before.

## v0.24.419 - 2026-12-01

- Groundwork for the race build: run mode reads the run timer through its own small connection. Nothing changes in game.

## v0.24.418 - 2026-12-01

- Groundwork for the race build: each feature is now labelled as core, practice or developer. Nothing changes in game.

## v0.24.417 - 2026-12-01

- In run mode, Reload save on death always loads through the title screen; the Skip the title screen option is hidden during a run.

## v0.24.416 - 2026-11-30

- Zone editor: leaving it no longer leaves the grid behind, and Edit zones works again straight after.
- Zone editor: a small key list in the bottom-right corner replaces the block of text at the top.
- Game controls: an extra key already used for another action, or for the other direction of the same movement, is refused with a one-line reason.

## v0.24.415 - 2026-11-30

- Timed segments: Edit zones in the Practice tab opens the zone editor - make a zone box with three clicks in the world (two corners, then the height), with grid snapping.
- Practice tab: a spot with no start state now says that Restart only teleports there.

## v0.24.414 - 2026-11-30

- Run options > Checkpoints: an untimed spot no longer shows the previous spot's Items list under 'This spot is not timed'.

## v0.24.413 - 2026-11-30

- A Quick load made just after leaving a cave no longer sets off the game's memory clean-up (a 0.4-0.5 s hitch).

## v0.24.412 - 2026-11-30

- Behind the scenes: the developer test bridge now finds the overlay's parts by name rather than by position, so adding a feature no longer breaks the test scripts. Nothing changes in game.

## v0.24.411 - 2026-11-30

- The overlay no longer times each of its parts every frame unless you ask it to, which trims a little work from every frame.
- To find a slow part, tick the new Measure modules switch in Developer > Benchmarks; the performance log then names the slow ones as before.

## v0.24.410 - 2026-11-30

- Run attempts no longer rewrite their whole log every 30 seconds while you play; new lines are added to the end instead, which avoids a growing hitch late in long runs.
- A log cut off by a crash still uploads as before, with its report.

## v0.24.409 - 2026-11-30

- Behind the scenes: the load memory fixes and the performance patches now run from one always-on part of the overlay. Nothing changes in what you see or in your settings.

## v0.24.408 - 2026-11-30

- Practice timer fixed: since v0.24.407 it stayed at 0 after every restart (to the start or from a checkpoint), and splits showed 0 too. It now counts from your first move again.

## v0.24.407 - 2026-11-28

- Fixed: changing a spot's checkpoints while its practice run is timing no longer breaks practice until the game restarts. That attempt is stopped and the spot re-armed.
- Practice: after a restart (F7 or from a checkpoint) the clock and you wait for your first move, so a run never loses time to the restart. A small line on screen says so while it waits.
- Developer tools: in a live session deter can now set up a test spot, switch website uploads and open tabs for you, so you don't have to click through each step.

## v0.24.406 - 2026-11-28

- Practice: a best segment set in an attempt you restart or abandon now counts toward your sum of best, as in LiveSplit. The same time no longer shows as a gold again after a restart.
- The first-start question about sending runs to the website is now a small centred dialog instead of a huge empty window.

## v0.24.405 - 2026-11-28

- Live sessions: the developer can now show you on-screen messages while looking at your game.
- Live sessions: your folder paths (which hold your Windows user name) stay hidden from the developer.

## v0.24.404 - 2026-11-28

- Practice > Share: upload a spot's saved runs and open it on the website from there. A line tells you whether the spot is on the website yet, and if not, why.
- Practice > Share: 'Submit to community' is gone. Your own spots go to the website by themselves with your finished runs.

## v0.24.403 - 2026-11-28

- Runs: nothing is sent to the website until you answer a one-time question in the F2 window. The Runs tab says plainly whether sending is on.
- Practice editor: switching a zone between zone, box and poly keeps its place and facing. New start, end and checkpoint triggers are a 3 m box.
- Practice tab: a live connection button. It gives you a code to send deter, who can then look at and test your game while you play. Stop ends it at any time.

## v0.24.402 - 2026-11-24

- Caves: the ground outside is drawn again in caves. Out of bounds through Cave 6 the floor no longer disappears.
- Settings > Performance: 'Caves: don't draw the ground and distant trees above you' is now off by default, and switched off once for everyone who had it on. Tick it again if you want the small saving in caves.

## v0.24.401 - 2026-10-21

- Run mode now notices when already-loaded code is swapped for a copy loaded from memory, and logs what changed.

## v0.24.400 - 2026-10-21

- Run mode now catches code loaded from memory even when it replaces something already loaded under the same name.

## v0.24.399 - 2026-10-21

- Run mode no longer adds a second 'clock' flag right after a time-scale change or the end of a cutscene fast-forward.
- Run mode now catches code loaded straight from memory within a few seconds and lists it in the attempt's report while the run is going.

## v0.24.398 - 2026-10-21

- Run mode now flags a game clock running faster than real time, a locked capture frame rate, and changed movement or physics values (any physics rate but the default, Low quality physics included).
- Run mode now lists cheat code it used to miss: MonoMod hooks, code loaded from memory, extra DLLs in the game or BepInEx folders, and a patch borrowing the overlay's ID.
- A run spot's start state is checked against the one it names; start states are now named by SHA-256 (older spots still match).
- Starting run mode by hand after practice flags the attempt, and the HUD says the run was not started from a category spot. The test bridge's teleport is refused in a run.

## v0.24.397 - 2026-10-21

- Checkpoint label, Wrap lines: the delta now sits level with the first line.
- The 'join line above' toggles only show for stats or items the label shows.

## v0.24.396 - 2026-10-21

- Run options > Checkpoints: new 'Label layout' row. 'Wrap lines' puts the line values, the stats and the items each on their own line in the drawn label; stats or items can join the line above.

## v0.24.395 - 2026-10-21

- Item names in runner words: Survival book and Walkie talkie in the checkpoint label, its Items list and the Inventory tab.
- The Inventory filter finds an item by either name (walkie or WalkyTalky).

## v0.24.394 - 2026-10-21

- Savestates made before v0.24.357: a stick or rock a Quick or Full load puts back now despawns on a normal 60 s timer instead of never.

## v0.24.393 - 2026-10-21

- A Full load of a savestate now puts back the sticks and rocks you had dropped, where they lay, and they disappear on the timer they had left at the capture.

## v0.24.392 - 2026-10-21

- Run mode now flags a raised run or swim speed (the debug console's speed-run cheat, or a mod), showing the speeds seen next to the game's 13.5 / 3.75.

## v0.24.391 - 2026-10-21

- Runs tab > Run options: the row for the comparison line's dots and labels is now called 'Checkpoint dots', apart from the 'Checkpoint states' saves.

## v0.24.390 - 2026-10-21

- Run mode's long always-on line now wraps onto a second line instead of running under the input overlay's tiles.

## v0.24.389 - 2026-10-21

- Run line, 'only the next few seconds': the checkpoint you just passed keeps its delta label until you pass the next one.
- Checkpoint dots look even at any line opacity, and checkpoint labels no longer overlap replay-camera labels.

## v0.24.388 - 2026-10-21

- Runs tab speed graph: the 'this run' line no longer flickers while a run is live.

## v0.24.387 - 2026-10-21

- Input overlay, Edit HUD: dragging or hiding a tile, or clicking in the F2 window, no longer lights the M1 / M2 tiles.

## v0.24.386 - 2026-10-21

- Run lines: show more than one comparison line at once (PB, best segments, a site run), each in its own colour with a name tag.
- Aim at a run line to see whose it is.

## v0.24.385 - 2026-10-21

- Input overlay, Add input: scrolling the list while it waits for a key no longer adds a Mouse wheel tile.
- Input overlay, Edit HUD: the add-row message clears after you hide, move or resize a tile or close Edit HUD, and the + Key tip no longer covers it while waiting.

## v0.24.384 - 2026-10-21

- The overlay's always-on lines (ON NOW, practice marker, run mode, test bridge) now sit at the top of the game's bottom-left messages, with item pickups below them.

## v0.24.383 - 2026-10-21

- Runs tab has a new Speed graph: your speed over run time for the comparison run, your current run and the last unfinished run, in their line colours.
- Hover the graph to read each run's speed and the time there; short spikes are smoothed in the picture only, your recorded run is untouched.

## v0.24.382 - 2026-10-21

- Edit HUD: the In panel button under a placed value no longer sits cramped against the Text button.

## v0.24.381 - 2026-10-21

- Input overlay: key labels are a bit bigger at the default size (15 pt), easier to read at a glance.

## v0.24.380 - 2026-10-21

- Input overlay: Add input is now at the top of the Tiles list, so you no longer scroll past every tile to reach it; its messages show under the button you clicked.

## v0.24.379 - 2026-10-21

- Input overlay: adding a key with no game action (a mouse side button, Alt) now says the tile stays dark under Game input and that Raw input lights it.
- Input overlay: while Add input waits, clicking M1 or M2 now says why it is not taken (already a tile, or use + M1 / + M2).
- Input overlay settings are shorter: the explanations moved into hover tips, so the tile list shows without scrolling.

## v0.24.378 - 2026-10-21

- Edit HUD > Input overlay: the x on a tile row now fits its Sure? word instead of cutting it off.

## v0.24.377 - 2026-10-19

- Edit HUD > Input overlay: the tiles and their add buttons sit in a Tiles fold; x asks Sure? before removing a tile, and the + / - size buttons are gone (drag a tile's corner to resize).
- Add input takes the next key, mouse side button or wheel step and makes it a tile.

## v0.24.376 - 2026-10-19

- Paint aimed at a rock about 30 m away now lands on the rock, not on the ground behind it.

## v0.24.375 - 2026-10-19

- Runs tab: a Recorder - Record, play anything (no spot needed), Done, then watch it in the replay camera; each recording can be watched or removed.
- The replay bar shows the keys you pressed, the items on your 1-4 hotkeys and the values you pick (Ghost and replay; the website's list by default).
- The replay camera has a free view (key 4) you fly with W A S D.

## v0.24.374 - 2026-10-19

- Settings > Game controls now works: extra bindings were not applied in v0.24.373.

## v0.24.373 - 2026-10-19

- Settings > Game controls: put any game action on an extra key, mouse button or wheel direction (e.g. scroll to jump). The game's own keys and Controls menu stay as they are.
- Extra bindings are allowed in runs.

## v0.24.372 - 2026-10-19

- Settings > HUD has a font for the HUD and a separate font for the F2 window, picked from the fonts installed on your PC.
- Step through fonts with < and >, or type a name and press Enter; default puts the game's own font back.

## v0.24.371 - 2026-10-19

- Internal clean-up: an unused piece of paint code is removed; nothing changes in game.

## v0.24.370 - 2026-10-19

- Internal clean-up: an unused piece of HUD profile code is removed; nothing changes in game.

## v0.24.369 - 2026-10-19

- Internal clean-up: an unused piece of UI code is removed; nothing changes in game.

## v0.24.368 - 2026-10-19

- Internal clean-up: an unused piece of HUD profile code is removed; nothing changes in game.

## v0.24.367 - 2026-10-19

- In a run mode attempt played with ModAPI, the HUD's run line now names what you just did that made the attempt not valid, with ModAPI after it, instead of only ModAPI Detected.

## v0.24.366 - 2026-10-19

- Four more small sources of the game's garbage in play are patched, each its own Settings > Performance switch (on by default): the ocean's wave key, the cave enemy-spawn sort, the ground-texture read under you, and idle fish spawners. The game behaves the same; about 10 KB/s less garbage on the surface (70 -> 42 KB/s in the measured window).

## v0.24.365 - 2026-10-19

- Flames, sparks, sheens, building ghosts and rain are drawn by the main camera instead of a second one: about 0.25-0.37 ms a frame faster on the author's machine (measured). They may look very slightly different; Settings > Performance > "Particles: draw them in the main camera" turns it off.

## v0.24.364 - 2026-10-19

- Logs in the inventory: with logs stored you can equip the axe, the repair tool or any other right-hand item again.
- Logs in the inventory: stored logs no longer drop into the world when you drink, eat, swim, use a rope or the glider.

## v0.24.363 - 2026-10-19

- Run mode now checks the game's code as it runs in memory, not only the file on disk.
- A game file changed on disk but not the one loaded shows as a note on the run report, not a failure.

## v0.24.362 - 2026-10-18

- A Quick load of a save from another game session no longer brings back pickups you took before the save (pot, cash, bones).
- After a save or Quick load, story pickups you had already taken (such as a tape) no longer reappear.

## v0.24.361 - 2026-10-18

- A Quick load brings back animals killed since the save and removes ones that appeared since.
- A Quick load also puts animals back where they stood and resets the game's animal spawn limits to the save.

## v0.24.360 - 2026-10-18

- Input overlay: Add a tile on a key brings back its per-action tiles you removed.
- Removing a key's tile now says which of its action tiles go with it.

## v0.24.359 - 2026-10-18

- A Quick load gives an animal that was alive at the save back its health and its hurt look as they were.
- A Quick load stops poison an animal got after the save.

## v0.24.358 - 2026-10-18

- A Quick load now puts out every fire started since the savestate: trees, bushes, built fires, cave fires, effigies, cave cannibals and animals. A fire burning at the savestate keeps burning.
- A bush that burnt down since the savestate comes back on a Quick load, and an effigy lit since no longer burns down and leaves bones.

## v0.24.357 - 2026-10-18

- A Quick load brings back dropped sticks, rocks and other dropped items that the game cleared away since the savestate, at the spot where they lay.
- After a Quick load, dropped items disappear on the game's own timer again, picking up where they stood when the savestate was made.

## v0.24.356 - 2026-10-18

- Input overlay (game input): a key that does several things - C, left click, right click - now shows one tile per action, each lit only when its own action fires; move, size or hide each tile on its own in Edit HUD.
- Raw input still shows one tile per key. A saved layout gets the extra tiles once, next to the key's old tile.

## v0.24.355 - 2026-10-18

- HUD values added in an update (Passengers found, Loads) now show their label in profiles you already had.
- A label you cleared on purpose stays cleared.

## v0.24.354 - 2026-10-18

- A Quick load now removes bombs, dynamite, molotovs and flares you threw after the capture, so a bomb no longer goes off after the load.
- A dropped rock or stick that rolled since the capture goes back to where it lay, even one you picked up after it rolled.

## v0.24.353 - 2026-10-18

- Your just-finished run's line now stays drawn after the run ends, until the next one starts, so you can look at it.
- New toggle in Runs > Run lines: "Keep the finished run's line" (on by default).

## v0.24.352 - 2026-10-18

- New HUD values "Passengers found" and "Loads": the same numbers the LiveSplit autosplitter's variable viewer shows. Both are off by default (Settings > HUD) and can be docked into the splits panel like any other value.

## v0.24.351 - 2026-10-18

- A Quick load no longer removes live rabbits (or other animals) that appeared after the capture; only dropped item copies go.

## v0.24.350 - 2026-10-18

- A Quick load now removes items dropped since the capture - the stick or rock the game drops when you take one with a full inventory, dropped rocks and spears.
- Items lying there when you captured stay; the restore line says how many it removed.

## v0.24.349 - 2026-10-18

- Run mode now flags another mod's patch on the game's .NET code too (for example on file reading); only BepInEx's own startup fixes are left out.

## v0.24.348 - 2026-10-18

- Run mode flags an attempt when the game's speed is changed mid-run (any time scale other than the game's own; a freeze outside the pause menu or inventory counts too), and logs how long it lasted.
- Pausing, menus, loading a save and savestate cutscene skips never raise that flag.

## v0.24.347 - 2026-10-18

- A Quick or Full load no longer regrows a tree you had half-chopped when you saved: it stays half-chopped and chops on normally.
- A Full load puts a cut sapling's two sticks back, and a Quick load no longer leaves a new sapling stick lying next to a loose stick.

## v0.24.346 - 2026-10-18

- A savestate taken on a rope (cave ropes and built Climbing Ropes) now restores at the captured height instead of near the top or stuck in the ground.
- With several built Climbing Ropes, a restore puts you back on the one you were on.

## v0.24.345 - 2026-10-18

- A Full load no longer keeps the previous world in memory after a teleport into or out of a cave.

## v0.24.344 - 2026-10-18

- A Quick load now puts back a stick or other pickup you tried to take with a full inventory (the game drops it instead).

## v0.24.343 - 2026-10-18

- The 100% tab no longer keeps the previous world in memory for up to 10 s after each load.

## v0.24.342 - 2026-10-18

- After a Full load or a death reload the previous world's pathfinding data is freed at once (75-115 MB in our tests) instead of being held for minutes, so memory no longer climbs with each load.
- The tree cache of the previous world is also released on load (about 20 MB).
- Settings: [Fixes] ClearPathPoolOnLoad switches the first one off.

## v0.24.341 - 2026-10-18

- Test bridge (developers): a new select command picks a Practice spot by id, the way clicking its row does.

## v0.24.340 - 2026-10-18

- The 30 s Perf log line's GL figures now count the input overlay's mouse path (Comet and Box), so a perf check of the input overlay reads a real number.

## v0.24.339 - 2026-10-18

- Run lines: your own line is no longer drawn while you run; the comparison line still is.
- New Runs > Run lines option 'Your own line while a run is going' brings it back live.

## v0.24.338 - 2026-10-18

- Collision view: a mesh collider with nothing to draw now shows its bounds box and counts as not drawable, instead of drawing nothing.

## v0.24.337 - 2026-10-18

- Inventory tab: an item you just equipped is marked held right away, not only after the game saves.
- Checkpoint settings: on a spot that is not timed, the status line now says 'This spot is not timed: no checkpoints to show.' instead of blaming the comparison run.

## v0.24.336 - 2026-10-17

- Run options > Checkpoints: the Items fold is a chevron header like the other folds, not a tick box (T-0404)
- Run options > Checkpoints: each stat's tip says what the label prints and when it is left off (Armor at 0); a comparison run with no items says so (T-0408)

## v0.24.335 - 2026-10-17

- Input overlay (game input): the Esc tile now reads Menu and lights when you press Esc, including the press that opens the pause menu - it shows over the menu while held.

## v0.24.334 - 2026-10-16

- Runs > Run options > Checkpoints: the label picker is now a short list of stats (Health, Stamina, Energy, Fullness, Thirst, Body temp, Armor) instead of every recorded field.
- Checkpoint labels can show item counts the comparison run held (Soda 3 ...), picked from an Items list.
- New default label: time, delta, speed, Health, Stamina and Armor (Armor only when above 0); the old default moves to it once.

## v0.24.333 - 2026-10-16

- You can now choose what the comparison line's checkpoint markers show: nothing, just the dots, or labels with the fields you pick (Runs > Run options > Checkpoints).
- Labels can show the split time, your delta, the segment time, the speed there, and health or stamina from the comparison run.

## v0.24.332 - 2026-10-16

- First-person replays show the runner's own arms and held item, including the blend into and out of a swing (runs recorded from this version on).
- Runs record the arms as changes only, about 50-65 KB per minute; older runs replay as before and the Runs tab says the arms were not recorded.
- Long runs (about an hour) now upload in full: run files up to 16 MB are accepted, and the upload waits longer on slow connections.

## v0.24.331 - 2026-10-16

- A run started the moment practice mode turns on now records health and stamina, so its replay shows them.
- An older run with no health or stamina data says so on the replay bar instead of showing speed alone.

## v0.24.330 - 2026-10-16

- The replay bar shows the watched run's health, stamina and speed at the playhead; they update as you play, scrub or step.
- A replay recorded without health and stamina says so on the bar instead of showing nothing.

## v0.24.329 - 2026-10-16

- Input overlay Comet: a slow mouse move now builds its tail and no longer blinks in Only while pressed.

## v0.24.328 - 2026-10-16

- The input overlay's mouse is now a Comet by default: a dot with a fading tail of the last 0.4 s of movement, no frame.
- A new Mouse style setting in Edit HUD switches back to the old Box.

## v0.24.327 - 2026-10-16

- Edit HUD: drag the small handle at an input tile's bottom-right corner to resize it; it snaps to the same steps as the - / + buttons, which still work.

## v0.24.326 - 2026-10-16

- Run lines: a new Comparison colour option colours the comparison line by speed - green fast, amber, red slow - with a legend in the Runs tab.

## v0.24.325 - 2026-10-16

- Run lines have a Behind things setting: Hidden (as before), Faint (the hidden parts drawn dimly) or Drawn through. The line, its checkpoint dots and their time labels all follow it.

## v0.24.324 - 2026-10-16

- "Only while pressed" now hides the mouse box while the mouse is still.
- With "Only while pressed", the scroll-wheel tile shows only on frames you scroll.

## v0.24.323 - 2026-10-16

- The input overlay's mouse path now runs right up to the box edge when the mouse wraps, and continues from the opposite edge instead of leaving a gap.

## v0.24.322 - 2026-10-16

- Adding a key to the input overlay (Edit HUD, + Key) no longer also runs that key's overlay hotkey (R, F2, F6, F9, F12 and the rest).
- Any key, including the overlay's own hotkeys, can now be added as an input tile.

## v0.24.321 - 2026-10-16

- Input overlay: new Game input / Raw input switch in Edit HUD. Game input (the default) labels each tile with what the press did in the game - Attack, Heavy attack, Block, Crouch, Take, Save and so on - and also lights for rebound keys, TAS replays and test-bridge inputs.
- Raw input keeps the old key tiles. HUD profiles saved before this version start on Game input; pick Raw input in Edit HUD for the old behaviour.

## v0.24.320 - 2026-10-16

- Overlay text (HUD column, placed values, big timer, splits, results, input overlay) now has the same thin dark outline as the game's own bottom-left messages, so it stays readable over bright sky and snow.

## v0.24.319 - 2026-10-16

- The collision view now really follows the replay camera (v0.24.318 listed this but shipped without it): watching a run shows the colliders along the route, including the Labskip jumping section's invisible platforms.

## v0.24.318 - 2026-10-16

- The collision view now follows the replay camera: watching a run shows the colliders along the route (including the Labskip jumping section's invisible platforms), not just the ones around where you stand.

## v0.24.317 - 2026-10-16

- Watching a replay now shows a bar at the bottom of the screen: a timeline with checkpoint and interaction ticks you can click or drag to seek, plus play / pause, step, speed and view buttons.
- While you watch a replay, the big timer and the splits panel show the replay's time and splits instead of your live run.

## v0.24.316 - 2026-10-16

- Run lines: the comparison line shows a dot with a dark ring at each checkpoint and at the end, labelled with that split's time.
- Once your run is past a checkpoint, its label also shows your delta there, coloured like the splits panel.

## v0.24.315 - 2026-10-16

- Views: mesh colliders (cliffs, cave walls, the plane hull) now show their real shape as wireframes instead of boxes. A mesh that cannot be drawn keeps its box, and the Views tab says how many and why.

## v0.24.314 - 2026-10-16

- Map tab: each spot category gets its own colour, in legend order, so no two categories share one until there are more than 8. A category's colour can change when categories are added or removed.

## v0.24.313 - 2026-10-16

- Input overlay: new 'Only while pressed' switch (Edit HUD) - each key or mouse button shows only while you hold it, exactly as pressed, and nothing shows otherwise. The mouse box and the wheel stay as before.
- Edit HUD still shows every tile so you can place them.

## v0.24.312 - 2026-10-16

- Input overlay: the mouse box path is now drawn as a continuous thin line inside the box (v0.24.311 showed scattered dashes, some outside the box).

## v0.24.311 - 2026-10-15

- Input overlay tiles have crisp square corners, and the mouse dot is a crisp square.
- The mouse box path is a smooth thin line instead of a dotted trail, and labels, borders and the mouse box all scale together with the tile.

## v0.24.310 - 2026-10-15

- Text in the F2 window is now sharp at 1080p, 1440p and above instead of slightly blurry; the window's layout is unchanged.

## v0.24.309 - 2026-10-15

- Edit HUD, input overlay: a tile you add now appears in a free spot at the bottom right of the screen instead of behind the Edit HUD window, so you can drag it straight away.
- Tiles you add after it fill the next free spot, never on top of one another.

## v0.24.308 - 2026-10-15

- Edit HUD, input overlay: the message after + Key, + Wheel or + Mouse box now shows right under the add buttons, no scrolling past Default layout to read it.

## v0.24.307 - 2026-10-15

- Edit HUD, input overlay: the + Key button now shows 'Press a key...' in full instead of cutting it off.

## v0.24.306 - 2026-10-15

- Run lines and the ghost are now a few pixels wide with soft edges and a dark rim, fading out in the distance (new Runs > Run lines > Width).
- Run lines no longer streak across the screen when they pass beside or behind the camera.

## v0.24.305 - 2026-10-15

- The Map tab is turned 180 degrees; spots, zones, the relief and the player arrow turn with it.

## v0.24.304 - 2026-10-15

- Collision view outlines mesh colliders by their real shape, not a box around the whole model (very large ones still show as boxes; the Views tab says how many).
- New "Hide behind walls" switch in Views hides collider and trigger outlines that sit behind scenery.

## v0.24.303 - 2026-10-15

- Any HUD value can now go into the splits panel as an extra row, like a LiveSplit component: "In panel" in Edit HUD, "To column" takes it out. Rows keep the order you added them and their trend colour.
- The current split in the splits panel has a highlight bar across its row, as in LiveSplit.

## v0.24.302 - 2026-10-15

- Map tab: a new look in the overlay's own colours - navy water, blue-grey land, a thin tan coast.
- Map tab: the comparison line, the ghost and 'Only cave spots' are gone; the hollow mark is now called 'Runner spot'.

## v0.24.301 - 2026-10-15

- The always-on lines (ON NOW, the practice marker, run mode's line) now show as the game's own bottom-left messages, with an icon each and a dark outline; where the game hides its messages (inventory open, HUD off) they show in the same spot as before.
- The input overlay's default layout moves to the bottom centre, out of the way of those lines.

## v0.24.300 - 2026-10-15

- The ForestOverlay window now grows with your screen: at 1080p and above its text is about 40% bigger than before (body text ~17 px at 1080p), so it reads at a glance. At 1366x768 it looks as before.
- Hints, descriptions and hover tips are now the same size as the rest of the window's text.
- Map tab: spots and the key's symbols stay on the map when the window is scaled.

## v0.24.299 - 2026-10-15

- Developer tab, Experimental: the trajectory preview's key is now set right under its switch.
- Settings > HUD and Edit HUD: with Trajectory preview or Bomb boost preview ticked and the preview off, a line under the value says why it shows nothing.

## v0.24.298 - 2026-10-15

- Paint lands on what you see: strokes on rocks, cave walls and bumpy ground no longer sink into the surface or change with your view angle.
- Paint stops at a rock's edge instead of hanging past it, and painting behind an object no longer erases paint on its near side.
- Known limits: a pooled rock about 30 m away cannot be painted yet (the paint lands behind it), and old strokes that floated off a rock no longer show.

## v0.24.297 - 2026-10-15

- Edit HUD: Reset profile now says under the button what a second click resets (no undo), and afterwards that the profile was reset.
- A quick double-click on Reset profile no longer resets by accident: the second click has to come a moment later.

## v0.24.296 - 2026-10-15

- Settings > HUD > Trend colours now says on the page that only values with Trend on use these colours (Trend is off by default, turned on per value in Edit HUD).
- The trend colour swatches are bigger, and the current colour has a ring around it.

## v0.24.295 - 2026-10-15

- Deaths: When I die no longer has an Automatic choice - the game's own death is the default. Pick Reload the save, Restart the current spot or Revive at the current spot to change what a death does.
- If you never changed When I die, a death is now the game's own death; choose Restart the current spot to keep restarting your spot on death.

## v0.24.294 - 2026-10-15

- Input overlay: the default tiles now fit any screen size (on smaller screens they were piled up along the bottom edge); Default layout in Edit HUD puts them back.
- Input overlay: the mouse box draws a trail for slow moves too, and the add buttons' words are no longer cut off.

## v0.24.293 - 2026-10-15

- New Input overlay: shows the keys and mouse buttons you press, lit in your theme's colours with a short pop. Turn it on in Edit HUD > Panels > Input overlay (off by default).
- Each tile is placed, sized, hidden or removed on its own anywhere on screen; + Key adds any key you press, plus M1, M2, the mouse wheel and a mouse box that draws your mouse movement as a fading trail.
- The tiles hide while a cursor is on screen and with the HUD (F5), and the layout is saved in your HUD profile.

## v0.24.292 - 2026-10-15

- With Auto-restart on, a finished run's time shows in the results panel instead of a quick flash at the top (the flash stays if the results panel is off).
- A run restarted from a checkpoint now gets a results panel too: the splits it ran, their golds, marked as practice (never a PB).

## v0.24.291 - 2026-10-14

- The results panel after a finished run now shows 3 decimals by default (11.197 instead of 11.20).
- Its decimals are their own setting: Edit HUD, Results panel, Decimals. The splits panel keeps its own.

## v0.24.290 - 2026-10-14

- The splits panel has its own run timer, green when ahead and red when behind, like LiveSplit's Timer. Edit HUD can pop it out to the HUD's Run timer line instead.
- Delta is its own HUD value now (off by default).
- A leaner default look for new profiles, Reset profile and fresh installs: fewer values on, each one labelled (Speed, Spot, Logs...). Saved profiles keep their switches.

## v0.24.289 - 2026-10-11

- HUD text (the info column, the splits panel and the results panel) is sharp again at high resolutions - it was blurry when the screen was larger than the one the layout was made at.

## v0.24.288 - 2026-10-11

- The redesign: the F2 window, its buttons, checkboxes and tips have a new look, with 8 preset themes in Settings -> Theme. Checkboxes are true squares - an outline when off, solid yellow when on.
- The HUD is a column of values at the top left, in the old info box's order with the title first. Every value you tick shows, value only, with your own text before / after it (Edit HUD -> Text). Drag a value out of the column in Edit HUD to place it anywhere; drop it back on the column (or right-click it) to return it. The Info box option and the 'own' toggle are gone.
- What changes the game and a used practice tool show as short orange flags, one per line, and nothing while clean.
- HUD values placed large stay sharp at every size, with no text shadow, and no longer stutter when their digits change.
- HUD profiles: the whole HUD (values and where they sit, their text, Compact, Text size, the splits and results panels) is a named profile, a file in config/ForestOverlay/hud you can share. Pick, add, duplicate, rename or delete profiles in Edit HUD. Your current HUD becomes the profile Default. Reset profile puts it back to the default HUD after a "Sure?".
- A profile remembers the screen size it was made at: one shared from another resolution puts everything in the same places on your screen.
- The HUD, splits, results and run code keep their place when you change resolution, and by default their size relative to the screen too (Settings -> HUD -> 'Sizes follow the screen' off keeps pixel sizes).
- Edit HUD: dragged pieces snap to the screen's centre and quarters and to each other's edges and centres, with a thin guide line; hold Alt to place freely.
- The HUD column, splits panel, results panel and run code box move only in Edit HUD; opening F2 alone no longer lets you drag them by accident.
- Speed and Total speed can show a trend colour, switched on per value in Edit HUD: one colour while gaining, one while losing (8 swatches or a typed colour), the theme's text colour while steady.
- The splits and results panels are switched on and set up in Edit HUD (its Panels group) and resized by dragging their edges. The Runs tab no longer repeats the splits table; Runner name moved to Upload to the website.
- Practice tab: a start strip on top for the selected spot - Restart, the Practice mode switch and how its run stands, and why Restart is greyed or locked. Restart on a timed segment turns practice mode on; F7 and the Runs tab's Restart follow the spot selected in the list; Go on a row selects it.
- Practice tab: the Import view closes by itself once a spot is imported, or when you click any spot in the list.
- Lists keep themselves up to date (the 100% list, the shared and LiveSplit folders, community and website spots, other runners' times, run categories), so their Refresh / Reload / Check buttons are gone.
- New Settings -> Network: 'Check online at startup' off means nothing is asked online at startup (update check, community spots, run categories); 'Refresh lists automatically' off stops every automatic refresh and puts a Check now button on each list. An Off from the old Community.UpdateOnStartup carries over.
- Settings: keys and HUD values sit under short headings and every value explains itself on hover. Reset all keys and Reset the values ask "Sure?" first and say what they did. A rebind message shows for 5 seconds. The developer keys and rarely used tools moved to a Developer tab. Paint settings have their own fold.
- Settings 'Info box (HUD)' is now 'HUD'. New settings [Runs] Ghost, [Runs] ReplayOpacity and [Splits] ResultsLoadTimeAlways carry your old settings over.
- Tips and messages name your own keys, not F7 / F11.
- If you had Deaths -> quick load on death off, a death now reloads when no spot applies.
- Inventory tab: typing in Filter also lists items you don't hold yet (greyed, x0); click one to pin it to the HUD.
- Map tab: a key on the map shows what each mark means, and how to zoom and pan shows while the pointer is over the map.
- Sessions with ModAPI or any other mod loaded (another BepInEx plugin, a patcher, an outside DLL, someone else's game patch) are labelled: an orange "ModAPI" / "Mods: ..." line on the HUD, and "ModAPI Detected" / "Mods Detected" on run mode attempts, uploaded practice runs and their page on the website. It is a label only; nothing is blocked.

## v0.24.287 - 2026-10-11

- Go and Restart inside the endgame no longer cause a short hitch (a teleport there took about 25 ms, now 1-2 ms).

## v0.24.286 - 2026-10-11

- Capture at checkpoints now spreads its work over a few frames by default: the worst frame of a capture is about 50 ms instead of about 150 ms (the state is taken a few frames after the checkpoint). Already on 0.24.285? Your config kept it off - turn it on under Performance: 'Checkpoint states: note the capture's extras over several frames'.

## v0.24.285 - 2026-10-11

- Capture at checkpoints no longer freezes a run for half a second: the worst frame of a capture went from about 600 ms to about 150 ms (the game's memory clean-up is skipped; the saved state is the same).
- The Runs tab checks whether your uploaded attempts were deleted with one small request to the site instead of loading each attempt.

## v0.24.284 - 2026-10-11

- In caves the game no longer draws the surface's ground and distant trees above you, which you cannot see there: about 0.3 ms faster a frame in Cave 6 (measured). Looking out of a cave mouth or up a sinkhole, the outside ground and distant trees are missing; switch it off in Debug views -> Performance (Caves: don't draw the ground and distant trees above you).

## v0.24.283 - 2026-10-11

- No more stutter (about 25 ms) on the frame practice mode is switched on, or on the first timed tick after a load.

## v0.24.282 - 2026-10-10

- A Quick load now warms you up the way a Full load does: body temperature, the cold and the frost on the screen go back to normal (a cold place makes you cold again).

## v0.24.281 - 2026-10-10

- A Quick load no longer recalculates enemy paths around the re-created plane wreck twice, when the wreck has not moved: about half the garbage a restore (22 -> 10 MB measured), so fewer collection pauses. Enemy paths stay exactly as before. A switch in Debug views -> Performance (on).

## v0.24.280 - 2026-10-10

- A comparison run's replay now lasts the run's full time (it stopped about a frame early, e.g. 11.186 for a run of 11.197).

## v0.24.279 - 2026-10-10

- Quick loads on the surface no longer freeze for about half a second just after the load: the game's asset clean-up that a restore set off is skipped (restore 0.83 -> 0.48 s measured). Its switch is under Performance in the Debug views tab (on by default).

## v0.24.278 - 2026-10-10

- Paint (practice mode): hold Mouse 4 to paint lines where the crosshair points, like KSF paint - for lineups and routes. Hold Mouse 5 to erase, press X to undo the last stroke; a small crosshair shows while you paint.
- Paint is saved with the selected spot. Colour, size and Clear all are in Settings -> Paint.
- Keys can now be bound to the middle and side mouse buttons.

## v0.24.277 - 2026-10-10

- ForestOverlay now runs alongside ModAPI mods such as UltimateCheatmenu - the game no longer crashes at launch with both installed.
- With ModAPI, the first launch after installing or updating ForestOverlay asks you to restart the game once; from the next launch both run.

## v0.24.276 - 2026-10-10

- Savestates put cave stalagmites back as they were at capture: one you broke since is whole again, one broken at capture is broken again (also after a Full load), and the debris of a later break is cleared.

## v0.24.275 - 2026-10-10

- Restarting the same spot or savestate leaves less garbage behind (measured: 16.9 -> 9.2 MB a restore), so the game's collection pauses come less often.
- Repeated Quick loads no longer leave one more invisible enemy-path blocker at the plane wreck each time.
- Each of the two has its own switch under Performance in the Debug views tab (on by default).

## v0.24.274 - 2026-10-10

- Unity's own error messages (including the graphics ones that come before a crash) now go into the log and the report zip, so a crash's cause is no longer lost.
- After a crash, the next launch puts that session's log into the crash folder beside TheForest.exe.

## v0.24.273 - 2026-10-10

- If the game freezes for 10 seconds or more, the log now says where it was stuck (also in a stall.log that the QA report zip includes), so a rare freeze can be tracked down.

## v0.24.272 - 2026-10-10

- Spots save themselves: every edit in the Practice editor is written within a second or so, so a restart no longer loses a rename, a category move or a timed spot's end. The Save and Reload buttons are gone.
- Deleting a spot in Practice only removes it from your list - the website copy stays until you press Delete from the website.
- Your own spots on the website can be added back to your list, or put back over your local copy with Update, then Replace?. A run finished afterwards uploads the new route.
- Run report: the summary counts the moves the game saw, All lists them by time beside the events, and tree cuts are left out.

## v0.24.271 - 2026-10-10

- Practice: a new Keep loaded switch on a spot's Start state row. The start state loads once, then restarts only put you and the endgame's elevators and doors back and teleport - instant instead of a Quick load. It loads again by itself when the world changes (a scene loads, a death, another load). Made for lab skip practice, works on any spot.

## v0.24.270 - 2026-10-10

- A timed run now starts on your first input - any key, button or movement - instead of when you start moving. Looking around with the camera and opening the pause menu (Esc) do not start it.
- Spots and LiveSplit imports that started on moving now start on the first input; their old times count as a different route, since the start moved.

## v0.24.269 - 2026-10-10

- A Go, F7 on a spot without a start state and an auto-restart no longer hitch for about 24 ms.

## v0.24.268 - 2026-10-10

- A cave spot restarted while you are in the endgame (lab) now has its body piles, ropes and planks, as when you walk out.

## v0.24.267 - 2026-10-10

- Making a savestate no longer changes the save slot's stats shown on the load screen (or their Steam Cloud copy).

## v0.24.266 - 2026-10-09

- Restarting (F7, a spot or a savestate) while the game's own death is playing now stops it: no more being sent to the main menu a few seconds later, captured anyway, or left upside down with the hanging rope still attached.
- After a restart the game counts deaths from zero again, as after loading a save - a death after being captured is a capture again, not a trip to the main menu.

## v0.24.265 - 2026-10-09

- Restarting a spot from the title screen works again after you quit to the menu from a game (it said 'the title screen's load buttons were not found').
- Quick-load on death no longer stops at the main menu when it reloads through the title screen.

## v0.24.264 - 2026-10-09

- Run report: entering the endgame area shows once per visit (it was listed two to four times).

## v0.24.263 - 2026-10-09

- Run mode now catches the log boost: shooting up off a custom wall while adding logs shows in the attempt's moves (it was missed before).

## v0.24.262 - 2026-10-09

- Run report: crawling or climbing through a cave mouth (cave 6 and others) now logs which cave you entered or left; it used to be missed or logged as a rope climb.
- Run report: rope climbs are logged only on real ropes - the keycard door, red elevator and other cutscenes no longer show a rope / wall climb.
- Runs tab: attempts deleted on the website leave your recent attempts list.

## v0.24.261 - 2026-10-09

- Developer tools: the FSM export and the dumps share one tested text helper - their files read exactly as before.

## v0.24.260 - 2026-10-08

- Elevator Boost: restarting after a ride that reached the top no longer turns the overlook and the shaft foggy-white until a game restart.

## v0.24.259 - 2026-10-08

- Website spots now come with the start state their creator recorded, so a restart restores the spot instead of only teleporting. A creator's next upload on a spot sends its state to the website.

## v0.24.258 - 2026-10-08

- Timed runs now log a line when they arm, naming what armed them (Go, F7 restart, start-state restore, auto-restart, ...), so a run that fails to start after a restore can be traced in the log.

## v0.24.257 - 2026-10-08

- Going from a run in progress to a different timed segment no longer shows the first run's red 'failed' line on the new segment.

## v0.24.256 - 2026-10-08

- The 100% tab no longer throws and catches 21 errors a second in the background while a save is loaded.

## v0.24.255 - 2026-10-08

- Typing the log cap in the Inventory tab no longer hitches: the setting is saved once you stop typing.

## v0.24.254 - 2026-10-08

- A teleport-only restart into the red elevator after its ride no longer unloads the endgame and drops you through the map.

## v0.24.253 - 2026-10-08

- In the endgame the game made a new material every frame that only a load out of the area freed (over a million after an hour of lab restarts); a new Performance switch, on by default, keeps the one it has.
- If the overlay's late drawing step ever fails, the frame is still shown instead of being left blank.

## v0.24.252 - 2026-10-08

- Restarting a spot in place no longer hitches twice right after the load (two ~0.2 s frames before the fix, measured on maks's Labskip Jumping Section): the restore's look-ups are kept between restores, and the plane wreck the game re-creates no longer re-cuts the grass on its crash path.

## v0.24.251 - 2026-10-07

- Sturdier overlays: if a line, marker, replay or free-camera drawing ever hits an error, it is now caught and written to the log once instead of repeating every frame.

## v0.24.250 - 2026-10-07

- Finishing a run no longer stutters on the finish frame: looking up your save's plane crash site took 22-25 ms each finish and now takes under 1 ms.

## v0.24.249 - 2026-10-07

- Run lines off now hides every run line, even while a marker or a replay is up.
- More log lines start with a clear name (Update:, Update download:, Item catalogue:, Segments:, Locations:, Modules:), so a report reads more easily.

## v0.24.248 - 2026-10-05

- Practice, Import: a new "Website spots" button lists the spots other runners uploaded to forest.deter.cloud - one click adds one under "Website" to practise, and their best run shows up under Compare to. Duplicate makes your own copy.
- Deleting a spot now clears it from the Runs tab too (it no longer stays "armed").
- A spot you delete in game now comes off the website by itself, retrying later if you are offline.

## v0.24.247 - 2026-10-05

- Restoring a savestate after starting a new game no longer hangs on LOADING, and a start state from another difficulty now loads that difficulty (enemies, damage, survival) instead of keeping this game's; a run spot's start turns cheat switches off (Creative's come back as it loads).

## v0.24.246 - 2026-10-05

- Run lines, the ghost, replay buildings and markers keep their real colours instead of turning white, by day and at night; replay labels at one spot are merged ("Crafted: Bomb x2"), and labels that would overlap stack upwards.
- Timed runs and the replay camera make much less garbage, so fewer game hitches; item checkpoints no longer rebuild the inventory list every frame.
- Load-removed time (LRT) beside the timer: a splits column, a HUD line, the results panel and the website show your time without the game's loading screens; the real-time timer is unchanged.

## v0.24.245 - 2026-10-04

- New Map tab: the island from above with all your spots (cave spots marked, community ones hollow), segment zones, the comparison run's line and ghost, and you - zoom, drag, click a spot to select it, Go to teleport.

## v0.24.244 - 2026-10-04

- Less stutter: the overlay makes far less garbage while idle, so the game's ~90 ms memory clean-ups come less often; the Perf log line now names the modules that allocate most.

## v0.24.243 - 2026-10-04

- Website: a daily per-runner limit on run mode attempts (5,000 a day); past it an attempt is set aside with the reason instead of retried.
- Fixed: run mode made garbage every frame, so the game's ~85 ms memory clean-ups kept landing in it (shown as "Slow tick: 'runmode'"). A slow-tick line now says when a clean-up caused it.
- The ghost is now a figure that faces where the run looked (Runs tab: Ghost look); runs now record where you look.
- Replay camera (Experimental): watch the comparison run from behind, through the runner's eyes, or side-on to see a boost's arc - with pause, seek and slow motion.
- The website's 2D and 3D maps show a run's buildings and interaction markers (Buildings / Markers buttons).

## v0.24.242 - 2026-10-04

- Replays show what happened: the comparison run's buildings appear as wireframe boxes at their time, with a marker (labelled when near) at each thing it did. Runs tab: "Replay shows: buildings / interaction markers".

## v0.24.241 - 2026-10-04

- Deaths tab: "Reload the save: in place (fast)" brings your save back in about a second instead of 6-10, without a load screen. It marks practice and is never used in run mode; across the vault door it uses the game's own load.

## v0.24.240 - 2026-10-04

- Debug views: a trajectory preview (Experimental, practice) draws where you'll land, with flight time, landing speed and fall damage; in the pause menu during a knockback it shows the bomb boost you're building.
- Experimental TAS (Runs tab): record your inputs from a spot's Restart and replay them frame by frame; the end says how far the replay drifted.

## v0.24.239 - 2026-10-04

- Segments can split on more of the game: building, crafting, eating, kills, trees cut, bombs, sleeping, story moments, the endgame area, and getting on or off a zipline, sled, glider or cliff climb.
- One thing happening (e.g. entering Cave 6) now moves a run on by one checkpoint only, even when it has several event names.
- A savestate taken on the surface after leaving the lab no longer loads the lab when restored, and a Full load of one no longer waits 30 s for it.

## v0.24.238 - 2026-10-04

- Run mode: restarting a run spot now times the run even with practice mode (F9) off - split times in the attempt, the splits table and the results panel.
- Runs tab: Capture at checkpoints (off by default; a short hitch at each checkpoint) and Restart from checkpoint N, with a hotkey you can bind. A run restarted from a checkpoint is practice: never a PB, but the segments you run from there can set golds.

## v0.24.237 - 2026-10-04

- Practice -> Share -> Delete from the website removes your own spot and its runs from forest.deter.cloud (only if nobody else has runs on it).
- The website's spot list groups runners' spots by their category; every group folds.
- Run mode attempts now keep an audit log: caves, items, deaths, rides, the pause menu, building, crafting, fights and endgame steps, each with its time and place. The Runs tab shows the last attempt's rundown.
- The website's attempt page has a new section, "What happened in the run": a short rundown, then the full timeline, filterable by kind.
- A results panel after every timed run: your time against your PB and the comparison, each split's delta and time saved or lost, golds, best possible time, PB chance, attempts and playtime. In run mode it also shows the attempt's code, report, upload state and page link. Splits options turn it off.

## v0.24.236 - 2026-10-04

- Deaths tab: one "When I die" choice - Automatic (as before), Reload the save, Restart the current spot, Revive at the current spot, or the game's own death.
- A "Next death" line says what your next death will do and why, and what happens instead when no spot is selected or run mode locks the choice.
- Savestates keep the weather: rain, clouds and fog come back as they were at capture, for Quick and Full load. Before, a Quick load kept whatever weather was live and a Full load always came back clear.

## v0.24.235 - 2026-10-04

- Exported spots now carry your name on every attempt, older ones included, so other runners see who ran them.
- Attempts in an older shared file with no name show as "a runner" and no longer count as your own best times.
- Capturing a start state over an existing one now asks for a second click and says which one it replaces.
- Zones can be drawn all the time, only the next one during a run, or not at all; any checkpoint can be hidden in the editor without resetting your times.
- A run going when you quit to the title screen now stops like a manual abort, keeps its red line and says why on screen.
- The Runs tab shows when each attempt was run, and when your PB and each best segment were set.
- Settings -> Info box (HUD): hide any line of the top-left info box (the practice marker and ON NOW always stay), a compact mode, a text size, and drag it anywhere while the window is open.
- Zones can now be polygons: pick "poly" and add a point at each corner of the area - for bends, ledges and odd cave mouths. The preview and the website's 2D / 3D maps draw them.

## v0.24.234 - 2026-10-03

- A clip is now only noted when it comes right after one of the two ways
  runners clip: **an axe ground smash** (the note says whether you stood
  up from a crouch), or **a wall you built squeezing you** into rock (the
  keycard cave clip). Getting pushed around in tight rooms is no longer
  noted. Ending up inside a rock counts as a clip.

## v0.24.233 - 2026-10-03

- The lift detection now only notes lifts that involve **a structure you
  built** (a log wall, a custom wall, a hut) - how a log boost or a wall
  boost works. Walking into low furniture can lift you too (the yacht's
  cabin), so other lifts are no longer noted.
- A clip is now only noted when your body went into a solid and out the
  other side, not for squeezing past a single surface in a tight room.

## v0.24.232 - 2026-10-03

- Fewer false notes from the new lift and clip detection: being set down
  by a teleport (and pushed out of whatever was there), and riding on
  something that moves (the yacht bobbing on the water, a closing door),
  no longer count.

## v0.24.231 - 2026-10-03

- Run mode now notices two more moves: a **lift out of a solid** (the
  physics pushing you up out of something that appeared in you or squeezed
  you - how a log boost or a wall boost works) and a **clip through a
  solid** (your body ending up on the other side of a wall, door or panel
  you were touching). Both go into the attempt's log with what you touched
  and how far you went. Like the other moves they are notes for the
  verifier, never flags.

## v0.24.230 - 2026-10-03

- Run mode now notices a **fall damage cancel**: a landing at a speed that
  should hurt (over 28 m/s) that took no damage because the game judged it
  on an earlier, slower contact. It goes into the attempt's log with the
  real speed, the speed the game judged and what the damage would have
  been. Like the other moves it is a note for the verifier, never a flag -
  a long slide down a steep slope can land the same way.

## v0.24.229 - 2026-10-03

- Run mode now notices a **cave state force load**: a crawl or swim cave
  entrance that puts you in cave state but lets go of you at the mouth,
  outside, instead of inside the cave. It goes into the attempt's log with
  where it happened and how far above / under the ground you were. Like the
  bomb boost, it is a note for the verifier, never a flag - the attempt stays
  valid, and the website lists it under "Moves the game saw".
- Normal cave entries never show: every crawl and swim entrance in the game
  was checked, and each leaves you at least 7 m underground.

## v0.24.228 - 2026-10-03

- Huge speed is no longer reported for a teleport (a cave entrance, the
  elevator, a load) that lands while the player still has a high speed.

## v0.24.227 - 2026-10-03

- Run mode notices two moves and writes them into the attempt's log for
  the verifier: a **bomb boost** (game time stopped during an explosion
  knockback - how long, how many frames of push piled up, the speed and
  distance after) and **huge speed** (over 200 m/s, not from a knockback,
  a ride or a cutscene). They are never flags: the attempt stays valid,
  and the attempt page lists them next to the category's banned moves so
  the verifier knows where to look in the video.
- The Runs tab lists the moves seen in the current attempt.

## v0.24.226 - 2026-10-03

- Quick load in the endgame puts the lab's sliding doors back as they
  were. Before, after a red elevator ride, a Quick load back into the car
  left its door open - the "locked" car stayed open for the whole ride, so
  the elevator skip did not behave like a real run.

## v0.24.225 - 2026-10-03

- Developer tool only: the state machine export names where each event
  is sent. Nothing changes for runners.

## v0.24.224 - 2026-10-03

- Developer tool only (the test bridge): the game's PlayMaker state
  machines (the player's actions, damage, combat) can be written out as
  text for research. Nothing changes for runners.

## v0.24.223 - 2026-10-03

- Developer tool only (the test bridge, off by default): the bridge can
  now press and hold the game's own controls (jump, sprint, crouch,
  take, ...) to test movement tech. Nothing changes for runners.

## v0.24.222 - 2026-10-03

- Teleporting out of the endgame (Go to a spot, F7) after loading a save
  there now brings the sunlight back. Before, the world outside stayed
  lit like a cave: dim, with no sun.

## v0.24.221 - 2026-10-02

- Website tooling only (no change in play): the photo map capture now
  puts its camera above the south mountains, so their tops are drawn
  instead of only their shadows.

## v0.24.220 - 2026-10-02

- A run category can set the numbers for the features it turns on for
  everyone: how many logs the inventory holds and the item caps (e.g. a
  manhunt with 50 rocks). During such a run the Inventory tab shows the
  category's numbers greyed out; your own settings come back after the
  run. A name the game does not know is shown there.
- The game now checks the site's categories by itself every 2 minutes
  and when an attempt ends, so *Check categories* is no longer needed.
  A changed category applies from the next attempt, never in the middle
  of one.

## v0.24.219 - 2026-10-02

- A run started with Start run mode shows its category's name on the
  HUD. On the website, an attempt's page is titled with the category's
  name, features a category turns on for everyone read "on, as the
  category asks", and a category without anti-splice codes no longer
  shows the check-a-code box.

## v0.24.218 - 2026-10-02

- Run categories: the moderators now set up categories on the website,
  starting from speedrun.com's (and kept in step with them). A category
  says which game setup it is played in, and for each overlay feature
  whether it is locked, your choice, or on for everyone (for events like
  a manhunt), plus whether the anti-splice code is shown.
- The Runs tab shows the category for Start run mode (pick one with
  < >); a run spot uses its own. During a run the category's settings
  apply, and the report and the attempt's page name the category.
- An attempt's page now checks the game against the category (difficulty,
  Creative, multiplayer) and lists the category's rules and banned moves.

## v0.24.217 - 2026-10-02

- Each run attempt now has its own page on the website - the link from
  the Runs tab's Copy link. It says in plain words whether the attempt
  checks out (green, amber or red), what the site saw during the run,
  what ran in the game, and has a box where anyone can type a code from
  the video to see where it shows in the run.
- When the game's own files are not the Steam game's, the run report
  now lets the website say which parts of the game were changed (for
  example "the Megan boss fight" or "player movement").

## v0.24.216 - 2026-10-02

- Run mode shows a **run code**: four characters at the top of the screen
  that change every second, so a video can be checked against the run's
  log and a spliced-in piece of another attempt shows. It stays on screen
  when F5 hides the overlay. Drag it while the F2 window is open; its size
  is `CodeSize` in the config.
- Each run mode attempt gets a link, made at once, offline too. The game
  sends the website a start code, a checkpoint about once a minute and the
  attempt's log when it ends (finished, reset or ended). Resets are
  included. The Runs tab lists the last attempts with **Copy link**; a
  switch there turns sending off. The page behind the link comes next.
- An attempt played offline is sent later, in order, and is marked as
  checked by the video's codes only.

## v0.24.215 - 2026-10-02

- After loading a spot from the title screen, saving in game asks before
  overwriting any slot. Before, Slot 1 counted as the loaded slot and was
  overwritten without the question.

## v0.24.214 - 2026-10-02

- Run mode: a reset on the run spot no longer marks the attempt that just
  ended as "not valid" in the log.
- Shorter text for the editor's Run field and the Runs tab.

## v0.24.213 - 2026-10-02

- **Run spots.** A spot with a run category (the editor's new *Run* field,
  e.g. "Any%") and a start state starts a run: Restart (F7) on it loads the
  start state with a Full load, turns run mode on and locks practice.
  Restart on it again during the run is a reset - the next attempt.
- Starting a new game no longer starts run mode. For a category with no run
  spot yet, **Start run mode** in the Runs tab turns it on by hand.
- A run's report names the category, the spot and its start state.

## v0.24.212 - 2026-10-02

- Restart from the title screen now goes through the game's own menu load
  (in v0.24.211 it could hang on the loading screen).

## v0.24.211 - 2026-10-02

- A spot's start state captured in Creative now loads into a survival game,
  and the other way round: the game switches to the capture's mode with a
  Full load (Quick load cannot change the mode). Saving in game afterwards
  saves in that mode.
- Restart works from the title screen: a spot with a start state loads
  straight into it (always a Full load).
- New captures remember the difficulty under Creative (Peaceful, Normal...),
  so a Creative start state loads with its own enemy setting.
- Removed the "allow restoring across Creative and survival (testing)"
  switch - no longer needed.

## v0.24.210 - 2026-10-02

- Reload save on death works during a run again (it saves menuing and load
  waits); the run carries on after the reload.
- Removed the experimental **Physics at 30 Hz** switch: it changes the
  game's physics noticeably. If you had it on, physics is put back to the
  normal 60 Hz once.

## v0.24.209 - 2026-10-02

- Run mode no longer counts Creative's own god mode, infinite energy and no
  survival as cheats in a Creative run.
- A save loaded after a reset no longer adds to the finished attempt's
  report, and each problem is listed once.

## v0.24.208 - 2026-10-02

- Run mode's report no longer lists BepInEx's own patches as "another mod".
- The info box shows the first reason a run is not valid and a count; the
  Runs tab lists them all.

## v0.24.207 - 2026-10-02

- Run mode now actually starts: in v0.24.206 it switched itself off at
  startup (an error), so nothing was locked.

## v0.24.206 - 2026-10-02

- **Run mode**: starting a new game now starts a run. While it is on, every
  practice feature is locked so nothing can spoil the run by accident: Go,
  F7, savestates, freecam, death revive, god mode, no blood / no stagger,
  item caps, logs in the inventory, fast building and the experimental
  performance switches (your settings are kept and come back afterwards).
  The info box says RUN MODE and the attempt number.
- During a run the overlay window opens over the pause menu (ESC) only, and
  a death is the game's own (no revive or reload).
- To practise again: Runs tab -> End run mode (click twice), or load a save
  instead of starting a new game. Going back to the title screen counts as a
  reset; the next new game is the next attempt.
- Each attempt writes a short report to `config/ForestOverlay/run-reports`
  and shows it in the Runs tab: whether the game is the unmodified Steam
  game, whether other mods are loaded or change the game's code, and whether
  the game's own cheats are on.
- Opening the overlay window no longer counts as a practice action.

## v0.24.205 - 2026-10-02

- The splits panel's summary lines no longer cut a long value at the left:
  "100% (Congrats!)" showed as "0% (Congrats!)".

## v0.24.204 - 2026-10-02

- Two more LiveSplit lines for the splits table, off until ticked in Runs ->
  Splits options -> Lines: **PB chance** (LiveSplit's PB Chance: from your
  more recent half of attempts, how often the rest of this run would still
  beat your PB; worked out at the start, each split and the finish) and
  **Total playtime** (every attempt's time on the segment, finished or not,
  plus the one running).
- Runs that do not finish (abort, F7, a death, Go, the title screen) now keep
  their time and the splits they reached, so both lines count them. Runs that
  did not finish before this version left no time, so they are not in either.

## v0.24.203 - 2026-10-02

- Quick load with a placed blueprint you added logs or sticks to after the
  capture: it now comes back as captured (the extra logs no longer stay
  drawn), and the "GATHER ..." build list on screen is counted again from
  the blueprints standing.
- Capturing a savestate with the inventory or the pause menu open closes it
  first, as the game's own save does: items on the crafting mat go back to
  the inventory instead of being lost, and the capture no longer waits
  until you close the inventory.
- Every restore closes an open inventory or pause menu first (F7 already
  did).

## v0.24.202 - 2026-10-02

- Hang glider savestates: a restore now really puts you back in the air
  gliding (v0.24.201 looked for the glider too close to the captured spot
  and left you falling).

## v0.24.201 - 2026-10-02

- Savestates on a zipline, sled, hang glider or cliff climb: a Quick or
  Full load now puts you back on it as captured (on the line at the same
  spot and speed, pushing the same sled, gliding at the same speed, on the
  cliff), as cave ropes already were.
- A capture while gliding no longer drops you out of the air.
- A capture while pushing a sled no longer loses the sled on a restore
  (it was put near the middle of the map).

## v0.24.200 - 2026-10-02

- The line of your last unfinished run (a restart, abort or death) stays
  on screen in red until the next one fails, to see where it went wrong.
  Runs -> Line options can turn it off.

## v0.24.199 - 2026-10-02

- Debug views: colliders and triggers are drawn in their real shape -
  turned boxes, spheres and capsules - instead of a box around each
  (mesh colliders still show their bounds).

## v0.24.198 - 2026-10-02

- Debug views: the collider / trigger filter takes a path part
  (`Caves/Cave6`), a layer (`layer:Prop`) and "show only" fragments
  (`+layer:PickUp`, `+Keycard`) as well as names - many hitboxes share
  generic names like "Collision".

## v0.24.197 - 2026-10-02

- 100% tab: under Timmy drawings, the drawing pieces you have found
  (held or put up on the wall), by number.

## v0.24.196 - 2026-10-01

- Inventory -> **Fast building** (gameplay mod, practice): hold the build
  button to keep adding resources to a blueprint, at Creative's pace -
  every resource still comes from your inventory.
- Attempts now count every run you start, finished or not, as LiveSplit
  does: the splits table and HUD show "23 (9 finished)".

## v0.24.195 - 2026-10-01

- A Go, Restart or Quick load during a cliff climb, sled push, glider
  flight or zipline ride now ends it the game's own way first, as it
  already did for cave ropes - the mode no longer carries on with your
  body somewhere else. (A savestate taken on one still restores you at
  the spot without it.)

## v0.24.194 - 2026-10-01

- The HUD says which game-changing options are on right now ("ON NOW: no
  stagger, god mode, item caps ..."), above the practice marker - so a
  practice setting is never mistaken for real gameplay.
- The HUD keeps the previous run's time ("Last") while the next one runs.

## v0.24.193 - 2026-10-01

- New events for segments: **first-input** (the first button or movement
  after a moment idle - the rules' "takes control", not while a menu or
  the overlay window is open), **rope-grab** and **rope-leave** (a cave
  rope). Event picker: Starts and Rope.
- A spot remembers which cave it is in (set where you stand; Practice
  editor -> Cave, < >). Go tells the game you are in that cave, as walking
  in does: cave splits (enter / exit) work from it, and the game streams
  only that cave's props instead of every cave's.
- A teleport or restart no longer counts as entering or leaving a cave.

## v0.24.192 - 2026-10-01

- Inventory -> **Item caps** (gameplay mod, practice): carry as many of
  any item as you set - find the item, add it, type its cap (e.g. 50
  rocks). Off by default; logs keep their own option.

## v0.24.191 - 2026-10-01

- Quick load keeps what is in your hands when it is what the savestate
  had: the lighter stays lit, no putting away and taking out again.
- Settings now stay as you left them across launches: practice mode, run
  lines, the Compare to choice, "show zones", the 100% tab's filters and
  the Inventory tab's toggles.
- Runs -> **Line options**: the run lines' opacity, and an option to show
  only the next few seconds of the comparison line (slider, 5 s to start).

## v0.24.190 - 2026-10-01

- Other runners' attempts that came in with an imported `.foseg` no longer
  count as yours (they were in your PB, best segments and sum of best).
  Each of those runners' best is now under Runs -> Compare to -> "another
  runner", marked "(file)", next to the website's - no download needed.
- "Upload saved runs" sends only your own runs.

## v0.24.189 - 2026-10-01

- A savestate captured with the survival book open really gives your
  held items back now (v0.24.188 put them in your hands, and the game put
  them away again a moment later).

## v0.24.188 - 2026-10-01

- A spot that starts on moving (a LiveSplit velocity start) no longer
  starts its clock on its own restart: the little settle after a long
  teleport is not you moving.
- A savestate captured with the survival book open now gives back the
  items you held (they came back empty-handed).
- After a Quick load the survival book's to-do list keeps updating (it
  stopped until the next Full load).

## v0.24.187 - 2026-10-01

- Quick load now puts the nature guide back as it was at the capture:
  entries found since are un-ticked (finding them again ticks them), and
  entries ticked in the savestate are ticked.
- A LiveSplit import with no category in the file is named after the
  file ("The Forest Coop Any%") instead of just "The Forest".

## v0.24.186 - 2026-10-01

- **Import a LiveSplit file as a spot, in one click**: put your `.lss`
  in `BepInEx/config/ForestOverlay/livesplit/`, stand where the run
  starts, then Practice -> **Import** -> the file's **Import** button.
  It makes a timed spot with one split per LiveSplit split (same names),
  started and split the way your autosplitter settings say - velocity or
  plane meal start, cave enter / exit, item pickups, clothing,
  passengers, endgame cutscenes. The file is linked as the comparison, so
  Compare to shows its PB straight away.
- If the autosplitter's settings live in your layout (`.lsl`) instead,
  put the layout beside the `.lss` - it is read from there. No settings
  at all: the splits are made by hand (F12).
- A spot's **Autosplit** list (Practice editor) says what the `autosplit`
  checkpoints split on, and can be edited.

## v0.24.185 - 2026-10-01

- LiveSplit splits files as comparisons: put a `.lss` in
  `BepInEx/config/ForestOverlay/livesplit/`, open Runs -> **LiveSplit
  file** and pick it for the segment. Your split names are matched to
  LiveSplit's in order (any row can be set by hand), real or game time.
  Compare to -> **LiveSplit** then offers the file's PB, its best segments
  and any other comparison it holds. They are comparisons only - your own
  PB and golds stay your own.

## v0.24.184 - 2026-10-01

- Segments can split on everything the LiveSplit autosplitter splits on:
  entering or leaving each cave (or any cave), putting on a clothing item,
  the found-passenger count, and the two autosplitter starts - the
  hold-to-interact press (the plane meal) and starting to move.
- The event picker in the segment editor has a group button (Endgame,
  Starts, Caves, Clothing, Passengers); `<` `>` step within the group.

## v0.24.183 - 2026-10-01

- Developer tooling only: the endgame area list names each object, so the
  website's lab keeps the whiteboard drawings on boards that physics moved.

## v0.24.182 - 2026-10-01

- Developer tooling only: the world dump lists what each endgame area
  switches on, so the website's 3D lab gets its floors, signs and
  whiteboard drawings.

## v0.24.181 - 2026-10-01

- Developer tooling only: the world dump keeps every part of the yacht
  (its hull and sails were left out).

## v0.24.180 - 2026-10-01

- Developer tooling only: the website map's photo capture keeps the
  player fed and switches off the screen's blood / frost effects (a hungry
  player put blood on a tile), shows lakes near a tile's edge as water
  instead of a black patch, and sees all the way down into the sinkhole.
  A new world dump writes the yacht where it really floats.

## v0.24.179 - 2026-10-01

- Developer tooling only: the website map's photo capture holds the
  weather clear while it runs (rain or clouds rolling in made the rest of
  the map darker), and logs the weather with its progress.

## v0.24.178 - 2026-10-01

- Developer tooling only: the website map's photo capture now uses one
  fixed exposure for every tile, so the map no longer comes out in bands of
  different brightness. The capture no longer takes the coast a second time
  without the sea (the game's ocean never showed in it); the website draws
  the water itself.

## v0.24.177 - 2026-10-01

- When buildings disappear at the same moment in different parts of the
  map (a Quick load from a savestate made in another save deletes the ones
  it does not have), enemy paths are now recalculated around each place
  instead of over one box covering most of the map. On slower PCs that box
  kept the game busy in the background for up to a minute, and it was
  running in both sessions of a reported crash. Part of the "Buildings
  removed" performance patch (Debug views -> Performance patches, on by default).

## v0.24.176 - 2026-10-01

- Developer tooling only: the 3D map dump also covers the ferns, bushes,
  rocks and cave spikes that greebles place. Nothing changes in game.

## v0.24.175 - 2026-10-01

- Developer tooling only: the 3D map dump also lists the sticks and rocks
  around trees and the bits on cave walls. Nothing changes in game.

## v0.24.174 - 2026-10-01

- Developer tooling only: the 3D map dump can list the small things the game
  scatters around (sticks, rocks, bodies, stalactites), for the website's 3D
  map. Nothing changes in game.

## v0.24.173 - 2026-09-28

- Developer tooling only: the 3D map dump keeps each object's own scale.
  Nothing changes in game.

## v0.24.172 - 2026-09-28

- No changes (published by mistake before its fix; see v0.24.173).

## v0.24.171 - 2026-09-28

- Developer tooling only: a dump of the trees, rocks and cave pieces the
  game places around the player, for the website's 3D map. Nothing changes
  in game.

## v0.24.170 - 2026-09-28

- Developer tooling only: the map photo capture now takes the sea too, and
  a second copy of the coast with the water hidden (the website's Water
  switch). Nothing changes in game.

## v0.24.169 - 2026-09-27

- Developer tooling only: even exposure across the map photo capture.
  Nothing changes in game.

## v0.24.168 - 2026-09-27

- Developer tooling only: the mouse can no longer turn the camera during
  the map photo capture. Nothing changes in game.

## v0.24.167 - 2026-09-27

- Developer tooling only: steady sunlight in the map photo capture.
  Nothing changes in game.

## v0.24.166 - 2026-09-27

- Developer tooling only: no cloud shadows in the map photo capture.
  Nothing changes in game.

## v0.24.165 - 2026-09-27

- Developer tooling only: the map photo capture now looks the same across
  the whole world. Nothing changes in game.

## v0.24.164 - 2026-09-27

- Developer tooling only: a top-down photo capture of the world for the
  website's map. Nothing changes in game.

## v0.24.163 - 2026-09-27

- Finished runs now remember where your save's plane crashed, so the
  website's map can show that plane instead of all twelve possible sites.

## v0.24.162 - 2026-09-27

- Developer tooling only: the overlay can write the world's terrain
  (heights and ground textures) to files, for the website's map. Nothing
  changes in game.

## v0.24.161 - 2026-09-27

- Runs now record every item you carry, not a fixed list: sodas, coins,
  energy mix, anything a route picks up. Only changes are written, and the
  inventory is read only when the game changes it, so it costs nothing
  while your bag stays the same.

## v0.24.160 - 2026-09-27

- Timed runs now record what you carry (sodas, booze, meds, sticks, rocks,
  logs, bombs and more), so the website can show your inventory at any
  point of a run.

## v0.24.159 - 2026-09-27

- Submit to community now always shows its answer under the button (it
  could stay blank the first time).

## v0.24.158 - 2026-09-27

- **Submit to community** (Practice tab, Share row): sends the selected
  spot and its start state to the website for review. Once approved it
  goes out to everyone as a community spot. Your times are not sent. A
  second submit replaces the one still waiting. An older spot with an
  old-style id has to be Duplicated first; the message says so.
- "Open on the website" opens a clean address (forest.deter.cloud/spot/...);
  old links with `#/` in them still work.

## v0.24.157 - 2026-09-27

- Capturing a savestate or start state inside an endgame section the game
  has not "turned on" (right after loading a save there, e.g. in the red
  elevator) now warns you: its walls, lamps and doors are not drawn, and
  every Quick load would keep it that way. Walk out through a doorway and
  back in, then capture again.

## v0.24.156 - 2026-09-27

- QA tab: each tester's own open-items list is in the tab now (maks,
  sxczurass). Type your name in "Your name" and the tab opens on your
  list; everyone else still gets the general one (< > steps through all).
- The QA name field saves once you stop typing, not on every key.

## v0.24.155 - 2026-09-27

- Race other runners: on a timed spot, the Runs tab lists every other
  runner's best from forest.deter.cloud under "Compare to" (pick one
  with < >). The splits table, the delta, the ghost and the run lines
  then race their run. Only runs of the same version of the spot show,
  and their times never count toward your own PB or best segments.
- The comparison key now cycles through the other runners too.

## v0.24.154 - 2026-09-27

- "Upload this spot's saved runs" works with practice mode off too: it
  uploads the runs of the spot you last went to.

## v0.24.153 - 2026-09-27

- Your finished timed runs now upload to the new website,
  forest.deter.cloud, where everyone's runs of a spot are shown together:
  lines on a map, ghosts, and splits. A run sends its path, split times
  and your runner name (your Steam name unless you set one); your Steam id
  itself is never sent.
- The Runs tab has a Website section: switch uploads off there, see what
  was sent, upload a spot's older saved runs, or open the spot on the
  website.
- Runs wait on disk while the game is offline or the site is down and are
  sent later.

## v0.24.152 - 2026-09-27

- Dragging the splits panel to the left edge of the screen now stops
  there, flush with the edge, instead of jumping to the right side.

## v0.24.151 - 2026-09-27

- **Time precision** for the splits (Splits options): 0 to 3 decimal
  places, set separately for times and for deltas, as in LiveSplit.
  Your attempts always save milliseconds, whatever is shown.

## v0.24.150 - 2026-09-27

- **Your last run stays on the splits** after it finishes, through the
  restart (auto-restart too), so you can read your times and deltas.
  They clear when the next run's clock starts; golds and your personal
  best update at that moment, as in LiveSplit.
- The opacity slider and the runner name no longer cause a small hitch
  while you move / type: the setting is saved once you stop.

## v0.24.149 - 2026-09-27

- **Move the splits panel by dragging it** with the mouse while the
  ForestOverlay window is open (F2). Splits options keep a button to
  reset it to the top right.
- **Background opacity slider** for the splits panel (Splits options);
  the text stays solid.
- The on-screen panel now shows the column titles.
- Runner name is one field, already filled in with your Steam name -
  change it there if you want another name on your times.

## v0.24.148 - 2026-09-27

- Splits options: the runner name and panel size lines show as soon as
  the options open (they stayed empty until a run changed the table).

## v0.24.147 - 2026-09-27

- Runs tab: everything below the buttons now scrolls, so the splits
  table, its options and your attempt list all fit. Splits options show
  the panel's width and row count beside their buttons.

## v0.24.146 - 2026-09-27

- **Splits, LiveSplit style.** A timed segment now has a splits table: on
  the game screen while the segment is current (F5 hides it) and in the
  Runs tab. Each checkpoint is a row and the end is the last one, with the
  delta (green / red, gold for a best segment), split time, segment time,
  segment delta, best segment and possible time save as columns, and
  previous segment, sum of best, best possible time, current pace,
  personal best and attempts below. Pick what shows under Runs ->
  Splits options, along with the panel's position, width and rows.
- **Compare to** has a new choice, best segments, and it drives
  everything: the splits, the delta, the ghost and the lines. A new
  (unbound) key cycles it mid-run.
- Checkpoints (and the end) can be named in the Practice editor's new
  *split* fields. Renaming does not retire any times.
- Attempts now save their split times and who ran them (your Steam name
  by default; change it under Splits options). Times recorded before this
  version show by their total only.

## v0.24.145 - 2026-09-27

- **Endgame load trigger outside the vault door's cutscene**: walking back
  through the endgame's load trigger after the door opened (e.g. after a
  Go, when the endgame had not loaded) held you in place until the load
  was done. That load is now the game's own again: one short freeze, and
  you keep your speed. The door's cutscene still loads in the background.

## v0.24.144 - 2026-09-27

- **Quick load of a Megan start state during the fight no longer leaves
  the old Megan behind.** When the boss had run far across the boss room,
  the restore missed her: a new Megan sat down while the old one kept
  fighting. The fighting Megan is now removed wherever she is.

## v0.24.143 - 2026-09-27

- New performance patch (on by default, Debug views -> Performance):
  **when a building or the plane wreck is removed, enemy paths are
  recalculated only where it stood.** The game remembered every earlier
  removal and recalculated all of those places again each time, which
  after a Quick load could cover most of the map (16 s of background
  work, and a death or another Quick load in that time froze until it
  was done).

## v0.24.142 - 2026-09-27

- **Quick load no longer leaves the game busy for half a minute** in a
  save with buildings. After a Quick load the game recalculated enemy
  paths for one huge area covering every building on the map, which
  took 16-60 s. Meanwhile enemies could not find new paths, and a death
  (Reload save on death) or another Quick load froze until it finished
  (about 30 s out of the Megan fight). The buildings are now handled
  the way a normal save load handles them: in small groups, done in
  moments.

## v0.24.141 - 2026-09-27

- Diagnostics for the long freeze when a death reloads the save out of
  the Megan fight: the log now says which pathfinding updates the game
  starts after a Quick load, how long they run, and how long the next
  load waits for them. No change to gameplay.

## v0.24.140 - 2026-09-27

- The crash after dying in the Megan fight with **Reload save on death**
  could still happen on v0.24.138-139 (it crashed again in testing). The
  grass patch now always holds the game's grass code back for the moment
  where it would crash, whatever else happened in that frame.

## v0.24.139 - 2026-09-27

- The crash on **Reload save on death** after dying in the Megan fight is
  now really fixed: v0.24.138 still crashed in testing. The grass camera
  patch now checks right before the game's grass code runs, instead of a
  frame later.

## v0.24.138 - 2026-09-27

- Fixed a game crash on **Reload save on death** after dying in the Megan
  fight (and possibly other reloads out of the endgame). The performance
  patch that switches off the terrain's unused grass camera could switch it
  off in the middle of the load, which made the game crash a moment after
  the save loaded.

## v0.24.137 - 2026-09-27

- A start state captured in another save no longer breaks the inventory.
  Restoring one used to remove some of the inventory's item pictures, and
  after that the inventory could not be closed again (stuck in it, e.g. in
  the Megan fight). Restart the game once if it already happened to you.

## v0.24.136 - 2026-09-27

- Freecam now looks like the game: it flies the game's own camera, so
  the lighting, fog, shadows and effects stay on (it used to go dark).

## v0.24.135 - 2026-09-27

- Logs in the inventory: savestates (Quick and Full load) now bring
  back the number of stored logs from the capture.

## v0.24.134 - 2026-09-27

- New gameplay mod, Inventory tab: **Logs in the inventory**. Picked-up
  logs are stored (5 by default, set how many) instead of carried, so
  your hands stay free. Building, fires, the log sled, holders and
  repairs use the stored logs. Off by default; turning it on marks the
  session as practice.

## v0.24.133 - 2026-09-27

- 100% tab: nature guide entries use the names printed in the book
  ("Chanterelle Mushroom", "Oval-Leaves Blueberries", "Loggerhead Sea
  Turtle") instead of the game's internal ones.

## v0.24.132 - 2026-09-27

- 100% tab: nature guide pages now carry the book's own names (Plant
  Life 1, Plant Life 2, Animals 1-3) instead of "15 0 Info Tick Off 1".

## v0.24.131 - 2026-09-27

- 100% tab: passenger seats are listed in order (1A, 1B, ... 11E), like
  the paper manifest.

## v0.24.130 - 2026-09-27

- 100% tab: a new **Passengers** section - every seat on the passenger
  manifest, found or not, with the total (also on the HUD with "show
  totals on the HUD"). It warns when you are not carrying the manifest:
  the game only counts a passenger while you have it.
- No more small hitches every few seconds on the title screen (the 100%
  and Inventory tabs were searching for a game that was not loaded yet).

## v0.24.129 - 2026-09-26

- Savestates: no more stray "can't carry any more plane axes / lighters"
  message a moment after a restore. It came from the game's own re-equip
  after a load and changed nothing in your inventory; it is now hidden
  during a restore (other "can't carry any more" messages are unchanged).

## v0.24.128 - 2026-09-26

- New experimental switch (Debug views, Performance patches, off by
  default): **Physics at 30 Hz** - turns on the game's own "Low Quality
  Physics" option, which its options menu no longer shows. Physics runs
  30 times a second instead of 60: faster on slower processors, but
  movement and physics tricks can behave differently. For testing.
- Caves: no grass bending (v0.24.127) no longer causes a short hitch the
  first time you enter a cave.

## v0.24.127 - 2026-09-26

- New experimental performance switch (Debug views, Performance patches,
  off by default): **Caves: no grass bending while inside**. The game keeps
  drawing where grass bends around you even inside caves, where there is
  no grass. Saves about 0.25 ms a frame in caves (more on some laptops).
  The only visible difference: looking out of a cave mouth, the grass
  outside does not bend around enemies until you leave the cave.

## v0.24.126 - 2026-09-26

- Developer tools only: one more measurement for the frame-rate work.
  Nothing changes in game.

## v0.24.125 - 2026-09-26

- New experimental performance switch (Debug views, Performance patches,
  off by default): **Sun shadows: redraw every second frame**. Uses the
  game's own built-in option; saves about 0.3 ms a frame (a few percent
  fps). Still shadows look the same, shadows of moving things update at
  half your frame rate.

## v0.24.124 - 2026-09-26

- Developer tools only: new measurements for the frame-rate work. Nothing
  changes in game.

## v0.24.123 - 2026-09-26

- Cave wooden panels: after a Quick load, a panel you had broken could
  come back unbreakable - hits did nothing and it never fell apart.
  Fixed; a broken panel now comes back as a normal one every time.
- F7 (and Restart, and a death revive) with the ESC menu, its options
  screens or the inventory open: the menu is closed first. Before, the
  restore stayed half done until you closed the menu yourself.
- Going to a spot inside a cave (Go, F7, a restore) now removes the black
  wall in the cave mouth, as walking in does. Leaving a cave by teleport
  puts the walls back.
- Log: a few seconds after a Full load, one line says what could be
  holding the player in place (locks, menus, ropes, cutscenes). If you
  ever cannot move after a Full load, send the log.

## v0.24.122 - 2026-09-26

- Log only: the `System:` line also lists the game's own graphics options
  (preset, draw distance, shadows, post effects, grass...).

## v0.24.121 - 2026-09-26

- The log now names your processor, graphics card, resolution and the
  game's graphics settings (a `System:` line), so a performance report
  needs no screenshots.
- Debug views: **Frame test** - adds 1 ms of work every frame while it is
  on. With it on for a minute and off for a minute, the log shows which
  part of your processor limits your frame rate. Off at every launch.

## v0.24.120 - 2026-09-26

- **Fix: v0.24.119's action-icon change is withdrawn.** It could leave
  the picture frozen (sound playing, image only moving when you tab out).
  If you are on v0.24.119, update now; nothing else changes.

## v0.24.119 - 2026-09-26

- **A little more frame rate:** the HUD's camera for action icons (take,
  light, the aim marker...) is skipped in frames where no icon is showing -
  most of the time. Icons still appear in the same frame as before. On by
  default under Debug views -> Performance patches.

## v0.24.118 - 2026-09-26

- Developer tools only (one more rendering test). Nothing in the game
  changes.

## v0.24.117 - 2026-09-26

- Developer tools only (measuring what the game draws). Nothing in the
  game changes.

## v0.24.116 - 2026-09-26

- **Higher frame rate, nothing changed in the picture:** two of the game's
  cameras drew every frame for nothing. The terrain's spare grass camera
  (the grass bends from another one) is switched off, and the endgame's
  plane-screen camera draws only when that screen is actually on screen
  (it is off until the end-crash ending). Each camera costs about a
  quarter of a millisecond every frame here, more on a slower processor.
  Both are on by default under Debug views -> Performance patches.

## v0.24.115 - 2026-09-26

- Log only: the `Frame (30 s):` line lists every camera the game draws
  with, not just the first eight. Nothing in the game changes.

## v0.24.114 - 2026-09-26

- The log now says where each frame's time goes, every 30 s next to the
  `Perf` line: a `Frame (30 s):` line (waiting for the graphics card,
  the game's scripts, each camera's drawing). If the game runs slowly
  for you, send your log - it tells whether your graphics card or your
  processor is holding the frame rate back. Nothing in the game changes.

## v0.24.113 - 2026-09-26

- Log wording only: the vault door's background endgame load no longer
  calls itself Experimental in the log (it has been on by default since
  v0.24.111).

## v0.24.112 - 2026-09-26

- **Go / teleport to the vault door** (or anywhere in the tunnel before it)
  now keeps the game's "in the endgame" state, as walking there does.
  Before, opening the vault door after a Go never loaded the endgame and
  you walked into an empty lab. A teleport out to the surface still clears
  it.

## v0.24.111 - 2026-09-26

- **Endgame: load it in the background at the vault door** is now on by
  default and no longer Experimental. The vault door's cutscene plays
  smoothly instead of freezing for about 5 seconds, and a run's time is
  the same as without it. It can still be turned off in Debug views ->
  Performance patches.

## v0.24.110 - 2026-09-26

- **Loads: skip the endgame-animation clean-up** is now on by default.
  Measured: it frees nothing (the same number of objects after the load
  either way), and a save load (Full load, death reload, Continue) gets
  to the game about 0.4 s sooner (5.4-5.7 s -> 5.0-5.2 s here). Turn it
  off in Debug views -> Performance patches if you ever suspect it.

## v0.24.109 - 2026-09-26

- New switch in Debug views -> Performance patches, off for now while it
  is measured: **Loads: skip the endgame-animation clean-up**. Every save
  load (a Full load, a death reload, Continue) spends about 1 second on
  an asset clean-up that runs too early to free anything it was meant
  to. The switch skips just that one.

## v0.24.108 - 2026-09-26

- Correction to the new Experimental switch **Endgame: load it in the
  background during play**: it does not make a run shorter. The game
  counts its ~5 s frozen frame as time passed, so the door's cutscene
  ends at the same moment either way. With the switch on, the cutscene
  plays smoothly instead of the picture freezing for 5 seconds. The
  switch's text in Debug views now says so.

## v0.24.107 - 2026-09-26

- New Experimental switch in Debug views -> Performance patches:
  **Endgame: load it in the background during play**. Off by default.
  When the vault door opens, the game normally freezes for about 5
  seconds while it loads the endgame area. With the switch on, that load
  runs during the door's cutscene instead, so there is no freeze. If the
  load is still going when the cutscene ends, you are held in place
  until it is done. (This first said a run gets about 5 s shorter; it
  does not - see v0.24.108.)

## v0.24.106 - 2026-09-26

- The Savestates tab is gone: it was the early testing panel. Start
  states in the Practice tab are how savestates work now (Capture and
  Restart on a spot, F7). Its remaining options - restoring across
  Creative and survival, putting enemies back after a restore, and the
  memory / load fixes - moved to the bottom of the Debug views tab.
- The Deaths tab's "Clear blood overlay" button (and its hotkey) is
  gone; the No blood toggle does the same job and keeps it off.

## v0.24.105 - 2026-09-26

- A Full load of a savestate taken on a cave rope now also puts you back
  on the rope (v0.24.104 did it for Quick loads only).

## v0.24.104 - 2026-09-26

- Savestates taken while on a cave rope (e.g. the cave 4 rope entrance)
  now put you back on the rope. Before, a restore threw you high into
  the air out of the rock around the hole. Savestates taken on a rope
  before this update don't know about the rope - capture them again.
- Go and teleports now let go of a rope you are climbing.

## v0.24.103 - 2026-09-26

- QA tab: note boxes wrap long text and grow downwards instead of
  scrolling sideways.
- QA tab: Write report now includes the note at the top, even without
  pressing Mark. Before, a note that was never marked was left out.

## v0.24.102 - 2026-09-26

- Savestates keep your stance: with toggle crouch, a Quick or Full load
  used to leave you crouched if you were crouched before it. A savestate
  now puts you back crouched or standing, the way it was captured
  (savestates made before this version leave the stance alone).

## v0.24.101 - 2026-09-26

- Deaths tab: a **God mode** toggle (practice) - the game's own cheat,
  no damage taken. It stays on through loads while ticked, and unticking
  it only switches god mode off if the toggle switched it on.

## v0.24.100 - 2026-09-26

- Teleporting (Go) while the red elevator is riding now stops the ride.
  Before, the ride finished on its own about 30 seconds later and left
  the cave you had teleported to (e.g. the vault door cave) partly
  invisible.

## v0.24.99 - 2026-09-26

- Savestates: when a restore has to load the endgame area (a Full load
  of a state taken with it loaded, or a Quick load past the vault door),
  it now loads it in the background while the restore holds you in
  place, instead of the game's single frozen frame of about 5 seconds.
  Walking into the endgame during play is unchanged. Switch: Debug
  views, Performance patches.

## v0.24.98 - 2026-09-26

- When the game says "can't carry any more" of an item, the log now says
  what caused it - for the "can't carry any more plane axes" seen once
  after a Full load. Nothing changes in game.

## v0.24.97 - 2026-09-26

- One short freeze less after every load (about 0.1 s, just as you get
  control): the tool no longer forces a memory clean-up to write its
  "Load finished" log line.

## v0.24.96 - 2026-09-26

- Debug views, Performance patches: a new **Experimental /
  gameplay-altering** section, off by default. Everything in it changes
  what the game does, not only how fast it runs, and says what under it.
- First experimental switch: **skip the game's fixed wait before you get
  control** after a save load. Measured: the end of a load from the title
  screen 2.7 s -> 1.35 s, a savestate Full load 2.4 s -> 1.5 s. What it
  changes: the game's nav-mesh update around buildings can still be
  finishing for a moment after you can move.

## v0.24.95 - 2026-09-26

- Save loads: the log now breaks the last stage of a load down step by
  step, to find what can be made faster.
- Testing, off by default: a switch in Debug views (Performance patches)
  that ends a save load without the game's fixed 0.6 s wait at the end.
  It stays off until it has been checked to change nothing else.

## v0.24.94 - 2026-09-26

- Entering a cave and loading a save hitch less: when the game asks
  for its unused-asset clean-up several times at once, it now runs once
  instead of once per request.
- One more small source of per-frame garbage removed (the VR switcher,
  which does nothing outside VR).
- Both have their own switch in Debug views (Performance patches).

## v0.24.93 - 2026-09-26

- The log now records where loading time goes (entering caves, the
  endgame scenes, save loads) - groundwork for faster loads.
- Correction to v0.24.92: measured in game, the performance patches cut
  the game's garbage by about half (not 60%) - still about half as many
  collection hitches.

## v0.24.92 - 2026-09-26

- First game performance patches: the game makes a lot less garbage
  while you play (about 60% less standing still), so its regular
  garbage-collection hitch comes about half as often. The game looks and
  plays exactly the same. Each patch has its own switch in Debug views
  (Performance patches) if you ever want the game's own code back.

## v0.24.91 - 2026-09-26

- Resetting (F7 or a savestate) just as the survival book finished
  opening no longer leaves the camera stuck: looking up and down works
  again straight after the reset.
- Allocation tracker (Debug views): now actually counts - v0.24.90's
  showed nothing.

## v0.24.90 - 2026-09-26

- Debug views: an **Allocation tracker** switch shows exactly what the
  game allocates, by type (and by script while the Game profiler runs) -
  for finding what triggers the regular garbage-collection hitch. Off
  unless switched on; `AllocationTrackerAtStartup` in the config makes it
  complete at the cost of a little speed.

## v0.24.89 - 2026-09-26

- Memory census: the largest roots now say how many objects they hold,
  and a deeper scene census (for the developer, through the test bridge)
  shows which of the game's scripts hold the memory - groundwork for
  shorter garbage-collection hitches.

## v0.24.88 - 2026-09-26

- Savestates tab: *Memory census now* no longer fails with "Collection was
  modified" when the game changes a list while it is being counted.

## v0.24.87 - 2026-09-26

- Game profiler: can also time every coroutine or any named method on all
  game scripts (`GameProfilerExtra`, e.g. `*::MoveNext`), for tracking down
  what makes garbage.
- The performance line's garbage-collection frame lengths are measured
  right (a collection late in a frame was matched to the frame before).

## v0.24.86 - 2026-09-26

- Debug views: a **Game profiler** switch (off at every launch). It times
  the game's own scripts and writes the slowest ones, and the ones that
  make the most garbage, to the log every 30 s and to the tab. For
  performance reports - the game runs a little slower while it is on.
- The 30 s performance line in the log now says how long the frames with a
  garbage collection took.

## v0.24.85 - 2026-09-26

- A Quick load of a spot past the vault door, on a save that has not
  opened it yet, no longer drops you through the world: the endgame area
  is loaded first (you are held for a few seconds), then the Quick load
  runs.

## v0.24.84 - 2026-09-26

- A blueprint brought back by a Quick load after you placed a building no
  longer shows a stray rotate icon over its own place icons.

## v0.24.83 - 2026-09-26

- Coordinate boxes also drop spaces and commas typed after a complete
  position, and typing the same position again no longer marks the spot
  as changed.

## v0.24.82 - 2026-09-26

- A Full load of a savestate taken just after the vault door opened
  loads the red corridor behind it (it stayed empty, and the load held
  you in place for 30 seconds).

## v0.24.81 - 2026-09-26

- Savestates taken during a keycard door's animation (the vault door,
  the gold door) work like the red elevator's: the door closes again,
  its animation plays again and is fast-forwarded to the captured
  moment, with you in the right place.

## v0.24.80 - 2026-09-26

- Red elevator savestates also work when taken late in the keycard
  animation, after the elevator has already reached the top.
- A savestate taken during a cutscene now lands exactly on the captured
  moment after a Full load (it could run half a second past it).

## v0.24.79 - 2026-09-26

- Savestates taken during the red elevator's keycard animation work: a
  Quick load or Full load plays the ride again and fast-forwards it to
  the moment you captured, instead of leaving the elevator at the bottom
  with a button that does nothing.
- A Full load of such a savestate no longer puts you outside the lab
  with the world unloaded, and a Quick load no longer drops you far
  away. (The keycard animation holds the player inside the elevator,
  which confused where the save thought you were.)

## v0.24.78 - 2026-09-26

- Coordinate boxes only take numbers: letters and other characters
  are ignored as you type or paste. The box still turns red while the
  value is incomplete (fewer than three numbers).

## v0.24.77 - 2026-09-26

- Fixed: the spawn coordinates box had "(none - cannot teleport here)"
  drawn over it.

## v0.24.76 - 2026-09-26

- Spot and zone coordinates in the Practice editor are text boxes: select
  and copy them, or type new ones ("x y z"; commas work too). A box
  turns red while what you typed is not three numbers. (maks)
- A demo community spot, "Demo - plane crash dash", shows how community
  packs work until real ones are added.

## v0.24.75 - 2026-09-26

- Box zones can turn: a new box, or Here on a box, faces the way you are
  looking (its depth runs along your view), and a new "turn" slider
  fine-tunes it. Handy for checkpoints across diagonal paths and
  doorways. Existing boxes and their times are unchanged.

## v0.24.74 - 2026-09-26

- The Practice editor no longer shows an Id field: every entry gets a
  hidden key of its own, and you only ever see its name. Renaming an
  entry is always safe. Existing entries and their times are unchanged.
- Shared files are named after the entry (cave-5-practice-run.foseg), and
  importing someone's spot no longer clashes with an unrelated one of
  yours that happened to have the same automatic id.

## v0.24.73 - 2026-09-26

- A savestate or start state restore at the title screen is refused
  (load a game first), as capture already was. Before, it loaded the
  save into the menu.

## v0.24.72 - 2026-09-26

- Community spots: shared spots and timed segments now download on their
  own a few seconds after the game starts and show in the Practice list
  under Community. They are read-only; Duplicate makes your own copy,
  start state included. Practice -> Import -> Check community now fetches
  them on demand. Your own spots are never changed.
- Duplicate now copies an entry's start state too.
- The Import list wraps long names instead of cutting them off.

## v0.24.71 - 2026-09-25

- Share spots and timed segments: the Practice editor's new Share row
  exports the selected entry as one file (its start state included, your
  attempts if ticked) to BepInEx/config/ForestOverlay/shared. Import (top
  of the Practice tab) lists the files in that folder and adds them; an
  entry you already have is only replaced on a second click.

## v0.24.70 - 2026-09-25

- Sticks and rocks around trees come back where they were at capture
  after a Quick or Full load. Before, leaving an area and restoring
  could put them in other spots (the game re-rolls them). Only savestates
  taken on this version or later carry it.

## v0.24.69 - 2026-09-25

- Opening the window while all UI is hidden (F5) shows the UI again.
  Before, the window opened invisibly and only freed the mouse.
- The window can no longer end up off screen (after a resolution change).

## v0.24.68 - 2026-09-25

- A Quick load no longer leaves a second plane axe at the plane wreck when
  the axe was already taken at capture.
- If a pickup disappears without reaching the inventory while savestates
  are in use, the log says so (`Pickup gone, inventory unchanged`) - send
  that line if a stick ever vanishes on you.

## v0.24.67 - 2026-09-25

- After a Quick load or Full load, if the sun is still out of step with the
  restored time of day, it is snapped into place instead of sweeping round
  through the night.

## v0.24.66 - 2026-09-25

- A savestate captured after a Quick load or a Full load now remembers the
  bushes that were already cut, so its own Full load keeps them cut too.

## v0.24.65 - 2026-09-25

- Full load now keeps bushes and saplings that were cut when the savestate
  was captured cut, as Quick load already did. (Their sticks are not put
  back yet.)

## v0.24.64 - 2026-09-25

- A restart or Quick load while the red elevator is riding (or during the
  keycard animation before it moves) now stops the ride and puts the car
  back. Before, the ride carried on a few seconds later and took the car -
  and you - up to the top.

## v0.24.63 - 2026-09-25

- The Quick load log no longer lists the plane axe as "not at capture"
  (it was read while the plane wreck was being rebuilt).

## v0.24.62 - 2026-09-25

- Quick load keeps a bush or sapling that was already cut at capture cut,
  with its sticks where they lay - only the ones cut after the capture come
  back.

## v0.24.61 - 2026-09-25

- Quick load now brings back trees chopped since the capture (half-chopped
  ones too), and cut bushes and saplings. The logs and sapling sticks those
  cuts dropped are removed; logs lying there at capture stay.
- A teleport out of the endgame back to the surface no longer leaves the
  lighting looking like a cave.

## v0.24.60 - 2026-09-25

- On-screen notices have a solid background, so the window behind them no
  longer shows through the text.

## v0.24.59 - 2026-09-25

- On-screen notices now show on top of the ForestOverlay window instead of
  under it.
- Capturing a savestate at the title screen now says to load a game first,
  instead of writing an empty file.

## v0.24.58 - 2026-09-25

- The info box (top left) wraps long lines and grows to fit, instead of
  cutting them off - update messages, long spot names in the PRACTICE
  line.

## v0.24.57 - 2026-09-25

- Settings: long key names (Keypad *) are no longer cut off.
- Savestates tab: "Current save slot" shows the slot straight away
  instead of "?" until the first capture.

## v0.24.56 - 2026-09-25

- New **QA** tab for testers: the current test list, with Pass / Fail /
  Skip and a note per item, saved as you go. Where the log shows an item
  ran, the line appears under it.
- **Mark now** (or a Mark key you bind in Settings) writes "something
  weird happened" into the log with the time, place and current spot,
  plus an optional note.
- **Write report** puts one zip on your desktop with your answers, your
  last logs, your settings, segments and savestates. Send that file.

## v0.24.55 - 2026-09-25

- The last 3 sessions' logs are now kept in
  `BepInEx/config/ForestOverlay/logs`, one file per game launch, so a
  restart no longer loses the log you meant to send. The number is
  `KeptLogs` in the `[Diagnostics]` config section.

## v0.24.54 - 2026-09-25

- Full load: v0.24.52 and v0.24.53 could remove a few items you never
  took (skulls, a Timmy drawing, a photo) - fixed. They come back with
  the next load of your save.

## v0.24.53 - 2026-09-25

- Full load: a first attempt at the fix above (did not fix it).

## v0.24.52 - 2026-09-25

- Full load: items that land a little differently after a load (a
  bottle, the modern axe) or at another of their spawn points are no
  longer mistaken for ones you picked up before capturing and removed.

## v0.24.51 - 2026-09-25

- Full load: coins and cash you picked up before capturing no longer
  come back (cave 5's first pile, maks).

## v0.24.50 - 2026-09-25

- Quick load in a cave: the cave's cannibals stay and are moved back at
  once, instead of vanishing and popping back in a few seconds later
  (the armsy, the babies).

## v0.24.49 - 2026-09-25

- Savestates in a cave: the cave's cannibals are put back where they
  were at capture, after a Quick load and a Full load (maks: "0 of 5
  placed").
- Quick load in a cave no longer doubles the cave babies each time.

## v0.24.48 - 2026-09-25

- Full load: skinny cannibals (the early-game families) are put back
  where they were at capture again. Since v0.24.45 they were left
  wherever the game spawned them.

## v0.24.47 - 2026-09-25

- Savestates: a blueprint you have out is put away on a reset, instead
  of staying in your hands (sxczurass).
- Savestates: a blueprint out when you capture comes back out after
  every restart, Quick or Full load (maks).

## v0.24.46 - 2026-09-25

- Full load: the lighter you held no longer goes missing when you swing
  through the restart (sxczurass).

## v0.24.45 - 2026-09-25

- Full load: the cannibals from your savestate are back within about a
  second of the load, not ~6 s after you get control (maks).
- Quick and Full load: they no longer stand around awake at their camp
  for a moment before being put back in place.

## v0.24.44 - 2026-09-25

- Restarting with the survival book open closes it: before, the book
  stayed in your hands after a Quick load (runner sxczurass).

## v0.24.43 - 2026-09-24

- Full load: the axe and lighter you held are usable again straight
  away (the axe hung at your side and the lighter clicked without light).

## v0.24.42 - 2026-09-24

- Go out of the endgame after the red elevator ride: the vault door cave
  and the Sahara cave's outside look normal again (the ride's overlook
  state stayed on after the teleport).

## v0.24.41 - 2026-09-24

- Quick load after the red elevator: the hallway looks as it did at the
  savestate again (it came back textured when it was invisible). Needs a
  savestate taken on this version.

## v0.24.40 - 2026-09-24

- Quick load puts the red elevator back where it was at the savestate, so
  it can be ridden again (it stayed at the top). Needs a savestate taken
  on this version.

## v0.24.39 - 2026-09-24

- Full load: pickups taken before the savestate are now also removed when
  they appear a few seconds after the load (cave coins came back).

## v0.24.38 - 2026-09-24

- Practice editor: Quick load / Full load is now a two-button switch, so
  the active mode is clear at a glance. The Restart button says which one
  it does.

## v0.24.37 - 2026-09-24

- Fixed: a Quick load into Megan's cutscene with Megan still seated (for
  example straight after loading the game) could break the cutscene and
  leave you out of it.

## v0.24.36 - 2026-09-24

- Quick load removes spears thrown or dropped since the savestate (they
  stayed on the floor while the inventory had them back).
- A cutscene fast-forwarded after a restore keeps its sounds in step:
  they are muted while it skips, then picked up where a normal run would
  have them, instead of starting late and running on into the fight.

## v0.24.35 - 2026-09-24

- Quick load in Megan's boss room puts seated Megan back: a savestate
  taken before or during her transformation now plays the cutscene again
  (fast-forwarded to the captured moment), instead of leaving the boss,
  her body or her babies behind. Older savestates taken during the
  cutscene work too.

## v0.24.34 - 2026-09-24

- After a restart cuts a swing, the next click swings at once (it could
  be swallowed for up to 3 s).

## v0.24.33 - 2026-09-24

- A restart right as a swing starts now cuts the swing too (it could
  play on).
- The cut blends back to the resting pose in 0.1 s (was about 0.25 s).

## v0.24.32 - 2026-09-24

- The swing cut on a restart now also handles the downward smash (it
  was mistaken for the resting pose).

## v0.24.31 - 2026-09-24

- Cutting a swing on a restart is smoother: your arms go straight back
  to how you hold the weapon, without the one-frame look into your
  character's neck, and the reset no longer swallows your next swing.

## v0.24.30 - 2026-09-24

- Developer test tools only (the test bridge): an animation recorder
  that runs alongside other commands, and screenshots. Nothing changes
  for runners.

## v0.24.29 - 2026-09-24

- A restart, a Quick load or a teleport cuts a swing or other action in
  progress instead of letting it play on. (For now you may see into your
  character's head for one frame when it does - being refined.)

## v0.24.28 - 2026-09-24

- A Full load now really holds you in place until the world is loaded:
  at the spot you captured, until every area loaded at capture is back
  (the invisible lab section after the lab had its floor load half a
  second too late and you still fell through).
- A savestate taken during Megan's transformation gives your weapon
  back when the cutscene ends, as the game does - capture it again with
  this version, older files do not know what you held before.

## v0.24.27 - 2026-09-24

- New names: **Quick load** (restore in place) and **Full load** (restore
  with a scene load). The Deaths tab's option is now **Reload save on
  death**.
- A Full load puts the cannibals back where they were at capture. Before,
  the load rolled new families elsewhere and none were near you.
- A Full load no longer brings back pickups you took before the capture
  (cash, tape and the like - the game re-creates them on every load).

## v0.24.26 - 2026-09-24

- An in-place restore after the red elevator clears the overlook-area
  state the ride leaves behind (it changes what the game draws). The
  elevator itself still needs a restore with a load - more to come.
- A restore with a load holds you in place until the world has finished
  loading, so you no longer drop into the floor before it exists.
- While Megan's transformation waits for Megan after a restore, you are
  held where you entered instead of being able to walk off.

## v0.24.25 - 2026-09-24

- A savestate in the invisible section after the lab, restored with a
  load, loads the endgame area again instead of dropping you through the
  map. Out of bounds there the game's own load skips the endgame; the
  restore now asks the game to load it when it was loaded at capture.

## v0.24.24 - 2026-09-24

- Megan practice: after restoring a savestate, Megan's transformation
  waits until the game has set Megan up (about 7 s after a load) instead
  of starting without her and leaving you stuck. No more walking around
  the boss room first.
- A savestate taken during the transformation now fast-forwards to its
  moment at up to 25x speed instead of 6x - about 2-3 s instead of 10.

## v0.24.23 - 2026-09-24

- Cave panels look whole again after an in-place restore. Their health
  was already put back (they break on the same hit as before); now the
  boards that each hit knocks crooked are straightened too, also on a
  panel that was broken and rebuilt. A panel already chipped when you
  captured keeps its look.

## v0.24.22 - 2026-09-24

- Cannibals asleep at capture fall asleep right after an in-place restore
  instead of running about for a few seconds first, and any that wandered
  off before sleeping are put back on their spot.

## v0.24.21 - 2026-09-24

- Cannibals that were asleep at capture stay asleep after an in-place
  restore. The game reuses cannibals, and one that had been searching
  earlier woke up again a few seconds after the restore.
- Restoring or teleporting while in the air: the landing that follows
  no longer plays the stagger, even with "No stagger" off (it already
  did no damage).

## v0.24.20 - 2026-09-24

- A cannibal the game had spawned standing on another's head is put on
  the ground by an in-place restore. Left in the air it could not get
  back to sleep, ran off and woke its whole family.

## v0.24.19 - 2026-09-24

- Cannibals that were asleep when you captured a savestate go back to
  sleep on the same spot after an in-place restore, and the family leader
  gets the leader's spot.

## v0.24.18 - 2026-09-24

- Fixed: restoring in place spawned every cannibal twice for a moment
  (the extras were removed at once, right in front of you).

## v0.24.17 - 2026-09-24

- Restoring a savestate in place now brings back the same cannibal
  families that were there at capture - the same kinds (big painted
  leaders stay big painted leaders, not the weaker skinny ones), the same
  members, where they stood and with their health - about 2 seconds after
  the restore. Only for savestates captured from this version on.

## v0.24.16 - 2026-09-24

- Savestates now remember where each cannibal was. After restoring in
  place, the cannibals are moved back to where they stood at capture, with
  the health they had (a few seconds after the restore, once the game has
  brought its families back). Only for savestates captured from this
  version on.

## v0.24.15 - 2026-09-24

- Restoring in place now really clears dead cannibal bodies (v0.24.14
  kept them).
- Restoring in place now brings back all the cannibal families, not just
  one: if fewer come back than were there before, the game's setup runs
  again a few seconds later.

## v0.24.14 - 2026-09-24

- Restoring a savestate in place no longer leaves the world without
  cannibals: if none came back a few seconds later, the game's own setup
  runs again.
- Restoring in place clears dead cannibal bodies, washes blood off you
  and your weapon, and no longer piles up extra copies of the plane wreck
  (with an extra plane axe each time).

## v0.24.13 - 2026-09-24

- New developer tool, off by default: a **test bridge** (Settings) that
  lets a helper outside the game look at and change the running game
  through a text file. Runners can leave it off; it marks the session
  as practice when it changes anything.

## v0.24.12 - 2026-09-24

- Restarting a spot (F7, auto-restart, a death) now stops the running
  timer at once, instead of letting it run on through the restore.
- Restoring in place clears severed arms, legs and heads left by kills
  since the capture.
- Fixed a small stutter every few seconds at the title screen.

## v0.24.11 - 2026-09-24

- Quitting to the title screen now stops a timed run (not saved) and
  clears its line; go to the spot again to run it.
- A timed spot's lines only show while that spot is selected in the
  Practice list.

## v0.24.10 - 2026-09-24

- Fixed: restoring in place no longer removes every enemy in a Creative
  game with "Allow enemies" off. With enemies on, the ones you killed
  come back the game's own way.
- Restoring in place now clears dead bodies left since the capture.
- Savestates now really keep the survival book's page - the book was
  never found before. Capture a new savestate to get it.
- The restore log no longer says "Equip refused" for held items the game
  put back in your hands a moment later.

## v0.24.9 - 2026-09-24

- Practice list: changing a spot's category to one that already exists
  now moves it under that heading, instead of making a second heading of
  the same name at the bottom. Capital letters and stray spaces in a
  category no longer split it either.
- The savestate area report (for the lab / red elevator case) now lists
  the streamed areas; it listed none before.

## v0.24.8 - 2026-09-24

- Fixed: after restoring a savestate in place, the axe (or any weapon)
  swung but hit nothing - no chopping, no enemy hits, cave panels passed
  through. The restore was deleting the hit parts of the weapons you were
  not holding. If a session is already broken, restore with a load once.

## v0.24.7 - 2026-09-24

- Two practice toggles in the Deaths tab, each on its own and off by
  default: **No blood** keeps the blood overlay off at all times, and
  **No stagger** skips the stagger (and the frozen, jumpless second after
  it) on every hard landing. They work in Creative too, where you cannot
  die.

## v0.24.6 - 2026-09-24

- Auto-restart (Runs tab): tick it and a timed spot restarts by itself as
  soon as you finish - your time flashes on screen, the attempt is saved,
  and you are back at the start (with its start state, like F7). Off by
  default.

## v0.24.5 - 2026-09-24

- Enemies you killed come back after an in-place restore. The game's own
  enemy restart runs, so they spawn where the game puts them - as after a
  load - not exactly where they stood. Turn it off in the Savestates tab
  ("Respawn enemies after an in-place restore").

## v0.24.4 - 2026-09-24

- For the lab / hellcave savestate problem: savestates now write down which
  parts of the world are loaded when you capture, and the log compares
  that with what is loaded after each restore. If the lab or hellcave
  comes back wrong for you, capture, restore, and send your
  LogOutput.log - that is what the fix needs.

## v0.24.3 - 2026-09-24

- A savestate captured during an endgame cutscene (like Megan's
  transformation) now comes back at the moment you captured it: the
  cutscene still starts over, but plays fast until it reaches that
  moment, then runs at normal speed. Capture a couple of seconds before
  it ends to keep its last seconds as your reference.

## v0.24.2 - 2026-09-24

- The wooden panels in caves come back as they were when you captured the
  savestate: axe clips no longer wear them down over restores, and a panel
  you broke is put back by an in-place restore. Savestates captured before
  this version do not know the panels; capture them again.

## v0.24.1 - 2026-09-23

- Restoring a savestate in place puts back what you were holding when you
  captured it - no more taking the lighter out again after every reset.
  Savestates captured before this version do not know what you held;
  capture them again.
- The "CANNOT CARRY ANY MORE LIGHTERS" message after a restore should be
  gone.

## v0.24.0 - 2026-09-23

- Savestates and start states remember the survival book's page: restoring
  one (in place or with a load) opens the book where it was when you
  captured it. A quick-load after a death still opens it on the game's
  usual page. Savestates captured before this version leave the book as
  it is - capture them again to keep the page.

## v0.23.9 - 2026-09-23

- Restoring a savestate or a start state while falling no longer carries
  the fall over: you arrive standing, with no landing damage. The same
  goes for Go on a spot in mid-air.

## v0.23.8 - 2026-09-23

- The Practice list no longer gets stuck on one spot. With unsaved
  changes it used to refuse to switch; now clicking a spot always
  switches, and your edits are kept.
- Spots with unsaved changes say "(unsaved)" in the list, and the button
  shows how many are waiting ("Save (2)"). Save now saves all of them.
  Leaving a spot with unsaved changes tells you so.
- Just looking at a zone no longer counts as editing it.

## v0.23.7 - 2026-09-23

- Updates now install even if your browser saved the plugin under another
  name, like `ForestOverlay(1).dll`. The overlay renames itself when it
  downloads an update, and after the restart you have a normal
  `ForestOverlay.dll` again (the old version is kept as
  `ForestOverlay.dll.bak`, as always).
- If your plugin file is already called something else, rename it to
  `ForestOverlay.dll` by hand once, with the game closed - older versions
  cannot fix this themselves. From this version on it is automatic.

## v0.23.6 - 2026-09-23

- Load slowdown: fixed. 20 reloads in a row now all take about 5 s, and
  memory stays flat after the first couple of loads (it used to climb to
  2.7 GB and 13 s a load).
- The memory report no longer runs after every load, so the short hitch a
  second after loading is gone. "Memory census now" in the Savestates tab
  still runs it on demand, and the switch can turn it back on.

## v0.23.5 - 2026-09-23

- Load slowdown: v0.23.4 worked - after 21 reloads memory stayed around
  400-600 MB (it used to reach 2.7 GB) and every load took about 5 s
  (it used to creep to 13 s). This version closes the gap it left: the
  first few reloads still grew until you killed, built or chopped
  something. Also cleans up dead tree-cutting listeners and the overlay's
  own list of picked-up items after each load.

## v0.23.4 - 2026-09-23

- Load slowdown, third try - the likely real cause: the game's event system
  keeps listeners from every previous load (it only clears them at the
  title screen), and each one keeps that old world in memory. The overlay
  now removes the dead ones after every load. Switch in the Savestates tab.
- The background-thread fix from v0.23.3 works (thread count stays flat)
  and stays on.

## v0.23.3 - 2026-09-23

- Load slowdown, second try: every load left two of the game's background
  threads running (one to organise world updates, one for the "window lost
  focus" sound), about two more per load. The overlay now stops the old
  ones. Whether this is what kept the ~120 MB a load is still being
  tested. Switch in the Savestates tab.
- The v0.23.1 pathfinding fix is removed: the game does clean up its
  pathfinding on a reload, so it never did anything.
- The short hitch about a second after a load is the memory report in the
  log (Savestates tab, "Memory census after every load"). It stays on
  while the slowdown is being tracked down.

## v0.23.2 - 2026-09-23

- Load slowdown: the v0.23.1 fix never had anything to do on a reload,
  and memory still grows about 120 MB a load, so pathfinding was not the
  cause. This version only adds detail to the memory report in the
  log (sizes, background threads, objects kept across loads) to find the
  real cause. Nothing changes in game.

## v0.23.1 - 2026-09-23

- Load slowdown, first fix: every quick-load or savestate load kept the old
  world's pathfinding (about 120 MB) in memory, because the game skips its
  cleanup when it reloads over itself. The overlay now runs that cleanup.
  Switch in the Savestates tab if you need it off.

## v0.23.0 - 2026-09-23

- Updates tab: shows what's new in the latest version (this list).
- Memory: every load now logs the game's memory use, plus a report of what
  the game keeps from earlier loads - for tracking down the load slowdown.
  Savestates tab: "Memory census now", and a switch to turn the per-load
  report off.

## v0.22.7 - 2026-09-23

- Timed runs: checkpoints can no longer be skipped. The end waits until
  every checkpoint has fired (the Runs tab says which one is missing; F12
  skips it). A checkpoint that is already met when you reach it - the
  keycard already in your bag, already standing in its zone - fires at once.
- Run lines from a previous segment are cleared when you go to another
  spot.
- Inventory tab fills in as soon as it opens.
- Savestates from another save no longer delete the weapon-upgrade spots
  (feathers, teeth, glass) on your weapons.
- Messages show under the button you clicked; less work every frame while
  the window is open.
