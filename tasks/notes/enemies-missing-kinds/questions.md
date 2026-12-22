# Missing kinds for replays and spot states: what must be read first

Enemies thread, 2026-12-22. The author (11:41 UTC): every kind is to be
covered in replays and in what a quick load and a full load put back, with
sounds, effects and animations; the distance limits are fine. Rule 7: every
member below is to be confirmed before it is built on. Answers go into a
notes file on the reader's branch, one section per number, with the exact
type / member names, and for live reads the values seen.

Already known (docs/game-notes.md *Animals as a replay sees them*, *An
animal's death, spawn and pool*, *A cannibal as a replay sees it*,
docs/savestates.md animals): the creatures pool
`PoolManager.Pools["creatures"]._spawned` holds the nine land animals and
`Fish_small / medium / large` and `shark_base`; birds (`lb_Bird`) are not
in it; zone animals have an `AnimalDespawner` and a zone
(`SpawnedAnimals`, `AddSpawnBackTimes`); worms are in
`mutantController.activeWorms`; babies in `activeBabies`. Do not re-read
those.

## Part A: from the game's code (IL, tools/ILScan; no running game)

A1. **Fish.** Which component drives a fish (`Fish`? `fishAI`?): its fields
for place, heading, speed, state (flee, dead, caught on a spear); who spawns
it (a spawner type per pond / sea area? its list and caps, respawn timer
fields); the call that despawns one and the call that spawns one at a place;
is there an Animator, or is the swim a script moving bones / a shader?
What `Hit` / `Die` does (which object appears: a pickup? a ragdoll?).

A2. **Sharks.** Same questions for `shark_base`: its AI type and state
fields (circling, attacking, target), spawner and caps, the attack's damage
call, death.

A3. **Birds.** `lb_Bird` and `lb_BirdController`: where the live birds are
listed (the controller's arrays / lists, with names), how one is spawned and
despawned (pooled inside the controller?), its state fields (perched,
flying, landing, target perch), how it dies (`die` / feather drop), whether
seagulls and the small birds are one type, how many the controller keeps
(`idealNumberOfBirds`-like fields), what moves it (Animator or its own
flight code with `Time.deltaTime`).

A4. **Geese** (`gooseGo`?): the AI type, where the flock is listed, spawner
(lake zones?), whether they are in the creatures pool, their Animator.

A5. **Turtles at sea / on the beach and tortoises**: `turtleGo` has no zone
in our capture ("zone-less"). Who spawns it (which spawner type, fields),
and how is one despawned; why does it have no `AnimalDespawner`, or does it?

A6. **Trap rabbits and caged animals** (rabbit in a trap or cage, fish trap,
`CoopAnimal`): the types that hold them, the fields saying which animal is
inside, and the calls that put one in and release it.

A7. **Zone-less spawns in general:** every caller of
`SpawnPool.Spawn` for a creatures-pool prefab that is not an animal zone
(`refs` on the pool's Spawn with the creatures pool; list callers).

A8. **Babies** (`mutant_baby`? in `activeBabies`): how a family's babies are
spawned (which method of the spawner / setup, count), whether a call exists
to spawn one baby at a place, their AI type / FSM names, health field, and
what `despawnGo` equivalent removes one.

A9. **Worms:** `wormHiveController` fields in full (the lists, the form:
single / tree / walker / angel, the form-change timers), how a hive is
spawned (who calls it, at what cave / story point) and removed; a single
worm's place: is it its own transform when alone and a joint's child when
in a form (which field names the joint)?

A10. **What a cannibal is doing.** For `mutantAI` / `mutantAI_net` /
`mutantScriptSetup` / the PlayMaker FSMs on a cannibal: (a) the names of
its FSMs and the list of each one's states (FSM export exists in docs/fsm
for male / female: say which file, do not redo it); (b) can a PlayMakerFSM
be put into a named state from outside (`Fsm.SetState(string)`,
`SendEvent`), and which events the action FSM takes for attack / flee /
stalk / sleep; (c) the fields that hold its target and its weapon
(`mutantPropManager`? which fields choose club / bone / torch / none, and
the call that equips one); (d) which Animator state it is in is already
recorded for replays (layers, state hash, time): is `Animator.Play(hash,
layer, normalizedTime)` enough to put the pose back, or does the FSM
overwrite it next frame?

A11. **Enemy and animal sounds.** The enemies have no AudioSource; they use
FMOD. Which types play them (`mutantAnimatorControl` animation events?
`FMOD_StudioEventEmitter`? a `FMODCommon.PlayOneshot` helper), with the
event paths as strings and the method names called from animation events
(steps, breath, screams, creepy limbs, the boss); the same for the nine
animals, fish, birds. Which call stops or mutes one emitter, and is there a
bus / VCA for enemies alone (`RuntimeManager.GetBus` paths in the code)?
For a replay copy: can `FMODCommon.PlayOneshot(path, position)` (or the
type's own name for it) be called from outside with a place?

A12. **Visual effects on enemies:** fire on a cannibal (`EnemyHealth.Burn`,
which child objects / particle systems switch on), blood and wound decals
(`_Damage1..4` and what else), the torch a cannibal carries (its light
object), the fire-thrower's and the armsy / virginia special effects: per
effect the object or field that says it is on, so a recorder can read it
and a copy can show it.

## Part B: live reads (the game running, over the bridge; one session)

Where: a save by the sea with a pond near (fish, sharks, turtles, birds,
geese on a lake); a cave with babies (a virginia family) and one with
worms; a built rabbit trap and a fish trap if the save has them (else the
debug spawn of each). For each kind: the root's name and path, its
components (type names), the Animator's object, controller name, layer
count, parameters; position and yaw source (root or a child, as for the
deer); renderers (count, kind, names); then the same again 5 s later so
what changes is seen.

B1. **Fish alive** (`Fish_small / medium / large` in the creatures pool):
the reads above; does the root move or a child; what a spear hit leaves
(new objects, the pool list before and after); what happens 60 m away
(despawn?) and coming back (respawn where?).

B2. **Shark alive** (`shark_base`): the reads above; its state while
circling and while attacking.

B3. **Birds:** find the live birds (per A3's list if it is answered first,
else `FindObjectsOfType` of `lb_Bird`): count near the player, the reads
above for a perched one and a flying one, what killing one leaves.

B4. **Geese, sea turtles, a tortoise:** the reads above; for the turtle and
tortoise which spawner owns them (from A5) and its fields now.

B5. **A trap with a rabbit, a fish trap with a fish, a cage:** the holder's
fields before and after a catch (use the game's own trigger: drive a rabbit
in, or wait), and whether the caught animal is still in the creatures pool.

B6. **Babies:** `activeBabies` count and one baby's reads; kill one: what is
left and what the lists say; does a quick load of a state captured with 4
babies give 4 (it should after T-1177) and where they stand against where
they stood (place per baby before / after).

B7. **A worm hive through one form change:** the single worms' transforms
(parent, local and world place) alone and inside a tree / walker; whether a
worm's world rotation is needed (pitch / roll far from 0?).

B8. **Putting a cannibal's state back (the proof for A10):** on a regular
male mid-attack and one mid-flee, read FSM names + active state names +
the Animator's state hash and time; then on a freshly spawned one of the
same kind try, one at a time, and say what it does over the next 3 s:
`Animator.Play(hash, 0, time)`; the FSM's `SetState(name)`; the event from
A10 (b). Does it go on from there, or fall back to idle?

B9. **Weapons:** read A10 (c)'s fields on five cannibals of one family;
then set one to another weapon by the call found and say whether the
model changes and stays.

B10. **Sounds:** with A11's names: (a) list the FMOD event instances alive
near a walking cannibal over 5 s (paths, 3D attributes follow the
cannibal?); (b) call the stop / mute found on one cannibal: is it silent,
and does its sound come back after un-muting; (c) call the one-shot from
outside at a place 5 m from the player with a step and a scream path: is
it heard from there; (d) the same three for a deer and the boss.

B11. **Effects:** set a cannibal on fire (molotov or the debug call) and
read A12's objects while it burns and after; read them on one carrying a
torch.

B12. **The first-move wait (T-1179, in the build under test once it is
pushed):** the verify steps of T-1179 in tasks/tasks.jsonl.

B13. **Added from the code reader's answers (2026-12-22 12:10 UTC):** a
baby's pmCombat state names; `isOneshot` per enemy / animal event path;
`setVolume(0)` on one hidden cannibal's sounds from the start() patch and
on its loops already running, `setVolume(1)` after: silent, then back?;
the flame prefab's contents (`spawnParticleController.spawnedPrefab` of
`EnemyHealth.Fire[i]`) while burning and 7 s after.

B14. **Spawner trap:** read a cave spawner's member list and the spawn
counts, remove its last member the way the game does
(`removeFromSpawn...`), read again: is the spawner object destroyed and
do the counts drop? Then a quick load of a state captured before: does
that family come back?

Hygiene for the tester: never print the config whole or list environment
variables, tokens only as "empty" / "set"; back up the save slot once.
