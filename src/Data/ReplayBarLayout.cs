using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The replay bar's clock row laid out from measured widths (T-0783,
    // forest-ux I-0214; mock docs/mocks/T-0712-modes.html bar()): the clock,
    // the run's length and the last action at the left, SPEED in the centre,
    // SPLITS / INPUTS / ACTIONS and the views (each group with its key cap)
    // from the right edge. Nothing may touch: SPEED moves right of the left
    // group when that reaches the centre; when SPEED and the right group
    // still meet, the caps go first; when they meet even without caps, the
    // right group takes a row of its own above the clock row (its caps back
    // if they fit there), and the action line goes only if SPEED still runs
    // off the right edge. Sizes at 1080 p times `S`. One instance, reused:
    // no allocation per frame. Pure, tested; PracticeRunModule.ReplayBar
    // draws it.
    // ------------------------------------------------------------------
    public sealed class ReplayBarLayout
    {
        /// The mock's gaps at 1080 p: clock to length, length to the action, SPEED to its
        /// value, a cap to its word, between words, between the two right groups, and the
        /// least room left between two groups.
        public const float ClockGap = 8f, ActionGap = 28f, SpeedGap = 8f, CapGap = 10f, WordGap = 22f, GroupGap = 26f, Clear = 16f;

        // --- in (pixels) ---
        public float Left, Right, S = 1f;
        public float ClockW, TotalW;
        /// The action line's width; 0 when it does not show.
        public float ActionW;
        public float SpeedWordW, SpeedW;
        public readonly float[] ShowW = new float[ReplayBar.ShowWords.Length], ShowCapW = new float[ReplayBar.ShowWords.Length], ViewW = new float[ReplayBar.ViewWords.Length];
        public float ViewCapW;
        /// KEY HINTS > Replay: the caps may show.
        public bool Hints = true;

        // --- out ---
        /// The caps show; the right group sits on its own row above the clock row; the action line shows.
        public bool Caps, TwoRows, Action;
        public float ActionX, SpeedX, RightX, RightW;

        /// The words' measured widths, however many there are.
        public void TakeWords(float[] show, float[] showCaps, float[] views)
        {
            for (int i = 0; i < ShowW.Length; i++) { ShowW[i] = show[i]; ShowCapW[i] = showCaps[i]; }
            for (int i = 0; i < ViewW.Length; i++) ViewW[i] = views[i];
        }

        /// The right group's width, with or without its caps.
        public float RightWidth(bool caps)
        {
            float s = S, w = 0f;
            for (int i = 0; i < ShowW.Length; i++) w += (i > 0 ? WordGap * s : 0f) + (caps ? ShowCapW[i] + CapGap * s : 0f) + ShowW[i];
            w += GroupGap * s + (caps ? ViewCapW + CapGap * s : 0f);
            for (int i = 0; i < ViewW.Length; i++) w += (i > 0 ? WordGap * s : 0f) + ViewW[i];
            return w;
        }

        /// SPEED and its value.
        public float SpeedWidth { get { return SpeedWordW + SpeedGap * S + SpeedW; } }

        /// The left group's right end, with or without the action line.
        public float LeftEnd(bool action)
        {
            float x = Left + ClockW + ClockGap * S + TotalW;
            if (action && ActionW > 0f) x += ActionGap * S + ActionW;
            return x;
        }

        public void Place()
        {
            Action = ActionW > 0f;
            ActionX = Left + ClockW + ClockGap * S + TotalW + ActionGap * S;
            if (Hints && OneRow(true)) { Caps = true; TwoRows = false; return; }
            if (OneRow(false)) { Caps = false; TwoRows = false; return; }

            TwoRows = true;
            Caps = Hints && RightWidth(true) <= Right - Left;
            RightW = RightWidth(Caps);
            RightX = Math.Max(Left, Right - RightW);
            SpeedX = SpeedAfter(LeftEnd(Action));
            if (Action && SpeedX + SpeedWidth > Right)
            {
                Action = false;
                SpeedX = SpeedAfter(LeftEnd(false));
            }
        }

        /// How far the timeline rises above the mock's 10 px over the clock row, so a count under a
        /// mark keeps 2 px from a key cap below it (T-1617): the count's digits, `font` px in a line of `line` px
        /// from the track's bottom, end `ring` px of outline lower; the 22 px cap stands 3 px into its 28 px row.
        public static float CountLift(float s, float font, float line, float ring)
        {
            float foot = line * 0.5f + font * 0.4f + ring, cap = (float)Math.Round(10f * s) + (float)Math.Round(3f * s);
            return Math.Max(0f, (float)Math.Ceiling(foot + 2f - cap));
        }

        /// Whether a mark's label, `x` to `x + w`, comes closer than `gap` to the key row standing
        /// at its height; it is drawn above the row then (T-1617).
        public static bool LabelMeetsRow(float x, float w, float rowLeft, float rowRight, float gap)
        {
            return rowRight > rowLeft && x < rowRight + gap && x + w > rowLeft - gap;
        }

        /// Whether to log that the dial was not measured. A reading of the wrong place just after the
        /// screen changed size is the game still moving its HUD: only one a second later counts (T-1617).
        public static bool DialLineDue(int why, int whyLogged, bool wrongPlace, float sinceSize)
        {
            return why > 1 && why != whyLogged && !(wrongPlace && sinceSize < 0.9f);
        }

        /// The least room left between the bar and the game's dial (1080 p).
        public const float DialGap = 14f;

        /// A measured box is the game's dial at the lower right (T-1609): whole, on the screen,
        /// in its lower right quarter and no wider than a third of it. Anything else is not built on.
        public static bool DialPlausible(float l, float t, float r, float b, float screenW, float screenH)
        {
            if (!(r > l) || !(b > t)) return false;   // also NaN
            return l >= screenW * 0.5f && t >= screenH * 0.5f && r <= screenW + 1f && b <= screenH + 1f && r - l <= screenW / 3f;
        }

        /// How many frames in a row the game may place the moved dial again before it is left
        /// alone for good (T-2652): one is a new screen size, more is the game holding it.
        public const int DialReplacedMax = 3;

        /// How many pixels the game's dial goes up (T-2652) for its lower edge, `ownBottom`
        /// from the screen's top when not moved, to stand clear of the lowest `clear` pixels
        /// of a screen `screenH` high. 0 when it is clear already or nothing is to be cleared;
        /// never more than a third of the screen (a `clear` that large is no bar).
        public static float DialLift(float ownBottom, float screenH, float clear)
        {
            if (!(clear > 0f) || !(screenH > 0f)) return 0f;
            float px = ownBottom - (screenH - clear);
            if (!(px > 0f)) return 0f;
            return (float)Math.Ceiling(Math.Min(px, screenH / 3f));
        }

        /// Where a row of the bar ends (T-1609): `right`, or `gap` before the dial's left edge
        /// when the row's band (top to bottom, y down) is level with the dial. Never less than
        /// half the row: a dial that far left is no dial.
        public static float RightBefore(float left, float right, float bandTop, float bandBottom, bool dial, float dialLeft, float dialTop, float dialBottom, float gap)
        {
            if (!dial || bandBottom < dialTop || bandTop > dialBottom) return right;
            float x = (float)Math.Floor(dialLeft - gap);
            if (x >= right) return right;
            return x - left < (right - left) * 0.5f ? right : x;
        }

        // The right group from the right edge and SPEED in the centre on one row: true when
        // nothing touches.
        private bool OneRow(bool caps)
        {
            RightW = RightWidth(caps);
            RightX = Right - RightW;
            SpeedX = SpeedAfter(LeftEnd(Action));
            return RightX >= Left && SpeedX + SpeedWidth + Clear * S <= RightX;
        }

        // SPEED centred, or just right of the left group when that reaches the centre.
        private float SpeedAfter(float leftEnd)
        {
            float x = (float)Math.Round((Left + Right - SpeedWidth) * 0.5f);
            float least = leftEnd + Clear * S;
            return x < least ? (float)Math.Ceiling(least) : x;
        }
    }
}
