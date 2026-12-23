# In-game check: a surface spot restarted from inside the sinkhole (T-1592)

Cause: the sinkhole's trigger turns the player's terrain collision off and
never sends `InACave`. Found by: tasks/notes/pc-2026-12-23-tester-1bx
(claude/project-thread-ttd52o).
Uploads off. Never print the config whole or list environment variables.
Spots without a start state: S on the surface (650, 95, -693), C in a cave,
P in the sinkhole (captured on its floor or a ledge).

1. `goto 0 100 0`, fall to about y -190, restart S: he stands (read y after 1
   and 3 s). The log has `Teleport to 'S': ... ground solid again`. Three times.
2. The same, restarting at about y 60, 10, -3, -20 and from the floor (-296).
   The ones near y 0 matter most: he may still be inside the sinkhole's trigger,
   and whether leaving it by a teleport turns the ground off again is not
   proved. If he falls: note the height, and read `CaveTriggers.OnTriggerExit`
   and `CaveTriggers.Update` in the IL.
3. In step 1 use bridge `tp 650 95 -693` instead of the restart: he stands.
4. Restart P from the surface and again from inside the sinkhole: both as in
   v0.24.493, nothing solid at y 0 in the way. Then walk in over the rim and
   fall: he goes through to the bottom as before.
5. Restart C from the sinkhole, S from C, S from S: he stands in all three; S
   from S logs no `ground solid again`, and the cannibals near S are not set up
   again by it.
6. Noclip down into the sinkhole, back out, land on the surface: he stands.
   Noclip into a cave and land: he stands on the cave's floor.
7. From inside the sinkhole restart a spot on the yacht or in the open sea, then
   swim ashore: the beach holds him.

Step 2 has to pass before this is released.
