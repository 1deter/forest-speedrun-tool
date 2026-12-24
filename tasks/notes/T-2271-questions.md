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

    **Answer (from the code, tester-1, 2026-12-24):** It sits on the object the swap reads it from: for a cannibal the animated body (the object with
    `getAnimatorParams`), for the others the parent of `clsragdollify` (an animal: that parent, else the object itself), and
    on the target too, because the target is asked for the same component. Two callers only: the cannibal's `spawnDummy`
    routine and `clsragdollify.metgoragdoll` (creepies, animals). Both at the SWAP, not at the death. A cannibal: the death
    animation has to run to its end (while it is on fire the game first waits for the burning-death or death state), then
    2 s and 0.5 s of waiting, then the dummy is made and the flames move. A creepy or an animal: when its ragdoll is made
    (an animation event; for `creepy_fat` / `creepy_male` at the latest 6 s after the death; an animal at once in `Die`).
    Only markers that are active at that moment are moved.

A2. What does it do with each flame: does the flame object become a
    transform child of something on the body (of what: a bone, by which
    name or field), or does only the thing it follows change (which field
    on `enemyParticleFireController`)? Does the flame keep following each
    frame afterwards?

    **Answer (from the code, tester-1, 2026-12-24):** The flame becomes a transform child of a bone of the target: the bone at the same index in the target's `allBones` as
    the marker's parent has in the source's. It takes over the marker's local position and rotation. It is told
    `disableFollowTarget` first (`doFollowTarget` false), so it no longer copies the marker: it is carried by the bone.

A3. Is the flame's remaining time changed at the transfer (`destroyTimer`,
    `setFireDuration`, any other number)? How long does a body that died
    burning keep its flames?

    **Answer (from the code, tester-1, 2026-12-24):** Not changed at the transfer. The time is set once, when the burn starts: burn length + 7 s, counted from the flame's
    creation (`destroyTimer`), and the particle's own duration gets the same number. Burn length: 7 to 14 s at random, 10 for
    `creepy_fat`, 5 for a fireman and the boss; 4 for one that is only singed (+ 7 as well). So a flame object ends 14 to 21 s
    after it was lit, dead or not, unless something below ends it first.

A4. Between the death and the swap (a cannibal plays its death first): are
    the markers' `spawnedPrefab` fields still set, or are they cleared at
    death?

    **Answer (from the code, tester-1, 2026-12-24):** Still set. Nothing clears `spawnedPrefab`, only a new `OnEnable` overwrites it. But the markers are switched off when
    the burn length is over: a cannibal's `Die` stops the burn damage, not the pending `disableBurn`. If that comes before the
    swap, the markers are inactive and their flames are NOT moved: they stay parentless, follow the marker, and run to their
    timer.

A5. Animals: `animalHealth` at a death while burning. Does the flame go at
    once, stay at the place, or move to the body (which code)? The same for
    a creepy and its ragdoll's `setupCreepyFire`: what does that script do
    with fire on the ragdoll (makes new flames, takes over the old ones)?

    **Answer (from the code, tester-1, 2026-12-24):** Animal: `Fire` is one object, on for 15 s. `Die` stops the burn damage and makes the ragdoll at once; if `Fire` is active
    its flame moves to the ragdoll by the same transfer. BUT a marker with its `animal` flag set destroys its flame when it is
    disabled, and the live animal goes away right after, so the moved flame would go with it. Whether the prefabs have the
    flag is data, not code: B3 decides it. Birds and bats do not transfer: their ragdoll gets `enableFire`.
    Creepy: `metgoragdoll` transfers its active flames like a cannibal's. `setupCreepyFire` on a ragdoll takes over nothing:
    `enableFire` switches on the ragdoll's own `fire` objects, each off again after 7 to 12 s; `enableBurntSkin` only swaps
    the material. In `metgoragdoll` I saw `enableFire` sent for a bat and a bird only, `enableBurntSkin` for any that was
    burnt.

A6. The boss: can she die burning, and is there anything of her own?

    **Answer (from the code, tester-1, 2026-12-24):** `Burn` and `HitFire` do nothing on her until `girlFullyTransformed`. After that she burns 5 s and takes fire damage of her
    own size, so by the code she can die burning. Of her own: `Die` stops her fire sound and the fight's music. I found
    nothing of her own for the flames at death.

A7. Sound, code: besides `StartOnFireEvent` (a doused creepy, animals), does
    anything in `spawnParticleController`, `enemyParticleFireController` or
    `mutantTransferFire` start or stop a sound? When is `onFireEventInstance`
    stopped: at the burn's end, at death, at the swap?

    **Answer (from the code, tester-1, 2026-12-24):** None of the three (nor `destroyTimer`, `setupCreepyFire`) touches a sound in code. A sound of the flame would sit on its
    prefab: B1. `EnemyHealth.onFireEventInstance` is started in `Burn`, for creepies and the boss; a cannibal does
    not get there. It is stopped (at once, no fade) by `disableBurn`, by `OnDisable`, and in `Die` for the boss only: another
    creepy that dies burning keeps it until the burn ends or it is disabled at the swap. Besides it, `Die` of one on fire plays
    `DieByFireEvent` once. Animal: only a deer starts one in `Burn`; it
    is stopped by `cancelFire` after 15 s only, its `Die` does not stop it.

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
    death do the flames go out? And each time the flame's `lossyScale` and
    its parent's (the copy gives the flame the bone's size; none is recorded).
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
