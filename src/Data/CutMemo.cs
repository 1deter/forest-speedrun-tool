using System;

namespace ForestOverlay.Data
{
    /// One label cut to its column with "..." (TextCut.Ellipsis), kept until the
    /// text, the room or the measure's key (a font size) changes - never cut
    /// per frame (T-0779: a split name too long for its column in the timer
    /// and the finish panel; the numbers keep their columns).
    public sealed class CutMemo
    {
        private readonly bool _keepNumber;
        private string _for;
        private float _room = float.NaN;
        private int _key = int.MinValue;

        public CutMemo() { }

        /// `keepNumber`: a split name's number stays after the dots
        /// (TextCut.NumberedEllipsis), so "Checkpoint 1" and "2" still differ.
        public CutMemo(bool keepNumber) { _keepNumber = keepNumber; }

        /// The text to draw: the full text, or its cut.
        public string Text { get; private set; }

        /// Cuts `text` to `room` with `width` (the drawn width of a string) when
        /// one of text / room / key moved; true when Text changed.
        public bool Update(string text, float room, int key, Func<string, float> width)
        {
            return Update(text, room, key, width, null);
        }

        /// As Update; when even the cut does not fit the room, `fallback` (null: the cut).
        public bool Update(string text, float room, int key, Func<string, float> width, string fallback)
        {
            if (ReferenceEquals(text, _for) && room == _room && key == _key) return false;
            if (string.Equals(text, _for, StringComparison.Ordinal) && room == _room && key == _key)
            {
                _for = text;
                return false;
            }
            _for = text;
            _room = room;
            _key = key;
            string cut = _keepNumber ? TextCut.NumberedEllipsis(text, room, width)
                       : fallback != null ? TextCut.EllipsisOr(text ?? "", room, width, fallback) : TextCut.Ellipsis(text ?? "", room, width);
            bool changed = !string.Equals(cut, Text, StringComparison.Ordinal);
            Text = cut;
            return changed;
        }
    }
}
