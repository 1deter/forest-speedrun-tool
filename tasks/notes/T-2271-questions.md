# T-2271 / T-2272: questions for the PC (flames on one that dies burning, the flames' sound)

Asked by the enemies thread, 2026-12-24, on top of e332cff37 (T-2270). Answers
in words only: no listings of the game's code in this repo. A name of a type,
a field or a method, a number, an object's name and a yes / no are fine.
Write the answers below each question and commit this file.

What is known (tasks/notes/pc-2026-12-22-il/enemies.md *Flames*): a body's
`Fire[]` markers each make a parentless flame (`spawnedPrefab`) that copies the
marker's position; at death `mutantTransferFire.transferFireToTarget` moves the
flames to the ragdoll, "same objects, new parent".

## Part A, from the game's code (ILScan, no game needed)

A1. `mutantTransferFire`: which object carries it (the live cannibal, the
    `*_Dummy`, the ragdoll)? Who calls `transferFireToTarget`, and at which
    moment: when the death animation starts, or when the body is swapped for
    its dummy / ragdoll?
A2. What does it do with each flame: does the flame object become a
    transform child of something on the body (of what: a bone, by which
    name or field), or does only the thing it follows change (which field
    on `enemyParticleFireController`)? Does the flame keep following each
    frame afterwards?
A3. Is the flame's remaining time changed at the transfer (`destroyTimer`,
    `setFireDuration`, any other number)? How long does a body that died
    burning keep its flames?
A4. Between the death and the swap (a cannibal plays its death first): are
    the markers' `spawnedPrefab` fields still set, or are they cleared at
    death?
A5. Animals: `animalHealth` at a death while burning. Does the flame go at
    once, stay at the place, or move to the body (which code)? The same for
    a creepy and its ragdoll's `setupCreepyFire`: what does that script do
    with fire on the ragdoll (makes new flames, takes over the old ones)?
A6. The boss: can she die burning, and is there anything of her own?
A7. Sound, code: besides `StartOnFireEvent` (a doused creepy, animals), does
    anything in `spawnParticleController`, `enemyParticleFireController` or
    `mutantTransferFire` start or stop a sound? When is `onFireEventInstance`
    stopped: at the burn's end, at death, at the swap?

## Part B, live (Dev build of e332cff37, uploads off)

B1. Burn a regular cannibal that survives. With the bridge, on its
    `Fire[0]`'s `spawnedPrefab`: the object's name, and the names of the
    component types on it and on its children (names only). Is there an FMOD
    emitter or a Unity AudioSource among them? If an emitter: its event path.
B2. Kill a cannibal while it burns (douse with a molotov, then hit). Look at
    the flame objects found in B1 at three moments: during the death
    animation, just after the body lies as a dummy, 10 s later. Each time:
    does the object still exist, what is its parent (name and path from the
    body's root, or "none"), is it at the body. How many seconds after the
    death do the flames go out?
B3. The same for a rabbit or lizard killed while burning, and for a creepy
    if one is at hand.
B4. Sound: record a timed run with one burn that is survived and one death
    while burning, standing within 10 m. In the run file, which sound lines
    fall into the burn (event paths, how many, running or one-shot)? Then
    WATCH: is the fire's crackle heard as in the run, from the body's place,
    for as long? If the run had a crackle and the run file has no line for
    it, say so: it is then not an FMOD sound and needs its own recording.
B5. In the same WATCH (T-2270's own steps 1 to 5 can be done in this run):
    the survivor's copy has its flames; the one that died loses them at the
    death (known, this task) - at which moment exactly: at the death
    animation's start or when the body copy replaces it?
