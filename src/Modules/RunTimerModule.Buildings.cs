using ForestOverlay.Data;
using ForestOverlay.Game;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Each blueprint placed and building finished, into the run (T-2328,
    // Game/BuildWatch): the boxes on the website's maps and the buildings of a
    // live run's ghost. In the run file for the same reason as the enemies
    // (RunTimerModule.Actors); it only reads. Always recorded, as spot runs
    // always did. A recording (RECORD, practice file) takes its own from there.
    // ------------------------------------------------------------------
    public sealed partial class RunTimerModule
    {
        private void InitBuildings(Core.ModuleContext ctx) { BuildWatch.Install(ctx.Log, OverlayPlugin.PluginGuid); }

        private void ShutdownBuildings() { BuildWatch.Uninstall(); }

        /// Each frame, also for a recording: what was caught since the last one goes into the run.
        private void TickBuildings()
        {
            BuildWatch.Running = Run.Recorder.State == RunRecorder.RunState.Running && Segment != null;
            if (!BuildWatch.Running) BuildWatch.Prepare(Ctx.Player);
            BuildWatch.Tick();
            if (BuildWatch.ForRun.Count == 0) return;
            for (int i = 0; BuildWatch.Running && i < BuildWatch.ForRun.Count; i++) Run.Recorder.RecordBuilding(BuildWatch.ForRun[i]);
            BuildWatch.ForRun.Clear();
        }

        /// One line for a finished run that placed or finished any.
        private void LogBuildings(Attempt done)
        {
            if (done == null || done.Buildings.Count == 0) return;
            Ctx.Log.LogInfo("Replay buildings: " + done.Buildings.Count + " placed or finished in the run; reading them took " + BuildWatch.Worst.ToString("0.00") + " ms at the most in a frame.");
        }
    }
}
