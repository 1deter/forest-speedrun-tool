# Two game copies in one co-op game on this PC (T-2166), 2026-12-30, tester 2

**It works: both players stood in one world, on the one Steam account.** Dev build of 33e066312 (v0.24.530) in
`C:\ForestCopies\2` (host) and `C:\ForestCopies\3` (joined). `C:\ForestCopies\3` was there from 2026-12-22, so
nothing was copied. The script's own `try` did not get there alone: two things below were done by hand.
`output.txt`: the script's whole output. `two-players.png`: each seen by the other (names over the heads covered).

## What the script needs (scripts/coop-pair.py, not changed here)

1. **Start the games outside the Claude app.** Its first start (`alone`) stopped at `the HOST GAME screen`: the game said
   STEAM NOT INITIALIZED, `SteamAPI_Init() failed`. Steam ran and was signed in; a game started from the app's shell
   reads the app's private registry copy, where Steam's `pid` is 0 (the real one, read through WMI, was right).
   `pair_outside.py` here runs the same script with each game started through explorer.exe: Steam was there in 3 of 3 starts.
2. **Press NEW in the second game.** It stands at YOU HAVE BEEN INVITED TO LOBBY with CANCEL / NEW / CONTINUE (greyed out)
   and `try` waits 120 s for the lobby, then stops. The button is
   `call TitleSceneMain/TitleScreen AutoJoinAfterMPInvite.OnClientNewGame`.
3. `Instance.MemberCount` is 1 on both sides with both in the lobby, and the lobby screen says PLAYERS 1 / 2. Presumably
   Steam counts accounts. So it is no sign of a failure. `other players` is right: 1 and 1.

## Part A, the host alone (seen)

- Lobby friends-only for 2, game started, world loaded: server True, 1 member, 0 other players, time scale 1. Woke in the plane.
- **T-1363's wait in co-op:** a spot that starts on the first input, no start state. WAITING FOR THE FIRST MOVE and 0.000 stood,
  time scale 1 each time it was read, branches and light moved, player on the spot, health 90 of 90 all along, no
  `the world waits with you` in the log. Moving forward started the clock (1.535 in the picture).
- **Not seen:** a hit during the wait. Two cannibals stood 2.7 m away for 22 s and did not attack (they were feeding).
  They moved by centimetres only. So "loses no health, cannot die" is not proved.
- Not played: a replay in co-op, the title row at 1024x768, death in co-op.

## Part B, two players (seen)

- Steam refused nothing. The second game's log: `Received MP invite`, after NEW `LobbyEnter`; its screen: WAITING FOR HOST TO START THE GAME.
- After the host's START GAME: within 15 s both in the world (host server True, second client True), within 30 s each had 1 other player.
- Both woke in the same plane, 3 m apart, and each game gave the other's position within 1 cm. The log's `setPlanePosition` said
  site 3 in the host and 9 in the second game, but both players stood in one wreck.
- Both teleported face to face: each picture shows the other. Still connected at the last read, before I closed them.
- The second game logged `NullReferenceException` twice, in the game's own `CoopTreeId.State_Pristine` while trees were attached;
  no overlay code in the lines read. The host logged no error.
- Nothing else of *With two players* was played.

## Left behind

- Window size 2560x1664, Steam runs, saves equal to the start (the game had made an empty `Multiplayer` folder, removed),
  both copies' settings as before, my test spot deleted. Copy 3 kept. Saves backup: `C:\ForestCopies\saves-backup-t2805-start`.
- **The game now remembers HOST GAME's last choices for every install:** the lobby name, 2 players, friends only. None was saved before.
