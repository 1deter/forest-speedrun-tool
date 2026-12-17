using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // A mode title's grey detail (the spot's name) cut with "..." to the room
    // the centred title has (T-0783, forest-ux I-0219; Data/ModeTitleFit,
    // Data/CutMemo): re-cut and re-measured only when the text, the room or
    // the font size changes, never per frame.
    // ------------------------------------------------------------------
    public sealed class ModeTitleDetail
    {
        private readonly CutMemo _memo = new CutMemo();
        private int _font = -1;

        /// The text to draw (the full detail, or its cut).
        public readonly GUIContent Shown = new GUIContent("");
        /// Its width in pixels (0: none).
        public float W;

        /// Fits `full` beside a word `wordW` wide. Call each frame before drawing (after ModeHud.Sync).
        public void Fit(string full, float wordW)
        {
            float room = ModeTitleFit.DetailRoom(ModeHud.TitleRoom, wordW, ModeHud.TitleGap);
            int key = ModeHud.TitleDetail.fontSize;
            bool changed = _memo.Update(full ?? "", room, key, ModeHud.MeasureTitleDetail);
            if (!changed && key == _font && ReferenceEquals(Shown.text, _memo.Text)) return;
            _font = key;
            Shown.text = _memo.Text ?? "";
            W = ModeHud.Width(ModeHud.TitleDetail, Shown);
        }
    }
}
