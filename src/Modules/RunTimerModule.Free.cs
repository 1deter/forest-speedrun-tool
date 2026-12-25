using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The free timer (T-0749, author 2026-12-13): a manual timer for
    // untimed play, drawn where the splits panel sits and in its look. The
    // show / hide key steps it (start, stop, hide) while no run or spot is
    // timed; a timed run or spot hides it and takes the key back.
    // ------------------------------------------------------------------
    public sealed partial class RunTimerModule
    {
        public readonly FreeTimer Free = new FreeTimer();

        /// A run or spot is timed: the show / hide key is the splits panel's.
        public bool AutoTiming { get { return Timing && Segment != null; } }

        private static readonly GUIContent FreeTitle = new GUIContent("Free timer");
        private readonly GUIContent[] _freeNames = MakeContents(FreeTimer.MaxSplits);
        private readonly GUIContent[] _freeTimes = MakeContents(FreeTimer.MaxSplits);
        private readonly GUIContent[] _freeSegs = MakeContents(FreeTimer.MaxSplits);
        private readonly char[] _freeChars = new char[TimerText.MaxLength];
        private int _freeRevision = -1, _freeDecimals = -1;

        private static GUIContent[] MakeContents(int n)
        {
            GUIContent[] a = new GUIContent[n];
            for (int i = 0; i < n; i++) a[i] = new GUIContent("");
            return a;
        }

        private void TickFree()
        {
            Free.Tick(Time.unscaledDeltaTime);
            if (Free.Shown && AutoTiming)
            {
                bool wasRunning = Free.Running;
                Free.Reset();
                Ctx.Log.LogInfo("Free timer: hidden, a run or spot is timed now.");
                if (wasRunning) Ctx.Notice.Show(NoticeKind.Happened, "FREE TIMER STOPPED", NoticeRules.RunIsTimed);
            }
            // The split rows' text, rebuilt only when the splits change (not in OnGUI).
            int dec = TimeDecimals.Value;
            if (Free.Revision == _freeRevision && dec == _freeDecimals) return;
            _freeRevision = Free.Revision;
            _freeDecimals = dec;
            for (int i = 0; i < Free.SplitCount; i++)
            {
                _freeNames[i].text = (Free.FirstNumber + i).ToString();
                _freeTimes[i].text = Clock(Free.SplitAt(i), dec);
                float seg = Free.SegmentAt(i);
                // Split 1's segment is its time: said once (I-0150).
                _freeSegs[i].text = float.IsNaN(seg) || Free.FirstNumber + i == 1 ? "" : Clock(seg, dec);
            }
        }

        private string Clock(float seconds, int dec)
        {
            int n = TimerText.Write(_freeChars, seconds, dec);
            return new string(_freeChars, 0, n);
        }

        private string FreeWord()
        {
            return Free.Running ? "started" : Free.Shown ? "stopped at " + Clock(Free.Elapsed, 2) : "hidden";
        }

        // The free timer's own keys act only in untimed play (the run's keys have the timed one).
        private bool FreeKeyRefused(string what)
        {
            if (!AutoTiming) return false;
            Ctx.Log.LogInfo("Free timer: " + what + " not taken, a run or spot is timed.");
            Ctx.Notice.Show(NoticeKind.NotDone, "FREE TIMER NOT STARTED", NoticeRules.RunIsTimed);
            return true;
        }

        private void FreeStartStop()
        {
            if (FreeKeyRefused("start / stop")) return;
            Free.StartStop();
            Ctx.Log.LogInfo("Free timer: " + FreeWord() + " by the start / stop key.");
        }

        private void FreeReset()
        {
            if (FreeKeyRefused("reset")) return;
            Free.Reset();
            Ctx.Log.LogInfo("Free timer: reset.");
        }

        private void FreeSplit()
        {
            if (FreeKeyRefused("split")) return;
            if (!Free.Split()) return;
            Ctx.Log.LogInfo("Free timer: split " + (Free.FirstNumber + Free.SplitCount - 1) + " at " + Clock(Free.Elapsed, 2) + ".");
            SayFreeSplit("SPLIT");
        }

        private void FreeUndoSplit()
        {
            if (FreeKeyRefused("undo split")) return;
            if (Free.SplitCount == 0) return;
            string line = FreeSplitText();   // the one taken back
            if (!Free.UndoSplit()) return;
            Ctx.Log.LogInfo("Free timer: last split taken back.");
            if (Look == TimerLook.ClockOnly) Ctx.Notice.Repeat("SPLIT UNDONE", line);
        }

        // The Clock only look draws no split rows, so the key's answer is a short notice (I-0147).
        private void SayFreeSplit(string what)
        {
            if (Look == TimerLook.ClockOnly) Ctx.Notice.Repeat(what, FreeSplitText());
        }

        private string FreeSplitText()
        {
            int i = Free.SplitCount - 1, number = Free.FirstNumber + i, dec = TimeDecimals.Value;
            float seg = Free.SegmentAt(i);
            return NoticeRules.FreeSplitLine(number, Clock(Free.SplitAt(i), dec), float.IsNaN(seg) || number == 1 ? "" : Clock(seg, dec));
        }

        /// At the splits panel's place, in its look: a title, the splits
        /// (number, time, segment), the clock (grey while stopped).
        private void DrawFreePanel()
        {
            EnsureTimerStyles();
            EnsureClockStyle();
            TimerLook look = Look;
            float w = Mathf.Clamp(_panelWidth.Value, MinPanelW, HudUi.VW);
            int rows = Free.SplitCount;
            bool clockOnly = look == TimerLook.ClockOnly;
            // the clock under a rule when splits stand above it (not compact), as the run timer's (T-2544)
            float rule = !clockOnly && rows > 0 && look != TimerLook.Compact ? 3f : 0f;
            float h = clockOnly ? TimerH + 8f : PadTop + TitleH + 6f + rows * RowH + rule + TimerH + 6f;
            float px = HudUi.PosX(_panelX.Value, w), py = HudUi.PosY(_panelY.Value);
            float x = px < 0f ? HudUi.VW - w - RightMargin : Mathf.Clamp(px, 0f, Mathf.Max(0f, HudUi.VW - w));
            float y = Mathf.Clamp(py, 0f, Mathf.Max(0f, HudUi.VH - h));
            GUIStyle st = Free.Running ? _timerStyle : _timerGrey;
            if (clockOnly)
            {
                float bw = Mathf.Min(w, ClockWidth(Free.Elapsed) + 2f * PadX);
                Rect box = new Rect(x + w - bw, y, bw, h);
                DrawBackdrop(box, Opacity);
                DrawClock(box.x + PadX, y + 4f, bw - 2f * PadX, Free.Elapsed, st);
                return;
            }
            DrawBackdrop(new Rect(x, y, w, h), Opacity);
            bool compact = look == TimerLook.Compact;
            float ix = x + PadX, iw = w - 2f * PadX;
            float cy = y + PadTop;
            CrispText.Label(new Rect(ix, cy, iw, TitleH), FreeTitle, compact ? _tTitleR : _tTitle);
            cy += TitleH + 6f;
            if (!compact && rows > 0) Band(new Rect(x, cy - 3f, w, 1f), SeparatorColour);
            float colW = 76f + 12f * TimeDecimals.Value;
            for (int i = 0; i < rows; i++)
            {
                CrispText.Label(new Rect(ix, cy, iw - 2f * colW, RowH), _freeNames[i], _tName);
                CrispText.Label(new Rect(ix + iw - 2f * colW, cy, colW, RowH), _freeSegs[i], _tCellDim);
                CrispText.Label(new Rect(ix + iw - colW, cy, colW, RowH), _freeTimes[i], _tCell);
                cy += RowH;
            }
            if (rule > 0f) { Band(new Rect(x, cy + 1f, w, 1f), SeparatorColour); cy += rule; }
            DrawClock(ix, cy, iw, Free.Elapsed, st);
        }
    }
}
