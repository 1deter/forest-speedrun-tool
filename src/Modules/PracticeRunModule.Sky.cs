using ForestOverlay.Data;
using ForestOverlay.Game;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // WATCH's time of day, weather and wind (T-1212; Game/SkyStage, Data/
    // SkyTrack): they follow the replay's clock, jumps on the bar included,
    // and are the game's again at its end. Off with `[Runs] ReplayWorld`
    // in the config file (no row: it would need a mock).
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private BepInEx.Configuration.ConfigEntry<bool> _replayWorldCfg;
        private SkyStage _skyStage;
        private Attempt _skyFor;

        private void InitReplaySky(Core.ModuleContext ctx)
        {
            _replayWorldCfg = ctx.Config.Bind("Runs", "ReplayWorld", true,
                "Replays: WATCH shows the time of day, the weather and the wind of the run. They are put back when it ends.");
            _skyStage = new SkyStage(ctx.Log);
            WorldPace.Released = EndReplaySky;
        }

        private void StartReplaySky(Attempt src)
        {
            EndReplaySky();
            if (!_replayWorldCfg.Value || src == null || MenuClose.Multiplayer()) return;
            _skyFor = src;
            try { _skyStage.Begin(src.Sky); }
            catch (System.Exception e) { SkyFailed(e); }
        }

        private void TickReplaySky(Attempt src, float t)
        {
            if (src == null || !ReferenceEquals(_skyFor, src) || GameLoading.Now) return;
            try { _skyStage.Show(src.Sky, t); }
            catch (System.Exception e) { SkyFailed(e); }
        }

        private void SkyFailed(System.Exception e)
        {
            // The replay goes on without it, everything put back.
            if (e.InnerException != null) e = e.InnerException;
            Ctx.Log.LogWarning("Replay sky: stopped, a frame failed: " + e.GetType().Name + ": " + e.Message);
            EndReplaySky();
        }

        private void EndReplaySky()
        {
            _skyFor = null;
            if (_skyStage != null) _skyStage.Release();
        }
    }
}
