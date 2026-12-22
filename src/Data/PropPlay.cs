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
        /// The longest clock step in one frame that is still the replay
        /// playing; anything longer, or backwards, is a jump. The fastest
        /// speed at 20 frames a second stays below it.
        public const float MaxStep = 0.5f;

        /// From `prev` to `now` the clock played on (it did not jump).
        public static bool Plays(float prev, float now)
        {
            return now >= prev && now - prev <= MaxStep;
        }

        /// A sound due at `at` starts in this frame: only when the clock
        /// played over it, so a jump past ten explosions is silent.
        public static bool Crossed(float at, float prev, float now)
        {
            return prev < at && at <= now && Plays(prev, now);
        }

        /// An effect that starts at `start` and is over `life` seconds
        /// later. `on`: it was shown in the frame before.
        public static EffectMove Effect(float start, float life, bool on, float prev, float now, out float by)
        {
            by = 0f;
            float age = now - start;
            if (age < 0f || age >= life) return EffectMove.Off;
            if (!on || !Plays(prev, now) || prev < start)
            {
                by = age;
                return EffectMove.Jump;
            }
            if (now == prev) return EffectMove.Hold;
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
