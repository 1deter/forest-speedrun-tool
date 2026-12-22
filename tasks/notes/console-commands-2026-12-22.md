# The Forest's debug console: commands, arguments, dispatch, macros (2026-12-22)

For the thread "Design a Cmdr-style command line". Read offline from the
PC's `Assembly-CSharp.dll` with `tools/ILScan` (IL only, nothing run in
game); the macros' contents from the scene file `level2`. The full list is
[`console-commands-2026-12-22.tsv`](console-commands-2026-12-22.tsv), one
command a line.

## 1. The list

**185 commands, not 256.** `TheForest.DebugConsole` has 256 methods in all;
185 of them start with `_`, and those are the commands ("256" in
`docs/game-notes.md` and `knowledge/cards/dev-console-and-creative.md`
counts every method).

| Parameter | Commands |
|---|---|
| `String` | 151 (34 of them never read it, `arg_used` = no) |
| `Object` | 29 (never read) |
| `Transform` | 4: the `spawn...Family` ones; they work only with no argument (= at the player) |
| none | 1: `resetInputAxes`, which cannot run from a typed line (below) |

TSV columns: `command` (as typed, lower case), `method`, `param`,
`arg_used`, `words` (literals the body compares with; `<...>` = free value),
`lowercases_arg` (the body changes the case of some text; "no" = the words
must be typed exactly), `number` (int / float / ulong or no), `parse`
(`TryParse` = a bad number is handled; `Parse` = it throws), `usage_text`
(the game's own usage line), `note`.

How sure: name, parameter and `arg_used` are exact. `words` and `number`
come from a script over the IL, with the odd ones read by hand (those have a
`note`). An empty `words` with `arg_used` = yes means free text: an item
name or id, an object name, a tag, a component.

Worth knowing for the design:

- 46 commands take `on` / `off`; eight of them also take `toggle`
  (`godmode`, `buildhack`, `enemies`, `animals`, `antialiasing`,
  `ambientocclusion`, `motionblur`, `LODManagerScaling`), as do
  `toggleWorkScheduler` and `toggleCullingGrid`.
- Most compare exactly: `godmode On` prints the usage line.
- `profile` says `<A|off>` but compares with lower-case `a`.
  `setWindIntensity off` throws (it parses a number first).
  `setVariationExtra` says `None`, which its enum lacks. The usage lines are
  not a safe source for suggestions; the `words` column is.
- Destructive: `clearsaveslot`, `clearallsettings`,
  `resetStatsAndAchievements`, `save`. Runs code: `eval`,
  `loadDebugConsoleMod`.
- `PlayerCloting` (`setVariationExtra`): Default, Jacket, Blacksuit, Vest,
  Hoodie, Beanie1, Beanie2, Beanie3, ShirtOpen, ShirtClosed, JacketLow,
  HoodieUp.
- `BuildingTypes` (`selectBlueprint`, any case): None, Cage, EffigyHead, EffigyLarge, EffigyRain, EffigySmall, EffigyEx, Fire, FireParallel, FireReflector, FireRockPit, FireStand, Roof, RoofOLD, Floor, Stairs, Dock, Foundation, FloorHole, RaftEx, RaftOarEx, Garden, GardenEx, UndergroundGardenEx, Coaster, HouseBoat, LeafShelter, LogCabin, LogCabinMed, LogHolder, LogHolderLarge, LogSled, Platform, RockSidePlatform, PlatformBridge, TreePlatform, TreePlatformAnchor, Raft, RockHolder, RockHolderLarge, Shelter, Staircase, ClimbingRope, StickHolder, StickHolderLarge, StickMarker, TempShelter, TrapDeadfall, TrapPole, TrapRope, TrapSimple, TrapSpikedWall, TrapSwingingRock, TreeHouse, TreeHouseAnchor, Wall, WallEx, WallExH, WallSmall, StickFence, RockFence, BoneFence, WallDefensive, WallDefensiveReinforcement, WallDefensiveGate, WallDoorway, WallWindow, WorkBench, ItemStash, WeaponRack, ArmorMannequin, DryingRack, DryingRackLite, BonFire, TreeHouseChatel, TreeHouseChatelAnchor, Walkway, RockPathEx, RabbitTrap, FishTrap, Gazeebo, DefensiveSpikes, MedicineCabinet, ExplosiveHolder, ArrowBasket, BoneBasket, SnackHolder, SkinRack, TrapTripWireExplosive, TrapTripWireMolotov, TrapLeafPile, SkullLight, CeilingSkullLight, Bed, Table, TableSmall, Chair, BoneChair, Couch, Target, SideTable, FirePlace, WallItemCache, FloorItemCache, WaterCollector, TreeSapCollector, Birdhouse, Decoration_deerSkin, Decoration_rabbitSkin, Decoration_skull, Decoration_Trophy, Decoration_WallWeaponHolder, Decoration_GroundWeaponHolder, Decoration_WallPlantPot, Decoration_BoneChandelier, Decoration_BoneFrame, Decoration_StickFrame, Decoration_RabbitWallRug, RockThrower, Crane, Zipline, ZiplineTree, Swap_AnimalTrap, Swap_Floor, Swap_Platform, Swap_WeaponHolderDecoration, TimmyEffigy, TimmyEffigySitting, MomEffigy, MomEffigySitting, TVeffigy, Dogeffigy, CarEffigy, Signal, Church, Coffin, HangGlider, Wardrobe, Cross, Tower.

## 2. From a typed line to a call

`Awake` builds `_availableConsoleMethods` (`Dictionary<string, MethodInfo>`)
from its own instance methods, public and private, whose name starts with
`_`; the key is the name without `_`, lower-cased.

Enter calls `FinalizeConsoleInput`, which calls
`HandleConsoleInput(_consoleInput)` and then closes the console.
`HandleConsoleInput(string)`:

1. Stores the line in `_history` (ring of 100; skipped if equal to the last).
2. Splits on single spaces. The first word, lower-cased, is the command, so
   **the name matches in any case**.
3. The first word starting with `--` is a repeat count: it is taken out and
   the call runs that many times (`additem Log --5`). `--abc` throws: that
   parse is outside the `try`.
4. The rest is joined back with spaces, case kept, as **one string**; `null`
   when nothing is left.
5. `MethodInfo.Invoke(this, [arg])` inside a `try` (a static method gets a
   null target). It always passes exactly one argument, so `resetInputAxes`
   (no parameter) and `spawnRegularFamily x` (string to `Transform`) fail and
   print the exception.

What it prints, all through `Debug.Log`:

- unknown command: `$> Unknown console command '<first word as typed>'`
  (an empty line prints nothing);
- a throw: `$> '<command> <arg>' #<n> exception:` and the exception;
- a repeat: `$> Being repeat command '<command> <arg>'<n> times`.

**There is no return value, and no output list of the console's own.**
Commands write with `Debug.Log`, nearly always with a `$> ` prefix. The
console subscribes `LogCallback` to `Application.logMessageReceived` and
queues every Unity log line, the game's own too, in `_logs`
(`Queue<LogContent>`: `content` a `GUIContent` with the text, and text +
stack trace as the tooltip; `type`; `amount`, which counts repeats of the
last line). It holds `_maxLogs` = floor(500 / (12 + 2)) = 35. To collect one
command's output, listen to the same event during the call; coroutine
commands print later.

Keys: F1 console; F2, `'` or the back quote cycles overlay, overlay + log,
off; F3 player stats; right Ctrl clears `_logs`; Up / Down history; Right
takes the completion. The completion is the first command starting with the
whole input, case-sensitive against lower-case keys, names only.

The component exists only with `Cheats.DebugConsole` on (`Awake` destroys it
otherwise; game-notes), so a command line needs its own way to have an
instance.

## 3. Macros

`runMacro <name>` looks through the active `TheForest.DebugMacro` components
(`FindObjectsOfType`), compares `_macroName` in any case and calls
`Trigger()`. No match, or no name: `$> usage: runMacro <macro name>`.
A macro is a `MacroItem[]` run in order, each after its own `_delay`
seconds. An item is a console line (`_command + " " + _args`, through
`HandleConsoleInput`), an additive scene load (skipped if loaded, unless
`_allowDuplicatedScenes`), or a `SendMessage` to the player or to its
special actions.

A scan of every `level*` and `*.assets` file found four, all in `level2`,
the file that holds the `ConsoleMacros` object:

| Macro | Object | Steps |
|---|---|---|
| `loadEndGame` | `loadEndGame_macro` | load scene `endgame_streaming`; load scene `endgame_animPrefabs` |
| `elevator1` | `elevator1_macro` | `runmacro loadendgame`; after 1 s `goto keypaddoor`; `addallstoryitems loadendgame` (the argument is ignored); after 4 s `goto -700 -430 967` |
| `bossRoom` | `bossroom_macro` | `goto keypaddoor`; load the same two scenes; after 4 s `goto bossroom` |
| `controlRoom` | `conrolroom_macro` (the game's spelling) | `goto keypaddoor`; load the same two scenes; after 4 s `goto controlroom` |

Which object carries which macro is matched by name, not by following the
file's references. That the objects are active in a loaded game was not
checked.
