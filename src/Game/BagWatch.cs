using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What the game's own inventory screen showed in a timed run (T-1291;
    // Data/BagTrack, Game/BagTree). Read-only, and only while it is open:
    // which of its parts are drawn, in which materials, and where the ones
    // are that move or were made on the mat (the game drops those at random
    // places, so they cannot be worked out later).
    //
    // COST: a few hundred parts. All of them once as it opens, then PerFrame
    // a frame in turn, and the ones that just changed or are under the
    // cursor (Game/MenuWatch) in every frame. New ones are looked for four
    // times a second.
    // ------------------------------------------------------------------
    public static class BagWatch
    {
        private sealed class Part
        {
            public Renderer R;
            public int Key;             // R's id, kept: a destroyed one may not answer
            public Transform At;
            public uint Path;
            public bool Several;        // more than one material
            public BagPart Track;       // this run's
            public Material Mat;        // the first one when it was last read
            public string Mats;         // as the run has it; null = not read in this run
            public Vector3 P;
            public Quaternion Q;
            public float Rested;        // when it was last read at P
            public float Hot;           // read in every frame until then
            public float NextPose;
        }

        private const int PerFrame = 64;
        private const float ScanEvery = 0.25f, HotFor = 0.4f, PoseEvery = 0.1f;

        private static ManualLogSource _log;
        private static readonly List<Part> Parts = new List<Part>();
        private static readonly Dictionary<int, Part> Known = new Dictionary<int, Part>();
        private static readonly Dictionary<int, string> Names = new Dictionary<int, string>();   // a material's id -> its number in this run
        private static readonly List<Renderer> Found = new List<Renderer>();
        private static readonly StringBuilder Sb = new StringBuilder();
        private static GameObject _bag;
        private static BagTrack _set;
        private static Behaviour _over;
        private static int _turn, _count;
        private static float _nextScan;
        private static bool _open, _gone;
        private static BagTrack _offFor;   // the run whose reading failed or is full; the next one is tried again (T-1365)

        public static void Install(ManualLogSource log) { _log = log; }

        public static void Uninstall()
        {
            Parts.Clear();
            Known.Clear();
            Names.Clear();
            _bag = null;
            _set = null;
            _over = null;
            _open = false;
        }

        /// RunRecorder.PropSource, at the end of the frame, after MenuWatch.
        public static void Read(RunRecorder run, float t, bool full)
        {
            if (!MenuWatch.BagOpen) { _open = false; return; }
            BagTrack set = run.Bag();
            if (set == null || ReferenceEquals(set, _offFor)) return;
            try { ReadInto(set, t); }
            catch (Exception e)
            {
                _offFor = set;   // not tried again each frame
                if (_log != null) _log.LogWarning("Replay inventory: off for this run, a reading failed: " + e.GetType().Name + ": " + e.Message);
            }
        }

        private static void ReadInto(BagTrack set, float t)
        {
            GameObject bag = BagTree.Bag(MenuWatch.Inventory);
            if (bag == null || !bag.activeInHierarchy) return;
            if (!ReferenceEquals(set, _set))
            {
                _set = set;
                _open = false;
                Names.Clear();
                for (int i = 0; i < Parts.Count; i++)
                {
                    Part p = Parts[i];
                    p.Track = null;
                    p.Mats = null;
                    p.Mat = null;
                    p.Hot = p.NextPose = p.Rested = 0f;
                }
            }
            bool opened = !_open;
            _open = true;
            if (!ReferenceEquals(bag, _bag)) First(bag, t);
            if (opened || t >= _nextScan) Scan(t);
            if (opened)
            {
                for (int i = 0; i < Parts.Count; i++) ReadPart(Parts[i], t);
                _over = MenuWatch.Over;
                return;
            }
            Behaviour over = MenuWatch.Over;
            if (!ReferenceEquals(over, _over))
            {
                Heat(_over, t);
                Heat(over, t);
                _over = over;
            }
            int n = Parts.Count;
            for (int i = 0; i < n; i++) if (Parts[i].Hot >= t) ReadPart(Parts[i], t);
            for (int i = 0; i < PerFrame && i < n; i++)
            {
                if (_turn >= n) _turn = 0;
                Part p = Parts[_turn++];
                if (p.Hot < t) ReadPart(p, t);
            }
        }

        // The item the cursor came to or left: its parts change now.
        private static void Heat(Behaviour view, float t)
        {
            if (view == null) return;
            Transform top = view.transform;
            for (int i = 0; i < Parts.Count; i++)
                if (Parts[i].R != null && Parts[i].R.transform.IsChildOf(top)) Parts[i].Hot = t + HotFor;
        }

        // The first time this inventory is seen: every part with its number.
        private static void First(GameObject bag, float t)
        {
            for (int i = 0; i < Parts.Count; i++) if (Parts[i].Track != null) _set.Look(t, Parts[i].Track, "");   // a level load: those are gone
            _bag = bag;
            Parts.Clear();
            Known.Clear();
            List<Renderer> parts = new List<Renderer>();
            List<uint> paths = new List<uint>();
            BagTree.Walk(bag.transform, parts, paths);
            for (int i = 0; i < parts.Count; i++) Take(parts[i], paths[i]);
            _count = -1;
        }

        private static void Take(Renderer r, uint path)
        {
            Part p = new Part();
            p.R = r;
            p.Key = r.GetInstanceID();
            p.At = BagTree.Carrier(r);
            p.Path = path;
            p.Several = r.sharedMaterials.Length > 1;
            p.P = p.At.position;
            p.Q = p.At.rotation;
            Parts.Add(p);
            Known[p.Key] = p;
        }

        // What was made since: a second stick on the mat, a feather on a club, what lies in a tray.
        private static void Scan(float t)
        {
            _nextScan = t + ScanEvery;
            _bag.GetComponentsInChildren(true, Found);
            if (Found.Count == _count && !_gone) { Found.Clear(); return; }
            _count = Found.Count;
            _gone = false;
            for (int i = 0; i < Found.Count; i++)
            {
                if (Known.ContainsKey(Found[i].GetInstanceID()) || Found[i] is ParticleSystemRenderer) continue;
                Take(Found[i], 0u);
                Parts[Parts.Count - 1].Hot = t + HotFor;
            }
            Found.Clear();
            for (int i = Parts.Count - 1; i >= 0; i--)
            {
                Part p = Parts[i];
                if (p.R != null && p.At != null) continue;
                if (p.Track != null) _set.Look(t, p.Track, "");
                Known.Remove(p.Key);
                Parts.RemoveAt(i);
            }
        }

        private static void ReadPart(Part p, float t)
        {
            if (p.R == null || p.At == null) { _gone = true; return; }
            bool on = p.R.enabled && p.R.gameObject.activeInHierarchy;
            if (!on)
            {
                if (p.Track != null && p.Mats != "") { _set.Look(t, p.Track, ""); p.Hot = t + HotFor; }
                p.Mats = "";
                p.Mat = null;
                return;
            }
            bool first = p.Track == null;
            if (first)
            {
                p.Track = _set.Add(p.Path, BagTree.MeshName(BagTree.MeshOf(p.R)));
                if (p.Track == null)   // the run holds no more
                {
                    _offFor = _set;
                    if (_log != null) _log.LogWarning("Replay inventory: off for this run, it holds " + BagTrack.MaxParts + " parts.");
                    return;
                }
            }
            Material m = p.R.sharedMaterial;
            if (!ReferenceEquals(m, p.Mat) || string.IsNullOrEmpty(p.Mats))
            {
                p.Mat = m;
                p.Mats = MatsOf(p, m);
                _set.Look(t, p.Track, p.Mats);
                p.Hot = t + HotFor;
            }
            Vector3 at = p.At.position;
            Quaternion q = p.At.rotation;
            bool moved = (at - p.P).sqrMagnitude > 0.001f * 0.001f || Mathf.Abs(Quaternion.Dot(q, p.Q)) < 0.99999f;
            if (first && p.Path == 0u) { Place(p, t, t, at, q); return; }   // made: nobody else knows where it lies
            if (!moved) { p.Rested = t; return; }
            p.Hot = t + HotFor;
            if (t < p.NextPose) return;
            // One of the game's own that moves for the first time: from where it belongs.
            if (p.Track.Poses.Count == 0) Place(p, p.Rested, p.Rested, p.P, p.Q);
            Place(p, t, p.Rested, at, q);
        }

        private static void Place(Part p, float t, float was, Vector3 at, Quaternion q)
        {
            Transform root = _bag.transform;
            Quaternion turned = Quaternion.Inverse(root.rotation) * q;
            _set.Place(t, was, p.Track, root.InverseTransformPoint(at), new Turn(turned.x, turned.y, turned.z, turned.w), p.At.lossyScale);
            p.P = at;
            p.Q = q;
            p.Rested = t;
            p.NextPose = t + PoseEvery;
        }

        private static string MatsOf(Part p, Material first)
        {
            if (!p.Several) return Number(first);
            Material[] all = p.R.sharedMaterials;
            Sb.Length = 0;
            for (int i = 0; i < all.Length; i++) Sb.Append(i > 0 ? "," : "").Append(Number(all[i]));
            return Sb.ToString();
        }

        private static string Number(Material m)
        {
            int id = m != null ? m.GetInstanceID() : 0;
            string n;
            if (!Names.TryGetValue(id, out n))
                Names[id] = n = _set.Name(m != null ? ActorSet.CleanName(m.name) : "").ToString(CultureInfo.InvariantCulture);
            return n;
        }
    }
}
