using System.Diagnostics;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Where the frame of a finish goes (T-2650: 44 to 60 ms on the PC, of
    // which FinishMemory's steps were 11 to 13). Dev build only. One line
    // two seconds after a finish: that frame, the second before it and the
    // longest frame after it, each with the engine's phases and what the
    // plugin's own Update and OnGUI took. "Ours" leaves out the Harmony
    // patches, the replay's LateUpdate and the other components. Reads only.
    // ------------------------------------------------------------------
    public static class FinishFrame
    {
        private const float Follow = 2f;
        private static readonly FinishFrames Frames = new FinishFrames(2048);   // 3 s at 600 fps
        private static readonly double PerMs = 1000.0 / Stopwatch.Frequency;
        private static FrameShare _now;
        private static long _update, _gui, _card;
        private static int _finish = -1;
        private static float _until;
        private static string _cardNote = "";

        /// The plugin's Update begins: the frame before it is known now.
        public static void UpdateBegins(ManualLogSource log)
        {
            _update = Stopwatch.GetTimestamp();
            _now.Number = Time.frameCount - 1;
            _now.Ms = Time.unscaledDeltaTime * 1000f;
            _now.CleanUps = FrameTimer.CleanUpsInLast;
            bool step;
            FrameTimer.MarkFrameStart();
            FrameTimer.Timeline.LastPhases(Stopwatch.Frequency, out _now.Waiting, out _now.Physics, out _now.Scripts, out _now.Drawing, out step);
            Frames.Add(_now);
            _now = new FrameShare();
            if (_finish < 0 || Time.realtimeSinceStartup < _until) return;
            log.LogInfo("Finish frame: " + Frames.Describe(_finish) + _cardNote + ".");
            _finish = -1;
        }

        public static void UpdateEnds() { _now.Update += Since(_update); }
        public static void GuiBegins() { _gui = Stopwatch.GetTimestamp(); }
        public static void GuiEnds() { _now.Gui += Since(_gui); }
        public static void CardBegins() { _card = Stopwatch.GetTimestamp(); }

        /// `ready`: its letters were drawn ahead and are still kept.
        public static void CardEnds(bool ready)
        {
            _now.Card += Since(_card);
            if (_finish == Time.frameCount) _cardNote = ready ? "; the card was prepared" : "; the card was NOT prepared";
        }

        /// A run finishes in this frame.
        public static void Finished()
        {
            _finish = Time.frameCount;
            _until = Time.realtimeSinceStartup + Follow;
            _cardNote = "; no card was drawn in it";
        }

        private static float Since(long from) { return (float)((Stopwatch.GetTimestamp() - from) * PerMs); }
    }
}
