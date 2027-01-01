using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Which camera our GL overlays draw into (the run file's half of the
    // debug drawing, T-0474: the input overlay and the practice file's
    // drawers ask it; Game/DebugViews holds the rest, in the practice file).
    //
    // OnRenderObject runs once for EVERY camera that renders - the main
    // view, but also reflection and UI cameras. Drawing a long run line
    // into each of them multiplied the cost for nothing anyone could see.
    // Only the view the player is looking through is drawn: the freecam
    // while it is on, otherwise Camera.main (the camera freecam flies,
    // so it is the world view). If there is no main camera at all, draw
    // everywhere rather than nowhere.
    // ------------------------------------------------------------------
    public static class DrawTarget
    {
        /// Set by FreeCamBehaviour while it is active.
        public static Camera FreeCam;

        /// Holds, at the player, what hangs on the view camera while it is flown (set
        /// beside FreeCam); null = nothing is flown.
        public static Transform StandIn;
        /// Set in each frame in which a replay shows the runner's pause menu or open bag, or the watcher's own
        /// menu is open over it: nothing of ours is drawn into the world then, it would lie over the menu's
        /// backing and the blur (I-0873, I-1051), or over the bag (I-1728). Over by itself.
        public static int CoveredFrame = -100;
        public static bool Covered { get { return Time.frameCount - CoveredFrame <= 1; } }

        private static int _frame = -1;
        private static Camera _main;

        public static bool ShouldDraw()
        {
            if (Covered) return false;
            Camera current = Camera.current;
            if (current == null) return false;

            Camera target = FreeCam;
            if (target == null)
            {
                // Camera.main searches by tag; once a frame is plenty.
                if (Time.frameCount != _frame)
                {
                    _frame = Time.frameCount;
                    _main = Camera.main;
                }
                target = _main;
            }

            if (target == null || current == target) return true;

            PerfCounters.SkippedPasses++;
            return false;
        }

        /// The camera the player looks through: the freecam while it is
        /// on, else the main camera (null when there is none). For world
        /// labels in OnGUI (the replay's markers).
        public static Camera View()
        {
            if (FreeCam != null) return FreeCam;
            if (Time.frameCount != _frame)
            {
                _frame = Time.frameCount;
                _main = Camera.main;
            }
            return _main;
        }

        private static bool _ownTried;
        private static System.Func<object> _own;

        /// The player's own camera, which goes on being theirs while it does not draw: View(), else
        /// LocalPlayer.MainCam. The open inventory switches that off, so there is no Camera.main then,
        /// and what a run reads from it stopped being recorded (I-1205). Null when there is none.
        public static Camera PlayerCamera()
        {
            Camera view = View();
            if (view != null) return view;
            if (!_ownTried)
            {
                _ownTried = true;
                System.Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                _own = FastField.Static<object>(local != null ? local.GetField("MainCam") : null);
            }
            Camera own = _own != null ? _own() as Camera : null;
            return own != null ? own : null;
        }

        /// Wraps a draw for the perf log: call with the Stopwatch
        /// timestamp taken before drawing and the vertices emitted.
        public static void Record(long startTicks, int vertices)
        {
            PerfCounters.DrawPasses++;
            PerfCounters.Vertices += vertices;
            PerfCounters.RenderTicks += System.Diagnostics.Stopwatch.GetTimestamp() - startTicks;
        }
    }
}
