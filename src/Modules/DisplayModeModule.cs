using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Borderless windowed (T-0587; decisions.md *Borderless windowed*):
    // picked in the game's own Options display row (Game/DisplayModeOption
    // adds it), applied live to the windowed game through its Win32 style
    // (Core/GameWindow; what the Fullscreenizer app does), kept in the
    // config and applied again on the next launch. Display only, no
    // gameplay effect: Core, in the run file and the practice file.
    //
    // A check twice a second puts the style back when Unity takes it away
    // (a resolution change re-creates its window style) and moves the
    // window over its monitor again. Fullscreen coming back after the game
    // was borderless (Alt+Enter) switches it off, and the next window
    // (Alt+Enter again) is borderless once more: the game itself would
    // leave a plain window with a title bar. The Options row is set to what
    // is on each time. Picking Fullscreen or Windowed in the row ends it.
    // ------------------------------------------------------------------
    public sealed class DisplayModeModule : OverlayModule
    {
        public override ModuleKind Kind { get { return ModuleKind.Core; } }
        public override string Id { get { return "displaymode"; } }
        public override string DisplayName { get { return "Display mode"; } }

        private const float CheckEvery = 0.5f;
        private const float Settle = 1f;   // Unity applies a resolution at the frame's end; give it a moment

        private ConfigEntry<bool> _borderless;
        private const float RetryStuck = 30f;   // after MaxApplies in a row, one more try this often

        private float _nextCheck, _settleUntil, _retryAt;
        private bool _wasWindowed, _saidFailure, _saidStuck;
        private bool _aside;   // full screen by Alt+Enter took borderless's place: the next window is borderless again (not kept over a restart)
        private int _applies;   // applies in a row that did not hold (DisplayModes.MaxApplies)
        private uint _savedStyle;

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _borderless = ctx.Config.Bind("Display", "BorderlessWindowed", false,
                "The game window fills its monitor with no title bar or border (picked in the game's Options, " +
                "DISPLAY, as Borderless Windowed). Applied again on every launch.");
            DisplayModeOption.Picked = OnPicked;
            DisplayModeOption.Borderless = () => _borderless.Value;
            DisplayModeOption.Install(ctx.Log, OverlayPlugin.PluginGuid);
            if (_borderless.Value) ctx.Log.LogInfo("Display mode: borderless windowed from the last launch - applied once the window is up.");
            _settleUntil = Time.realtimeSinceStartup + Settle;
        }

        public override void Shutdown()
        {
            DisplayModeOption.Picked = null;
            DisplayModeOption.Borderless = null;
            DisplayModeOption.Uninstall();
        }

        private void OnPicked(DisplayMode mode)
        {
            bool want = mode == DisplayMode.Borderless;
            _aside = false;   // the runner chose: nothing to come back to
            if (want == _borderless.Value) return;   // the row applied another option; this one is unchanged
            _borderless.Value = want;
            _settleUntil = Time.realtimeSinceStartup + Settle;
            if (want)
            {
                _wasWindowed = !Screen.fullScreen;
                Ctx.Log.LogInfo("Display mode: borderless windowed picked in the game's Options (was " + (Screen.fullScreen ? "fullscreen" : "windowed") + ").");
                return;
            }
            Ctx.Log.LogInfo("Display mode: " + (mode == DisplayMode.Fullscreen ? "fullscreen" : "windowed") + " picked in the game's Options - borderless off.");
            if (!Screen.fullScreen) PutFrameBack();
        }

        public override void Tick()
        {
            if (!_borderless.Value && !_aside) return;
            float now = Time.realtimeSinceStartup;
            if (now < _nextCheck) return;
            _nextCheck = now + CheckEvery;
            if (!_borderless.Value && !ComeBack()) return;

            if (!GameWindow.Find())
            {
                if (!_saidFailure && GameWindow.Failure != null && now > 30f)
                {
                    _saidFailure = true;
                    Ctx.Log.LogWarning("Display mode: borderless windowed not applied - " + GameWindow.Failure + ".");
                    Ctx.Notice.Show(NoticeKind.NotDone, "BORDERLESS NOT APPLIED", NoticeRules.Grey(GameWindow.Failure));
                }
                return;
            }

            bool fullScreen = Screen.fullScreen;
            uint style = fullScreen ? 0u : GameWindow.Style();
            bool hasFrame = !fullScreen && DisplayModes.HasFrame(style);
            bool fills = !fullScreen && GameWindow.FillsMonitor();
            bool minimised = !fullScreen && GameWindow.Minimised();
            DisplayStep step = DisplayModes.Next(true, fullScreen, now < _settleUntil, _wasWindowed, hasFrame, fills, minimised);
            if (step != DisplayStep.Apply && !minimised) { _applies = 0; _saidStuck = false; }   // it holds (or is not ours to do)
            switch (step)
            {
                case DisplayStep.LeaveFullscreen:
                    GameWindow.Rect mon;
                    if (GameWindow.Monitor(out mon))
                        Screen.SetResolution(mon.Right - mon.Left, mon.Bottom - mon.Top, false);
                    else
                        Screen.fullScreen = false;
                    _wasWindowed = true;   // asked: fullscreen after the settle is the runner's, not ours
                    _settleUntil = now + Settle;
                    Ctx.Log.LogInfo("Display mode: the game is fullscreen - made windowed for borderless.");
                    break;
                case DisplayStep.Apply:
                    _wasWindowed = true;
                    if (!DisplayModes.ApplyAgain(_applies))
                    {
                        if (!_saidStuck)
                        {
                            _saidStuck = true;
                            _retryAt = now + RetryStuck;
                            Ctx.Log.LogWarning("Display mode: borderless windowed keeps being undone (" + DisplayModes.MaxApplies +
                                " tries in a row) - tried again every " + (int)RetryStuck + " s.");
                            Ctx.Notice.Show(NoticeKind.NotDone, "BORDERLESS NOT HOLDING", "trying again every " + (int)RetryStuck + " s");
                        }
                        if (now < _retryAt) break;
                        _retryAt = now + RetryStuck;
                        _applies = DisplayModes.MaxApplies - 1;   // one more try, not logged again
                    }
                    if (hasFrame) { _savedStyle = style; GameWindow.SetStyle(DisplayModes.Borderless(style)); }
                    bool filled = GameWindow.Fill();
                    if (_applies == 0 && !_saidStuck)   // the first of a streak; repeats are not new actions
                        Ctx.Log.LogInfo("Display mode: borderless windowed applied (" + Screen.width + "x" + Screen.height +
                            (filled ? ", window over its monitor)." : ", the window could not be moved)."));
                    _applies++;
                    break;
                case DisplayStep.GiveUp:
                    _borderless.Value = false;
                    _aside = true;
                    DisplayModeOption.Show(DisplayMode.Fullscreen);
                    Ctx.Log.LogInfo("Display mode: the game went fullscreen (Alt+Enter or a resolution change) - borderless off until it is a window again.");
                    break;
            }
        }

        // Full screen left again without a pick in the Options: borderless is on again, the check goes on and applies it.
        private bool ComeBack()
        {
            if (Screen.fullScreen || !GameWindow.Find()) return false;
            if (!DisplayModes.ComesBack(_aside, false, GameWindow.Minimised(), DisplayModes.HasFrame(GameWindow.Style()))) return false;
            _aside = false;
            _borderless.Value = true;
            _wasWindowed = true;
            DisplayModeOption.Show(DisplayMode.Borderless);
            Ctx.Log.LogInfo("Display mode: the game is a window again - borderless windowed back on.");
            return true;
        }

        // Windowed again: the title bar and border back, the window left where it is.
        private void PutFrameBack()
        {
            if (!GameWindow.Find()) return;
            uint style = GameWindow.Style();
            if (DisplayModes.HasFrame(style)) return;
            GameWindow.SetStyle(DisplayModes.Restored(style, _savedStyle));
            GameWindow.Refresh();
        }
    }
}
