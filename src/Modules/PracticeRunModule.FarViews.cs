using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Far things in a replay as they were beside the runner (T-1226,
    // Game/FarViews).
    //
    // Near views come in on the game's time, half a second to a second of
    // it. So a replay that stands gets a moment of it after a jump, once
    // the camera rests (WorldPace.Settle, as a cave switch does), and a
    // spot that waits for the first input lets the world run that long
    // before it stops it.
    //
    // What the watcher stands on (a rock, a cave's floor) can lose its
    // collider with its near look: once the camera is far off, the body is
    // held still, and after the replay until there is ground under it.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private const float FarFrom = 30f;      // metres the camera goes before near views are missed
        private const float NearFrom = 10f;     // and the runner, in a paused replay that looks at them: small bushes have theirs within 10 m, trees 15 (T-2848)
        private const float ComeIn = 1.5f;      // seconds for them to come in
        private const float RestsFor = 0.3f;    // seconds: the camera has stopped
        private const float NoFades = 3f;       // seconds after a jump: a jump back soon after finds nothing old lying about (T-2274)

        private BepInEx.Configuration.ConfigEntry<bool> _farViewsCfg;
        private FarViews _farViews;
        private FarCells _farCells;     // what stands there at all
        private SoundEar _ear;         // and its water and wind
        private bool _farHeld, _farStood, _stoodBefore;   // held for this; stood on something then, at WATCH
        private float _farUntil, _comingUntil;            // unscaled; game time
        private Vector3 _nearAt, _restsAt;                // the near views are in there; the camera's last place
        private Vector3 _nearRunner;                      // where the runner was then: turning the view round them is no jump
        private float _restsFrom;

        private void InitFarViews(Core.ModuleContext ctx)
        {
            _farViewsCfg = ctx.Config.Bind("Runs", "ReplayFarViews", true,
                "Replays: trees, bushes, rocks and small plants near the runner look as they do up close, also far from where you stand. Off = as they look from where you stand. Needs ReplayWorld.");
            _farViews = new FarViews(ctx.Log);
            _farViews.Install(OverlayPlugin.PluginGuid);
            _farCells = new FarCells(ctx.Log);
            _farCells.Install(OverlayPlugin.PluginGuid);
            _ear = new SoundEar(ctx.Log);
            _ear.Install(OverlayPlugin.PluginGuid);
        }

        /// Once the camera stands for this frame.
        private void LendFarViews(Vector3 runner)
        {
            if (!_replayWorldCfg.Value || GameLoading.Now || MenuClose.Multiplayer() || _replayCam.Camera == null) { _ear.Return(); return; }
            Vector3 at = _replayCam.Camera.transform.position;
            _ear.Lend(at);
            if (!_farViewsCfg.Value) return;
            bool on = _farViews.Lent;
            _farViews.Lend(at);
            if (!_farViews.Lent) return;
            _farCells.Lend(at);
            if (!on) { _nearAt = _restsAt = at; _nearRunner = runner; _farStood = Ctx.Bridge.StandsOnGround(); PoolFade.CutFor(NoFades); }
            if ((at - _restsAt).sqrMagnitude > 0.25f) { _restsAt = at; _restsFrom = Time.unscaledTime; }
            // While it plays the views follow the camera, and only a jump is further than that in one frame.
            bool far = (at - _nearAt).sqrMagnitude > FarFrom * FarFrom ||
                       _clock.Paused && _camView != ReplayView.Free && (runner - _nearRunner).sqrMagnitude > NearFrom * NearFrom;
            if (far) PoolFade.CutFor(NoFades);
            if (!_barScrub && (!_clock.Paused || far && Time.unscaledTime - _restsFrom > RestsFor))
            {
                _nearAt = at;
                _nearRunner = runner;
                if (far) WorldPace.Settle();
            }
            if (!_farHeld && (at - PlayerPosition()).sqrMagnitude < FarFrom * FarFrom) return;
            _farHeld = true;
            _farUntil = 0f;
            Ctx.Bridge.HoldBody();
        }

        private void EndFarViews()
        {
            // Put back where they stood at WATCH, not where the start had them.
            if (_placeKept) _farStood = _stoodBefore;
            if (_farHeld) _comingUntil = Time.time + ComeIn;
            if (_farViews.Lent) PoolFade.CutFor(NoFades);
            _ear.Return();
            PutBack("far cells", _farCells.Return);
            _farViews.Return();
        }

        // The world by the watcher is still coming back from a replay.
        private bool NearViewsComing { get { return Time.time < _comingUntil; } }

        /// `wait`: the watcher is back where they stood, whose ground may still be on its way.
        private void LetBodyGo(bool wait)
        {
            if (!_farHeld) return;
            _farUntil = wait ? Time.unscaledTime + ComeIn : 0f;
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
            _farCells.Tick(PlayerPosition());
            if (!_farHeld || _camOn) return;
            if (!_farStood || !Ctx.Player.Found || Time.unscaledTime >= _farUntil || Ctx.Bridge.StandsOnGround()) FreeBody();
            else Ctx.Bridge.HoldBody();
        }
    }
}
