using System;
using System.Collections.Generic;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The loose stones and sticks on the ground, for the replay
    // (Data/LooseSet, T-2612). Read-only.
    //
    // The game lays them round the player's body as he goes, elsewhere each
    // time (game-notes, *The ground sticks and small rocks are random per
    // spawn*), so a replay had the watcher's or none. All of them, and the
    // looks they get near and far, are objects right under two pools:
    // Pooling/Pool_Greebles and Pooling/Pool_PickUps. An object is used again
    // and again: it is on where a stone lies, and off or elsewhere later.
    //
    // Some of each pool's objects are looked at a reading (is one new?), and
    // some of the stones known (is it on, where?). No search of the scene:
    // the pool's root is looked for by its name, seconds apart.
    // ------------------------------------------------------------------
    public static class LooseWatch
    {
        private const string Root = "/Pooling";
        private static readonly string[] PoolNames = { "Pool_Greebles", "Pool_PickUps" };

        private const int WalkATick = 60, NewATick = 6, Effort = 90, BeginATick = 8;
        private const float FindEvery = 3f, FirstRound = 15f;
        public const float Reach = 40f;               // of the runner; a stone further off is a few pixels
        private const float SamePlace = 0.0025f;      // squared
        private const float SwapPlace = 0.0225f, SwapWithin = 3f;   // squared; the near look in place of the far one

        /// One object of a pool that is a loose stone or stick, and what draws it.
        public sealed class Item
        {
            public GameObject Go;
            public Transform At;
            public MeshRenderer[] R;
            public MeshFilter[] F;
            // This run's:
            internal int[] Open;                      // per renderer its number in the run; -1: not there
            internal Vector3 P;                       // where it lay as they were begun
            internal float Ended = -1f;               // when it was last found gone from P
            internal bool Off;                        // its object was off as it was last looked at
        }

        /// Set while a timed run records.
        public static bool Recording;

        /// Every one met so far, of the world as it stands. One can be destroyed (Go is null then).
        public static readonly List<Item> Items = new List<Item>();

        private static readonly HashSet<int> Seen = new HashSet<int>();
        private static readonly Transform[] Pools = new Transform[2];
        private static ManualLogSource _log;
        private static PlayerRef _player;
        private static Type _board;
        private static float _findNext;
        private static int _pool, _child, _at;
        private static int _known;                    // 0: the pools are gone through once, 1: so is what was found, 2: both done in this run
        private static bool _failed, _full, _warm;

        public static void Install(ManualLogSource log, PlayerRef player)
        {
            _log = log;
            _player = player;
            log.LogInfo("Replay stones: the loose stones and sticks near the runner go into the run.");
        }

        /// Another run: nothing of the last one's carries over; what is known of the pools does.
        public static void Reset()
        {
            for (int i = 0; i < Items.Count; i++) Forget(Items[i]);
            _known = 0;
            _pool = _child = _at = 0;
            _failed = _full = false;
        }

        private static void Forget(Item one)
        {
            for (int k = 0; k < one.Open.Length; k++) one.Open[k] = -1;
            one.Ended = -1f;
            one.Off = false;
        }

        // --- which objects ---------------------------------------------------------------

        private static bool Found()
        {
            if (Pools[0] != null && Pools[1] != null) return true;
            if (Time.unscaledTime < _findNext && _findNext - Time.unscaledTime <= FindEvery) return Pools[0] != null || Pools[1] != null;
            _findNext = Time.unscaledTime + FindEvery;
            GameObject root = GameObject.Find(Root);
            if (root == null) return false;
            for (int i = 0; i < Pools.Length; i++) if (Pools[i] == null) Pools[i] = root.transform.Find(PoolNames[i]);
            return Pools[0] != null || Pools[1] != null;
        }

        /// Looks at the next `count` of the pools' objects for ones not known yet, `most` new ones at the most.
        /// True as it comes round to the first again.
        public static bool Look(int count, int most)
        {
            if (!Found()) return false;
            for (int n = 0; n < count; n++)
            {
                Transform pool = Pools[_pool];
                if (pool == null || _child >= pool.childCount)
                {
                    _child = 0;
                    if (++_pool < Pools.Length) continue;
                    _pool = 0;
                    return true;
                }
                Transform c = pool.GetChild(_child++);
                if (!Seen.Add(c.GetInstanceID()) || !LooseSet.IsLoose(c.name)) continue;
                Add(c);
                if (--most <= 0) return false;
            }
            return false;
        }

        /// All of them at once: for a replay's start, not for a run.
        public static void LookAll()
        {
            _findNext = 0f;
            _pool = _child = 0;
            for (int n = 0; n < 200 && !Look(500, int.MaxValue) && (Pools[0] != null || Pools[1] != null); n++) { }
        }

        private static void Add(Transform c)
        {
            if (_board == null) _board = GameBridge.FindGameType("SheenBillboard");
            Item one = new Item();
            one.Go = c.gameObject;
            one.At = c;
            MeshRenderer[] all = c.GetComponentsInChildren<MeshRenderer>(true);
            int n = 0;
            // The picture at its key is no part of it: Game/PromptWatch has those.
            for (int i = 0; i < all.Length; i++) if ((_board == null || all[i].GetComponent(_board) == null) && all[i].GetComponent<MeshFilter>() != null) all[n++] = all[i];
            Array.Resize(ref all, n);
            one.R = all;
            one.F = new MeshFilter[n];
            one.Open = new int[n];
            for (int i = 0; i < n; i++) { one.F[i] = all[i].GetComponent<MeshFilter>(); one.Open[i] = -1; }
            if (n > 0) Items.Add(one);
        }

        /// Takes one out whose object is gone for good.
        public static void Drop(int at)
        {
            Items[at] = Items[Items.Count - 1];
            Items.RemoveAt(Items.Count - 1);
        }

        // --- a run ----------------------------------------------------------------------------

        /// Each frame while none runs: the pools are known before one starts.
        public static void Prepare()
        {
            if (_failed || _player == null || !_player.Found || PlayerRef.AtTitleScreen) return;
            try
            {
                // Its first use compiles it: not in a run.
                if (!_warm) { _warm = true; SceneWatch.Compile(new[] { typeof(LooseWatch), typeof(LooseSet), typeof(KeyList<LooseThing>), typeof(KeyList<LooseEnd>) }); return; }
                Look(WalkATick / 4, 2);
                if (Items.Count == 0) return;
                if (++_at >= Items.Count) _at = 0;
                if (Items[_at].Go == null) Drop(_at);
            }
            catch (Exception e) { Fail(e); }
        }

        /// RunRecorder.PropSource.
        public static void Read(RunRecorder run, float t, bool full)
        {
            if (!full || !Recording || _failed || _player == null || !_player.Found || PlayerRef.AtTitleScreen) return;
            Began();
            try
            {
                SceneSet set = run.Scene();
                if (set == null) return;
                if (Look(WalkATick, NewATick) && _known == 0) { _known = 1; _at = 0; }
                if (t > FirstRound) _known = 2;
                Check(set, t);
            }
            catch (Exception e) { Fail(e); }
            Ended();
        }

        private static void Fail(Exception e)
        {
            _failed = true;
            if (_log != null) _log.LogWarning("Replay stones: no more of them are recorded, " + e.GetType().Name + ": " + e.Message);
        }

        private static void Check(SceneSet set, float t)
        {
            Vector3 me = _player.Transform.position;
            int left = Effort, begins = BeginATick;
            for (int n = Items.Count; n > 0 && left > 0 && begins > 0; n--)
            {
                if (_at >= Items.Count)
                {
                    _at = 0;
                    if (_known == 1) _known = 2;
                }
                if (Items.Count == 0) return;
                Item one = Items[_at];
                left--;
                if (one.Go == null)
                {
                    Close(set, one, t);
                    Drop(_at);
                    continue;
                }
                _at++;
                bool on = one.Go.activeInHierarchy;
                if (!on && one.Off) continue;
                one.Off = !on;
                left -= 2;
                Vector3 p = one.At.position;
                if (!on || (p - one.P).sqrMagnitude > SamePlace) Close(set, one, t);
                if (on) Draw(set, one, p, (p - me).sqrMagnitude <= Reach * Reach, t, ref begins);
            }
        }

        // It lies at `p`: what of it is drawn is in the run from now on, what is not any more ends.
        private static void Draw(SceneSet set, Item one, Vector3 p, bool near, float t, ref int begins)
        {
            for (int k = 0; k < one.R.Length; k++)
            {
                MeshRenderer r = one.R[k];
                bool seen = r != null && r.enabled && r.gameObject.activeInHierarchy;
                if (one.Open[k] >= 0)
                {
                    if (!seen) { set.Loose.End(one.Open[k], t); one.Open[k] = -1; one.Ended = t; }
                    continue;
                }
                Mesh mesh = seen && near && one.F[k] != null ? one.F[k].sharedMesh : null;
                if (mesh == null) continue;
                if (set.Loose.Full) { if (!_full && _log != null) _log.LogWarning("Replay stones: the run holds no more of them, from " + t.ToString("0") + " s on."); _full = true; return; }
                begins--;
                float since = Since(set, one, p, t);
                Quaternion q = r.transform.rotation;
                one.P = p;
                one.Ended = -1f;
                one.Open[k] = set.Loose.Begin(SceneWatch.MeshOfRun(set, mesh), SceneWatch.LookOfRun(set, r), since, r.transform.position, new Turn(q.x, q.y, q.z, q.w), r.transform.lossyScale);
            }
        }

        // When it came: as the other look of the same stone went, else with the run in the first round through all of them.
        private static float Since(SceneSet set, Item of, Vector3 p, float t)
        {
            float since = _known < 2 ? 0f : t, gone = of.Ended >= 0f && t - of.Ended <= SwapWithin && (of.P - p).sqrMagnitude <= SwapPlace ? of.Ended : -1f;
            for (int i = 0; i < Items.Count; i++)
            {
                Item one = Items[i];
                if (ReferenceEquals(one, of) || (one.P - p).sqrMagnitude > SwapPlace) continue;
                if (one.Go == null || !one.Go.activeInHierarchy) Close(set, one, t);
                if (one.Ended >= 0f && t - one.Ended <= SwapWithin) gone = Mathf.Max(gone, one.Ended);
            }
            return gone >= 0f ? gone : since;
        }

        private static void Close(SceneSet set, Item one, float t)
        {
            for (int k = 0; k < one.Open.Length; k++)
            {
                if (one.Open[k] < 0) continue;
                set.Loose.End(one.Open[k], t);
                one.Open[k] = -1;
                one.Ended = t;
            }
        }

        // --- what it costs, for the test ------------------------------------------------------
#if DEV
        private static readonly System.Diagnostics.Stopwatch Watch = new System.Diagnostics.Stopwatch();
        private static double _spent, _worst;
        private static int _readings, _over;

        /// Since the last time it was asked.
        public static string Spent()
        {
            string said = Items.Count + " stones, " + Seen.Count + " in the pools; " + _readings + " readings, " + (_spent / Math.Max(1, _readings)).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) +
                          " ms each, worst " + _worst.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " ms, " + _over + " over 0.5 ms";
            _spent = _worst = 0;
            _readings = _over = 0;
            return said;
        }
#endif

        [System.Diagnostics.Conditional("DEV")]
        private static void Began()
        {
#if DEV
            Watch.Reset();
            Watch.Start();
#endif
        }

        [System.Diagnostics.Conditional("DEV")]
        private static void Ended()
        {
#if DEV
            double ms = Watch.Elapsed.TotalMilliseconds;
            _spent += ms;
            _worst = Math.Max(_worst, ms);
            _readings++;
            if (ms > 0.5) _over++;
#endif
        }
    }
}
