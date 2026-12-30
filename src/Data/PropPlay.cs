using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    /// What a replay does with an effect this frame (PropPlay.Effect).
    public enum EffectMove
    {
        Off,       // not on at this time
        Hold,      // on, the clock stands still
        Advance,   // on, carried on by `by` seconds
        Jump       // on, set afresh to `by` seconds after its start
    }

    // ------------------------------------------------------------------
    // What a replay works out before it shows a run's props and explosions
    // (Data/PropTrack; T-1190), kept apart from the game so it is tested.
    // The effects run on the replay's clock, never on their own: slow
    // speed, a pause and a jump on the bar show the moment they should.
    // ------------------------------------------------------------------
    public static class PropPlay
    {
        /// A longer step than this is a hitch: what it passed is shown as
        /// after a jump. The fastest speed at 20 frames a second stays below.
        public const float MaxStep = 0.5f;

        /// From `prev` to `now` the clock played on. `played` is how far the
        /// clock ran by itself this frame; any other way it moved (the bar, a
        /// step key, a split row) is a jump, however short.
        public static bool Plays(float prev, float now, float played)
        {
            return played >= 0f && played <= MaxStep && !Jumped(prev, now, played);
        }

        /// It plays on and does not stand: `now` can still be `prev`, on a
        /// slowed frame shorter than a float's step (T-1595).
        public static bool Runs(float prev, float now, float played)
        {
            return played > 0f && Plays(prev, now, played);
        }

        /// It went elsewhere, not on by itself, however short: the bar dragged slowly, a frame step. A hitch
        /// is no jump: what sounds then sounds on.
        public static bool Jumped(float prev, float now, float played)
        {
            // `prev` and `now` are floats: hours into a run they are rounded to 0.001 s.
            return Math.Abs(now - prev - played) >= 0.0005f + Math.Abs(now) * 1.2e-7f;
        }

        /// It stands where it stood: no jump, and not playing.
        public static bool Stands(float prev, float now, float played) { return played == 0f && now == prev; }

        /// A sound due at `at` starts in this frame: only when the clock
        /// played over it, so a jump past ten explosions is silent.
        public static bool Crossed(float at, float prev, float now, float played)
        {
            return prev < at && at <= now && Plays(prev, now, played);
        }

        /// An effect that starts at `start` and is over `life` seconds
        /// later. `on`: it was shown in the frame before.
        public static EffectMove Effect(float start, float life, bool on, float prev, float now, float played, out float by)
        {
            by = 0f;
            float age = now - start;
            if (age < 0f || age >= life) return EffectMove.Off;
            if (!on || !Plays(prev, now, played) || prev < start)
            {
                by = age;
                return EffectMove.Jump;
            }
            if (!Runs(prev, now, played)) return EffectMove.Hold;
            by = now - prev;
            return EffectMove.Advance;
        }

        /// The most props of one kind on stage at the same time: how many
        /// copies a replay needs.
        public static int Most(List<PropTrack> props, string kind)
        {
            int most = 0;
            for (int i = 0; i < props.Count; i++)
            {
                if (props[i].Kind != kind) continue;
                int on = 0;
                for (int k = 0; k < props.Count; k++)
                    if (props[k].Kind == kind && props[k].ShownAt(props[i].From)) on++;
                most = Math.Max(most, on);
            }
            return most;
        }

        /// The most explosions of one kind shown at the same time, each for `life` seconds.
        public static int MostBlasts(List<RunBlast> blasts, string kind, float life)
        {
            int most = 0;
            for (int i = 0; i < blasts.Count; i++)
            {
                if (blasts[i].Kind != kind) continue;
                int on = 0;
                for (int k = 0; k < blasts.Count; k++)
                    if (blasts[k].Kind == kind && blasts[k].T <= blasts[i].T && blasts[i].T < blasts[k].T + life) on++;
                most = Math.Max(most, on);
            }
            return most;
        }
    }
}
