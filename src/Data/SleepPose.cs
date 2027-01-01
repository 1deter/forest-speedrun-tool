using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // How a cannibal asleep at a capture lay there (T-1254): which way its
    // body faced (the object its Animator sits on turns, its root does not
    // have to), which of the game's two sleeping poses it had drawn, and
    // where each layer of its Animator was. Game/SleepersDown puts it back.
    //
    //   <yaw>/<pose 0 or 1>/<state hash>,<time>[/<state hash>,<time>...]
    //
    // In memory it stands behind the cannibal's own entry (EnemyRecord,
    // after the /s). In a savestate file it has a line of its own,
    // `sleepers`, by the entry's number in `enemies`: a version from before
    // it refuses an entry with more in it, and would leave the cannibal out.
    // ------------------------------------------------------------------
    public sealed class SleepPose
    {
        public float Yaw;
        public int Draw;
        public int[] Hash = new int[0];
        public float[] Time = new float[0];

        /// Where a state is to be started again: within its one round when it repeats, else not past its end.
        public static float TimeOf(float normalized, bool loops)
        {
            if (float.IsNaN(normalized) || float.IsInfinity(normalized) || normalized < 0f) return 0f;
            if (loops) return normalized - (float)Math.Floor(normalized);
            return normalized > 1f ? 1f : normalized;
        }

        public string Encode()
        {
            StringBuilder s = new StringBuilder();
            s.Append(Yaw.ToString("0.#", CultureInfo.InvariantCulture)).Append('/').Append(Draw.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < Hash.Length; i++)
                s.Append('/').Append(Hash[i].ToString(CultureInfo.InvariantCulture)).Append(',').Append(Time[i].ToString("0.###", CultureInfo.InvariantCulture));
            return s.ToString();
        }

        /// Null when it isn't one.
        public static SleepPose Decode(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string[] p = text.Split('/');
            if (p.Length < 3) return null;
            SleepPose s = new SleepPose();
            if (!VectorText.TryParseFloat(p[0], out s.Yaw) ||
                !int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out s.Draw)) return null;
            s.Hash = new int[p.Length - 2];
            s.Time = new float[p.Length - 2];
            for (int i = 2; i < p.Length; i++)
            {
                int comma = p[i].IndexOf(',');
                if (comma <= 0 ||
                    !int.TryParse(p[i].Substring(0, comma), NumberStyles.Integer, CultureInfo.InvariantCulture, out s.Hash[i - 2]) ||
                    !VectorText.TryParseFloat(p[i].Substring(comma + 1), out s.Time[i - 2])) return null;
            }
            return s;
        }

        private const string Mark = "/s/";

        /// The `enemies` line's entries without their poses, and the `sleepers` line ("" when nobody has one).
        public static string[] Apart(IList<string> entries, out string poses)
        {
            string[] plain = new string[entries.Count];
            StringBuilder s = new StringBuilder();
            for (int i = 0; i < entries.Count; i++)
            {
                plain[i] = entries[i];
                // The kind may hold a /s of its own: only what stands behind the place.
                int at = entries[i] != null ? entries[i].IndexOf('@') : -1;
                int cut = at >= 0 ? entries[i].IndexOf(Mark, at, StringComparison.Ordinal) : -1;
                if (cut < 0) continue;
                plain[i] = entries[i].Substring(0, cut + 2);
                if (s.Length > 0) s.Append(';');
                s.Append(i.ToString(CultureInfo.InvariantCulture)).Append('=').Append(entries[i].Substring(cut + Mark.Length));
            }
            poses = s.ToString();
            return plain;
        }

        /// The other way round; what does not fit an entry asleep is left out.
        public static void Together(IList<string> entries, string poses)
        {
            if (entries == null || string.IsNullOrEmpty(poses)) return;
            string[] all = poses.Split(';');
            for (int i = 0; i < all.Length; i++)
            {
                int eq = all[i].IndexOf('=');
                int n;
                if (eq <= 0 || !int.TryParse(all[i].Substring(0, eq), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) continue;
                if (n < 0 || n >= entries.Count || !entries[n].EndsWith("/s", StringComparison.Ordinal)) continue;
                string pose = all[i].Substring(eq + 1).Trim();
                if (Decode(pose) != null) entries[n] += "/" + pose;
            }
        }
    }

    /// When a captured sleeper's pose is given to it again (T-1254): once its body can take one, and anew while the
    /// game throws it out again, until it stood for a few frames. Then the game has it.
    public sealed class SleepPoseHold
    {
        public const int Enough = 5;     // frames it stood: the game's own reset comes one frame after the body is switched on
        public const int Most = 120;     // times at most

        public int Times { get; private set; }
        public bool Done { get; private set; }
        /// It stayed, not only given up.
        public bool Held { get; private set; }
        private int _stood;
        private bool _given;

        public const float LongestWait = 3f;   // s of game time since they were placed
        public const float InView = 170f;      // m: the game has a body further off switched off (180 m out of view, 220 m in view)

        /// Whether the world is kept running for it before a wait for the first move stops it: the game's second with
        /// the body off is game time, and later for the first bodies of a loaded world (1.8 s, PC 2027-01-01). Not for
        /// one that is awake or so far off that its body never comes on, and never longer than LongestWait.
        public bool KeepsTheWorldRunning(bool asleep, float away, float sincePlaced)
        {
            return !Done && asleep && away <= InView && sincePlaced >= 0f && sincePlaced < LongestWait;
        }

        /// It woke and goes back to sleep: it is to be laid down anew (T-2279).
        public void Again() { Done = Held = _given = false; _stood = 0; }

        /// `ready`: the game has it asleep and its body is on. `there`: the body is in the captured state and not
        /// on its way out of it. True when the pose is to be given now.
        public bool Step(bool ready, bool there)
        {
            if (Done) return false;
            if (!ready) { _stood = 0; return false; }
            if (_given && there)
            {
                if (++_stood >= Enough) Done = Held = true;
                return false;
            }
            _stood = 0;
            if (Times >= Most) { Done = true; return false; }
            Times++;
            _given = true;
            return true;
        }
    }

    // ------------------------------------------------------------------
    // How long a captured sleeper is turned back to the way it faced
    // (T-2281, Game/SleepersTurned): as long as something turns it, and
    // until that has been still for Quiet, but never one that woke for good.
    // ------------------------------------------------------------------
    public sealed class SleepTurnHold
    {
        public const float For = 1.2f;       // s of game time since the placement, as the place and the noises are kept
        public const float Quiet = 1f;       // s of game time in which nothing turned it
        public const float Late = 4.5f;      // s of game time since the placement: not asleep by then, the restore sends it to sleep and it lies as it likes
        public const float Longest = 20f;    // s of game time since the placement
        public const float Off = 0.1f;       // degrees

        public bool Over { get; private set; }
        public int Times { get; private set; }     // turned back
        public float Last { get; private set; }    // s after the placement, the last time
        private bool _slept;

        /// Each frame; true when it is to be turned back now. `waits`: a wait for the first move is about to stop the
        /// world, or it stands. One that woke before For is put back to sleep by SleepersKept, so it is waited for.
        public bool Step(float since, float off, bool asleep, bool waits, bool dead)
        {
            if (Over) return false;
            if (dead || since < 0f || since >= Longest) { Over = true; return false; }
            bool early = since < For || waits;
            if (asleep) _slept = true;
            else if (_slept)
            {
                if (!early) Over = true;
                return false;
            }
            else if (!early)   // not asleep yet: where it goes is its own
            {
                if (since >= Late) Over = true;
                return false;
            }
            if (off > Off) { Times++; Last = since; return true; }
            if (!early && since - Last >= Quiet) Over = true;
            return false;
        }
    }
}
