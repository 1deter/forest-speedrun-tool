using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The overlay's own rows on the runner's options pages, in FIRST PERSON of
    // their replay (T-2256; Data/DrawTrack): drawn again mark by mark over the
    // copy of the game's menu (Game/UiStage), with the runner's hand above them.
    // Nothing of the watcher's settings is in them. A run from before has none:
    // there the copy still shows the game's own rows.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private int[] _rowMarks;       // what is drawn this frame, null = nothing
        private DrawTrack _rowSet;
        private int _rowFrame = -1;

        // From TickReplayProps; `up`: the runner's menu shows.
        private void SetReplayRows(Attempt src, float t, bool up)
        {
            _rowSet = src.Drawn;
            _rowMarks = up && _rowSet != null ? _rowSet.At(t) : null;
            _rowFrame = Time.frameCount;
            _pauseShow.RowsOver = _rowMarks != null;
        }

        /// From DrawScreen, or DrawScreenAlways while the overlay is hidden: they are the runner's picture, not our HUD.
        private void DrawReplayRows()
        {
            if (_rowMarks == null || _rowFrame != Time.frameCount || _hudFor == null || !MenuRows.Repaint) return;
            WinPx.K = MenuFrame.Scale(Screen.height);
            try { DrawTape.Draw(_rowSet, _rowMarks); }
            finally { WinPx.K = 1f; }
            _pauseShow.Over();
        }

        public override void DrawScreenAlways()
        {
            if (!Host.UiVisible) DrawReplayRows();
        }
    }
}
