using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A run's path as drawable points, built incrementally.
    //
    // WHY
    // The current run's line used to be rebuilt from scratch - a fresh
    // Vector3[] of every sample - each time a sample was added, 30 times a
    // second. Ten minutes in that is ~18,000 points copied 30 times a
    // second, megabytes of garbage a second for Mono's non-generational
    // GC to stop the game over. And every sample became a vertex drawn
    // every frame, including hundreds piled up on one spot while standing
    // still.
    //
    // Now new samples are APPENDED (capacity doubles, so growth is rare)
    // and a point closer than MinSpacing to the last kept one is dropped.
    // At running speed that keeps roughly every other sample; standing
    // still adds nothing.
    //
    // Pure, so it is linked into the tests.
    // ------------------------------------------------------------------
    public sealed class LineBuffer
    {
        public const float DefaultSpacing = 0.75f;

        private readonly float _minSpacingSqr;

        /// The kept points. Replaced (not resized in place) when capacity
        /// grows, so re-read it after Sync.
        public Vector3[] Points = new Vector3[256];
        public int Count;

        /// Each kept point's sample time (seconds into the run), index-aligned
        /// with Points - for showing only a window of the line (v0.24.191).
        public float[] Times = new float[256];

        /// Each kept point's recorded speed, index-aligned (T-0372), and the
        /// slowest / fastest of them (the range the by-speed colour spans;
        /// MinSpeed > MaxSpeed while empty).
        public float[] Speeds = new float[256];
        public float MinSpeed = float.MaxValue, MaxSpeed = float.MinValue;

        /// How many source samples have been consumed, so Sync only walks
        /// the new ones.
        public int SourceCount;

        /// The terrain's height under a point (NaN: unknown), read once per
        /// kept point: a point whose feet sank into it is raised so the line
        /// stays over it (GhostBody.OverGround, T-1149). Null: as recorded.
        public Func<Vector3, float> Ground;

        public LineBuffer() : this(DefaultSpacing) { }

        public LineBuffer(float minSpacing)
        {
            _minSpacingSqr = minSpacing * minSpacing;
        }

        public void Clear()
        {
            Count = 0;
            SourceCount = 0;
            MinSpeed = float.MaxValue;
            MaxSpeed = float.MinValue;
        }

        public void Append(Vector3 p)
        {
            Append(p, Count > 0 ? Times[Count - 1] : 0f);
        }

        public void Append(Vector3 p, float t) { Append(p, t, 0f); }

        public void Append(Vector3 p, float t, float speed)
        {
            if (Count > 0 && (p - Points[Count - 1]).sqrMagnitude < _minSpacingSqr) return;
            if (Ground != null) p.y = GhostBody.OverGround(p.y, Ground(p));

            if (Count == Points.Length)
            {
                Vector3[] bigger = new Vector3[Points.Length * 2];
                Array.Copy(Points, bigger, Count);
                Points = bigger;
                float[] times = new float[Points.Length];
                Array.Copy(Times, times, Count);
                Times = times;
                float[] speeds = new float[Points.Length];
                Array.Copy(Speeds, speeds, Count);
                Speeds = speeds;
            }

            Times[Count] = t;
            Speeds[Count] = speed;
            if (speed < MinSpeed) MinSpeed = speed;
            if (speed > MaxSpeed) MaxSpeed = speed;
            Points[Count++] = p;
        }

        /// The points to draw for times [from, to]: `start` and `end`
        /// (exclusive), widened by one point each side so the line reaches
        /// the window's edges. Times only grow, so a binary search.
        public void Window(float from, float to, out int start, out int end)
        {
            start = 0;
            end = Count;
            if (Count == 0) return;
            int lo = 0, hi = Count;            // first index with Times >= from
            while (lo < hi) { int mid = (lo + hi) / 2; if (Times[mid] < from) lo = mid + 1; else hi = mid; }
            start = Math.Max(0, lo - 1);
            lo = start; hi = Count;            // first index with Times > to
            while (lo < hi) { int mid = (lo + hi) / 2; if (Times[mid] <= to) lo = mid + 1; else hi = mid; }
            end = Math.Min(Count, lo + 1);
        }

        /// Appends any samples added since the last call. If the source
        /// shrank (a new run started) the line starts over.
        public void Sync(IList<RunSample> samples)
        {
            if (samples == null) { Clear(); return; }
            if (samples.Count < SourceCount) Clear();

            for (int i = SourceCount; i < samples.Count; i++) Append(samples[i].P, samples[i].T, samples[i].Speed);
            SourceCount = samples.Count;
        }
    }
}
