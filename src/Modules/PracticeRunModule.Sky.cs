using ForestOverlay.Data;
using ForestOverlay.Game;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // WATCH's world: what the run took, cut and chopped (T-1210; Game/
    // WorldStage, Data/WorldPlay), and its time of day, weather and wind
    // (T-1212; Game/SkyStage, Data/SkyTrack). All of it follows the replay's clock, jumps on the bar included,
    // and is the game's again at its end. Off with `[Runs] ReplayWorld`
    // in the config file (no row: it would need a mock).
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private BepInEx.Configuration.ConfigEntry<bool> _replayWorldCfg;
        private SkyStage _skyStage;
        private Attempt _skyFor;
        private WorldStage _worldStage;
        private Attempt _worldFor;

        private void InitReplaySky(Core.ModuleContext ctx)
        {
            _replayWorldCfg = ctx.Config.Bind("Runs", "ReplayWorld", true,
                "Replays: WATCH shows the time of day, the weather and the wind of the run, and what it took, cut and chopped. All is put back when it ends.");
            _skyStage = new SkyStage(ctx.Log);
            _worldStage = new WorldStage(ctx.Log);
            WorldPace.Released = EndReplaySky;
        }

        private void StartReplaySky(Attempt src)
        {
            EndReplaySky();
            if (!_replayWorldCfg.Value || src == null || MenuClose.Multiplayer()) return;
            _skyFor = src;
            try { _skyStage.Begin(src.Sky); }
            catch (System.Exception e) { SkyFailed(e); }
            _worldFor = src;
            try { _worldStage.Set(src.World, src.Props); }
            catch (System.Exception e) { WorldFailed(e); }
        }

        private void TickReplaySky(Attempt src, float t)
        {
            if (src == null || GameLoading.Now) return;
            if (ReferenceEquals(_skyFor, src))
            {
                try { _skyStage.Show(src.Sky, t); }
                catch (System.Exception e) { SkyFailed(e); }
            }
            if (!ReferenceEquals(_worldFor, src)) return;
            try { _worldStage.Show(t, _replayCam.Camera != null ? _replayCam.Camera.transform.position : PlayerPosition()); }
            catch (System.Exception e) { WorldFailed(e); }
        }

        private void WorldFailed(System.Exception e)
        {
            Ctx.Log.LogWarning("Replay world: the run's changes are not shown, " + e.GetType().Name + ": " + e.Message);
            _worldFor = null;
            _worldStage.Clear();
        }

        private void SkyFailed(System.Exception e)
        {
            // The replay goes on without it, everything put back.
            if (e.InnerException != null) e = e.InnerException;
            Ctx.Log.LogWarning("Replay sky: stopped, a frame failed: " + e.GetType().Name + ": " + e.Message);
            _skyFor = null;
            _skyStage.Release();
        }

        private void EndReplaySky()
        {
            _skyFor = _worldFor = null;
            if (_skyStage != null) _skyStage.Release();
            if (_worldStage != null) _worldStage.Clear();
        }
    }
}
