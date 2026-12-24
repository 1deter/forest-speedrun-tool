using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Hide the game's black boxes around the caves (T-1072, under T-1066):
    // a view for freecam and noclip, off by default. Its row is Views >
    // WORLD's "Hide black boxes" (DebugViewModule draws it, T-1066); the
    // setting is [DebugViews] HideBlackBoxes, SetHidden over the bridge.
    // Game/CaveBlockers does the work; this holds the setting, the throttle
    // (the groups stream in and out with the caves) and the log line.
    // ------------------------------------------------------------------
    public sealed class CaveBlockersModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Practice; } }
        public override string Id { get { return "caveblockers"; } }
        public override string DisplayName { get { return "Black boxes"; } }
        public override ForestOverlay.Data.Feature Feature { get { return ForestOverlay.Data.Feature.Views; } }
        public override bool IsPracticeOnly { get { return true; } }

        private const float Interval = 2f;
        private ConfigEntry<bool> _hideCfg;
        private bool _on;
        private float _next;

        public bool HiddenOn { get { return _on; } }

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _hideCfg = Ctx.Config.Bind("DebugViews", "HideBlackBoxes", false,
                "Do not draw the game's large black boxes around the caves (they still cast their shadow). For freecam and noclip. Marks practice.");
        }

        /// The switch (Views > WORLD's row, the bridge). Saved.
        public string SetHidden(bool hide)
        {
            if (hide && Ctx.Run.Refuse("freecam", "hiding the black boxes")) return Ctx.Run.RefusedText("Hiding the black boxes");
            if (_hideCfg.Value != hide) _hideCfg.Value = hide;
            Apply();
            return hide ? "hidden " + CaveBlockers.Hidden : "shown";
        }

        public override void Tick()
        {
            // a run that locks freecam starts: back at once, not on the throttle
            if (Time.unscaledTime < _next && !(_on && Ctx.Run.Locks("freecam"))) return;
            _next = Time.unscaledTime + Interval;
            Apply();
        }

        private void Apply()
        {
            // a freecam view: locked with it in a run (RunCategory "freecam")
            bool want = _hideCfg.Value && Host.FeatureShown(Feature) && !Ctx.Run.Locks("freecam");
            if (want)
            {
                bool first = !_on;
                // "freecam ...": the mark belongs to the freecam feature (RunCategory.FeatureOfMark),
                // so a category that allows freecam records a use and one that locks it never gets here.
                if (first) { _on = true; Ctx.Practice.Mark("freecam view: black boxes hidden"); }
                // hidden since before this run began: the run records the use (as the trajectory preview's)
                if (Ctx.Run.Active) Ctx.Run.Use("freecam");
                int took = CaveBlockers.Hide(Ctx.Log);
                // one line for the switch (also with no cave loaded yet), one when a group streams in
                if (first || took > 0) Ctx.Log.LogInfo("Black boxes: hidden " + took + " (" + CaveBlockers.Hidden + " in all).");
            }
            else if (_on)
            {
                _on = false;
                Ctx.Log.LogInfo("Black boxes: shown again (" + CaveBlockers.Show() + ").");
            }
        }

        public override void FeatureTurnedOff(ForestOverlay.Data.Feature f)
        {
            if (f == Feature) Apply();   // at once, not on the throttle (T-1252)
        }

        public override void Shutdown()
        {
            CaveBlockers.Show();
            _on = false;
        }
    }
}
