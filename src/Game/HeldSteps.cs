using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What of the watcher's world must stand still during a replay (I-1190,
    // I-1210). The game's time runs on under it, and all of this is saved, or
    // ends in something that is: the water in rain collectors (a replay's rain
    // is the game's own), the fuel of fires, what burns, tree sap, how many
    // cannibals are left, meat going bad.
    //
    // These steps (IL, tasks/notes/T-2151-answers.md) take the time of one
    // frame, or add one amount each time they come: left out, nothing is
    // caught up later. Nothing is written, so nothing has to be put back, and
    // a save made meanwhile holds what it held. What goes by a moment kept
    // from before, or by an Invoke, is in Game/StandStill.
    //
    // The scheduler runs some of its work on a thread of its own: the
    // prefix reads one field and calls nothing.
    // ------------------------------------------------------------------
    public sealed class HeldSteps
    {
        /// The game's type (its bare name: some have a namespace), then its methods. "?" before one: it may be missing.
        public static readonly string[][] All =
        {
            new[] { "RainCollector", "RainCheck", "Update" },
            new[] { "Fire2", "Update" },
            new[] { "FireDamage", "Update" },
            new[] { "FireDamageTree", "?Update" },
            new[] { "FireParticle", "Update" },
            new[] { "TreesapSource", "AddRandomAmount" },
            new[] { "mutantSpawnManager", "addToMutantAmounts" },
            new[] { "ItemDecayMachine", "Update" },
        };

        private static volatile bool _held;
        private Harmony _harmony;

        /// All of it stands still, or goes on.
        public static bool Held
        {
            get { return _held; }
            set { _held = value; }
        }

        /// What was not found, "" when all of it is held.
        public string Install(string harmonyId, Func<string, Type> find)
        {
            string missing = "";
            try
            {
                _harmony = new Harmony(harmonyId + ".heldsteps");
                HarmonyMethod goes = new HarmonyMethod(typeof(HeldSteps).GetMethod("Goes", BindingFlags.Static | BindingFlags.NonPublic));
                List<MethodInfo> steps = new List<MethodInfo>();
                for (int i = 0; i < All.Length; i++) missing += Steps(find(All[i][0]), All[i], steps);
                for (int i = 0; i < steps.Count; i++)
                {
                    // Each by itself: one that fails must not leave the others running.
                    try { _harmony.Patch(steps[i], goes); }
                    catch (Exception e) { missing += " " + steps[i].DeclaringType.Name + "." + steps[i].Name + " (" + e.GetType().Name + ")"; }
                }
            }
            catch (Exception e) { missing += " " + e.GetType().Name + ": " + e.Message; }
            return missing;
        }

        /// The methods of one row, and the names of what is not there.
        internal static string Steps(Type type, string[] row, List<MethodInfo> into)
        {
            string missing = "";
            for (int i = 1; i < row.Length; i++)
            {
                bool may = row[i][0] == '?';
                string name = may ? row[i].Substring(1) : row[i];
                MethodInfo m = type != null ? type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null) : null;
                if (m != null) into.Add(m);
                else if (!may) missing += " " + row[0] + "." + name;
            }
            return missing;
        }

        public void Uninstall()
        {
            _held = false;
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
        }

        // The prefix: false = the game's step is left out.
        internal static bool Goes() { return !_held; }
    }
}
