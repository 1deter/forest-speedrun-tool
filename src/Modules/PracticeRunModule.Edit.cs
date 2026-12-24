using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // What the Practice tab's EDIT frame takes from the run module (T-0762
    // stage 2; mock docs/mocks/T-0712-practice.html rev 9, edit / cmp):
    // Compare to, Auto-restart and the checkpoint states with their
    // restart-from rows. Moved from the Runs tab, behaviour unchanged: the
    // same Compare to list (best, last, average, best segments, the site's
    // runners, typed letters narrow it), the same global Auto-restart and
    // Capture-at-checkpoints settings, the same Restart-from-checkpoint of
    // the armed spot. Drawn with the kit (Core/MenuRows) in the caller's frame.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private static readonly GUIContent CheckpointStatesText = new GUIContent("Checkpoint states");
        private static readonly GUIContent DeleteStatesWord = new GUIContent("DELETE STATES");
        private static readonly GUIContent RestartWord = new GUIContent("RESTART");
        private static readonly GUIContent CpArmedNote = new GUIContent("Restart this spot to see its checkpoint states here.");

        /// The spot the Practice EDIT frame is editing now (its rows' scope; set by the frame).
        public Segment EditSpot;
        private bool _deleteStatesAsked;

        /// DELETE STATES was clicked since the last call: the frame asks first.
        public bool TakeDeleteStatesAsked() { bool a = _deleteStatesAsked; _deleteStatesAsked = false; return a; }

        private bool EditCompareShown() { return EditSpot != null && Host.FeatureShown(ForestOverlay.Data.Feature.Timing) && EditSpot.IsTimed && EditRowsShown; }
        private bool EditStatesShown()
        {
            Segment s = EditSpot;
            return s != null && Host.FeatureShown(ForestOverlay.Data.Feature.Timing) && s.IsTimed && EditRowsShown;
        }
        private bool AutoRestartNow() { return _autoRestart.Value; }
        private void SetAutoRestart(bool on)
        {
            _autoRestart.Value = on;
            Ctx.Log.LogInfo("Practice: auto-restart " + (on ? "on" : "off") + ".");
        }
        private float CompareRowPart(float x, float y, float w) { return DrawCompareRow(x, y, w, PracticeModule.EditLook, EditSpot); }
        private float CheckpointStatesPart(float x, float y, float w)
        {
            bool asked;
            y = DrawCheckpointRows(x, y, w, PracticeModule.EditSubLook, EditSpot, out asked);
            if (asked) _deleteStatesAsked = true;
            return y;
        }

        // The EDIT frame's rows that are this module's (T-0957): Compare to and Auto-restart in the
        // left column after Start, the checkpoint states in the right between + Checkpoint and Zones.
        private void DeclareEditRows(SettingsRegistry s)
        {
            s.Part(this, SettingGroups.SpotLeft, 40, "edit.spot.compare", CompareRowPart).OfFeature(ForestOverlay.Data.Feature.None).Shown(EditCompareShown);
            s.Tick(this, SettingGroups.SpotLeft, 50, "edit.spot.autoRestart", "Auto-restart", AutoRestartNow, SetAutoRestart)
                .OfFeature(ForestOverlay.Data.Feature.None).Rows(PracticeModule.EditLook).Shown(EditCompareShown);
            s.Part(this, SettingGroups.SpotRight, 20, "edit.spot.states", CheckpointStatesPart).OfFeature(ForestOverlay.Data.Feature.None).Shown(EditStatesShown);
        }

        /// The Compare to / Auto-restart rows are the timing page's (Overlay features > Timing).
        public bool EditRowsShown { get { return TimingOn && _timer != null; } }

        /// Compare to, one list under its row (typed letters narrow it, the site's runners among
        /// the choices): the row's label at the left, the pick at the right. Returns the y under the
        /// row, the open list included.
        public float DrawCompareRow(float x, float y, float w, RowLook k, Segment s)
        {
            if (!ReferenceEquals(_cmpItemsFor, _runnerItems)) BuildCompareItems();
            _cmpDd.Look(k.Value, 24f);
            _cmpDd.SetItems(_cmpItems);
            _cmpDd.MaxWidth = w * 0.6f;
            MenuRows.RowLine(x, y, w);
            MenuRows.Text(new Rect(x, y, w * 0.4f, k.H), CompareText, k.Label, TextAnchor.MiddleLeft, _cmpDd.LabelTint(MenuRows.White), false);
            Reference kind = _timer.ReferenceKind;
            int cmpAt = kind == Reference.Runner ? (_runnerPick >= 0 && _runnerPick < _runnerItems.Length ? 4 + _runnerPick : -1) : (int)kind < 4 ? (int)kind : -1;
            _cmpDd.DimEmpty = kind == Reference.Runner;   // a runner no longer on the board: the stored name, grey
            int picked = _cmpDd.Draw(new Rect(x, y, w, k.H), cmpAt,
                                     kind == Reference.LiveSplit ? "LiveSplit" : kind == Reference.Board ? "The board" : kind == Reference.Runner ? _runnerPickName ?? "" : "");
            if (picked >= 0) PickCompare(picked);
            y += _cmpDd.Height;
            return _cmpDd.IsOpen ? y : DrawBoardState(x, y, w, k, s);
        }

        private static readonly GUIContent CheckNowWord = new GUIContent("CHECK NOW");

        /// The other runners' answer under Compare to (only a failure, or not checked yet: T-1068), and CHECK NOW while the
        /// automatic refresh is off (Settings > Network). Only the armed spot has a board; never during a
        /// run, whose comparison must not change under it.
        private float DrawBoardState(float x, float y, float w, RowLook k, Segment s)
        {
            if (!OnlineOn || s == null || _timer.Segment == null || !ReferenceEquals(_timer.Segment, s)) return y;
            if (!ReferenceEquals(_boardText.text, _boardState)) _boardText.text = _boardState;
            bool check = !Ctx.Network.Refresh.Value && _timer.Run.Recorder.State != RunRecorder.RunState.Running;
            float aw = check ? MenuRows.ActionWidth(CheckNowWord, k.Value) : 0f;
            float h = 0f;
            // on the page, not a hover: what is left to say is a failure (T-1068; src/CLAUDE.md "show why on screen")
            if (_boardState.Length > 0) h = UiText.DrawDim(x, y + 2f, w - aw - 14f, _boardText);
            if (check && MenuRows.Action(new Rect(x + w - aw - MenuRows.Inset, y, aw, k.H), CheckNowWord, k.Value, _boardFetching != _boardKey, TextAnchor.MiddleRight))
            {
                Ctx.Log.LogInfo("Site board '" + _boardKey + "': Check now.");
                FetchBoard();
            }
            return y + Mathf.Max(h + 4f, check ? k.H : 0f);
        }

        /// Off the draw (the EDIT frame showing): the checkpoint states' files looked at again when
        /// something changed or every few seconds - the same refresh the Runs tab did.
        public void TickEdit()
        {
            if (_cpCapture == null || _timer == null) return;
            if (_cpDirty || Time.unscaledTime >= _cpNextRefresh) RefreshCheckpointRows();
        }

        /// Checkpoint states: the capture tick (a hitch at each checkpoint, so off by default), then
        /// one row per checkpoint of the armed spot `s` with its state and RESTART. Returns the y
        /// under it; `deleteAsked` is true when DELETE STATES was clicked (the caller asks first,
        /// then calls DeleteCheckpointStatesNow with the asked spot).
        public float DrawCheckpointRows(float x, float y, float w, RowLook k, Segment s, out bool deleteAsked)
        {
            deleteAsked = false;
            if (_cpCapture == null || s == null) return y;
            if (MenuRows.TickRow(x, ref y, w, k, CheckpointStatesText, _cpCapture.Value))
            {
                _cpCapture.Value = !_cpCapture.Value;
                _cpDirty = true;
                Ctx.Log.LogInfo("Practice: capture at checkpoints " + (_cpCapture.Value ? "on" : "off") + ".");
            }
            if (s.Checkpoints.Count == 0) return y;

            // the states are the armed spot's (the run module keeps one timer segment)
            if (_timer.Segment == null || !ReferenceEquals(_timer.Segment, s))
            {
                y += UiText.Note(x, y + 2f, w, CpArmedNote) + 4f;
                return y;
            }

            int rows = Mathf.Min(_cpRows, Mathf.Min(_cpLines.Count, _cpRowUsable.Length));
            for (int i = 0; i < rows; i++)
            {
                bool can = _cpRowUsable[i] && !_cpRestoring;
                if (MenuRows.ActionRow(x, ref y, w, k, CutToRow(i, _cpLines[i], w, k, RestartWord), RestartWord, can)) RestartFromCheckpoint(i);
            }
            if (_cpUsable.Count > 0 && MenuRows.ActionRow(x, ref y, w, k, CutToRow(-1, _cpHeader, w, k, DeleteStatesWord), DeleteStatesWord, true)) deleteAsked = true;
            else if (_cpUsable.Count == 0) y += UiText.Note(x, y + 2f, w, _cpHeader) + 4f;
            if (_cpStatus.text.Length > 0) y += UiText.Draw(x, y + 2f, w, _cpStatus) + 4f;
            return y;
        }

        // A row's sentence cut with "..." to the room before its action (T-0896: it ran into RESTART /
        // DELETE STATES); kept until the text or the room moves. Slot -1 is the header's.
        private readonly List<ForestOverlay.Data.CutMemo> _cutMemo = new List<ForestOverlay.Data.CutMemo>();
        private readonly List<GUIContent> _cutShown = new List<GUIContent>();
        private readonly GUIContent _cutProbe = new GUIContent("");
        private System.Func<string, float> _cutMeasure;
        private int _cutSize;

        private float CutWidth(string t)
        {
            _cutProbe.text = t;
            return MenuRows.Width(_cutProbe, _cutSize, false);
        }

        private GUIContent CutToRow(int slot, GUIContent full, float w, RowLook k, GUIContent action)
        {
            int at = slot + 1;
            while (_cutMemo.Count <= at) { _cutMemo.Add(new ForestOverlay.Data.CutMemo()); _cutShown.Add(new GUIContent("")); }
            if (_cutMeasure == null) _cutMeasure = CutWidth;
            _cutSize = k.Label;
            // ActionRow's label room, less a gap before the action
            float room = Mathf.Max(0f, w - k.Pad * 2f - MenuRows.ActionWidth(action, k.Value) - 16f - 4f);
            ForestOverlay.Data.CutMemo m = _cutMemo[at];
            m.Update(full.text, room, k.Label, _cutMeasure);
            GUIContent shown = _cutShown[at];
            if (!ReferenceEquals(shown.text, m.Text)) shown.text = m.Text;
            return shown;
        }

        /// How many checkpoint states of the armed spot are on disk (the ask's count).
        public int CheckpointStateCount { get { return _cpUsable.Count; } }

        /// DELETE STATES, after the ask.
        public void DeleteCheckpointStatesNow(Segment asked)
        {
            if (asked == null || _savestates == null) return;
            int n = _savestates.DeleteCheckpointStates(asked);
            _cpStatus.text = "";   // the rows say it (T-1068)
            Ctx.Log.LogInfo("Practice: " + n + " checkpoint state file(s) of '" + asked.Id + "' deleted.");
            _cpLast = -1;
            _cpDirty = true;
        }
    }
}
