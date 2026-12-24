# I-1206: a crow's copy 1.5 m in front of the runner that the run's pictures do not have

Asked by the enemies thread, 2026-12-24. Run `e2e-hitC3` (v0.24.504's frozen
build, `C:\ForestCopies\t62`). Answers in words under each question; no
listings of the game's code.

What the code says: the recorder takes a bird from
`sceneTracker.birdController.myBirds` when its object is switched on
(`activeInHierarchy`), its animator has started and it is within the animals'
distance. It does not ask whether the bird is drawn. Whether a bird is shown
is in its look line (`xl`: which renderers are on), read five times a second.
Nothing in the code puts a copy anywhere but at its track's keys, and a copy
is hidden outside its track's time. So the cause is one of: (a) the live crow
really was there, switched on but not drawn, and the look did not say so;
(b) it was there and drawn, but outside the pictures' view; (c) the copy is
shown outside its track's time or away from its keys. The answers pick one.

## Part A, from the run file (no game needed)

A1. The crow's track (`x|` line with `lb_crow`, then its `xp` / `xk` / `xe` /
    `xl` lines by its id): its first and last time, and how many position
    keys. Is it "gone" (`xe` ... gone) before the run's end?
A2. Its position at 5.3 s and at three other times spread over the run: does
    it stand at 649.9, 93.4, -691.6 the whole time, or move? Where is the
    runner at those times (distance and height against the crow)?
A3. Its `xl` lines, whole (they are the plugin's own text): how many, and
    what each says (scale, each renderer = material).
A4. Is there more than one bird in the run, and are the others in the
    replay where the run's pictures have them?

## Part B, live (Dev build of v0.24.504's frozen commit, same slot and place)

B1. Stand where the run started. Over the bridge, each entry of
    `birdController.myBirds`: name, switched on or off, position, distance
    to the player; for each one switched on: its renderers (name, `enabled`,
    `isVisible`), its `lb_Bird` fields that say what it does (names and
    values of the bools and of any target field), its scale.
B2. Is one of them within 3 m of the player and not to be seen? If so: what
    makes it invisible (renderer off, a child switched off, scale 0, under
    the ground, inside the player), and does it move with the player when
    you walk 10 m?
B3. WATCH `e2e-hitC3` and, paused at 5.3 s, on the copy
    `ForestOverlay_Actor_animal:lb_crow`: position, scale, its renderers
    (`enabled`), and whether a live crow of the game stands at the same
    place at that moment.
B4. Record a new 20 s run at the same place without touching anything and
    WATCH it: is the crow's copy there again, at the same place?
