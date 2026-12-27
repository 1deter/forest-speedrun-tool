using ForestOverlay.Data;
using ForestOverlay.Game;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // WATCH's world: what the run took, cut and chopped (T-1210; Game/
    // WorldStage, Data/WorldPlay), and its time of day, weather and wind
    // (T-1212; Game/SkyStage, Data/SkyTrack), and the runner's health dial
    // (T-1219; Game/DialShow). All of it follows the replay's clock, jumps on the bar included,
    // and is the game's again at its end. Off with `[Runs] ReplayWorld`
    // in the config file (no row: it would need a mock), the dial excepted.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private BepInEx.Configuration.ConfigEntry<bool> _replayWorldCfg, _replayBuildingSceneCfg;
        private SkyStage _skyStage;
        private StandStill _stand;   // the watcher's own fires, food and the like
        private BushVisitor _bushes;   // the runner's way through the bushes
        private Attempt _skyFor;
        private WorldStage _worldStage;
        private BurnStage _burnStage;
        private PartStage _partStage;
        private SceneStage _sceneStage;
        private Attempt _worldFor;
        private DialShow _dialShow;
        private Attempt _dialFor;
        private bool _blackNow;

        private void InitReplaySky(Core.ModuleContext ctx)
        {
            _replayWorldCfg = ctx.Config.Bind("Runs", "ReplayWorld", true,
                "Replays: WATCH shows the time of day, the weather and the wind of the run, and what it took, cut and chopped. All is put back when it ends.");
            _skyStage = new SkyStage(ctx.Log);
            NoteWakes(ctx);
            NavGather.Install(OverlayPlugin.PluginGuid, ctx.Log);
            _stand = new StandStill();
            _stand.Install(OverlayPlugin.PluginGuid, ctx.Log);
            _bushes = new BushVisitor(ctx.Log);
            _worldStage = new WorldStage(ctx.Log);
            _burnStage = new BurnStage(ctx.Log, _worldStage);
            _replayBuildingSceneCfg = ctx.Config.Bind("Runs", "ReplayBuildingScene", true,
                "Replays: WATCH shows the buildings near the runner mesh by mesh as the run drew them, and the loose stones and sticks on the ground where the run had them. Off = the older way, from models of what was built and used. Needs ReplayWorld.");
            _sceneStage = new SceneStage(ctx.Log);
            _partStage = new PartStage(ctx.Log, _buildings, _sceneStage);
            _buildings.Covered = _sceneStage.Covers;
            _dialShow = new DialShow(ctx.Log);
            WorldPace.Released = EndReplaySky;
            InitFarViews(ctx);
        }

        // What a WATCH and a restore ask the world for, noted as it wakes instead (T-2616).
        private static void NoteWakes(Core.ModuleContext ctx)
        {
            System.Collections.Generic.List<System.Type> types = new System.Collections.Generic.List<System.Type>(), enabled = new System.Collections.Generic.List<System.Type>();
            System.Collections.Generic.List<PartKind> kinds = PartTable.All();
            for (int i = 0; i < kinds.Count; i++) if (!types.Contains(kinds[i].Type)) types.Add(kinds[i].Type);
            foreach (string name in new[] { "GreebleZone", "GreebleZonesManager", "TheForest.Items.World.PickUp", WorldWatch.ClothingType, "LOD_Base", "animalHealth", "lb_BirdController", "gooseController", "TheForest.UI.VirtualCursor" })
            {
                System.Type t = PartTable.FindType(name);
                if (t != null && !types.Contains(t)) types.Add(t);
                if (t != null && name == "GreebleZone") enabled.Add(t);   // its OnEnable sets up its data (IL, game-notes *Greebles*)
            }
            WakeNotes.Install(OverlayPlugin.PluginGuid, types, enabled, ctx.Log);
        }

        private void StartReplaySky(Attempt src)
        {
            EndReplaySky();
            if (src == null || MenuClose.Multiplayer()) return;
            PutBack("own fires and food", _stand.Begin);   // before the first rain; whatever of the world is shown, the game's time runs
            WatchCost.Lap("own fires and food held");
            _dialFor = src;
            _dialShow.Set(src);
            if (!_replayWorldCfg.Value) return;
            _skyFor = src;
            try { _skyStage.Begin(src.Sky); }
            catch (System.Exception e) { SkyFailed(e); }
            WatchCost.Lap("dial and sky");
            _worldFor = src;
            try
            {
                _worldStage.Set(src.World, src.Props);
                WatchCost.Lap("trees and pickups");
                _burnStage.Set(src.World);
                WatchCost.Lap("burning plants");
                if (_replayBuildingSceneCfg.Value) _sceneStage.Set(src, _replayPromptsCfg.Value);
                WatchCost.Lap("buildings");
                _partStage.Set(src);
                WatchCost.Lap("moving parts");
            }
            catch (System.Exception e) { WorldFailed(e); }
        }

        private void TickReplaySky(Attempt src, float t)
        {
            if (src == null || GameLoading.Now) return;
            _stand.Tick();
            if (ReferenceEquals(_dialFor, src))
            {
                try { _dialShow.Show(t); }
                catch (System.Exception e)
                {
                    Ctx.Log.LogWarning("Replay dial: the watcher's own stays, " + e.GetType().Name + ": " + e.Message);
                    _dialFor = null;
                    _dialShow.Clear();
                }
            }
            if (ReferenceEquals(_skyFor, src))
            {
                try { _skyStage.Show(src.Sky, t); }
                catch (System.Exception e) { SkyFailed(e); }
            }
            WatchCost.Lap("dial and sky shown");
            if (!ReferenceEquals(_worldFor, src)) return;
            UnityEngine.Vector3 eye = _replayCam.Camera != null ? _replayCam.Camera.transform.position : PlayerPosition();
            try
            {
                _worldStage.Show(t, eye);
                WatchCost.Lap("trees and pickups shown");
                _burnStage.Show(t, eye);
                WatchCost.Lap("burning plants shown");
                _partStage.Show(t, eye);
                WatchCost.Lap("moving parts shown");
                UnityEngine.Vector3 runner = ReplayCamera.PositionAt(src.Samples, t);
                _sceneStage.Show(t, eye, _camOn && _camView == ReplayView.FirstPerson, runner);
                WatchCost.Lap("buildings shown");
                _bushes.Show(src.Samples, t, runner);
                WatchCost.Lap("bushes shown");
                _blackNow = _camOn && _camView == ReplayView.FirstPerson && _partStage.Black(t);
            }
            catch (System.Exception e) { WorldFailed(e); }
        }

        private void WorldFailed(System.Exception e)
        {
            Ctx.Log.LogWarning("Replay world: the run's changes are not shown, " + e.GetType().Name + ": " + e.Message);
            _worldFor = null;
            _blackNow = false;
            PutBack("bushes", _bushes.Clear);
            PutBack("burning plants", _burnStage.Clear);
            _worldStage.Clear();
            _partStage.Clear();
            _sceneStage.Clear();
        }

        private void SkyFailed(System.Exception e)
        {
            // The replay goes on without it, everything put back.
            if (e.InnerException != null) e = e.InnerException;
            Ctx.Log.LogWarning("Replay sky: stopped, a frame failed: " + e.GetType().Name + ": " + e.Message);
            _skyFor = null;
            _skyStage.Release();
        }

        /// The runner saw nothing at this moment (asleep, knocked out, dead), and the
        /// watcher sees through their eyes. Under the replay's bar.
        private void DrawBlackScreen()
        {
            if (!_blackNow || UnityEngine.Event.current.type != UnityEngine.EventType.Repaint) return;
            UnityEngine.Color was = UnityEngine.GUI.color;
            UnityEngine.GUI.color = UnityEngine.Color.black;
            Core.WinPx.DrawTexture(new UnityEngine.Rect(0f, 0f, UnityEngine.Screen.width, UnityEngine.Screen.height), UnityEngine.Texture2D.whiteTexture);
            UnityEngine.GUI.color = was;
        }

        private void EndReplaySky()
        {
            _skyFor = _worldFor = null;
            _blackNow = false;
            _dialFor = null;
            // Each by itself: one that fails must not leave the others' changes in the world (T-1360).
            if (_dialShow != null) PutBack("dial", _dialShow.Clear);
            if (_skyStage != null) PutBack("sky", _skyStage.Release);
            if (_burnStage != null) PutBack("burning plants", _burnStage.Clear);
            if (_worldStage != null) PutBack("world", _worldStage.Clear);
            if (_partStage != null) PutBack("moving parts", _partStage.Clear);
            if (_sceneStage != null) PutBack("buildings", _sceneStage.Clear);
            if (_bushes != null) PutBack("bushes", _bushes.Clear);
            if (_stand != null) PutBack("own fires and food", _stand.End);   // once the watcher's own weather is back
        }

        private void PutBack(string what, System.Action step)
        {
            try { step(); }
            catch (System.Exception e) { Ctx.Log.LogWarning("Replay world: putting the " + what + " back failed: " + e.GetType().Name + ": " + e.Message); }
        }
    }
}
