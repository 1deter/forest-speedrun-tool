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
        public static FieldInfo GameSetupSlot, GameSetupMode, GameSetupUserId;
        public static Type EventRegistry, TfEvent;
        public static FieldInfo TreeCutDown, PlayMakerGlobalsInstance;
        public static Type InventoryItem, MutantTypeSetup, SpawnMutants;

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
            Missing = Missing.Trim();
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
