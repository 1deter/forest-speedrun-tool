# Your own things out of a replay: burning axe, throw mark, open suitcase, and suitcases at every Quick load (T-2273, T-2274, T-2275)

One sitting for version 544, about 40 minutes. Dev build, copy 2, a throwaway save, sends off. It replaces the steps still open in T-2273.md and T-2274.md.
What changed since the last one:

- **Axe (I-1718):** the flame that hangs in the air has a light of its own, which nothing on the player leads to. Now the flames in the world are asked which one follows the player's weapon; flame and light are off while a frame of the replay is drawn.
- **Bomb (I-1719):** the pale shaft is the game's mark for where a throw lands, aimed with the replay's camera. Off the same way, with the line of the throw and the mark on a target.
- **Suitcase (T-2275):** at a replay's end the suitcases' lids are put back before the far places are hidden. The other way round, your own open one could have stood open elsewhere.

Pictures after every step. `static` reads are only for what a picture can't tell.

## A. Burning weapon and bomb, Cave 2 (about 15 minutes)

The place of run544b (`tp -186.83 53.45 1011.40`, a spot with no start state, Fullbright off), a run with empty hands. Light the axe before a wait for the first move.

1. **(decides)** Own axe burning (`IsWeaponBurning` True), WATCH: PLAYER and FREE CAM as dark as with empty hands, no red-brown on the rock at the right. FREE CAM to where you stand: no flame in the air, the rock not lit.
2. **(decides)** ESC while it burns: flame and light there in the first picture, as bright as before; a swing takes both along.
3. **(decides)** The axe burns out **during** a replay (its fuel set low, some 10 s): nothing flares up in the picture, after ESC no flame or light is left, no error of the plugin's own. Then light one again: WATCH once more, dark as in 1.
4. **(decides)** A run with a burning axe, watched with an own burning axe, zoomed out: the runner's axe burns and lights the cave, only one flame.
5. **(decides if one can be lit)** An own burning torch or stick (its script is another, `BurnableItem`): 1 and 2 with it. If it still shows: which object carries the flame, does it have a `weaponFireParticleController`, and what is its `weaponFollowTr`?
6. **(decides)** Own timed bomb in the hand, WATCH, PLAYER and FREE CAM, turned by 20 degrees: no shaft, no ring. After ESC both are there again, where you aim.
7. The same with a spear or molotov ready to throw: no mark, no line in the replay; after ESC as the game has it.
8. The first frames of WATCH with the axe burning: one long frame more than with empty hands? (`Replay: WATCH` cost lines.) The log has no `Held lights: not found` line.

## B. Suitcases after Quick loads (about 15 minutes; not again if played on 0acaa620e, nothing there changed)

T-2274.md steps 1 to 7 and 9; 2 to 5 decide.

## C. Suitcases and a replay's end (about 10 minutes)

1. **(decides)** T-2274.md step 8.
2. **(decides)** T-2274.md step 10, your own open suitcase far away.
3. T-2849.md's pushed suitcase (T-2850) once: a suitcase pushed aside by you, a replay in which the runner opens it, ESC from over 300 m off: back at it, it lies where you had pushed it, shut, and opens.
