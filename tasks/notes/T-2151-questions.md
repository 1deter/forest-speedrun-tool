# T-2151, IL read (no game): what of the watcher's runs on during a replay

A replay lets the game's time run (`Time.timeScale` 1, or the replay's speed), so whatever goes by `Time.deltaTime`,
`Time.time`, an Invoke or a coroutine runs on. The game's own clock stands (`GameTimeScale` 0), so what goes by
`Clock.ElapsedGameTime` or `DeltaTimeOfDay` (gardens, the water going down, hunger, thirst) stands already.
Wanted: everything **saved** that runs on, so that it can be held for as long as the replay plays.

With `tools/ILScan` in `Assembly-CSharp.dll`. For each: the exact method and field names, and the method's body where it is short.

1. **`RainCollector`**: which method adds the water every frame in rain (thought: `Update`)? What else does it do?
2. **`Fire2`**: is `_fuel` taken down in `Update` or in something it calls, and only there? Does anything else of a lit fire go by time
   (Invokes, coroutines, a stamp)? What would be wrong after a few minutes in which `Update` did not run and then goes on?
   The same for the old **`Fire`** (its `Fuel`, `Lit`; are they saved?) and **`FireStand`**.
3. **`Cook`** (food on a fire, a drying rack, in a pot): all fields with their save marks; what turns raw into cooked, burnt, dried, spoilt and dissolved:
   a stamp of `Time.time`, an Invoke (its name, its time), a coroutine? What does `OnDeserialized` do with the time left?
   And the pot of stew, if it is another class.
4. **`DecayingInventoryItemView`** (meat in the bag) and `DecayProperties`: the same. Is the change made by a stamp or an Invoke, and where is the time left kept?
   What does the change do while the bag is shut?
5. **`enableEffigy`** and **`SerializableTimer`**: all fields and methods in full; when it reads the time; what would have to be moved so that
   the effigy burns N seconds longer (the two Invokes `ShutdownFire` and `die`, the timer's start).
6. **`FireDamage`** (a burning bush, a burning building): is the time in `Update` alone? What of its end is in a save (a building destroyed, a bush gone)?
7. **Traps and cages**: rabbit cage, fish trap, `trapTrigger`: anything saved that changes by time alone.
8. **The rest**: every field with `SerializeThis`, and every public field of a class whose objects carry `StoreInformation` and that is not
   `DoNotSerializePublic`, that is written by a method which reads `Time.deltaTime` / `Time.time`, or that is reached from an `InvokeRepeating`,
   `Invoke` or coroutine. One line each: type, field, method, by what. The player's own (`PlayerStats`) is put back already: only list the names.
