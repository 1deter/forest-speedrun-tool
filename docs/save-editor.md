# The start editor for custom official runs - the plan

T-0546 (author, 2026-12-03: an advanced mode for "fun" custom runs that
are still official - community events, hunger games: item limits, start
positions - "clearly stating what is modified"). A plan: what a start is,
what the game's save can and cannot carry, what is shown with the run,
the admin's flow, the options, the build tasks. **Nothing here is built
and no such run exists yet**; the author picks, item by item (*Questions
for the author*).

Standard categories are not part of this: they start as the game's own
new game at a difficulty with a picked plane spawn, no editor (T-0547,
T-0539; docs/run-mode.md *What starts a run*). The earlier wish "set the
spawn so nobody re-rolls" is that pick.

## The rules the plan follows (author)

1. **Done by the game where possible**, not by writing values into a
   save.
2. **Every change is listed with the run** - in the run file and on the
   site: where the start came from, what was changed, the hashes.
   Moderators seeing the edits is fine.
3. **The edited start loads through the game's own load, unchanged**
   (T-0469's path: `LevelSerializer.Resume` reads the save's text).
4. **As easy as the zone editor**, in the practice file (author,
   2026-12-12: the run file never carries the editing calls); the admin
   sign-in (T-0598) still decides who may submit a start.

## The model

> **start = origin + changes, saved by the game.**

- **Origin**: the game's own new game at a difficulty and a plane spawn
  (`Game/NewGameStart`, the standard start), or a start the category
  already has (to revise it).
- **Changes**: made **in the running game**, never in the file - by the
  editor's few buttons (each one a call the game's own debug console
  makes) or simply by playing (walk somewhere, build, eat, wait).
- **Saved by the game**: the game's own save, as at a shelter. That
  save's text is the start (a run preset, T-0469); its SHA-256 is the
  start's hash. The tool never writes or patches a save file.
- **The start sheet**: the record that goes with the start - origin,
  changes, what the game's load adds, hashes (*Shown with the run*).
- **At run time nothing is new**: the run file downloads the preset,
  uses it only if its hash matches and loads it through `IRunStart`
  (T-0598 as planned).

So "the editor" is not a file editor. It is an **edit session**: the tool
loads the origin, watches what changes, lets the game save, and writes
down the difference.

Why not edit the file: the save is 367 KB of the game's own binary
serializer; a value written into it skips whatever the game does when
that value changes in play (adding molotovs also filled a quick-select
slot; after the body edits the game reset the starvation timer - both
seen live, *Proofs*). A save the game wrote is consistent by
construction.

## What a game save holds

A new Normal game at control (Geese Lake), dumped with the game's own
JSON serializer (bridge, 2026-12-11): **170 saved components of 37
types**, 670 KB as JSON, 320 KB of it greeble zone states.

| Part | Saved components (fields) |
|---|---|
| Place | the player's `Transform` (position, rotation = facing) |
| Body | `PlayerStats`: Health, HealthTarget, Energy, Stamina, Fullness, Thirst, Starvation, Armor, BatteryCharge, rebreather air, fuel, Skills (run / lung time), Sanity, PhysicalStrength (strength, weight), Calories, infections, the body / clothes variation numbers; `PlayerClothing` (outfits) |
| Items | `PlayerInventory`: `_possessedItems` (id, amount, max amount), what is in the hands, the four quick-select slots, upgrade counters; one view per item kind (arrows, meats, maps, drawings, bombs, the water skin, the log holder, the walkman's tape) |
| Time | `Clock` (Day, ElapsedGameTime, NextSleepTime), `TheForestAtmosphere.TimeOfDay`, `WeatherSystem.LastRainTime` only |
| World | `PlaneCrashController` (crashed, the wreck's place), `MassDestructionSaveManager` (cut trees), `GreebleZonesManager` (which loose sticks / rocks were taken, not where they lie), `GlobalDataSaver` (858 keyed numbers at a new game, keys like `sm_male_skinny_30`), built structures (one object each, by playing) |
| Progress | `SurvivalBookTodo`, `SurvivalBookBestiary`, `TickOffSystem` (nature guide), `PassengerManifest`, `CaveMapDrawer`, `PlayerTuts`, `AchievementsManager`, `GameStats`, `ActiveAreaInfo` (cave / endgame) |

A new game starts with four items: the lighter (48), the survival book
(74), the multiplayer radio (122) and a developer item (302). Not the
plane axe.

**Not in a save** (T-0468, and seen again here): the cannibal families
and where loose sticks, rocks and wreck debris lie (rolled on every
load), world pickups (they respawn on every load), the weather, cheats
(reset by every run start), the game mode (the save's name carries the
difficulty; `Resume` sets it), and **looking up or down**.

## What the game's own load changes

A custom start is a loaded save, so the game's load has its say in
every one of them. The sheet states what it did (*Shown with the run*).

- **The plane axe is given to a save that never had one.**
  `PlayerInventory.OnDeserialized` adds the default weapon (item 80)
  when the save's item list has no entry for it and the hands do not
  hold it (IL). Live: a save made without the axe loaded with it, in
  quick-select slot 2. The preset runners use today ("Normal Any%",
  Slot 3) loads with the axe too. A new game at control has none - the
  runner takes it in the plane (the plugin's new-game start gives it at
  control since T-1046).
- **The lighter** is given the same way (IL).
- **An item that was held and removed stays away.** Removing an item
  leaves its entry in the list at amount 0, and the load counts that as
  "has one". Live: the lighter removed, the axe added and removed again,
  saved - loaded with neither, and the load added nothing. So a start
  with nothing in hand can be saved; the axe has to be given and taken
  back once.
- **Item carry limits go back to the game's.** The load sets each
  possessed item's `_maxAmount` from the item database (IL): a limit
  cannot travel in a save.
- **The view is level.** Saved looking 25 degrees down, loaded level;
  the facing (45 degrees) came back.
- **Day-0 cannibals come later than in a new game** and the new-game-only
  setup is skipped (T-0547's item 6; game-notes *A new game*).
- Families, greebles and pickups are rolled again (vanilla, T-0468).

## Item by item: what an admin may change

"By the game" names how the change is made. Recommended = what the
first version would offer; the author decides each row.

| What | In the save? | By the game | Proved | Recommended |
|---|---|---|---|---|
| Start place | yes | stand there (walk; or the console's own move: velocity zero + `Transform.position`) | live: moved 13 m, loaded at the same place (+0.08 m up) | **yes** - where the admin stands when the game saves |
| Facing | yes | turn | live: 290 -> 45 degrees, loaded 45 | **yes** - same |
| Looking up / down | **no** | - | live: 25 -> level | no (would need an after-load step) |
| Items: add, remove | yes | `PlayerInventory.AddItem` / `RemoveItem`, what the console's `additem` / `removeitem` call | live: +3 molotovs, +2 ropes, the book removed; all loaded as saved | **yes** |
| Start without the axe or the lighter | yes, once removed in the game | `RemoveItem` (the axe: `AddItem` then `RemoveItem`, else the load gives it) | live: loaded with neither | **yes** - the editor's `-` does both steps |
| Item limits ("max 2 molotovs") | **no** (the load resets them) | the game's own carry check reads `MaxAmount`; the category's caps answer it (`cap Rock = 50`, v0.24.220) | IL; the cap patch live since v0.24.192 | **yes, as a category rule**, not in the save - needs the cap patch in the run file (*Questions* 3) |
| Health, energy, stamina, fullness, thirst | yes | eat, drink, sleep - or set directly: the console's `setstat` is itself a plain field write | live: Health 80, Energy 60, Fullness 0.8 set; read 80 / 58.3 / 0.78 half a minute after the load | **yes**, each marked "set directly" on the sheet |
| Day number | yes | the console's `setCurrentDay` = `Clock.Day` | live: 0 -> 2, loaded 2 | yes |
| Time of day | yes | wait or sleep - or set directly (as the console's `advanceday` writes `TimeOfDay`) | live: 316 -> 60, loaded 64.9 | yes |
| Weather | no | - | live: not kept | no |
| Difficulty | the save's name | the origin's New Game difficulty | T-0469 | by the origin only |
| Buildings, cut trees, opened things, book progress | yes | play | T-0468 (a leaf hut) | **yes** - anything played is allowed and listed by the comparison |
| Clothes, body variation | yes | console `setPlayerVariation`, `addClothingById` | IL only | not now |
| Skills, strength, weight, sanity, armour | yes | console `setSkill`, `setstat` (field writes); armour by wearing it | IL only | not now |
| Cannibals, loose sticks and rocks, pickups | no | - | T-0468 | cannot be set |
| Cheats (no enemies, god mode) | no | statics; a run start switches them off | T-0468 | not here (a category rule if ever wanted) |

**Several start places** (hunger games): one start per place - the admin
stands at each and saves; the category lists them and the runner picks,
or is told, one, as with the plane spawn. Every place is the game's own
save with its own hash and sheet. No new mechanism (*Questions* 5).

## Shown with the run: the start sheet

One short text per start, made by the admin's game, stored with the
category version on the site next to the preset, hashed.

1. **Made from**: `New game, Normal, Geese Lake` (the new-game identity
   hash) or `the start <hash>` of the same category.
2. **Changed by the admin** - two lists that must agree:
   - what the editor's buttons did, in order (`added 3 Molotov`,
     `Health set to 80 (set directly)`);
   - **what a comparison found**: the game's state when the origin had
     loaded against its state when it was saved, field by field. This
     list is computed, not declared. It catches what a button caused
     beyond itself and everything done by playing.
3. **Added by the game's load**: the saved state against the state after
   loading the start the way runners will (`Plane axe given`, `view
   level`).
4. **Hashes**: the start (SHA-256 of the save text), the sheet, the
   game build and plugin version that made it, the time spent editing.

Nothing is hidden. Fields that only move with time (thirst, the clock)
are grouped as "time passed: N s"; differences that are only how the
serializer writes (an empty list's capacity) are grouped last.

Where it shows:
- **Run file**: under the category pick, one line - `Custom start: 6
  changes` - opening the lists (the category's info page, T-0594).
- **Site**: the category page (the sheet in full, the hashes), each
  attempt's page (the start's hash, linked to the sheet), `/admin`
  before an admin accepts a submitted start (T-0598).
- **Report**: the attempt names the start hash as today; the site judges
  it against the category's accepted start (red if another).

The sheet is the admin's game speaking: nothing proves it
cryptographically. What makes it checkable is that any admin can load
the origin and the start and run the same comparison (*Build tasks* 2,
the Check step).

### What the comparison looks like (live, 2026-12-11)

Origin = a new Normal game at Geese Lake. Buttons: 3 molotovs, 2 ropes,
the survival book removed, Health 80, Energy 60, Stamina 60, Fullness
0.8, Day 2, time of day 60, moved 13 m, facing 45.

Found between the origin's dump and the dump before saving:

- every one of those;
- **beyond the buttons**: Starvation 0.0019 -> 0 and its timer 4 -> 2
  (the game's own doing after the edits), the lighter moved to the left
  hand, the molotov in quick-select slot 1, the load screen's day 0 ->
  2;
- time passed: `Clock.ElapsedGameTime`, `DaySurvived`, Thirst +0.03;
- how it is written: two count fields the first serialize of a game
  leaves at 0 (`GlobalDataSaver._intDataCount`,
  `ActiveBonusMassSaver._itemsData.count`).

Found between that dump and the dump after the game's own save and load:

- **the plane axe given** (and put in quick-select slot 2), the view
  level;
- one greeble zone's seed, `LastStrengthUpdateDay` 0 -> 5 (set at load,
  read by nothing);
- time passed: 30 s of drain;
- how it is written: 35 empty upgrade lists' capacity, the cave map's
  empty grid, one todo entry stored inline.

A second start (molotovs added, the lighter and the axe removed) came
back from the game's save and load with only those last two groups: the
load added nothing.

## The admin's flow

In the practice file (author, 2026-12-12), submitting only after the
admin sign-in (T-0598); never during an attempt; a game being edited
never becomes an attempt. The run file only downloads a start, checks
its hash, loads it and shows its sheet.

1. **New start**: pick the origin - a difficulty and a plane spawn (the
   same picks a runner has), or one of the category's starts.
2. The tool loads it as a run would (`IRunStart`) and takes the first
   dump at control.
3. **Edit in the world** - a small panel, the game running behind it:
   - *Place*: nothing to press - "The start is where you stand and face
     when you save."
   - *Items*: a search box, `+` / `-` per item.
   - *Body*, *Day and time*: a number each (if the author allows them).
   - *Changes so far*: the two lists, live.
4. **Save start**: the game's own slot screen opens; the admin picks a
   slot (the game asks before overwriting one that holds a save). That
   slot's fresh save is the start.
5. **Check**: the tool loads the start as runners will, takes the last
   dump and fills "added by the game's load". The sheet is shown whole.
6. **Submit** (T-0598): the preset and the sheet go to the site; an
   admin accepts there.
7. *Another place*: back to 3 in the same game, move, save again - one
   more start of the same category.

UI comes mock-first (an HTML mock, the author's rounds, then the build).

## Proofs (bridge, 2026-12-11, v0.24.456 Dev build)

All with bridge calls on the released DLL; slots hashed before and after
(identical), Slot 4 backed up and put back.

- **Origin**: a new-game spot (`newgame = Normal planecrashPos14`)
  restarted: `New game start: Normal, site planecrashPos14 (index 4 of
  12) ... control after 7.5 s`; the game's slot none.
- **Edit by the game's calls**: `Inventory.AddItem 71 3 true false
  null`, `AddItem 54 2 ...`, `RemoveItem 74 1 false false`,
  `Stats.Health` / `Energy` / `Stamina` / `Fullness` set, `Clock.Day`,
  `TimeOfDay`, a move and a turn. Each read back at once.
- **The game's own save from a game with no slot**:
  `Stats.JustSave` opened the game's slot screen;
  `SaveSlotSelectionScreen.OnSlotSelection Slot4` raised the overwrite
  question (`_confirmPanel` active, `_pendingConfirmationSlot` Slot4);
  `OnSlotConfirmed` wrote Slot 4 within 4 s: `__RESUME__` 367,408 bytes
  (the old one kept as `__RESUME__prev`), `thumb.png`, `info`,
  `difficulty` = Normal; the game's slot became Slot4.
- **The game's own load of it** (title -> Continue, Slot 4): the player
  at (904.12, 100.61, 345.24), facing 45, the view level; Health 80,
  Energy and Stamina 58.3, Fullness 0.78, Day 2, time of day 64.9;
  molotovs 3, ropes 2, the book 0, **the plane axe 1**; Normal.
- **The comparison**: `scripts/save-diff.py` over four
  `JSONLevelSerializer.SerializeLevelToFile` dumps gave the lists above.
  Two dumps 5 s apart with nothing done differ only in the time fields
  and the two first-serialize counts.
- **The same calls on a second new game** gave the same inventory and
  hands - they need no save to work.
- **A start with no lighter and no axe** (a third new game, a fresh
  process): `RemoveItem 48`, `AddItem 80` then `RemoveItem 80`, saved
  into Slot 4 the same way and loaded from the title: `AmountOf 48` 0,
  `AmountOf 80` 0, molotovs 3; the dumps before the save and after the
  load differ only in time and serializer artefacts.

Found on the way (game-notes *Editing a running game and saving it*):
a serialize in a game with no slot writes `SinglePlayer/0/info` (the
editor's dumps must run under `Game/SlotInfoGuard`);
`JSONLevelSerializer.SerializeLevel()` returns the same JSON as a string,
no file.

## Not proved

- **The run file alone.** The bridge needs the practice file, so every
  start above loaded as practice. An official attempt from a custom
  start waits for T-0598.
- **The comparison inside the plugin** (net35, a 670 KB JSON text; the
  game writes `None` for null). Proved with the Python script only.
- **A start saved with no slot** (catching the save's text instead of
  letting it reach a slot): IL only - `PerformSaveCheckPoint` hands the
  text to `PlayerPrefsFile.SetString`; the thumbnail, `info` and
  `difficulty` are written beside it.
- **The lighter given at load** to a save with no entry for it,
  clothes, skills, armour: IL only.
- **Which call moved the lighter to the left hand** (seen twice after
  the first set of calls; not `AddItem 71` alone; not traced).
- **Multiplayer** (a manhunt host's save, clients' characters): not
  looked at.

## Build tasks

Filed in the inbox (the plugin area is over its task cap; main promotes
them with the author, hold `custom runs`, after T-0598's sign-in and
submit). Each contract below is what the task gets.

**1. The start sheet and the comparison** (I-0034; plugin, pure
`src/Data`, checker).
- *Behaviour.* `StartDiff`: two dumps of the game's JSON serializer in
  (the game writes `None` for null), rows out - per saved component
  (type + id) and field path: old value, new value and a group. Groups:
  *change*; *time passed* (`Clock.ElapsedGameTime`, `PlayerStats`
  `DaySurvived` / `Thirst` / `Starvation` / `BatteryCharge`,
  `TimeOfDay`, the slow drain of Energy / Stamina / Fullness, the
  player's height within 0.1 m); *how it is written* (a list's
  `Capacity`, null against an empty array, an object stored inline
  against by reference, a quaternion against its negative, the two
  counts a game's first serialize leaves at 0). Added and removed
  components are rows. Known fields get a readable line (`Health 28 ->
  80`, `Molotov +3`, `moved 13.2 m`, `facing 290 -> 45`, `plane axe
  given`); an unknown field is shown raw. Nothing is dropped - the
  groups only sort. `StartSheet`: the text format (made from, buttons
  in order, the comparison, what the load adds, hashes, game build,
  plugin version, edit time), Parse / Format, its own SHA-256.
- *Scope.* `src/Data/StartDiff.cs`, `src/Data/StartSheet.cs`, tests
  with small hand-cut dumps of the cases under *What the comparison
  looks like*.
- *Verify.* `dotnet test`: every edit found; the beyond-the-buttons
  rows; the axe row after a load and no row when it was removed; drift
  grouped; artefacts grouped last; an unknown field raw; the sheet's
  round trip and a stable hash. Both builds, lint.
- *Keep.* No game reference in `src/Data`; `scripts/save-diff.py`.

**2. The edit session** (I-0035; plugin, UI: an HTML mock and the
author's rounds first; checker, forest-ux, forest-tester).
- *Behaviour.* *The admin's flow* above, in the practice file (author,
  2026-12-12; the save goes into no real slot - the patch that allows
  that is still to be proved, where the text below says "slot screen").
  Origin through `Ctx.RunStart`; dumps through
  `JSONLevelSerializer.SerializeLevel()` under `SlotInfoGuard` (no file
  written); buttons call `PlayerInventory.AddItem` / `RemoveItem` (the
  axe's `-`: add, then remove) and, if allowed, the body / day / time
  writes; Save start = `PlayerStats.JustSave` and the game's slot
  screen, the picked slot's new `__RESUME__` taken unchanged as the
  preset (`Game/GameSave`, today refused with no slot); Check = the
  preset through `Ctx.RunStart`, a dump at control, the sheet's third
  part. Refused during an attempt; the edited game never becomes one.
  One log line per step.
- *Verify (in game).* Origin new game Normal + a spawn; add and remove
  items, move, save, Check: the sheet lists exactly those, the
  beyond-the-buttons rows and what the load adds; the preset's hash =
  `sha256sum` of the slot's `__RESUME__`; the other slots unchanged;
  no `SinglePlayer/0` folder; with the practice file absent the
  preset starts an attempt (T-0598).
- *Keep.* Standard categories' start; the preset load; no official run
  while the practice file is loaded.

**3. The site** (I-0036; site, checker).
- *Behaviour.* A submitted start carries its sheet; the site stores it
  with the category version next to the preset and its hash. Shown: the
  category page (in full), each attempt's page (the start's hash, linked
  to the sheet), `/admin` before accepting. Read-only: the site does
  not compute it.
- *Verify.* Site tests: submit with a sheet, accept, the category page
  and an attempt page show it; a start without a sheet says so.

**4. The run file shows it** (I-0037; plugin, UI, checker, forest-ux).
- *Behaviour.* Under the category pick: `Custom start: N changes`,
  opening the sheet's lists (T-0594's info page). A category with
  several starts lists them by name to pick from, as the plane spawn is
  picked; the pick is remembered and reported with its hash.
- *Verify.* Tests for the lines; in game, a two-start category: pick,
  start, the report names the picked start's hash.

**5. Item limits in an official run** (I-0038; plugin, checker; needs
the author's yes to *Questions* 3).
- *Behaviour.* `Game/ItemCapPatch` moves into the run file; on only
  while the running category sets caps (`cap <item> = n`), off
  otherwise and between attempts; the report lists the caps applied
  (`used`, as today). The practice file's own Item caps tab unchanged.
- *Verify.* In game, a category with `cap Rock = 2`: a third rock is
  refused by the game ("can't carry any more"); after the attempt the
  game's own limit is back; `lint.py runfile` passes.

Not filed - only on the author's yes: a look up / down set after the
load; making a start again from its recipe (the tool replays the origin
and the buttons, then saves - anyone can rebuild the same start, and it
is the way to remake starts after a game update).

## Questions for the author

**Answered 2026-12-12** (decisions.md *Answers 2026-12-12*, *Custom
starts*): 1 yes; 2 every recommended row plus body values and day / time
set directly, kept small (only for custom / event categories, must not
read as bloat); 4 leave it level; 5 later; 6 never a real slot (the
extra patch still needs its proof); 8 the axe is the game's own start
behaviour, nothing to tell; 3 the cap patch into the run file, on only
when the category sets caps; 7 the editor in the practice file, the run
file only downloads, checks, loads and shows (the link-code sign-in
still gates who submits). All answered.

1. **The model**: starts are made in the running game and saved by the
   game; the tool only records and shows. Agreed?
2. **The list** (*Item by item*): place and facing, items (down to
   nothing), anything played - recommended yes. Body values and day /
   time set directly - recommended yes, marked on the sheet; or only by
   playing (eat, sleep, wait)? Clothes, skills, strength, armour -
   recommended not now.
3. **Item limits** are a category rule (a save cannot carry them).
   Today the cap patch is in the practice file, so an official run
   cannot apply a category's caps (run-mode.md *Categories*, open since
   T-0474). Move it into the run file, on only when the category sets
   caps?
4. **Looking up or down** cannot be saved: every start loads with the
   view level. Recommended: leave it. Or should the run file set it
   after the load (a listed, hashed step)?
5. **Several start places**: one saved start per place, picked like the
   plane spawn - in the first version, or later?
6. **Where the save goes**: a slot the admin picks in the game's own
   screen (proved; the game asks before overwriting) - or never a slot
   (one more patch, not proved)?
7. **Where the editor lives**: the plan follows the task - the run
   file's admin view. That puts add-item and set-value calls in the run
   file, behind the admin sign-in (router rule 12: the run file holds no
   practice tool). Accept that for admins, or keep the editor in the
   practice file and let the run file only submit and show?
8. **Today's premade saves give the plane axe** at the load, a new game
   does not (*What the game's own load changes*). Answered 2026-12-21
   (author with the speedrun.com admin, T-1046): the plugin's new-game
   start gives it at control, as the saves do.
