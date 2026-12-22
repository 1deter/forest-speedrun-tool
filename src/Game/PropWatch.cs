using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The lit bombs and the explosions of a timed run, for the replay
    // (T-1190; Data/PropTrack). Read-only: it notes that a fuse started or
    // a blast began and reads where the bomb is; it changes nothing.
    //
    // WHAT (IL, game-notes *Bombs as a replay sees them*): Bomb.Start
    // starts every fuse, whoever threw or tripped the bomb. Bomb.Explode
    // frees the object in its `Explosion` field to the scene's root and
    // switches it on. Explode.Start is every blast, the worm's too, which
    // has no Bomb.
    //
    // A bomb is known from its fuse on whether a run is going or not (a
    // bomb lit just before the start still flies in it): that is one list
    // entry a throw. Places are read only while a run records.
    // ------------------------------------------------------------------
    public static class PropWatch
    {
        private struct Lit
        {
            public Component Bomb;
            public Transform Moves;   // what the physics moves: the nearest object with a Rigidbody
            public string Kind;
            public int Key;
        }

        private struct Blast
        {
            public string Kind;
            public Vector3 P;
            public int Key;
        }

        /// Set while a timed run records.
        public static bool Recording;
        public static string Status = "not installed";

        private const int MaxLit = 64;
        private const int MaxPending = 64;

        private static readonly List<Lit> Bombs = new List<Lit>();
        private static readonly List<Blast> Pending = new List<Blast>();
        private static readonly HashSet<int> Known = new HashSet<int>();   // explosion objects a Bomb has already told of
        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static FieldInfo _explosion;

        public static void Install(ManualLogSource log, string harmonyId)
        {
            _log = log;
            try
            {
                const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                Type bomb = GameBridge.FindGameType("Bomb");
                Type explode = GameBridge.FindGameType("Explode");
                MethodInfo fuse = bomb != null ? bomb.GetMethod("Start", inst, null, Type.EmptyTypes, null) : null;
                MethodInfo blast = bomb != null ? bomb.GetMethod("Explode", inst, null, Type.EmptyTypes, null) : null;
                MethodInfo any = explode != null ? explode.GetMethod("Start", inst, null, Type.EmptyTypes, null) : null;
                if (bomb != null) _explosion = bomb.GetField("Explosion", inst);
                _harmony = new Harmony(harmonyId + ".propwatch");
                Patch(fuse, "FusePrefix");
                Patch(blast, "BlastPrefix");
                Patch(any, "ExplodePrefix");
                Status = fuse != null && blast != null && any != null && _explosion != null
                    ? "watching bombs and explosions"
                    : "not everything found (Bomb.Start " + (fuse != null) + ", Bomb.Explode " + (blast != null) +
                      ", Bomb.Explosion " + (_explosion != null) + ", Explode.Start " + (any != null) + ")";
            }
            catch (Exception e) { Status = "error: " + e.Message; }
            if (log != null) log.LogInfo("Replay props: " + Status + ".");
        }

        private static void Patch(MethodInfo target, string prefix)
        {
            if (target != null)
                _harmony.Patch(target, new HarmonyMethod(typeof(PropWatch).GetMethod(prefix, BindingFlags.Static | BindingFlags.NonPublic)));
        }

        public static void Uninstall()
        {
            Recording = false;
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            Bombs.Clear();
            Pending.Clear();
            Known.Clear();
        }

        /// A run began or ended: no blast carries over. The lit bombs do.
        public static void Reset()
        {
            Pending.Clear();
            Known.Clear();
        }

        /// RunRecorder.PropSource: the blasts since the last frame, then
        /// where each lit bomb is.
        public static void Read(RunRecorder run, float t, bool full)
        {
            if (Pending.Count == 0 && Bombs.Count == 0) return;
            try { ReadInto(run, t); }
            catch (Exception e)
            {
                // Dropped, not tried again each frame: the actors are read after this.
                if (_log != null) _log.LogWarning("Replay props: reading failed, " + Bombs.Count + " bomb(s) dropped from the recording: " + e.GetType().Name + ": " + e.Message);
                Pending.Clear();
                Bombs.Clear();
            }
        }

        private static void ReadInto(RunRecorder run, float t)
        {
            PropSet set = run.Props();
            if (set == null) return;
            // A bomb is read before its blast ends it: one thrown at the
            // feet with no fuse left has a place too.
            for (int i = Bombs.Count - 1; i >= 0; i--)
            {
                Lit b = Bombs[i];
                if (b.Bomb == null || b.Moves == null)
                {
                    Bombs.RemoveAt(i);
                    if (!IsPending(b.Key)) set.Leave(t, b.Key, PropTrack.Gone);
                    continue;
                }
                Quaternion q = b.Moves.rotation;
                set.Read(t, b.Key, b.Kind, b.Moves.position, new Turn(q.x, q.y, q.z, q.w));
            }
            for (int i = 0; i < Pending.Count; i++)
            {
                Blast b = Pending[i];
                set.Blast(t, b.Kind, b.P, b.Key);
                if (b.Key != 0) Forget(b.Key);
            }
            Pending.Clear();
        }

        private static bool IsPending(int key)
        {
            for (int i = 0; i < Pending.Count; i++) if (Pending[i].Key == key) return true;
            return false;
        }

        private static void Forget(int key)
        {
            for (int i = Bombs.Count - 1; i >= 0; i--) if (Bombs[i].Key == key) Bombs.RemoveAt(i);
        }

        // --- the patches: read-only, never throw into the game ---------------------

        private static void FusePrefix(object __instance)
        {
            try
            {
                Component bomb = __instance as Component;
                if (bomb == null) return;
                for (int i = Bombs.Count - 1; i >= 0; i--) if (Bombs[i].Bomb == null && !Recording) Bombs.RemoveAt(i);
                if (Bombs.Count >= MaxLit) return;
                Lit b;
                b.Bomb = bomb;
                Rigidbody body = bomb.GetComponentInParent<Rigidbody>();
                b.Moves = body != null ? body.transform : bomb.transform;
                b.Kind = PropSet.KindOf(b.Moves.name);
                b.Key = bomb.GetInstanceID();
                Bombs.Add(b);
            }
            catch (Exception) { }
        }

        private static void BlastPrefix(object __instance)
        {
            try
            {
                Component bomb = __instance as Component;
                if (bomb == null) return;
                int key = bomb.GetInstanceID();
                if (!Recording) { Forget(key); return; }
                if (Pending.Count >= MaxPending || IsPending(key)) return;
                GameObject shown = _explosion != null ? _explosion.GetValue(bomb) as GameObject : null;
                Blast b;
                b.Key = key;
                b.Kind = PropSet.KindOf(bomb.name);
                for (int i = 0; i < Bombs.Count; i++) if (Bombs[i].Key == key) b.Kind = Bombs[i].Kind;
                b.P = shown != null ? shown.transform.position : bomb.transform.position;
                if (shown != null) Known.Add(shown.GetInstanceID());
                Pending.Add(b);
            }
            catch (Exception) { }
        }

        private static void ExplodePrefix(object __instance)
        {
            if (!Recording || Pending.Count >= MaxPending) return;
            try
            {
                Component c = __instance as Component;
                if (c == null || Known.Contains(c.gameObject.GetInstanceID()) || Known.Contains(c.transform.root.gameObject.GetInstanceID())) return;
                Blast b;
                b.Key = 0;
                b.Kind = PropSet.KindOf(c.name);
                b.P = c.transform.position;
                Pending.Add(b);
            }
            catch (Exception) { }
        }
    }
}
