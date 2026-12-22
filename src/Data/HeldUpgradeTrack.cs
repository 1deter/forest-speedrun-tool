using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    /// One thing stuck on a weapon: its prefab's name and its place on the
    /// weapon's holder (position, rotation as x y z w, scale). Never changed once made.
    public sealed class UpgradePiece
    {
        public const int PoseValues = 10;
        public readonly string Name;
        public readonly float[] Pose;

        public UpgradePiece(string name, float[] pose) { Name = name; Pose = pose; }

        public bool Same(UpgradePiece other)
        {
            if (ReferenceEquals(this, other)) return true;
            if (!string.Equals(Name, other.Name)) return false;
            for (int i = 0; i < PoseValues; i++) if (Math.Abs(Pose[i] - other.Pose[i]) > 0.0005f) return false;
            return true;
        }
    }

    /// What is stuck on the held weapons now, filled by the game side
    /// (Game/HeldUpgrades): per holder its key ("item id/path") and its
    /// pieces. The lists are the reader's: a change makes a new one, so an
    /// unchanged one costs a look at the reference.
    public sealed class HeldUpgradeSample
    {
        public int Count;
        public string[] Holder = new string[8];
        public UpgradePiece[][] Pieces = new UpgradePiece[8][];

        public void Clear() { Count = 0; }

        public void Add(string holder, UpgradePiece[] pieces)
        {
            if (Count == Holder.Length)
            {
                Array.Resize(ref Holder, Count * 2);
                Array.Resize(ref Pieces, Count * 2);
            }
            Holder[Count] = holder; Pieces[Count] = pieces;
            Count++;
        }
    }

    // ------------------------------------------------------------------
    // The feathers, teeth, coins and so on stuck on the runner's weapons
    // (T-1189, author 2026-12-22: "preserve all of the relevant sound, visual
    // and animation effects"). The game only ever adds a piece or takes all of
    // them off (IL), so a holder's line says it starts bare and the next ones
    // what came on it. A holder a run never names was not in the hand.
    //
    // Own lines in the .run, after the look's, skipped by older readers and
    // the site:
    //   hc|<t>|<item id>/<path>                  nothing on it from t on (first seen, or taken apart)
    //   hu|<t>|<item id>/<path>|<name>|<x>,<y>,<z>,<rx>,<ry>,<rz>,<rw>,<sx>,<sy>,<sz>|...
    //                                            these came on it at t, all of one kind
    // ------------------------------------------------------------------
    public sealed class HeldUpgradeTrack
    {
        /// A bound, not a plan: some upgrades put several pieces on at once.
        public const int MaxPieces = 4096;

        /// A piece on its holder from T until End; Piece null = the holder is bare from T on.
        public sealed class Entry
        {
            public float T, End = float.PositiveInfinity;
            public string Holder;
            public UpgradePiece Piece;

            public bool OnAt(float t) { return Piece != null && T <= t && t < End; }
        }

        /// In the order of their times.
        public readonly List<Entry> Entries = new List<Entry>();
        /// The holders the run names, in the order it saw them.
        public readonly List<string> Holders = new List<string>();
        private readonly Dictionary<string, UpgradePiece[]> _last = new Dictionary<string, UpgradePiece[]>();

        // --- recording -------------------------------------------------------

        public void Add(float t, HeldUpgradeSample s)
        {
            for (int i = 0; i < s.Count; i++)
            {
                UpgradePiece[] before, now = s.Pieces[i];
                bool known = _last.TryGetValue(s.Holder[i], out before);
                if (known && ReferenceEquals(before, now)) continue;
                float at = (float)(Math.Floor(t * 1000.0 + 1e-4) / 1000.0);
                int kept = known ? before.Length : 0;
                for (int k = 0; k < kept; k++) if (k >= now.Length || !before[k].Same(now[k])) kept = -1;
                if (!known || kept < 0) { Bare(at, s.Holder[i]); kept = 0; }
                for (int k = kept; k < now.Length && Entries.Count < MaxPieces; k++) Put(at, s.Holder[i], now[k]);
                _last[s.Holder[i]] = now;
            }
        }

        private void Bare(float t, string holder)
        {
            for (int i = 0; i < Entries.Count; i++)
                if (Entries[i].End > t && string.Equals(Entries[i].Holder, holder)) Entries[i].End = t;
            if (!Holders.Contains(holder)) Holders.Add(holder);
            Put(t, holder, null);
        }

        private void Put(float t, string holder, UpgradePiece piece)
        {
            Entry e = new Entry();
            e.T = t; e.Holder = holder; e.Piece = piece;
            Entries.Add(e);
        }

        // --- the file ----------------------------------------------------------

        public void Write(StringBuilder sb, string nl)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            for (int i = 0; i < Entries.Count; )
            {
                Entry e = Entries[i];
                sb.Append(e.Piece == null ? "hc|" : "hu|").Append(e.T.ToString("0.###", inv)).Append('|').Append(Clean(e.Holder));
                if (e.Piece == null) { sb.Append(nl); i++; continue; }
                sb.Append('|').Append(Clean(e.Piece.Name));
                for (; i < Entries.Count && Entries[i].T == e.T && Entries[i].Piece != null &&
                       string.Equals(Entries[i].Holder, e.Holder) && string.Equals(Entries[i].Piece.Name, e.Piece.Name); i++)
                    for (int v = 0; v < UpgradePiece.PoseValues; v++)
                        sb.Append(v == 0 ? '|' : ',').Append(Entries[i].Piece.Pose[v].ToString("0.#####", inv));
                sb.Append(nl);
            }
        }

        private static string Clean(string s) { return s.Replace('|', ' ').Replace('\r', ' ').Replace('\n', ' '); }

        public static bool IsLine(string first) { return first == "hc" || first == "hu"; }

        /// One of its lines, split at '|'. A broken one, or a broken piece, is skipped.
        public void Read(string[] p)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            float t;
            if (p.Length < 3 || !float.TryParse(p[1], NumberStyles.Float, inv, out t)) return;
            if (p[0] == "hc") { Bare(t, p[2]); return; }
            if (p.Length < 5 || !Holders.Contains(p[2])) return;
            for (int i = 4; i < p.Length && Entries.Count < MaxPieces; i++)
            {
                string[] at = p[i].Split(',');
                float[] pose = new float[UpgradePiece.PoseValues];
                bool good = at.Length == pose.Length;
                for (int v = 0; good && v < pose.Length; v++) good = float.TryParse(at[v], NumberStyles.Float, inv, out pose[v]);
                if (good) Put(t, p[2], new UpgradePiece(p[3], pose));
            }
        }

        // --- playback ------------------------------------------------------------

        /// How many entries have come by t: while it stays the same, so does the picture.
        public int CountAt(float t)
        {
            int lo = 0, hi = Entries.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (Entries[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            return lo;
        }
    }
}
