using ForestOverlay.Data;
using ForestOverlay.Game;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The runner in a run's recording (T-1079, Game/RunnerReader): where they
    // look, how their body and hands move, what they wear and hold and what
    // is on their screen, for the replay's figure and its first person. In
    // the run file for the same reason as the enemies (RunTimerModule.Actors);
    // it only reads.
    // ------------------------------------------------------------------
    public sealed partial class RunTimerModule
    {
        private bool _recordRunner;

        /// Practice's recordings (RECORD) read through it too, also with [Runs] RecordRunner off.
        public RunnerReader Runner { get; private set; }

        private void InitRunner(Core.ModuleContext ctx)
        {
            Runner = new RunnerReader(ctx.Player, ctx.Inventory, ctx.Log);
            _recordRunner = ctx.Config.Bind("Runs", "RecordRunner", true,
                "A run also records where you look, how your body and hands move, what you wear and hold, and the effects on your screen, so a replay shows you as you were. Only reads the game. Off: the replay's figure only stands, walks and runs.").Value;
            if (!_recordRunner)
            {
                ctx.Log.LogInfo("Replay runner: recording is off ([Runs] RecordRunner = false in the config file).");
                return;
            }
            Run.Recorder.LookSource = Runner.Look;
            Run.Recorder.ScreenSource = Runner.Screen;
            Run.Recorder.AnimSource = Runner.Anim;
            Run.Recorder.BodySource = AnimReader.BodyPlace;   // where the drawn body stood (T-1626)
        }

        /// Each frame: a new player is looked over while no run goes, not in a run's first frame.
        private void TickRunner()
        {
            if (!_recordRunner) return;
            if (Run.Recorder.State == RunRecorder.RunState.Running) return;
            double mean, worst;
            int frames;
            Runner.TakeCost(out mean, out worst, out frames);   // the next run's from its first frame on
            Runner.Prepare();
        }

        /// One line for a finished run: what is in it, and what reading it cost.
        private void LogRunner(Attempt done)
        {
            if (!_recordRunner || done == null) return;
            double mean, worst;
            int frames;
            Runner.TakeCost(out mean, out worst, out frames);
            AnimTrack a = done.Anim;
            Ctx.Log.LogInfo("Replay runner: the run recorded " + done.Looks.Count + " look(s), " +
                            (a != null ? a.LayerKeys.Count + a.FloatKeys.Count + a.YawKeys.Count : 0) + " animation key(s), " +
                            (a != null && a.Look != null ? a.Look.Parts.Count : 0) + " part(s) of the body, " +
                            (done.Screen != null ? done.Screen.Keys.Count : 0) + " screen change(s); reading them took " +
                            (mean * 1000.0).ToString("0") + " us a frame, " + worst.ToString("0.00") + " ms at the most, over " + frames + " frames.");
        }
    }
}
