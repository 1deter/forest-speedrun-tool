namespace ParitySampler
{
    /// Where each of the plan's systems 1-15 is in the records, and every
    /// known gap - written into each sample's header (and the notes).
    internal static class Coverage
    {
        public static readonly string[] Systems =
        {
            /* 1 */ "player: light+heavy player.pos/rot/pitch/vel/fsm_state (pmControl.fsm.activeStateName); heavy player.fpc = FirstPersonCharacter fields (grounded, swimming, ...)",
            /* 2 */ "PlayerStats: light stats = every field (objects as type tags); heavy stats = every field + nested objects' fields",
            /* 3 */ "inventory: heavy inventory.items [id, amount, _maxAmount, _maxAmountBonus, MaxAmount (allow-list getter)], equipped = _equipmentSlotsIds, fields = PlayerInventory's own fields",
            /* 4 */ "areas: light+heavy area = ActiveAreaInfo fields, in_endgame; heavy scenes (every loaded scene, order, roots) + active_scene; events scene_loaded / scene_unloaded / active_scene / cave",
            /* 5 */ "mode and cheats: heavy statics records (GameSetup, Cheats, RainEffigy.RainAdd and every other static); header preset (slot, mode, __RESUME__ sha256)",
            /* 6 */ "time: light+heavy clock.day/dark/time_of_day; heavy clock_fields (Clock) + atmosphere (TheForestAtmosphere fields); rate = d(time_of_day)/d(t) between lights",
            /* 7 */ "weather: light weather.state/type; heavy weather.fields (WeatherSystem: rain dice, durations, cloud targets, ...)",
            /* 8 */ "enemies: light enemies.cannibals/families counts; heavy enemy_detail (mutantController + mutantSpawnManager fields incl. desired*; each cannibal's type (mutantAI flags), family index in activeFamilies + kind (spawnMutants flags) + spawner name, 25 m distance bucket, every PlayMaker FSM's active state (mutantScriptSetup.allFSM, name=state, ' (off)' when disabled) and mutantTypeSetup fields; each family's kind + spawnMutants fields) + ai_summary (order-free counts: type, family_kind, family_name, dist25, active, fsm_state, family); cells.mutantAI; errors for the spawn exception; events spawn = each change of the cannibal / spawner counts in a sample's first 20 s (T-0614)",
            /* 9 */ "animals and birds: heavy census.by_type counts + cells (250 m) for animalAI, lb_Bird, AnimalSpawnController",
            /* 10 */ "world: heavy census.by_type (pickups, constructions, fires, breakables, story objects, UniqueIdentifier ...) + cells for PickUp, Fire2, GreebleZone; plane (PlaneCrashController fields); greeble_manager fields; greebles (active zones, visible, slots, drawn, spawned / destroyed slots, kind = each live instance's name up to '(Clone)' as counts, saved_state = GreebleZonesManager's per-slot state bytes over every zone as counts)",
            /* 11 */ "statics: one heavy statics record per assembly (Assembly-CSharp, -firstpass, Assembly-UnityScript(-firstpass), PlayMaker, bolt, bolt.user), .cctor-gated; heavy playmaker_globals = every global variable by name",
            /* 12 */ "engine: heavy engine (Time, Physics, QualitySettings, RenderSettings, Application.targetFrameRate, screen, every camera's enabled / cullingMask / depth); heavy random = Random.state",
            /* 13 */ "object census: heavy census (MonoBehaviours by type on active objects, the tool's / BepInEx's / the sampler's assemblies excluded and counted apart; GameObjects, lights, rigidbodies, audio sources, animators, particle systems)",
            /* 14 */ "event registries: heavy events (each EventRegistry: events, live / dead callbacks, per event by TfEvent name) + tree_cut_down (TreeHealth.OnTreeCutDown live / dead); static delegates' invocation counts in statics",
            /* 15 */ "health: light errors_new + heavy errors_total (Unity errors / exceptions by message @ first stack line, warnings counted, info lines counted and kept by text @ caller in errors_total.log_lines, the first 20 in order in log_first - T-0615); header load_s, anchor_tsl (T-0614: a sample's second 0 as game time since the level load; absent = real time from FinishGameLoad), tsl on every record; light frames (n, mean, max, histogram) and mem (GC.GetTotalMemory(false)); heavy_cost",
        };

        public static readonly string[] Gaps =
        {
            "11: a type whose static constructor has not run is listed (cctor_not_run), never read; with the check off (cctor_check.on false) every such type is cctor_unknown",
            "11: statics are read one level deep - an object a static points to shows as its type (obj:Type), its own fields are not compared (the named systems dump the important ones)",
            "9, 10: positions are 250 m cells, not exact positions",
            "13: the census sees MonoBehaviours on active GameObjects only (Object.FindObjectsOfType); inactive ones and most engine components are not counted; cameras likewise",
            "15: Unity's output_log.txt does not exist on this install (BepInEx WriteUnityLog = false) - errors come from Application.logMessageReceivedThreaded instead",
            "header: preset = the slot's __RESUME__ file; a tool-side run started from a savestate (.fosave) is not hashed here",
            "3: bag / pouch upgrades are in PlayerInventory's fields only as far as they are scalars; nested upgrade objects are type tags",
        };
    }
}
