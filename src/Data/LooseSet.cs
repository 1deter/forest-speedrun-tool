using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// A loose stone or stick on the ground as the run drew it: a mesh and a look of its SceneSet, at one place.
    public struct LooseThing
    {
        public int Mesh, Look;
        public float From;
        public Vector3 P, S;
        public Turn R;
    }

    public struct LooseEnd
    {
        public int Id;
        public float T;
    }

    // ------------------------------------------------------------------
    // The loose stones and sticks near the runner (T-2612). The game rolls
    // them anew round the player's body wherever he goes (game-notes, *The
    // ground sticks and small rocks are random per spawn*), so nothing but
    // the run knows where they lay.
    //
    // They never move: one that lies elsewhere is another one. So each is one
    // line, and one more once it is gone:
    //   ns|<id>|<mesh>|<look>|<t>|<x>|<y>|<z>|<n>|<a>|<b>|<c>|<s>[+<sy>+<sz>]
    //   nx|<id>|<t>
    // Mesh and look are the numbers of the nm and nl lines, the turn is
    // written as in nk (Data/SceneSet).
    // ------------------------------------------------------------------
    public sealed class LooseSet
    {
        // A safety stop: three hours on foot are a quarter of it.
        public const int MaxThings = 100000;

        public readonly KeyList<LooseThing> Things = new KeyList<LooseThing>();
        public readonly KeyList<LooseEnd> Ends = new KeyList<LooseEnd>();

        public bool Empty { get { return Things.Count == 0; } }
        public bool Full { get { return Things.Count >= MaxThings; } }

        /// Of the game's pools (Pool_Greebles, Pool_PickUps), by the name of the object in it.
        public static bool IsLoose(string name)
        {
            return name.StartsWith("Rock", StringComparison.Ordinal) && (name.Length == 4 || name[4] == '_' || name[4] == '(') ||
                   name.StartsWith("SmallRock", StringComparison.Ordinal) || name.StartsWith("Stick_", StringComparison.Ordinal);
        }

        /// -1 when the run holds no more.
        public int Begin(int mesh, int look, float t, Vector3 p, Turn r, Vector3 s)
        {
            if (mesh < 0 || look < 0 || Things.Count >= MaxThings) return -1;
            LooseThing n;
            n.Mesh = mesh;
            n.Look = look;
            n.From = ActorSet.KeyTime(t);
            n.P = p;
            n.R = r;
            n.S = s;
            Things.Add(n);
            return Things.Count - 1;
        }

        public void End(int id, float t)
        {
            LooseEnd e;
            e.Id = id;
            e.T = ActorSet.KeyTime(t);
            Ends.Add(e);
        }

        /// A line of the kinds above, split.
        internal void Parse(string[] p, int meshes, int looks)
        {
            int id;
            if (p.Length < 3 || !SceneSet.I(p[1], out id) || id < 0) return;
            if (p[0] == "nx")
            {
                LooseEnd e;
                e.Id = id;
                if (id < Things.Count && Ends.Count < MaxThings && SceneSet.F(p[2], out e.T)) Ends.Add(e);
                return;
            }
            LooseThing n;
            if (p.Length < 13 || id != Things.Count || id >= MaxThings || !SceneSet.I(p[2], out n.Mesh) || !SceneSet.I(p[3], out n.Look) || !SceneSet.F(p[4], out n.From)) return;
            if (n.Mesh < 0 || n.Mesh >= meshes || n.Look < 0 || n.Look >= looks) return;
            if (!SceneSet.V(p, 5, out n.P) || !SceneSet.Three(p, 8, out n.R) || !SceneSet.Scale(p[12], out n.S)) return;
            Things.Add(n);
        }
    }

    /// Which of them lie there at a moment of the replay, told as what came and what went since the last one.
    public sealed class LoosePlay
    {
        private readonly float[] _from, _until;
        private readonly int[] _order;               // by when they came
        private readonly List<int> _now = new List<int>();
        private int _next;
        private float _t = float.MinValue;

        public LoosePlay(LooseSet of)
        {
            int n = of.Things.Count;
            _from = new float[n];
            _until = new float[n];
            _order = new int[n];
            for (int i = 0; i < n; i++)
            {
                _order[i] = i;
                _from[i] = of.Things[i].From;
                _until[i] = float.MaxValue;
            }
            for (int i = 0; i < of.Ends.Count; i++) _until[of.Ends[i].Id] = Math.Min(_until[of.Ends[i].Id], of.Ends[i].T);
            float[] by = (float[])_from.Clone();
            Array.Sort(by, _order);
        }

        public void At(float t, List<int> came, List<int> went)
        {
            came.Clear();
            went.Clear();
            for (int i = _now.Count - 1; i >= 0; i--)
            {
                int id = _now[i];
                if (_from[id] <= t && t < _until[id]) continue;
                went.Add(id);
                _now[i] = _now[_now.Count - 1];
                _now.RemoveAt(_now.Count - 1);
            }
            // Back in time: from the start again, but for those that are still there.
            float over = _t;
            if (t < _t) { _next = 0; over = float.MinValue; }
            _t = t;
            for (; _next < _order.Length && _from[_order[_next]] <= t; _next++)
            {
                int id = _order[_next];
                if (t >= _until[id] || over == float.MinValue && _now.Contains(id)) continue;
                _now.Add(id);
                came.Add(id);
            }
        }
    }
}
