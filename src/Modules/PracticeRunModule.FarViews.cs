using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Far things in a replay as they were beside the runner (T-1226,
    // Game/FarViews). With the game looking from the replay camera, what
    // the watcher stands on (a rock, a cave's floor) can lose its collider
    // with its near look: once the camera is far off, the body is held
    // still, and after the replay until there is ground under it again.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private const float HoldFrom = 30f;     // metres from the body to the camera
        private const float GroundWait = 1.5f;  // seconds at most until the ground is back

        private BepInEx.Configuration.ConfigEntry<bool> _farViewsCfg;
        private FarViews _farViews;
        private bool _farHeld, _farStood;
        private float _farUntil;

        private void InitFarViews(Core.ModuleContext ctx)
        {
            _farViewsCfg = ctx.Config.Bind("Runs", "ReplayFarViews", true,
                "Replays: trees, bushes, rocks and small plants near the runner look as they do up close, also far from where you stand. Off = as they look from where you stand. Needs ReplayWorld.");
            _farViews = new FarViews(ctx.Log);
            _farViews.Install(OverlayPlugin.PluginGuid);
        }

        /// Once the camera stands for this frame.
        private void LendFarViews()
        {
            if (!_farViewsCfg.Value || !_replayWorldCfg.Value || GameLoading.Now || MenuClose.Multiplayer() || _replayCam.Camera == null) return;
            Vector3 at = _replayCam.Camera.transform.position;
            _farViews.Lend(at);
            if (!_farViews.Lent) return;
            if (!_farHeld && (at - PlayerPosition()).sqrMagnitude < HoldFrom * HoldFrom) return;
            _farHeld = true;
            _farUntil = 0f;
            Ctx.Bridge.HoldBody();
            _farStood = PlayerTeleport.HeldOnGround;
        }

        /// `wait`: the watcher is back where they stood, whose ground may still be on its way.
        private void LetBodyGo(bool wait)
        {
            if (!_farHeld) return;
            _farUntil = wait ? Time.unscaledTime + GroundWait : 0f;
            if (!wait) FreeBody();
        }

        private void FreeBody()
        {
            _farHeld = false;
            _farUntil = 0f;
            if (!_bodyHeld) Ctx.Bridge.ReleaseBody();   // else the wait for the first move holds it
        }

        private void TickFarViews()
        {
            _farViews.Tick();
            if (!_farHeld || _camOn) return;
            if (_bodyHeld || !Ctx.Player.Found || Time.unscaledTime >= _farUntil || !Ctx.Bridge.GroundMissing(_farStood)) FreeBody();
            else Ctx.Bridge.HoldBody();
        }
    }
}
