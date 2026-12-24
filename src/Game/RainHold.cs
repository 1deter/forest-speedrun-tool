using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The watcher's rain collectors during a replay (I-1190): a replay's
    // rain is the game's own (SkyStage), and a collector that sees rain
    // switches itself on and adds water every frame until it stops. That
    // water is in the save.
    //
    // Both of its steps (IL: RainCheck, once a minute from the game's work
    // scheduler, and its frame method) are skipped while the replay's sky is
    // up. Nothing of it is written, so nothing has to be put back and a save
    // made meanwhile holds what it held; the next check after the replay
    // makes up for the time since the last one. The water a run's own
    // collectors show is drawn by PartStage.
    //
    // The scheduler runs some of its work on a thread of its own: the
    // prefix reads one field and calls nothing.
    // ------------------------------------------------------------------
    public sealed class RainHold
    {
        public const string Collector = "RainCollector";   // the game's type
        private const string Check = "RainCheck";
        private static readonly string[] Frame = { "Update", "LateUpdate", "FixedUpdate" };
        private static volatile bool _held;

        private Harmony _harmony;

        /// The watcher's collectors stand still, or go on.
        public static bool Held
        {
            get { return _held; }
            set { _held = value; }
        }

        /// What was not found, "" when both steps are held.
        public string Install(string harmonyId, Type collector)
        {
            List<MethodInfo> steps = new List<MethodInfo>();
            string missing = Steps(collector, steps);
            try
            {
                _harmony = new Harmony(harmonyId + ".rainhold");
                HarmonyMethod goes = new HarmonyMethod(typeof(RainHold).GetMethod("Goes", BindingFlags.Static | BindingFlags.NonPublic));
                for (int i = 0; i < steps.Count; i++) _harmony.Patch(steps[i], goes);
            }
            catch (Exception e) { missing += " " + e.GetType().Name + ": " + e.Message; }
            return missing;
        }

        /// Its check and its frame method, and the names of what is not there.
        internal static string Steps(Type collector, List<MethodInfo> into)
        {
            string missing = Add(collector, Check, into) ? "" : " " + Check;
            bool frame = false;
            for (int i = 0; i < Frame.Length; i++) frame |= Add(collector, Frame[i], into);
            return frame ? missing : missing + " Update";
        }

        private static bool Add(Type t, string name, List<MethodInfo> into)
        {
            MethodInfo m = t != null ? t.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null) : null;
            if (m != null) into.Add(m);
            return m != null;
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
