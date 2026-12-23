# In-game check: first input, the false fall, zone touch (PR 162; T-1346, T-1347, T-1348)

Uploads off. Never print the config whole or list environment variables.
Screenshot after every step that changes the screen.

## A. First input (T-1346) - a ground spot, start = first input

1. Hold W, press RESTART, keep W held: the clock runs from the first
   movement. Five times. Same with S, with W + Shift, and with GO.
2. Restart, let go of everything, wait, tap W: starts once, at the tap.
3. Restart, wait: Space, crouch, left click (attack), each on its own: starts.
4. GO with the mouse in the menu: the click itself does not start the clock.
5. RESTART bound to a key the game uses (say E): that press does not start it.
6. During a run hold W and abort: no new clock starts.

## B. No false fall (T-1347)

1. A spot captured standing on the ground: RESTART, touch nothing for 5 s,
   then W. The viewmodel stays still, no landing sound at the first input.
   Log: a `Hold:` line about a fall that had begun is fine.
2. The same, first input Space: a normal jump.
3. A spot captured in mid-air: RESTART, wait 5 s, W: the fall goes on from
   there, with its landing sound at the ground.
4. Open and close the pause menu while waiting, then W: as in 1.

## C. Zones (T-1348) - box, sphere and polygon as the END zone

1. Walk in from each side, once at a walk and once at a sprint: the finish
   comes as the body reaches the drawn edge (0.66 m from its middle), not
   half inside. Screenshot from third person if it helps.
2. A zone hanging over a crouched runner's head: nothing. Standing: fires.
3. Start zone round the spawn: standing in it does not start the clock,
   walking out does, as the middle of the body leaves.
4. End zone right beside the start zone (0.3 m gap): finishes when walked into,
   never standing still.
5. A loop, the same place captured twice as start and end, walked into from
   outside: no finish on the way in; walk out and back: finishes.
6. A checkpoint zone between two others splits once, at the touch.
7. Perf: frame time in a timed run about as before.

## The watcher's own bag after a replay (T-1349, the combined build)

1. An item-change checkpoint or end, and one with `+N`, on a first-input spot whose start state holds another bag than yours. WATCH, close it, move at once: nothing splits by itself; your own pickup does. The log has "hands put back - ..." with the items.
2. WATCH a spot with a start state, then at once (before closing) another recording that plays in the world as it is: once in the same cave state, once in another. Close it: your own bag and hands are back, and step 1 holds.
3. WATCH a cave spot with a start state, and during "Loading the cave" press Go on a spot without one: your own health and stamina are back.
4. Go (no hold) to a first-input spot, WATCH a recording in the world as it is, hold W through its end: the clock starts.
