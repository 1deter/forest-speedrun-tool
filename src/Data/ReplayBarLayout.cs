using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The replay bar's clock row laid out from measured widths (T-0783,
    // forest-ux I-0214; mock docs/mocks/T-0712-modes.html bar()): the clock,
    // the run's length and the last action at the left, SPEED in the centre,
    // SPLITS / INPUTS / ACTIONS and the views (each group with its key cap)
    // from the right edge. Nothing may touch: SPEED moves right of the left
    // group when that reaches the centre, and a little left of it (Nudge) when
    // that keeps the right group's caps; when SPEED and the right group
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

        /// How far left of the centre SPEED may stand for the right group to keep its row and caps
        /// (THIRD PERSON is a longer word than the CHASE and TOP it replaced, 2026-12-22).
        public const float Nudge = 40f;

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

        // The right group from the right edge and SPEED in the centre on one row: true when
        // nothing touches.
        private bool OneRow(bool caps)
        {
            RightW = RightWidth(caps);
            RightX = Right - RightW;
            SpeedX = SpeedAfter(LeftEnd(Action));
            float over = SpeedX + SpeedWidth + Clear * S - RightX;
            if (over > 0f && over <= Nudge * S) SpeedX = Math.Max(SpeedX - (float)Math.Ceiling(over), (float)Math.Ceiling(LeftEnd(Action) + Clear * S));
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
