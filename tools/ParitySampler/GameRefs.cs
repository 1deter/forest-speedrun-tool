using System;
using System.Reflection;

namespace ParitySampler
{
    // ------------------------------------------------------------------
    // Every game member the sampler names, each confirmed with tools/ILScan
    // `type` on build 20229486 (T-0533; the list is in the notes). Resolved
    // once by name; a missing one reads as null and shows as a gap in the
    // record, never as an error. Statics go through Statics.Read (the .cctor
    // gate); instance fields through Values.Field.
    // ------------------------------------------------------------------
    internal static class GameRefs
    {
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        public static FieldInfo FinishGameLoad, MutantControler, MutantSpawnManager, WeatherSystem, Clock,
            Atmosphere, PlaneCrash, GreebleZonesManager;
        public static FieldInfo PlayerTransform, PlayerRigidbody, MainCamTr, Stats, Inventory, ScriptSetup,
            FpCharacter, ActiveAreaInfo, IsInEndgame;
        public static FieldInfo ClockDay, ClockDark;
        // P12 (T-0771): Clock.planecrash (set true on the plane's first frame,
        // docs/game-notes.md *A new game*) and the static
        // PlaneCrashLocations.<crashSite>k__BackingField (IL: static, no .cctor;
        // tasks/notes/T-0533.md P12). planecrash is bound as a static like Day /
        // Dark; a miss shows in Missing (the log's bind line), not as an error.
        public static FieldInfo ClockPlanecrash, CrashSite;
        public static FieldInfo GameSetupSlot, GameSetupMode, GameSetupUserId;
        public static Type EventRegistry, TfEvent;
        public static FieldInfo TreeCutDown, PlayMakerGlobalsInstance;
        public static Type InventoryItem, MutantTypeSetup, SpawnMutants;

        // Round 2 (T-0533): a cannibal's type / family / AI FSM states, and
        // greeble zones' drawn kinds. Instance fields, each confirmed with
        // ILScan `type` on build 20229486 (PlayMaker's with --asm PlayMaker.dll):
        // mutantTypeSetup.ai / setup / spawner; mutantScriptSetup.allFSM
        // (= GetComponents<PlayMakerFSM>() in doAwake); PlayMakerFSM.fsm;
        // HutongGames.PlayMaker.Fsm.name / activeStateName; mutantAI's type
        // flags; GreebleZone.instances / InstanceData / currentlyVisible;
        // GreebleZone+GreebleInstanceData.Spawned / Destroyed;
        // GreebleZonesManager._greebleZonesData; GZData._instancesState.
        public static FieldInfo TsAi, TsSetup, TsSpawner, SetupAllFsm, PmFsm, FsmName, FsmState;
        public static FieldInfo GzInstances, GzInstanceData, GzVisible, GidSpawned, GidDestroyed, GzmData, GzdState;
        public static Type GreebleZone;

        /// mutantAI's bool fields that say what a cannibal is (ILScan `type mutantAI`).
        public static readonly string[] AiTypeFlagNames =
        {
            "leader", "maleSkinny", "femaleSkinny", "male", "female", "creepy", "creepy_male", "creepy_baby",
            "creepy_fat", "fireman", "fireman_dynamite", "pale", "cutScene", "creepy_boss", "painted", "skinned",
        };
        public static FieldInfo[] AiTypeFlags;

        /// spawnMutants' bool fields that say what a family is (ILScan `type spawnMutants`).
        public static readonly string[] FamilyFlagNames =
        {
            "leader", "pale", "paleOnCeiling", "patrolling", "sleepingSpawn", "spawnInCave", "creepySpawner",
            "paintedTribe", "skinnedTribe", "oldMutant",
        };
        public static FieldInfo[] FamilyFlags;

        /// Census types whose positions are also bucketed (systems 8-10).
        public static readonly string[] CellTypeNames =
        {
            "animalAI", "lb_Bird", "mutantAI", "TheForest.Items.World.PickUp", "Fire2", "GreebleZone",
            "AnimalSpawnController",
        };
        public static Type[] CellTypes;

        public static string Missing = "";

        public static void Bind()
        {
            Missing = "";
            Type scene = Find("TheForest.Utils.Scene");
            FinishGameLoad = S(scene, "FinishGameLoad");
            MutantControler = S(scene, "MutantControler");
            MutantSpawnManager = S(scene, "MutantSpawnManager");
            WeatherSystem = S(scene, "WeatherSystem");
            Clock = S(scene, "Clock");
            Atmosphere = S(scene, "Atmosphere");
            PlaneCrash = S(scene, "PlaneCrash");
            GreebleZonesManager = S(scene, "GreebleZonesManager");

            Type lp = Find("TheForest.Utils.LocalPlayer");
            PlayerTransform = S(lp, "Transform");
            PlayerRigidbody = S(lp, "Rigidbody");
            MainCamTr = S(lp, "MainCamTr");
            Stats = S(lp, "Stats");
            Inventory = S(lp, "Inventory");
            ScriptSetup = S(lp, "ScriptSetup");
            FpCharacter = S(lp, "FpCharacter");
            ActiveAreaInfo = S(lp, "ActiveAreaInfo");
            IsInEndgame = S(lp, "<IsInEndgame>k__BackingField");

            Type clock = Find("Clock");
            ClockDay = S(clock, "Day");
            ClockDark = S(clock, "Dark");
            ClockPlanecrash = S(clock, "planecrash");
            CrashSite = S(Find("PlaneCrashLocations"), "<crashSite>k__BackingField");

            Type setup = Find("TheForest.Utils.GameSetup");
            GameSetupSlot = S(setup, "<Slot>k__BackingField");
            GameSetupMode = S(setup, "<Mode>k__BackingField");
            GameSetupUserId = S(setup, "<SaveUserId>k__BackingField");

            EventRegistry = Find("TheForest.Tools.EventRegistry");
            TfEvent = Find("TheForest.Tools.TfEvent");
            if (TfEvent == null) Missing += " TheForest.Tools.TfEvent";
            TreeCutDown = S(Find("TreeHealth"), "OnTreeCutDown");
            PlayMakerGlobalsInstance = S(Find("PlayMakerGlobals"), "instance");

            InventoryItem = Find("TheForest.Items.Inventory.InventoryItem");
            MutantTypeSetup = Find("mutantTypeSetup");
            SpawnMutants = Find("spawnMutants");

            CellTypes = new Type[CellTypeNames.Length];
            for (int i = 0; i < CellTypeNames.Length; i++) CellTypes[i] = Find(CellTypeNames[i]);

            Type mutantAi = Find("mutantAI");
            Type scriptSetup = Find("mutantScriptSetup");
            TsAi = I(MutantTypeSetup, "ai");
            TsSetup = I(MutantTypeSetup, "setup");
            TsSpawner = I(MutantTypeSetup, "spawner");
            SetupAllFsm = I(scriptSetup, "allFSM");
            PmFsm = I(Find("PlayMakerFSM"), "fsm");
            Type fsm = Find("HutongGames.PlayMaker.Fsm");
            FsmName = I(fsm, "name");
            FsmState = I(fsm, "activeStateName");
            AiTypeFlags = new FieldInfo[AiTypeFlagNames.Length];
            for (int i = 0; i < AiTypeFlagNames.Length; i++) AiTypeFlags[i] = I(mutantAi, AiTypeFlagNames[i]);
            FamilyFlags = new FieldInfo[FamilyFlagNames.Length];
            for (int i = 0; i < FamilyFlagNames.Length; i++) FamilyFlags[i] = I(SpawnMutants, FamilyFlagNames[i]);

            GreebleZone = Find("GreebleZone");
            GzInstances = I(GreebleZone, "instances");
            GzInstanceData = I(GreebleZone, "InstanceData");
            GzVisible = I(GreebleZone, "currentlyVisible");
            Type gid = Find("GreebleZone+GreebleInstanceData");
            GidSpawned = I(gid, "Spawned");
            GidDestroyed = I(gid, "Destroyed");
            GzmData = I(Find("GreebleZonesManager"), "_greebleZonesData");
            GzdState = I(Find("GreebleZonesManager+GZData"), "_instancesState");
            Missing = Missing.Trim();
        }

        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        /// A named instance field, declared on t itself; null (and named in Missing) when absent.
        private static FieldInfo I(Type t, string name)
        {
            FieldInfo f = t != null ? t.GetField(name, Inst) : null;
            if (f == null) Missing += " " + (t != null ? t.Name : "?") + "." + name;
            return f;
        }

        /// One instance field's value; null when the field or the object is absent / destroyed.
        public static object Of(FieldInfo f, object obj)
        {
            if (f == null || obj == null) return null;
            UnityEngine.Object u = obj as UnityEngine.Object;
            if (!ReferenceEquals(u, null) && u == null) return null;
            if (!f.DeclaringType.IsInstanceOfType(obj)) return null;
            return f.GetValue(obj);
        }

        public static Type Find(string fullName)
        {
            Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
            for (int n = 0; n < Statics.AssemblyNames.Length; n++)
                for (int i = 0; i < asms.Length; i++)
                {
                    if (asms[i].GetName().Name != Statics.AssemblyNames[n]) continue;
                    Type t = asms[i].GetType(fullName, false);
                    if (t != null) return t;
                }
            Missing += " " + fullName;
            return null;
        }

        private static FieldInfo S(Type t, string name)
        {
            FieldInfo f = t != null ? t.GetField(name, Stat) : null;
            if (f == null) Missing += " " + (t != null ? t.Name : "?") + "." + name;
            return f;
        }

        /// A gated static read: null when absent or its .cctor has not run.
        public static object Get(FieldInfo f)
        {
            if (f == null) return null;
            bool gated;
            object v = Statics.Read(f, out gated);
            return gated ? null : v;
        }
    }
}
