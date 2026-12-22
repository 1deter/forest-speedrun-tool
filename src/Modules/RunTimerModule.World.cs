using ForestOverlay.Data;
using ForestOverlay.Game;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The world around the runner in a run's recording (T-1212, the first of
    // T-1210 to T-1215; decisions.md *Replays: the world's changes*): time
    // of day, weather and wind, twice a second. In the run file for the
    // same reason as the enemies (RunTimerModule.Actors); it only reads.
    // ------------------------------------------------------------------
    public sealed partial class RunTimerModule
    {
        private const float SkyEvery = 0.5f;

        private BepInEx.Configuration.ConfigEntry<bool> _recordWorld;
        private SkyReader _sky;
        private float _skyNext, _skyLast;
        private bool _skyFailed;

        private void InitWorld(Core.ModuleContext ctx)
        {
            _recordWorld = ctx.Config.Bind("Runs", "RecordWorld", true,
                "A run also records the time of day, the weather and the wind, so a replay shows them as they were. Only reads the game.");
            if (!_recordWorld.Value)
            {
                ctx.Log.LogInfo("Replay world: recording is off ([Runs] RecordWorld = false in the config file).");
                return;
            }
            _sky = new SkyReader(ctx.Log);
            Run.Recorder.PropSource += ReadSky;
        }

        private void ReadSky(RunRecorder run, float t, bool full)
        {
            if (!full || _skyFailed) return;
            if (t < _skyLast) _skyNext = 0f;   // another run
            _skyLast = t;
            if (t < _skyNext) return;
            _skyNext = t + SkyEvery;
            SkyTrack track = run.Sky();
            if (track == null) return;
            try { _sky.Read(track, t); }
            catch (System.Exception e)
            {
                _skyFailed = true;
                Ctx.Log.LogWarning("Replay sky: recording stopped, a reading failed: " + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
