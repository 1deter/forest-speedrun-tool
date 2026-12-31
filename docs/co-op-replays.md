# Co-op replays: what a teammate without the tool leaves behind

A feasibility study (2026-12-23, for the author's question in the project
chat). **Nothing here is built, and co-op replays wait until after 1.0**
(author, 2026-12-23; decisions.md *Co-op replays*).

**How it was found.** Everything below is read from IL (`Assembly-CSharp`,
`bolt.user`, `bolt`) or from the shipped settings file. **Nothing was seen
live**: rule 7 still asks for a live proof before building on it. "Not
settled" marks what the code alone cannot answer.

## Short answer

- A teammate's first person view can be rebuilt to a good likeness: place,
  body turn, **the view's up and down angle**, items held, animations.
- Their inventory and book pages, exact mouse movement, health and needs are
  not in the synced player state.
- Only what is recorded during the run can be shown. Today's plugin records
  no other player, so older co-op runs cannot get it later.

## How it travels

- The game uses Photon Bolt. Each player owns their own `IPlayerState`; the
  server passes it on, so the host and every other client hold a copy.
- Settings (`BoltRuntimeSettings` in `resources.assets`, read in
  `BoltConfig` field order): 60 steps a second, `clientSendRate` and
  `serverSendRate` 3, so **up to 20 packets a second**. A packet carries at
  most 16 properties / 1024 bits of one player's state (`PlayerState_Meta`),
  highest priority first, so a small change can arrive a packet or more late.
- The receiver holds data back about 5 steps (`DejitterDelay` 5, 4 to 8),
  some 0.08 s, plus the ping. A teammate's track is that much late against
  the recorder's own; two players' clocks are not lined up by this.

## The teammate

| What | Sent | Where | Limits |
|---|---|---|---|
| Position | yes | `IPlayerState.Transform`, priority 50 | steps of about 1 mm |
| Body turn | yes | the same `Transform` | whether it is the exact view heading while sitting, on a rope or on a sled: not settled |
| View up / down | **yes** | `normCamX`, an uncompressed float | see below |
| View left / right against the body | yes | `normCamY` | clamp(angle / 60, -1, 1) x 10, before smoothing |
| Item in each hand, at the feet | yes | `itemInRightHand`, `itemInLeftHand`, `itemAtFeet` | an index into `itemConstrainToHand.Available`, not an item id |
| Animations, attacks included | yes | `MecanimLayerHashes` / `Times` / `Weights`, `MecanimSpeed` | state, its time and weight per synced layer; which layers is prefab data (not settled) |
| Walk, crouch, water, climbing, bow | yes | `hSpeed`, `vSpeed`, `crouch`, `inWaterBlend`, `inWater`, `climbSpeed`, `bowSpeed` | |
| Clothes, armour, blood, mud, cold | yes | `PlayerVariation`, `PlayerClothingIds`, `Armors`, `Leaves`, `Bones`, `Creepy`, `Warmsuit`, `Rebreater`, `Bloody`, `Muddy`, `Cold` | |
| Flashlight, burning weapon, molotov, dynamite | yes | `BatteryTorch*`, `altHeldFireIndex`, `FX_Fire`, `MolotovFire`, `DynamiteFire`, `arrowFire` | |
| Lighter flame | not settled | the held item and animation are sent; no lighter field of its own | |
| Weapon upgrades, logs or a body carried | yes | `WeaponUpgrades`, `logsHeld`, `logHeld`, `bodyHeld` | |
| Which screen is open | yes | `CurrentView` (world, inventory, book, pause...) | that it is open, not the page, cursor or contents |
| Quick select items, map pieces | yes | `QuickSelectItemIds`, `MapPieces` | |
| Dropped and thrown things | mostly | networked objects (`ItemUtils.SpawnItem`, `DropItem`; `IRigidbodyState.Transform`) | each kind not checked |
| Health, stamina, food, water, inventory | **no** | no such field in `IPlayerState` | |
| Camera shake, field of view, HUD | **no** | no such field | |

**Turning `normCamX` back into an angle** (`playerAnimatorControl.Update`;
`x` = the camera's `eulerAngles.x` as -180..180, down is positive):

- normally: `clamp(x / 82, -1, 0.75) - 0.1`, so `x = (v + 0.1) * 82`;
- with a spear: `clamp(x / 70, -1, 1)`; with the chainsaw:
  `clamp(x / 85, -1, 1)`; upside down the sign flips; sitting multiplies it
  by 100; it is scaled by `startPlaneBlend` at the plane;
- **looking down past 61.5 degrees is cut off** in the normal case (0.75 x
  82): picking things up at your feet would show a view that stops there.

The camera's place is not sent. It would come from the teammate's body (head
height with `crouch`), so bob and lean are ours, not theirs.

## The shared world

| What | Host | Client | Where |
|---|---|---|---|
| Trees: cuts, fall, burning | yes | yes | `DamageTree` to the server; `ITreeCutState` (4 chunks, damage, falling transform), `ITreeFallState` |
| Buildings, blueprints, ingredients | yes | yes | networked entities, `IConstructionState`, `IBuildingState` and kin |
| Doors on built walls | yes | yes | `ToggleWallDoor` goes to the server. Keypad and story doors: not checked |
| Enemies | runs them | copies | `IMutantState` (place, turn, look), layer state; the AI runs on the host. A client has no reasons (`ai` state), only what they do |
| Enemy animation far away | exact | coarser | with event based sync on, the 30 m threshold (`eventDistanceThreshold`) picks the finer path or the events |
| Animals | runs most | copies | `IAnimalState`; which kinds a client spawns itself is not settled |
| Networked pickups taken | yes | yes | `DestroyPickUp` names the player and the item; a pickup without a network entity is local and says nothing |
| Weather, time of day | runs it | copy | `IWeatherState` |
| Fires, racks, traps, suitcases | yes | yes | their own states and events |

A client may hold less than the host does: some entities are frozen or
filtered per connection (`BoltEntity.Freeze`, `AllowReplicationTo`). How far
away that starts is not settled. The host's recording is the better source.

**A gap in our own recorder.** `ActorReader` and `ActorCast` read
`mutantController.activeCannibals`. On a client the game puts the copies in
`activeNetCannibals` (`CoopMutantSetup.Attached`). So a run recorded by a
player who joined probably has no cannibals in its replay. Not seen live.

## What to record, so a run can be replayed later

Per teammate, at 20 a second, only on change:

1. `Transform` position and rotation, `normCamX`, `normCamY`, and the held
   item (it decides how `normCamX` is read);
2. `hSpeed`, `vSpeed`, `crouch`, the water / climb / bow values, and hash,
   time and weight per layer;
3. hands and feet items, upgrades, logs, lights and fire, `CurrentView`;
4. once and on change: name, variation, clothes, armour, blood / mud;
5. when they join, leave, die or respawn, by their network id;
6. who took a pickup or dropped a thing (`DestroyPickUp`, `DropItem`).

Raw this is roughly 100 bytes a sample, about 7 MB an hour for each teammate
before leaving out what did not change and before compression (an estimate,
not measured). The world comes from the recorders we have, once they read the
client's lists too. A teammate's name in a recording is another person's
data: ask before a run with it is uploaded.

## Can two games on this PC join each other?

**Yes, on one Steam account** (played 2026-12-30, T-2166:
`tasks/notes/pc-2026-12-30-tester-2-coop/run.md`): both stood in one world,
each had the other within 1 cm. From IL before that, and it held:

- `CoopSteamServer.Start` logs the host's server on with `LogOnAnonymous`, so
  the server has **its own Steam id**. A joining game connects from the
  user's id to the server's id (`CoopSteamClientStarter.Connect`), so the two
  ends differ even with one account.
- The host's socket reads through the game server interface, the client's
  through the user interface (`SteamSocket.ReadP2PPacket`).
- No check in the game was found that refuses a client with the host's
  account. `CoopLobbyInfo.IsOwner` is set only in the process that made the
  lobby, so the second game does not see itself as the owner.
- `+connect_lobby <id>` on the command line joins a lobby by id
  (`AutoJoinAfterMPInvite`), so a friends-only lobby needs no browser.
- **Steam does let the account in twice.** The second game first shows an
  invitation screen; NEW there joins (`AutoJoinAfterMPInvite.OnClientNewGame`).
  Steam counts the account once: `MemberCount` stays 1, so read
  `SceneTracker.allPlayerEntities.Count` (1 on each side).
- **Not a third game** (played twice, 2026-12-31, T-2817): two teammates on one account
  both reach the lobby and load a world, but the host makes one connection, counts two players, and it breaks.
  Three or four players need an account for each teammate (the likely cause, not proved).

**There is a direct path, but not to a player's game.** `+connect ip:port`
uses plain UDP and only for a dedicated server. That server asks for a Steam
sign-in ticket per client (`SendUserConnectAndAuthenticate`), so two clients
would most likely need two accounts. `BoltInit` and `BoltDebugStart` hold a
127.0.0.1 path left over from the network library; nothing in the game's code
starts them, and using them would skip the lobby and so not test the real
thing.

## The live test

`scripts/coop-pair.py try` plays steps 1 to 4 with two test copies, `check look`
the first of steps 5 and 7 (T-2166, `tasks/notes/T-2166.md`). Both passed
2026-12-30: `normCamX` was the same in the host's copy of the player, up and
down; near 14 cannibals the second game had `activeCannibals` 0 and
`activeNetCannibals` 14. The rest waits for
co-op replays, after 1.0. Needs both game locks.

1. Set up the second game: docs/bridge.md, the `game-copy.py make` section.
   Dev build in both. Uploads off in both. The save folder is shared: back up
   the slots, and note that a client keeps its own save there as well.
2. Host in game 1: `TitleScreen.OnCoOp`, `OnMpHost`, a difficulty, then
   `OnHostLobbySetup` with 2 players and PRIVATE on (game-notes.md *The
   host's lobby screen*). Read `CoopLobby.Instance.Info.LobbyId`.
3. Start game 2 with `+connect_lobby <LobbyId>`. Read its
   `CoopLobby.IsInLobby` and `MemberCount` in both. (Seen: NEW on its
   invitation screen first; `MemberCount` stays 1.)
4. `OnHostStartGame`; wait for game 2 to load. In game 1
   `Scene.SceneTracker.allPlayerEntities.Count` should be 1. The host's log
   line `CoopSteamServer.P2PSessionRequest` shows the connection.
5. In game 2 look straight up, level, 45 and 80 degrees down with an axe, a
   spear and empty hands. In game 1 read the copy's `normCamX` and compare
   with the formula above. Turn, crouch, sit, climb and swim the same way.
6. Swing, block, throw and drop in game 2; log the layer hashes and hand
   items in game 1. Note the real packet rate and which layers are synced.
7. Read `activeCannibals` and `activeNetCannibals` in game 2 near an enemy,
   and at 30 m and 200 m, against game 1.
8. Swap: read the host's player from game 2. Close only the games you
   started, put the slots back, release the locks.
