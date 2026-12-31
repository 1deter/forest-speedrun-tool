using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// One thing of the world that changed in a run: what it is, where it
    /// stands, and its state from T on. Kind, Name and place say which thing.
    public struct WorldMark
    {
        /// Something lying around, taken. Name = the item's id.
        public const string Pickup = "pickup";
        /// The Name of a piece of clothing lying around, which has no item id.
        public const string Clothing = "clothing";
        /// A bush, fern or sapling, cut. Name = its scene path.
        public const string Bush = "bush";

        /// A tree, chopped or felled. Name = the game's tree id; its state is
        /// TreeLook's.
        public const string Tree = "tree";

        /// A plant that burns. Name = as a bush's or a tree's; its state is BurnState's.
        public const string Burn = "burn";

        /// One flame on a plant. Name = its prefab; "lit" until "gone".
        public const string Flame = "flame";

        /// The state of a thing that is not there any more.
        public const string Gone = "gone";
        public const string Lit = "lit";

        /// The state of a taken pickup that is one part of a bigger thing (a berry of a bush: they share id and
        /// place): "gone Twinberries_01". A thing of its own has a clone's name or no parent, which says nothing: "gone".
        public static string GoneAs(string name, bool inside)
        {
            return inside && !string.IsNullOrEmpty(name) && name.IndexOf("(Clone)", StringComparison.Ordinal) < 0 ? AttemptFormat.Clean(Gone + " " + name) : Gone;
        }

        public static bool NamesPart(string state) { return state != null && state.Length > Gone.Length; }

        /// Whether two such states name two parts, so that one can't stand for the other. Runs from before T-2262 name none.
        public static bool OtherPart(string a, string b)
        {
            return NamesPart(a) && NamesPart(b) && a != b;
        }

        public static bool IsFire(string kind) { return kind == Burn || kind == Flame; }

        public float T;
        public string Kind;
        public Vector3 P;
        public string Name;
        public string Value;
    }

    // ------------------------------------------------------------------
    // How a chopped tree looks, as a mark's state: the four chunks' damage
    // ("1,0,4,0"; 4 = that chunk is out) or "fallen" (the stump alone).
    // ------------------------------------------------------------------
    public static class TreeLook
    {
        public const string Fallen = "fallen";
        public const int Chunks = 4;

        /// The falling trunk is followed among the run's props as this + the tree's id.
        public const string TrunkKind = "tree:";

        public static string Write(int[] damage)
        {
            StringBuilder sb = new StringBuilder(8);
            for (int i = 0; i < Chunks; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(Math.Max(0, Math.Min(4, damage[i])).ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        /// False for "fallen" and for text this version does not read.
        public static bool TryRead(string text, int[] damage)
        {
            string[] p = (text ?? "").Split(',');
            if (p.Length != Chunks) return false;
            for (int i = 0; i < Chunks; i++)
                if (!int.TryParse(p[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out damage[i]) || damage[i] < 0 || damage[i] > 4) return false;
            return true;
        }

        /// Which of a chunk's four pictures shows (1 to 4), 0 = none: it is out.
        public static int Picture(int damage) { return damage >= 4 ? 0 : damage + 1; }
    }

    // ------------------------------------------------------------------
    // What a run changed in the world (T-1210 on; docs/decisions.md
    // *Replays: the world's changes*): each change once, as the state the
    // thing has from then on, so a replay can show any moment whichever way
    // the playhead came there (Data/WorldPlay). Own lines in the .run,
    // which older readers and the site skip:
    //
    //   wm|<kind>|<name>|<state>|<t>|<x>|<y>|<z>
    // ------------------------------------------------------------------
    public sealed class WorldSet
    {
        /// A safety stop: a long 100% run takes some thousands; about 60 bytes each.
        public const int MaxMarks = 100000;

        /// In time order.
        public readonly KeyList<WorldMark> Marks = new KeyList<WorldMark>(4);

        /// The fires alone (Game/BurnStage), or all but them (Game/WorldStage).
        public WorldSet Only(bool fires)
        {
            WorldSet s = new WorldSet();
            for (int i = 0; i < Marks.Count; i++) if (WorldMark.IsFire(Marks[i].Kind) == fires) s.Marks.Add(Marks[i]);
            return s;
        }

        public bool Empty { get { return Marks.Count == 0; } }

        /// False when the run holds no more.
        public bool Add(float t, string kind, Vector3 p, string name, string value)
        {
            if (Marks.Count >= MaxMarks || string.IsNullOrEmpty(kind)) return false;
            WorldMark m;
            m.T = ActorSet.KeyTime(t < 0f ? 0f : t);
            // Never before the one ahead of it: a change is told a frame or two late.
            if (Marks.Count > 0 && m.T < Marks[Marks.Count - 1].T) m.T = Marks[Marks.Count - 1].T;
            m.Kind = AttemptFormat.Clean(kind);
            m.P = p;
            m.Name = AttemptFormat.Clean(name);
            m.Value = AttemptFormat.Clean(value);
            Marks.Add(m);
            return true;
        }

        /// When the pickup `name` (`state` as WorldMark.GoneAs says it) near p was taken, the nearest one from `from` on;
        /// MaxValue when the run took none there.
        public float TakenAt(float from, string name, string state, Vector3 p, float reach)
        {
            float best = float.MaxValue, at = reach * reach;
            for (int i = 0; i < Marks.Count; i++)
            {
                WorldMark m = Marks[i];
                if (m.T < from || m.Kind != WorldMark.Pickup || m.Name != name || m.Value == null || !m.Value.StartsWith(WorldMark.Gone, StringComparison.Ordinal) || WorldMark.OtherPart(m.Value, state)) continue;
                float d = (m.P - p).sqrMagnitude;
                if (d >= at) continue;
                at = d;
                best = m.T;
            }
            return best;
        }

        public static bool IsLine(string first) { return first == "wm"; }

        /// One line of a file; a broken one, one out of order or one past the cap is skipped.
        public void Parse(string[] p)
        {
            WorldMark m;
            if (p.Length < 8 || Marks.Count >= MaxMarks || p[1].Length == 0) return;
            if (!N(p[4], out m.T) || !N(p[5], out m.P.x) || !N(p[6], out m.P.y) || !N(p[7], out m.P.z)) return;
            if (Marks.Count > 0 && m.T < Marks[Marks.Count - 1].T) return;
            m.Kind = p[1];
            m.Name = p[2];
            m.Value = p[3];
            Marks.Add(m);
        }

        private static bool N(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }
    }
}
