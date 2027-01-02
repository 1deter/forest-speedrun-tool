using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The food on a savestate's fires (T-2296, Game/FoodKeeper), as the
    // header line `food`: pieces parted by ';', each
    //   x,y,z|turn x,y,z|decay|state|age|calls|prefab name
    // state r = raw, s = raw and not cooking (its fire went out), c = cooked,
    // b = burnt; age = seconds on the fire; calls = which the game had still to
    // make (1 cooked, 2 burnt). A piece has no id that outlives it, so what
    // lies there after a load is told by name and place.
    //
    // A pot (T-2860) has |cooked after|burnt after behind its name, its age
    // counts from the last thing put in: the game sets both anew with each. A
    // version before that leaves such a piece out, and so the pot as it is.
    //
    // Food on a drying rack (T-2888) has |rack:<its id in the save> there, left
    // out by older ones too. It is told by that id: its rack may ride on a raft.
    // ------------------------------------------------------------------
    public static class FireFood
    {
        public const char Raw = 'r', Stopped = 's', Cooked = 'c', Burnt = 'b';
        public const int CookedToCome = 1, BurntToCome = 2;
        /// Two pieces lie up to 0.2 m from the middle of a fire: closer than this is the same one.
        public const float Same = 0.05f;

        public sealed class Piece
        {
            public Vector3 Place, Turn;
            public int Decay, Calls;
            public char State = Raw;
            public float Age;
            public string Name = "";
            public bool Pot;
            public float CookFor, BurnFor;      // a pot's: seconds from Age 0
            public string RackId = "";          // food on a drying rack: its id in the save
            public bool Rack { get { return RackId.Length > 0; } }
        }

        public static string Write(List<Piece> all)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < all.Count; i++)
            {
                Piece p = all[i];
                if (p.Name.Length == 0 || p.Name.IndexOfAny(Parting) >= 0 || p.RackId.IndexOfAny(Parting) >= 0) continue;
                if (sb.Length > 0) sb.Append(';');
                Add(sb, p.Place, "0.###");
                sb.Append('|');
                Add(sb, p.Turn, "0.##");
                sb.Append('|').Append(p.Decay.ToString(CultureInfo.InvariantCulture)).Append('|').Append(p.State).Append('|');
                sb.Append(p.Age.ToString("0.###", CultureInfo.InvariantCulture)).Append('|');
                sb.Append(p.Calls.ToString(CultureInfo.InvariantCulture)).Append('|').Append(p.Name);
                if (p.Rack) sb.Append('|').Append(OnRack).Append(p.RackId);
                else if (p.Pot) sb.Append('|').Append(p.CookFor.ToString("0.###", CultureInfo.InvariantCulture)).Append('|').Append(p.BurnFor.ToString("0.###", CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        private const string OnRack = "rack:";     // an eighth field (T-2888): a version before that leaves the piece out
        private static readonly char[] Parting = { ';', '|', '\r', '\n' };

        private static void Add(StringBuilder sb, Vector3 v, string format)
        {
            sb.Append(v.x.ToString(format, CultureInfo.InvariantCulture)).Append(',');
            sb.Append(v.y.ToString(format, CultureInfo.InvariantCulture)).Append(',');
            sb.Append(v.z.ToString(format, CultureInfo.InvariantCulture));
        }

        /// Pieces that can't be read are left out.
        public static List<Piece> Parse(string line)
        {
            List<Piece> all = new List<Piece>();
            if (string.IsNullOrEmpty(line)) return all;
            string[] parts = line.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                string[] f = parts[i].Trim().Split('|');
                Piece p = new Piece();
                if ((f.Length != 7 && f.Length != 9 && (f.Length != 8 || !f[7].StartsWith(OnRack, StringComparison.Ordinal) || f[7].Trim().Length == OnRack.Length)) || !Place(f[0], out p.Place) || !Place(f[1], out p.Turn)) continue;
                if (!int.TryParse(f[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out p.Decay)) continue;
                if (f[3] != "r" && f[3] != "s" && f[3] != "c" && f[3] != "b") continue;
                p.State = f[3][0];
                if (!Number(f[4], out p.Age) || p.Age < 0f) continue;
                if (!int.TryParse(f[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out p.Calls)) continue;
                p.Name = f[6].Trim();
                p.Pot = f.Length == 9;
                if (f.Length == 8) p.RackId = f[7].Substring(OnRack.Length).Trim();
                if (p.Pot && (!Number(f[7], out p.CookFor) || !Number(f[8], out p.BurnFor) || p.CookFor <= 0f || p.BurnFor <= 0f)) continue;
                if (p.Name.Length > 0) all.Add(p);
            }
            return all;
        }

        private static bool Number(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }

        private static bool Place(string s, out Vector3 v)
        {
            v = Vector3.zero;
            string[] n = s.Split(',');
            return n.Length == 3 && Number(n[0], out v.x) && Number(n[1], out v.y) && Number(n[2], out v.z);
        }

        /// Which of `live` is each of `wanted`, -1 = none: the same name, the nearest within Same, each live one once.
        public static int[] Match(List<Piece> wanted, List<Piece> live)
        {
            int[] of = new int[wanted.Count];
            bool[] taken = new bool[live.Count];
            for (int i = 0; i < of.Length; i++) of[i] = -1;
            while (true)
            {
                int w = -1, l = -1;
                float best = Same * Same;
                for (int i = 0; i < of.Length; i++)
                    for (int k = 0; of[i] < 0 && k < taken.Length; k++)
                    {
                        if (taken[k] || live[k].Name != wanted[i].Name) continue;
                        float d = (live[k].Place - wanted[i].Place).sqrMagnitude;
                        if (d > best || (w >= 0 && d == best)) continue;
                        best = d;
                        w = i;
                        l = k;
                    }
                if (w < 0) return of;
                of[w] = l;
                taken[l] = true;
            }
        }

        // The game's own limits for a pot, the later ones (IL: 25 or 30 s, 60 or 600 s). Cooked = just past the
        // first, whatever the age: a Full load's hold is up to 30 s, and the pot must not burn in it.
        private const float PotCooked = 31f, PotBurns = 600f;

        /// What a pot's own saved time has to be, so that the load makes of it what it is now and no more: the game counts
        /// from the pot, not from the last thing put in, and cooks or burns one that is past its limits at once.
        /// The true age comes after (Game/FoodKeeper).
        public static float SavedPotTime(char state, float age)
        {
            if (state == Burnt) return Math.Max(age, PotBurns);
            if (state == Cooked) return PotCooked;
            return 0f;
        }

        /// Takes the pots out of `all`.
        public static List<Piece> TakePots(List<Piece> all)
        {
            List<Piece> pots = new List<Piece>();
            for (int i = all.Count - 1; i >= 0; i--)
                if (all[i].Pot) { pots.Insert(0, all[i]); all.RemoveAt(i); }
            return pots;
        }

        /// Takes the food on racks out of `all`.
        public static List<Piece> TakeRacks(List<Piece> all)
        {
            List<Piece> racks = new List<Piece>();
            for (int i = 0; i < all.Count; i++) if (all[i].Rack) racks.Add(all[i]);
            all.RemoveAll(IsRack);
            return racks;
        }

        private static readonly Predicate<Piece> IsRack = delegate(Piece p) { return p.Rack; };

        /// Which of `live` is each of `wanted` by its id in the save, -1 = none.
        public static int[] MatchRacks(List<Piece> wanted, List<Piece> live)
        {
            int[] of = new int[wanted.Count];
            for (int i = 0; i < of.Length; i++)
            {
                of[i] = -1;
                for (int k = 0; k < live.Count && of[i] < 0; k++) if (wanted[i].Rack && live[k].RackId == wanted[i].RackId) of[i] = k;
            }
            return of;
        }

        /// Which of the food on racks in `live` has changed its look since `wanted` in a way the game can't take back.
        public static List<int> FurtherOn(List<Piece> wanted, List<Piece> live)
        {
            List<int> on = new List<int>();
            int[] of = MatchRacks(wanted, live);
            for (int i = 0; i < of.Length; i++) if (of[i] >= 0 && !CanBecome(live[of[i]].State, wanted[i].State)) on.Add(of[i]);
            return on;
        }

        /// Raw can be stopped or cooked, and cooked can be burnt, by the game's own calls; there is no way back but a new piece.
        public static bool CanBecome(char now, char wanted) { return now == wanted || now == Raw || (now == Cooked && wanted == Burnt); }

        /// Seconds until a call that comes at `due` of its age; never 0 (Unity calls that one at once).
        public static float Left(float due, float age) { return Math.Max(0.01f, due - age); }

        public static string DescribeRacks(int set, int further, int none)
        {
            string s = "food on racks: " + set + " as old as at the capture";
            if (further > 0) s += ", " + further + " further on already and left";
            return none > 0 ? s + ", " + none + " not there" : s;
        }

        public static string DescribePots(int set, int further, int none)
        {
            string s = "pots: " + set + " as long on the fire as at the capture";
            if (further > 0) s += ", " + further + " further on already and left";
            return none > 0 ? s + ", " + none + " not there" : s;
        }

        /// "" when there was nothing to do.
        public static string Describe(int set, int made, int removed, int noFire)
        {
            if (set + made + removed + noFire == 0) return "";
            string s = "food on fires: " + set + " as old as at the capture, " + made + " put on anew, " + removed + " taken off";
            return noFire > 0 ? s + ", " + noFire + " not put back (no such fire or food here)" : s;
        }
    }
}
