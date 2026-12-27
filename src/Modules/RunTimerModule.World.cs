using ForestOverlay.Data;
using ForestOverlay.Game;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The world around the runner in a run's recording (T-1212, the first of
    // T-1210 to T-1215; decisions.md *Replays: the world's changes*): time
    // of day, weather and wind, twice a second, each pickup taken, bush
    // cut and tree chopped as it happens (Game/WorldWatch), and what moves or
    // breaks while it does (Game/PartWatch). In the run file for the
    // same reason as the enemies (RunTimerModule.Actors); it only reads.
    // ------------------------------------------------------------------
    public sealed partial class RunTimerModule
    {
        private const float SkyEvery = 0.5f;
        private const float StartedBy = 0.25f;   // what happened this long before the clock is the run's first frame

        private BepInEx.Configuration.ConfigEntry<bool> _recordWorld;
        private SkyReader _sky;
        private float _skyNext, _skyLast;
        private bool _skyFailed;
        private bool _worldWere, _worldWatched, _recordBuildings, _recordStones;

        private void InitWorld(Core.ModuleContext ctx)
        {
            _recordWorld = ctx.Config.Bind("Runs", "RecordWorld", true,
                "A run also records the time of day, the weather and the wind, what you take, cut and chop, and the doors, lifts, fires, traps and rides that move, so a replay shows it. Only reads the game.");
            if (!_recordWorld.Value)
            {
                ctx.Log.LogInfo("Replay world: recording is off ([Runs] RecordWorld = false in the config file).");
                return;
            }
            _sky = new SkyReader(ctx.Log);
            Run.Recorder.PropSource += Counted("sky", ReadSky);
            WorldWatch.Install(ctx.Log, OverlayPlugin.PluginGuid);
            BurnWatch.Install(ctx.Log, OverlayPlugin.PluginGuid);
            Run.Recorder.PropSource += Counted("trees", WorldWatch.Read);
            PartWatch.Install(ctx.Log, OverlayPlugin.PluginGuid, ctx.Player);
            Run.Recorder.PropSource += Counted("moving parts", PartWatch.Read);
            _recordBuildings = ctx.Config.Bind("Runs", "RecordBuildings", true,
                "A run also records every building near you as it is drawn, so a replay shows it as it was. Only reads the game. Needs RecordWorld.").Value;
            if (_recordBuildings)
            {
                SceneWatch.Install(ctx.Log, ctx.Player);
                Run.Recorder.PropSource += Counted("buildings", SceneWatch.Read);
            }
            _recordStones = ctx.Config.Bind("Runs", "RecordLooseStones", true,
                "A run also records the loose stones and sticks that lie within 40 m of you, so a replay shows those and not its own. Only reads the game. Needs RecordWorld.").Value;
            if (_recordStones)
            {
                LooseWatch.Install(ctx.Log, ctx.Player);
                Run.Recorder.PropSource += Counted("loose stones", LooseWatch.Read);
            }
            _worldWatched = true;
        }

        private void ShutdownWorld()
        {
            if (_worldWatched)
            {
                WorldWatch.Uninstall();
                BurnWatch.Uninstall();
                PartWatch.Uninstall();
                SceneWatch.Recording = LooseWatch.Recording = false;
                SceneWatch.Reset();
                LooseWatch.Reset();
            }
            _worldWatched = false;
        }

        /// Each frame, beside the actors: what changed since the last one goes
        /// into the run; a run that began or ended starts clean.
        private void TickWorld()
        {
            if (!_worldWatched) return;
            bool running = Run.Recorder.State == RunRecorder.RunState.Running;
            if (running != _worldWere)
            {
                _worldWere = running;
                if (running) { WorldWatch.KeepRecent(StartedBy); BurnWatch.Begin(); }
                else WorldWatch.Reset();
                PartWatch.Reset();
                SceneWatch.Reset();
                LooseWatch.Reset();
            }
            // An armed spot listens too: the pickup that starts the clock comes first (T-1369).
            bool armed = Run.Recorder.State == RunRecorder.RunState.Armed;
            WorldWatch.Recording = running || armed;
            PartWatch.Recording = running;
            SceneWatch.Recording = running && _recordBuildings;
            LooseWatch.Recording = running && _recordStones;
            BurnWatch.Tick(running || armed);
            if (armed) { WorldWatch.Tick(); WorldWatch.KeepRecent(StartedBy); }
            if (!running && _recordBuildings) SceneWatch.Prepare();
            if (!running && _recordStones) LooseWatch.Prepare();
            if (!running) return;
            WorldWatch.Tick();
            PartWatch.Tick();
            for (int i = 0; i < WorldWatch.Pending.Count; i++)
            {
                WorldWatch.Change c = WorldWatch.Pending[i];
                Run.Recorder.RecordWorld(c.Kind, c.P, c.Name, c.State, UnityEngine.Time.unscaledTime - c.At);
            }
            WorldWatch.Pending.Clear();
        }

        /// One line for a finished run that changed anything.
        private void LogWorld(Attempt done)
        {
            if (done == null) return;
            int changes = done.World != null ? done.World.Marks.Count : 0, parts = done.Parts != null ? done.Parts.Parts.Count : 0;
            if (changes + parts > 0) Ctx.Log.LogInfo("Replay world: the run recorded " + changes + " change(s) and " + parts + " moving part(s) of the world.");
            if (done.Scene != null) Ctx.Log.LogInfo("Replay buildings: the run recorded " + done.Scene.Things.Count + " building(s), " + done.Scene.Pieces.Count + " mesh(es), " + done.Scene.Keys.Count + " change(s).");
            if (done.Scene != null && !done.Scene.Loose.Empty) Ctx.Log.LogInfo("Replay stones: the run recorded " + done.Scene.Loose.Things.Count + " loose stone(s) and stick(s).");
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
