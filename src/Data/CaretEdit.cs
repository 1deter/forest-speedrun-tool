using System;
using System.Globalization;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A typed value with no box (T-0773; docs/ui-pass.md *The closing
    // review* round 5: "values lose their box, click the value, a caret
    // appears"): one value types at a time; ESC puts back what was there,
    // Enter (or a click elsewhere) keeps what was typed. Pure: the draw code
    // (Core/MenuRows.Value) passes the key it read and draws Text with the
    // yellow caret after it. No allocation per frame: a string is made only
    // when a letter is typed.
    // ------------------------------------------------------------------
    public sealed class CaretEdit
    {
        public enum Result { None, Typed, Commit, Cancel }

        /// Which value types now (the caller's own id), 0 = none.
        public int Id { get; private set; }
        /// The text as typed so far.
        public string Text { get; private set; }
        /// What the value was when typing began (ESC puts it back).
        public string From { get; private set; }
        /// The most letters a value takes.
        public int Max = 40;
        /// Ctrl+A selected the whole text (T-1005, author QA 2026-12-19 #17): Backspace then clears
        /// it, a letter replaces it, any other key lets the selection go.
        public bool AllSelected { get; private set; }

        public CaretEdit() { Text = ""; From = ""; }

        public bool Active { get { return Id != 0; } }
        public bool Is(int id) { return id != 0 && Id == id; }

        /// Starts typing value `id` (its text now `from`). `replace`: the first
        /// letter replaces the value (a number), else letters add to it (a name).
        public void Begin(int id, string from, bool replace)
        {
            Id = id;
            From = from ?? "";
            Text = replace ? "" : From;
            AllSelected = false;
        }

        /// Ctrl+A: the whole text is selected (nothing to select when it is empty).
        public void SelectAll()
        {
            if (!Active) return;
            AllSelected = Text.Length > 0;
        }

        /// The whole text at once (a paste, worked out by the caller).
        public void Put(string text)
        {
            if (!Active) return;
            Text = text ?? "";
            AllSelected = false;
        }

        /// Ends typing; returns the typed text as it stands ("" when nothing
        /// was typed into a value that is replaced: the caller's parse fails
        /// and the value stays as it was).
        public string Commit()
        {
            string kept = Text;
            Id = 0;
            AllSelected = false;
            return kept;
        }

        /// Ends typing with nothing kept; returns From.
        public string Cancel()
        {
            Id = 0;
            AllSelected = false;
            Text = From;
            return From;
        }

        /// One key while typing: Enter commits, ESC cancels, Backspace takes
        /// the last letter, a printable character adds itself.
        public Result Key(bool enter, bool escape, bool backspace, char c)
        {
            if (!Active) return Result.None;
            bool all = AllSelected;
            AllSelected = false;
            if (enter) return Result.Commit;
            if (escape) return Result.Cancel;
            if (backspace)
            {
                if (all) Text = "";
                else if (Text.Length > 0) Text = Text.Substring(0, Text.Length - 1);
                return Result.Typed;
            }
            if (c >= ' ' && c != '\u007f' && (all || Text.Length < Max))
            {
                Text = all ? c.ToString() : Text + c;
                return Result.Typed;
            }
            AllSelected = all && c == '\0';   // a key with no character (Ctrl or Shift itself) keeps it
            return Result.None;
        }
    }

    /// A number set by a hairline slider or typed on its value (T-0773: "a
    /// number is a hairline slider plus a typed number, no unit mark").
    public static class SliderNumber
    {
        /// A typed number: dot or comma, no unit; false for no number or one
        /// out of [min, max] after a clamp is not wanted (NaN, infinity); a
        /// number outside is clamped into it.
        public static bool TryParse(string text, float min, float max, out float value)
        {
            value = min;
            if (text == null) return false;
            string t = text.Trim().Replace(',', '.');
            if (t.EndsWith("%", StringComparison.Ordinal)) t = t.Substring(0, t.Length - 1).Trim();
            float v;
            if (!float.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return false;
            if (float.IsNaN(v) || float.IsInfinity(v)) return false;
            value = Clamp(v, min, max);
            return true;
        }

        /// Typed text that is not a number the row keeps: red (I-0205). Empty is not red
        /// (nothing typed); a number outside [min, max] is kept clamped, so not red.
        public static bool Bad(string typed, float min, float max)
        {
            float v;
            return !string.IsNullOrEmpty(typed) && !TryParse(typed, min, max, out v);
        }

        public static float Clamp(float v, float min, float max)
        {
            return v < min ? min : v > max ? max : v;
        }

        /// Where the thumb sits, 0..1, on a slider from `min` to `reach`.
        public static float Fraction(float v, float min, float reach)
        {
            if (reach <= min) return 0f;
            float f = (v - min) / (reach - min);
            return f < 0f ? 0f : f > 1f ? 1f : f;
        }

        /// The value at a point 0..1 along the slider, on its step.
        public static float At(float fraction, float min, float reach, float step)
        {
            float f = fraction < 0f ? 0f : fraction > 1f ? 1f : fraction;
            float v = min + f * (reach - min);
            if (step > 0f) v = min + (float)Math.Round((v - min) / step) * step;
            return (float)Math.Round(v, 4);
        }

        /// A typed number put on the slider's step (counted from `min`), then
        /// kept inside [min, max].
        public static float Snap(float v, float min, float max, float step)
        {
            if (step > 0f) v = min + (float)Math.Round((v - min) / step) * step;
            return Clamp((float)Math.Round(v, 4), min, max);
        }

        /// The number as shown: up to `decimals` places, no trailing zeros, no unit.
        public static string Format(float v, int decimals)
        {
            if (decimals <= 0) return Math.Round(v).ToString("0", CultureInfo.InvariantCulture);
            return v.ToString("0." + new string('#', decimals), CultureInfo.InvariantCulture);
        }
    }
}
