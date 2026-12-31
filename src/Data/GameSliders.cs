using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The game's own settings-menu sliders (T-0996): which UISlider row is
    // which setting, the number we show for its 0..1 value, and the default
    // mark. The game's slider stays the input (its value 0..1); this maps
    // that value to the number shown (and typed) and back. Facts: tasks/notes/
    // T-0996.md (IL CopySettingsFromGUI + live, 2026-12-20). Pure, tested.
    // ------------------------------------------------------------------
    public static class GameSliders
    {
        /// One switch each: drop the small default mark (the two brightness rows and Contrast) or the
        /// typed number. Both on: the author chose number and default tick (card, 2026-12-20; decisions.md).
        public const bool ShowDefaultMark = true;
        public const bool ShowNumber = true;

        /// A row's scale: the number shown at value 0 and at value 1, its decimals, and the value of the
        /// game's default tick (NaN when the row has none).
        public sealed class Spec
        {
            public readonly string Key;
            public readonly float Min, Max, Default;
            public readonly int Decimals;
            public Spec(string key, float min, float max, int decimals, float def)
            {
                Key = key; Min = min; Max = max; Decimals = decimals; Default = def;
            }
            public bool HasDefault { get { return !float.IsNaN(Default); } }
        }

        public const string MouseX = "Mouse X Sensitivity", MouseY = "Mouse Y Sensitivity";

        private static readonly Spec[] All = new[]
        {
            new Spec("Fov", 60f, 95f, 0, float.NaN),                           // PlayerPreferences.Fov = 60 + 35 v
            new Spec("Brightness World And Day", 0f, 100f, 0, 0.63f),          // Lerp(1.5, 2.3, v); the tick by eye
            new Spec("Brightness Caves And Night", 0f, 100f, 0, 0f),           // Lerp(2, 2.5, v)
            new Spec("Contrast", 0f, 100f, 0, 0.4f),                           // Lerp(0.9, 1.15, v)
            new Spec("Sound Effects", 0f, 100f, 0, float.NaN),
            new Spec("VolumeMusic", 0f, 100f, 0, float.NaN),
            new Spec("VolumeMicrophone", 0f, 100f, 0, float.NaN),              // Lerp(0, 10, v)
            new Spec("Ghost Opacity", 0f, 100f, 0, float.NaN),                 // Lerp(0.0784, 0.75, v)
            new Spec(MouseX, 0f, 100f, 1, float.NaN),                          // one decimal: 7.8 and 8.5 both read "8" (T-2841)
            new Spec(MouseY, 0f, 100f, 1, float.NaN),
            new Spec("Mouse SMOOTHING", 0f, 100f, 0, float.NaN),
        };

        public const string RowPrefix = "Option - ";

        /// The scale of the row whose object is named `holderName` ("Option - Fov"); null for a row we do not know.
        public static Spec Find(string holderName)
        {
            if (holderName == null || !holderName.StartsWith(RowPrefix, StringComparison.Ordinal)) return null;
            string key = holderName.Substring(RowPrefix.Length).Trim();
            for (int i = 0; i < All.Length; i++)
                if (string.Equals(All[i].Key, key, StringComparison.OrdinalIgnoreCase)) return All[i];
            return null;
        }

        /// The number shown for the slider's value 0..1 (rounded to the row's decimals).
        public static float Number(Spec s, float value)
        {
            float v = value < 0f ? 0f : value > 1f ? 1f : value;
            return (float)Math.Round(s.Min + v * (s.Max - s.Min), s.Decimals);
        }

        /// The slider value 0..1 for a number (clamped into the row's range).
        public static float Value(Spec s, float number)
        {
            if (s.Max <= s.Min) return 0f;
            float v = (number - s.Min) / (s.Max - s.Min);
            return v < 0f ? 0f : v > 1f ? 1f : v;
        }

        /// The number as the row shows it, no unit mark.
        public static string Text(Spec s, float value)
        {
            return SliderNumber.Format(Number(s, value), s.Decimals);
        }

        /// Whether a committed number should be written: not when it is the number already
        /// shown (a click into the value and out again commits it, and writing the rounded
        /// number back would turn a stored 0.0784 into 0.08, or FOV 77.5 into 78).
        public static bool Changed(string shown, string committed)
        {
            return (committed ?? "").Trim() != (shown ?? "").Trim();
        }

        /// A typed number to the slider's value; false for text that is no number.
        public static bool TryValue(Spec s, string typed, out float value)
        {
            float n;
            value = 0f;
            if (!SliderNumber.TryParse(typed, s.Min, s.Max, out n)) return false;
            value = Value(s, n);
            return true;
        }

        /// A slider row's drawn track end and its number's right edge (I-1534: on DISPLAY the game's bars ran past
        /// the other values, so the numbers stood right of them): the number ends at the column's values' edge
        /// `valuesRight`, and our track ends NumberRoom before it, never past the game's bar `barL`..`barR`. With no
        /// other row in the column (NaN) or a track that would be shorter than MinTrack: the game's bar, the number
        /// at the box's edge `boxRight` or right of the bar, as before.
        public const float NumberW = 44f, NumberRoom = NumberW, MinTrack = 60f;   // the number's field starts where the track ends: a press on one never reaches the other

        public static void Fit(float barL, float barR, float valuesRight, float boxRight, out float trackR, out float numberR)
        {
            numberR = float.IsNaN(valuesRight) ? boxRight : valuesRight;
            trackR = Math.Min(barR, numberR - NumberRoom);
            if (!float.IsNaN(valuesRight) && trackR - barL >= MinTrack) return;
            trackR = barR;
            numberR = Math.Max(boxRight, barR + NumberW);
        }

        /// Where along a drawn track `left`..`right` the pointer's x sets the slider, 0..1.
        public static float At(float x, float left, float right)
        {
            if (right - left < 1f) return 0f;
            float f = (x - left) / (right - left);
            return f < 0f ? 0f : f > 1f ? 1f : f;
        }

        /// How far left of its bar a slider takes a press, as a share of the bar's length: the bar's end is easy to
        /// hit for 0. None on the right, where the typed number begins.
        public const float GripLeft = 0.04f;

        /// The area that takes a press, along one line of axes (`barA`..`barB` the bar, `rowA`..`rowB` the row's
        /// box, top and bottom in either order): the bar's length plus GripLeft, as high as the row (T-1294).
        public static void Grip(float left, float right, float barA, float barB, float rowA, float rowB,
            out float x0, out float x1, out float y0, out float y1)
        {
            x0 = left - (right - left) * GripLeft;
            x1 = right;
            y0 = Math.Min(Math.Min(barA, barB), Math.Min(rowA, rowB));
            y1 = Math.Max(Math.Max(barA, barB), Math.Max(rowA, rowB));
        }

        /// Where the default tick sits across a bar, 0..1, from the tick's centre and the bar's two ends
        /// along the bar (any common axis): NaN for a degenerate bar.
        public static float Across(float at, float left, float right)
        {
            float w = right - left;
            if (w > -0.0001f && w < 0.0001f) return float.NaN;
            float f = (at - left) / w;
            return f < 0f ? 0f : f > 1f ? 1f : f;
        }
    }
}
