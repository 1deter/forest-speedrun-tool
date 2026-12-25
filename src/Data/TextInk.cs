namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Where the letters of a text stand inside its field, for the Dev
    // build's page measure (Core/TextProbe, T-2553). Dev build only.
    // ------------------------------------------------------------------
    public static class TextInk
    {
        /// The start of `size` in a field of `room` at `from`, by a third of Unity's TextAnchor:
        /// 0 left / top, 1 middle, 2 right / bottom.
        public static float Start(float from, float room, float size, int third)
        {
            return third == 0 ? from : third == 1 ? from + (room - size) / 2f : from + room - size;
        }

        /// A text on one line of a tab-separated file.
        public static string OneLine(string text)
        {
            return (text ?? "").Replace("\\", "\\\\").Replace("\t", " ").Replace("\r", "").Replace("\n", "\\n");
        }
    }
}
