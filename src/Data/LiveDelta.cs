using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The live positional delta (T-0745, idea I-0083, author 2026-12-13):
    // how far ahead or behind the runner is right now, from where they
    // stand on the comparison run's recorded path. The runner's position
    // is projected onto that path (its 30 Hz samples joined into a line),
    // and the delta is the runner's time minus the comparison's time at
    // that point of the line.
    //
    // Searched only near the current progress: a window of the
    // comparison's time around the last match, with a small cost for
    // moving far from it, so a path that loops over itself or a runner
    // who turns back does not jump to another pass of the same place.
    // Past OffPath metres from the line there is no value (blank), back
    // within RejoinPath it returns. A jump in the runner's position (a
    // teleport, a cave's load, a restore) drops the match; the next step
    // searches the whole current split's stretch of the path afresh. A
    // split or a checkpoint restore anchors it at the comparison's time
    // for that split.
    //
    // Shown smoothed (an exponential average) and updated ShowsPerSecond
    // times a second, rounded to one decimal, so it reads rather than
    // flickers. A comparison with no recording (a speedrun.com row, a
    // LiveSplit file) has no path: Begin(null) and nothing shows.
    //
    // Per frame: no allocation, a walk over the samples within the
    // window (a few hundred at most). Pure: linked into the tests.
    // ------------------------------------------------------------------
    public sealed class LiveDelta
    {
        /// Metres from the path past which there is no value.
        public const float OffPath = 10f;
        /// Metres within which a lost match comes back (a little nearer
        /// than OffPath, so the edge does not flicker).
        public const float RejoinPath = 8f;
        /// Metres moved in one step that count as a jump (a teleport, a
        /// cave, a restore): about 750 m/s at 30 fps, never a run.
        public const float Jump = 25f;
        /// The comparison's seconds searched behind and ahead of the last match.
        public const float Behind = 3f;
        public const float Ahead = 8f;
        /// While off the path the window ahead widens by this much per
        /// second off it (the runner kept moving), up to AheadMax.
        public const float AheadPerOff = 2f;
        public const float AheadMax = 60f;
        /// Square metres added per square second of the comparison's time
        /// away from the last match, past StickFree seconds (plus the
        /// window's widening while off the path): where the path crosses
        /// itself, the pass nearer the current progress wins, and a match
        /// near the last one is not pulled towards it.
        public const float StickCost = 0.5f;
        public const float StickFree = 1f;
        /// Seconds of the cold search's margin past the split's stretch.
        public const float SectionPad = 2f;
        /// The smoothing's time constant, in seconds.
        public const float Smoothing = 0.35f;
        /// How often the shown value changes (author: a few updates a second).
        public const float ShowsPerSecond = 4f;

        private IList<RunSample> _path;
        private int _at = -1;              // the matched sample (its line goes to _at + 1); -1: search afresh
        private float _matchT = float.NaN; // the comparison's time at the match
        private float _secFrom, _secTo = float.MaxValue;
        private Vector3 _last;
        private bool _hasLast;
        private bool _on;                  // on the path (OffPath / RejoinPath)
        private float _offFor;
        private bool _hasEma;
        private float _ema;
        private float _shown = float.NaN;
        private float _showIn;
        private float _distance = float.NaN;

        /// The value to show: seconds behind (positive) or ahead
        /// (negative), one decimal; NaN = none (no path, off it, not yet).
        public float Shown { get { return _shown; } }
        public bool Has { get { return !float.IsNaN(_shown); } }
        /// The comparison's time at the last match (NaN: none).
        public float MatchTime { get { return _matchT; } }
        /// Metres from the path at the last step (NaN: no search).
        public float Distance { get { return _distance; } }
        public bool HasPath { get { return _path != null && _path.Count >= 2; } }

        /// A new comparison or a new run: the path to match against (null
        /// or fewer than two samples: none). Searches the whole path's
        /// first split until Section says otherwise.
        public void Begin(IList<RunSample> path)
        {
            _path = path;
            _secFrom = 0f;
            _secTo = float.MaxValue;
            _hasLast = false;
            Lose();
        }

        /// The stretch of the comparison's time the current split covers
        /// (from its previous split to its own): where a fresh search looks.
        public void Section(float from, float to)
        {
            _secFrom = float.IsNaN(from) ? 0f : from;
            _secTo = float.IsNaN(to) ? float.MaxValue : to;
        }

        /// A split, a checkpoint restore: the comparison was at `compareTime`
        /// here; the search goes on from there and the shown value starts
        /// over (no smoothing across it).
        public void Anchor(float compareTime)
        {
            ClearShown();
            if (!HasPath || float.IsNaN(compareTime)) { _at = -1; _matchT = float.NaN; return; }
            _at = IndexAt(_path, compareTime);
            if (_at >= _path.Count - 1) _at = _path.Count - 2;
            _matchT = compareTime;
            _offFor = 0f;
            _on = true;
            _hasLast = false;   // a restore moves the runner: not a jump
        }

        /// A teleport or a load the caller knows of: the next step searches
        /// the current split's stretch afresh.
        public void Lose()
        {
            _at = -1;
            _matchT = float.NaN;
            _offFor = 0f;
            _on = false;
            ClearShown();
        }

        /// Nothing to show (the run ended or was dropped).
        public void Clear()
        {
            _path = null;
            _hasLast = false;
            Lose();
        }

        /// One frame: the runner at `position`, `elapsed` seconds into the
        /// run, `dt` seconds since the last step. True while a value shows.
        public bool Step(Vector3 position, float elapsed, float dt)
        {
            if (!HasPath) { _distance = float.NaN; ClearShown(); return false; }
            if (dt < 0f) dt = 0f;

            if (_hasLast && (position - _last).sqrMagnitude > Jump * Jump) Lose();
            _last = position;
            _hasLast = true;

            IList<RunSample> p = _path;
            int n = p.Count;
            int lo, hi;
            float widen = 0f;
            bool fresh = _at < 0;
            if (fresh)
            {
                lo = IndexAt(p, _secFrom - SectionPad);
                hi = _secTo >= float.MaxValue ? n - 1 : IndexAt(p, _secTo + SectionPad) + 1;
            }
            else
            {
                float from = _matchT - Behind;
                widen = Math.Min(AheadMax, _offFor * AheadPerOff);
                float to = _matchT + Ahead + widen;
                lo = _at;
                while (lo > 0 && p[lo].T > from) lo--;
                hi = _at + 1;
                while (hi < n - 1 && p[hi].T < to) hi++;
            }
            if (hi > n - 1) hi = n - 1;
            if (lo < 0) lo = 0;
            if (lo >= hi) lo = Math.Max(0, hi - 1);

            int bestI = -1;
            float bestCost = float.MaxValue, bestD2 = 0f, bestT = 0f;
            for (int i = lo; i < hi; i++)
            {
                RunSample a = p[i], b = p[i + 1];
                Vector3 ab = b.P - a.P;
                float len2 = ab.sqrMagnitude;
                // A line across the comparison's own teleport or load is not
                // a path anyone ran: only its ends count.
                float f = 0f;
                if (len2 > 1e-6f && len2 <= Jump * Jump)
                {
                    f = Vector3.Dot(position - a.P, ab) / len2;
                    if (f < 0f) f = 0f; else if (f > 1f) f = 1f;
                }
                float d2 = (position - (a.P + ab * f)).sqrMagnitude;
                float t = a.T + (b.T - a.T) * f;
                if (i + 1 == hi)
                {
                    // The window's last sample on its own (its line was not walked).
                    float e2 = (position - b.P).sqrMagnitude;
                    if (e2 < d2) { d2 = e2; t = b.T; }
                }
                float cost = d2;
                if (!fresh)
                {
                    float away = Math.Abs(t - _matchT) - StickFree - widen;
                    if (away > 0f) cost += StickCost * away * away;
                }
                if (cost >= bestCost) continue;
                bestCost = cost;
                bestD2 = d2;
                bestT = t;
                bestI = i;
            }

            if (bestI < 0) { _distance = float.NaN; ClearShown(); return false; }
            _distance = (float)Math.Sqrt(bestD2);
            float limit = _on ? OffPath : RejoinPath;
            if (bestD2 > limit * limit)
            {
                // Off the path: nothing shown, the match held where it was
                // (a fresh search keeps searching the split's stretch).
                _on = false;
                if (!fresh) _offFor += dt;
                ClearShown();
                return false;
            }

            _on = true;
            _offFor = 0f;
            _at = bestI;
            _matchT = bestT;
            Smooth(elapsed - bestT, dt);
            return true;
        }

        private void Smooth(float raw, float dt)
        {
            if (!_hasEma)
            {
                _hasEma = true;
                _ema = raw;
                _shown = Round1(raw);
                _showIn = 1f / ShowsPerSecond;
                return;
            }
            _ema += (raw - _ema) * (float)(1.0 - Math.Exp(-dt / Smoothing));
            _showIn -= dt;
            if (_showIn > 0f) return;
            _shown = Round1(_ema);
            _showIn += 1f / ShowsPerSecond;
            if (_showIn <= 0f) _showIn = 1f / ShowsPerSecond;
        }

        private void ClearShown()
        {
            _hasEma = false;
            _shown = float.NaN;
        }

        /// Whether the splits' comparison `kind` is the recording the live
        /// delta follows (the timer's ReferenceAttempt): your best or last
        /// run, a runner's run with its recording. Times-only comparisons
        /// (best segments, an average, a LiveSplit file, a board row) have
        /// none of their own - the delta would race another run than the
        /// splits do.
        public static bool Fits(Reference kind)
        {
            return kind == Reference.Best || kind == Reference.Last || kind == Reference.Runner;
        }

        /// What the live delta shows with no number (off the path, or before
        /// the first match): a dash, so a runner sees it is on (T-0758).
        public const string NoValue = "-";

        /// Whether the live delta draws NoValue: a run is on against a
        /// comparison with a recorded path (`pathKind` fits and a recording
        /// is there) and `shown` has no number.
        public static bool ShowsNoValue(bool running, Reference pathKind, bool hasRecording, float shown)
        {
            return running && hasRecording && Fits(pathKind) && float.IsNaN(shown);
        }

        /// One decimal, half away from zero (-0.0 shows as 0.0).
        public static float Round1(float v)
        {
            float r = (float)Math.Round(v * 10.0, MidpointRounding.AwayFromZero) / 10f;
            return r == 0f ? 0f : r;
        }

        /// The last sample at or before `t` (0 before the first).
        public static int IndexAt(IList<RunSample> p, float t)
        {
            int lo = 0, hi = p.Count - 1;
            if (hi < 0 || p[0].T >= t) return 0;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) >> 1;
                if (p[mid].T <= t) lo = mid; else hi = mid - 1;
            }
            return lo;
        }
    }
}
