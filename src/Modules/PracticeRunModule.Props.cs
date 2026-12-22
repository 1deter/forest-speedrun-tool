using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // WATCH shows the bombs a run threw and what blew up (T-1190;
    // decisions.md *Replays: bombs, bodies, prompts and menus*): copies
    // that can hurt nobody (Game/PropStage), only for a run that recorded
    // them (Data/PropTrack) and only while the replay is on.
    //
    // No setting on screen: `[Runs] ReplayProps` in the config file turns
    // it off (a row would need a mock first).
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private ConfigEntry<bool> _replayPropsCfg;
        private readonly PropStage _props = new PropStage();
        private Attempt _propsFor;

        private void InitReplayProps(ModuleContext ctx)
        {
            _replayPropsCfg = ctx.Config.Bind("Runs", "ReplayProps", true,
                "Replays: WATCH shows the bombs a run threw and its explosions, as copies that do no damage.");
        }

        /// WATCH started, or it switched to another run.
        private void StartReplayProps(Attempt src)
        {
            EndReplayProps();
            if (_replayPropsCfg == null || !_replayPropsCfg.Value || src == null || src.Props == null || src.Props.Empty) return;
            _propsFor = src;
            try { _props.Set(src.Props, Ctx.Log); }
            catch (System.Exception e) { StopReplayProps("setting them up failed", e); }
        }

        /// Every frame of WATCH, at the clock's time.
        private void TickReplayProps(Attempt src, float t, float played)
        {
            if (src == null || !ReferenceEquals(_propsFor, src) || GameLoading.Now) return;
            try { _props.Show(t, played); }
            catch (System.Exception e) { StopReplayProps("a frame failed", e); }
        }

        // The replay goes on without them.
        private void StopReplayProps(string what, System.Exception e)
        {
            Ctx.Log.LogWarning("Replay props: not shown, " + what + ": " + e.GetType().Name + ": " + e.Message);
            EndReplayProps();
        }

        /// WATCH ended, however it did.
        private void EndReplayProps()
        {
            if (_propsFor == null) return;
            _propsFor = null;
            _props.Clear();
        }
    }
}
