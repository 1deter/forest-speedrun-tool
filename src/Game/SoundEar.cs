using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Surf, ponds and the wind in the trees round the runner of a replay
    // (T-2815). They are not recorded (Data/SoundTrack.Wanted): the
    // watcher's own world makes them. But it does so round the player's
    // BODY, which stands at the run's start (IL and live, PC 2026-12-31,
    // tasks/notes/T-2815.md):
    //
    // - LinearEmitter (surf along a shore), AreaEmitter (rain on water) and
    //   TreeWindSfxManager look for the nearest shore, area and trees;
    // - an FMOD_StudioEventEmitter that starts by nearness (a pond, a yacht
    //   in the waves, songbirds) measures from its LocalPlayerTransform.
    //
    // Where those ask that transform for its place they get the replay
    // camera's while one is lent, and the body's own at any other time. The
    // transform itself is never touched.
    //
    // An emitter whose event the run records goes on by the body: the
    // recording plays that one (Game/SoundStage), and it would sound twice.
    //
    // Lent again every frame. Left alone for a few, the body's place counts.
    // ------------------------------------------------------------------
    public sealed class SoundEar
    {
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private const int LapseFrames = 5;
        private const string Emitter = "FMOD_StudioEventEmitter";

        private static bool _lent;
        private static int _lentIn;
        private static Vector3 _ear;
        private static Transform _body, _emittersBody;
        private static FieldInfo _path, _emittersBodyField;
        private static readonly Dictionary<object, bool> Ambient = new Dictionary<object, bool>();   // per emitter, while lent
        private static int _reads;

        private readonly ManualLogSource _log;
        private Harmony _harmony;

        public SoundEar(ManualLogSource log) { _log = log; }

        public void Install(string harmonyId)
        {
            _harmony = new Harmony(harmonyId + ".soundear");
            string missing = Each("LinearEmitter", "FromEar") + Each("AreaEmitter", "FromEar") + Each("TreeWindSfxManager", "FromEar") + Each(Emitter, "FromEarByPath");
            if (missing.Length > 0) _log.LogWarning("Replay sounds: water and wind stay by the watcher, not found:" + missing + ".");
        }

        // Each by itself: one that fails leaves the others.
        private string Each(string type, string how)
        {
            try
            {
                Type t = GameBridge.FindGameType(type);
                if (t == null) return " " + type;
                if (type == Emitter)
                {
                    _path = t.GetField("path", Any);
                    _emittersBodyField = t.GetField("LocalPlayerTransform", Any);
                    if (_path == null || _emittersBodyField == null) return " " + type + "'s path or LocalPlayerTransform";
                }
                int n = 0;
                MethodInfo[] all = t.GetMethods(Any);
                for (int i = 0; i < all.Length; i++)
                {
                    if (!AsksBody(all[i])) continue;
                    _reads = 0;
                    _harmony.Patch(all[i], null, null, new HarmonyMethod(typeof(SoundEar).GetMethod(how, BindingFlags.Static | BindingFlags.NonPublic)));
                    n += _reads;
                }
                return n > 0 ? "" : " " + type + "'s player place";
            }
            catch (Exception e) { return " " + type + " (" + e.GetType().Name + ": " + e.Message + ")"; }
        }

        // It names the player's transform, and asks some transform for its place.
        private static bool AsksBody(MethodInfo m)
        {
            if (m.IsAbstract || m.IsGenericMethodDefinition || m.GetMethodBody() == null) return false;
            bool body = false, place = false;
            foreach (KeyValuePair<OpCode, object> c in PatchProcessor.ReadMethodBody(m))
            {
                MemberInfo to = c.Value as MemberInfo;
                if (to == null || to.DeclaringType == null) continue;
                if (to.Name == "LocalPlayerTransform" || to.DeclaringType.Name == "LocalPlayer" && (to.Name == "Transform" || to.Name == "get_Transform")) body = true;
                else if (IsPlace(c.Value)) place = true;
            }
            return body && place;
        }

        private static bool IsPlace(object operand)
        {
            MethodInfo m = operand as MethodInfo;
            return m != null && m.Name == "get_position" && m.DeclaringType == typeof(Transform);
        }

        public void Uninstall()
        {
            Return();
            _body = _emittersBody = null;
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
        }

        /// Every frame of a replay, `camera` where it is heard from.
        public void Lend(Vector3 camera)
        {
            if (!_lent)
            {
                _body = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Transform") as Transform;
                _emittersBody = _emittersBodyField != null ? _emittersBodyField.GetValue(null) as Transform : null;
            }
            _ear = camera;
            _lentIn = Time.frameCount;
            _lent = true;
        }

        /// The game goes by the body again, from its next frame on.
        public void Return()
        {
            _lent = false;
            Ambient.Clear();
        }

        // --- the game's own moments --------------------------------------------------------

        private static bool IsBody(Transform t)
        {
            return (ReferenceEquals(t, _body) || ReferenceEquals(t, _emittersBody)) && Time.frameCount - _lentIn <= LapseFrames;
        }

        private static Vector3 PlaceOf(Transform t) { return _lent && IsBody(t) ? _ear : t.position; }

        private static Vector3 PlaceFor(Transform t, object emitter) { return _lent && IsBody(t) && IsAmbient(emitter) ? _ear : t.position; }

        private static bool IsAmbient(object emitter)
        {
            bool yes;
            if (Ambient.TryGetValue(emitter, out yes)) return yes;
            yes = SoundSet.WorldMakes(_path.GetValue(emitter) as string);
            Ambient[emitter] = yes;
            return yes;
        }

        private static IEnumerable<CodeInstruction> FromEar(IEnumerable<CodeInstruction> instructions) { return Swapped(instructions, false); }

        private static IEnumerable<CodeInstruction> FromEarByPath(IEnumerable<CodeInstruction> instructions, MethodBase original) { return Swapped(instructions, !original.IsStatic); }

        // Every place asked for in the method: which transform it was is seen as it runs.
        private static IEnumerable<CodeInstruction> Swapped(IEnumerable<CodeInstruction> instructions, bool byPath)
        {
            MethodInfo ours = typeof(SoundEar).GetMethod(byPath ? "PlaceFor" : "PlaceOf", BindingFlags.Static | BindingFlags.NonPublic);
            List<CodeInstruction> list = new List<CodeInstruction>();
            foreach (CodeInstruction c in instructions)
            {
                if (!IsPlace(c.operand)) { list.Add(c); continue; }
                _reads++;
                CodeInstruction call = new CodeInstruction(OpCodes.Call, ours);
                CodeInstruction first = byPath ? new CodeInstruction(OpCodes.Ldarg_0) : call;
                first.labels.AddRange(c.labels);
                first.blocks.AddRange(c.blocks);
                list.Add(first);
                if (byPath) list.Add(call);
            }
            return list;
        }
    }
}
