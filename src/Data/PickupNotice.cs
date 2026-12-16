using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The pick-up notice (T-0752, mock .toast): the item's name, a green
    // "+N" and the total found rolling to its new number. Pick-ups in a row
    // change the name, count +N up and roll through each step; it fades
    // about 3 s after the last one. Pure state; Core / the module draw it.
    // ------------------------------------------------------------------
    public sealed class PickupNotice
    {
        public const float Hold = 3f;
        public const float Fade = 0.5f;
        public const float FadeIn = 0.15f;

        public string Name = "";
        public int Plus;
        public readonly RollingNumber Roll = new RollingNumber();
        /// Changes with each pick-up: the drawing rebuilds its measured text.
        public int Version;

        private float _first = -1000f, _last = -1000f;

        public bool Visible(float now) { return now - _last < Hold + Fade; }

        /// `delta` things found now, `total` found altogether after them.
        public void Add(string name, int delta, int total, float now)
        {
            if (delta < 1) delta = 1;
            if (!Visible(now))
            {
                Plus = 0;
                _first = now;
                Roll.Reset(total - delta);
            }
            Plus += delta;
            Name = name ?? "";
            Roll.Set(total, now);
            _last = now;
            Version++;
        }

        /// 0 (not shown) to 1.
        public float Alpha(float now)
        {
            if (!Visible(now)) return 0f;
            float a = 1f;
            float fadeT = now - _last - Hold;
            if (fadeT > 0f) a = 1f - fadeT / Fade;
            float fin = (now - _first) / FadeIn;
            if (fin < 1f) a *= Math.Max(0f, fin);
            return a < 0f ? 0f : a;
        }

        public void Clear() { _last = -1000f; Plus = 0; }
    }

    /// One source's found flags (the item list, the nature guide, the
    /// passengers, the to-do list): its first reading after a Reset is a
    /// silent baseline, then a flag turning on is a find (T-0752).
    public sealed class PickupSource
    {
        private bool[] _prev = new bool[0];
        private bool _primed;

        /// Forget the baseline: the next reading is silent (a list resolved or reloaded, a reader back after a load).
        public void Reset() { _prev = new bool[0]; _primed = false; }

        /// A reading of `n` flags starts. True when rises may be reported: a
        /// baseline exists, the count is the same as before and the gate is ready.
        public bool Begin(int n, bool ready)
        {
            if (n <= 0) { Reset(); return false; }
            bool baseline = !_primed || _prev.Length != n;
            if (_prev.Length != n) _prev = new bool[n];
            _primed = true;
            return !baseline && ready;
        }

        /// Flag `i` now reads `on`; true when it just rose and `allow` (Begin's answer).
        public bool Step(int i, bool on, bool allow)
        {
            bool rose = allow && on && !_prev[i];
            _prev[i] = on;
            return rose;
        }
    }

    /// A source read as a count, not as flags (the Timmy drawings' pieces,
    /// T-0752): a rise is a find. A count that drops (the reader lost the
    /// item during a Full load, run 41's false "+5") makes the next
    /// non-zero reading a silent baseline, as does the first reading.
    public sealed class PickupCount
    {
        private int _prev = -1;
        private bool _resync;

        public void Reset() { _prev = -1; _resync = false; }

        /// The count now; returns how many were found since the last reading
        /// (0 when not `ready`, on a baseline, or while it comes back).
        public int Step(int now, bool ready)
        {
            if (_prev < 0) { _prev = now; return 0; }
            if (now < _prev) { _resync = true; _prev = now; return 0; }
            if (_resync) { if (now > 0) _resync = false; _prev = now; return 0; }
            int found = ready ? now - _prev : 0;
            _prev = now;
            return found;
        }
    }

    /// When a rising count is a pick-up and not a load, a restore or the
    /// first reading after a save loads (T-0752): the player must have been
    /// in the world for Settle seconds and no restore ended within RestoreQuiet.
    /// Until then the module only takes its baseline.
    public sealed class PickupGate
    {
        public const float Settle = 5f;
        public const float RestoreQuiet = 5f;

        private float _since = -1f;

        /// Fed each refresh: the player is in the world (not loading, not the title screen).
        public void Observe(bool inWorld, float now)
        {
            if (!inWorld) { _since = -1f; return; }
            if (_since < 0f) _since = now;
        }

        /// `restoreEnded`: when the last savestate restore ended (negative: none).
        public bool Ready(float now, float restoreEnded)
        {
            if (_since < 0f || now - _since < Settle) return false;
            if (restoreEnded >= 0f && now - restoreEnded < RestoreQuiet) return false;
            return true;
        }
    }
}
