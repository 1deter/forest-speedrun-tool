using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Everyone but the player in a run's recording (T-1074; Data/ActorTrack,
    // docs/decisions.md *Replays: enemies, animals, the boss and
    // breakables*): the cannibals near the runner, the boss, and each cave
    // panel that broke, for the replay to show (T-1075); the lit bombs and
    // the explosions beside them (T-1190, Game/PropWatch).
    //
    // In the run file, not the practice file: the runs it is for
    // (glitchless: a cannibal breaks the panel) are official runs, made
    // with the run file alone. It only reads.
    //
    // On by default ([Runs] RecordActors; no menu has a row for it yet):
    // its frame cost and the file's growth were measured on the PC
    // (decisions.md). Off, nothing is bound, patched or read.
    // ------------------------------------------------------------------
    public sealed partial class RunTimerModule
    {
        private BepInEx.Configuration.ConfigEntry<bool> _recordActors;
        private ActorReader _actors;
        private bool _breakWatch;
        private bool _actorsWere;

        private void InitActors(Core.ModuleContext ctx)
        {
            _frameLoop = true;   // whatever is recorded: the body is read there too
            ctx.Runner.StartCoroutine(AtFrameEnd());
            _recordActors = ctx.Config.Bind("Runs", "RecordActors", true,
                "A run also records the cannibals and animals near you, the boss, each cave panel that broke, the dead bodies, what is thrown, shot and dropped, the explosions, the sounds, the key prompts, the book and the inventory, " +
                "so a replay can show them. Only reads the game. Off: runs record none of them, and their replays show none.");
            if (!_recordActors.Value)
            {
                ctx.Log.LogInfo("Replay actors: recording is off ([Runs] RecordActors = false in the config file).");
                return;
            }
            _actors = new ActorReader(ctx.Log);
            Run.Recorder.ActorSource = ReadActors;
            // Read at the end of each frame, when the game has moved everyone (RunRecorder.
            // ActorsAtFrameEnd): in Update a cannibal was a frame behind, an animal sometimes.
            Run.Recorder.ActorsAtFrameEnd = true;
            BreakWatch.Install(ctx.Log, OverlayPlugin.PluginGuid);
            PropWatch.Install(ctx.Log, OverlayPlugin.PluginGuid);
            Run.Recorder.PropSource += Counted("thrown things", PropWatch.Read);
            SoundWatch.Install(ctx.Log, OverlayPlugin.PluginGuid);
            Run.Recorder.PropSource += Counted("sounds", SoundWatch.Read);
            BodyWatch.Install(ctx.Log, OverlayPlugin.PluginGuid, _actors, ctx.Player);
            Run.Recorder.PropSource += Counted("bodies", BodyWatch.Read);
            ThrowWatch.Install(ctx.Log, OverlayPlugin.PluginGuid);
            PromptWatch.Install(ctx.Log, OverlayPlugin.PluginGuid);
            Run.Recorder.PropSource += Counted("prompts", PromptWatch.Read);
            MenuWatch.Install(ctx.Log, OverlayPlugin.PluginGuid);
            Run.Recorder.PropSource += Counted("menus", MenuWatch.Read);
            BagWatch.Install(ctx.Log);
            Run.Recorder.PropSource += Counted("inventory", BagWatch.Read);   // after MenuWatch: it says whether it is open
            UiWatch.Install(ctx.Log);
            Run.Recorder.PropSource += Counted("item cards", UiWatch.Read);
            Run.Recorder.PropSource += Counted("options rows", MenuTape.Read);   // after MenuWatch too
            SignWatch.Install(ctx.Log, OverlayPlugin.PluginGuid);
            Run.Recorder.PropSource += Counted("icons over buildings", SignWatch.Read);
            _breakWatch = true;
            ctx.Log.LogInfo("Replay actors: recording is on ([Runs] RecordActors).");
        }

        private bool _frameLoop;

        /// A frame is drawn (a recording of the practice file reads its body then).
        public event System.Action FrameEnded;

        private System.Collections.IEnumerator AtFrameEnd()
        {
            WaitForEndOfFrame end = new WaitForEndOfFrame();
            while (_frameLoop)
            {
                yield return end;
                try
                {
                    Run.Recorder.BodyNow();
                    if (FrameEnded != null) FrameEnded();
                }
                catch (System.Exception e)
                {
                    if (!_bodySaid) Ctx.Log.LogWarning("Replay camera: a frame's body was not read: " + e.GetType().Name + ": " + e.Message);
                    _bodySaid = true;
                }
                Asked(AskedByTheRest);
                try { Run.Recorder.ActorsNow(); }
                catch (System.Exception e)
                {
                    // Never out of the loop: the run goes on, the actors of this frame are missed.
                    if (!_actorsLoopSaid) Ctx.Log.LogWarning("Replay actors: a frame's reading failed: " + e.GetType().Name + ": " + e.Message);
                    _actorsLoopSaid = true;
                }
                Asked("enemies, kept");
            }
        }

        private bool _actorsLoopSaid, _bodySaid;

        private void ShutdownActors()
        {
            _frameLoop = false;
            if (_breakWatch)
            {
                BreakWatch.Uninstall();
                PropWatch.Uninstall();
                SoundWatch.Uninstall();
                ThrowWatch.Uninstall();
                BodyWatch.Uninstall();
                PromptWatch.Uninstall();
                MenuWatch.Uninstall();
                BagWatch.Uninstall();
                UiWatch.Uninstall();
                SignWatch.Uninstall();
            }
            _breakWatch = false;
        }

        private int ReadActors(bool full, out ActorSample[] samples)
        {
            if (!Ctx.Player.Found) { samples = null; return 0; }
            int n = _actors.Read(Ctx.Player.Transform.position, full, out samples);
            Asked("enemies, read");
            return n;
        }

        /// Each frame, before the recorder's own tick: the panels that broke
        /// since the last one go into the run; a run that began or ended
        /// starts both readers clean.
        private void TickActors()
        {
            if (_actors == null) return;
            bool running = Run.Recorder.State == RunRecorder.RunState.Running;
            if (running != _actorsWere)
            {
                _actorsWere = running;
                _actors.Reset();
                BreakWatch.Reset();
                PropWatch.Reset();
                if (SoundWatch.Failed > 0)
                    Ctx.Log.LogWarning("Replay sounds: " + SoundWatch.Failed + " sound(s) of the run could not be read (the first: " + SoundWatch.FirstFailure + ").");
                SoundWatch.Reset();
            }
            BreakWatch.Recording = running;
            PropWatch.Recording = running;
            SoundWatch.Recording = running;
            BodyWatch.Recording = running;
            SignWatch.Recording = running;
            if (!running) ThrowWatch.Prepare(Ctx.Player);
            if (!running || BreakWatch.Pending.Count == 0) return;
            for (int i = 0; i < BreakWatch.Pending.Count; i++)
            {
                BreakWatch.Broke b = BreakWatch.Pending[i];
                if (Run.Recorder.RecordBreak(WorldBreak.Panel, b.P, b.Index))
                    Ctx.Log.LogInfo("Replay breaks: a panel broke at " + b.P.ToString("F1") + " (index " + b.Index + ") " +
                                    Format(Run.Recorder.Elapsed) + " into the run.");
            }
            BreakWatch.Pending.Clear();
        }

        /// One line for a finished run that recorded any.
        private void LogActors(Attempt done)
        {
            if (_actors == null || done == null) return;
            if (done.Props != null && !done.Props.Empty)
                Ctx.Log.LogInfo("Replay props: the run recorded " + done.Props.Props.Count + " thrown thing(s) in " + done.Props.Keys +
                                " key(s) and " + done.Props.Blasts.Count + " explosion(s).");
            if (done.Sounds != null && !done.Sounds.Empty)
                Ctx.Log.LogInfo("Replay sounds: the run recorded " + done.Sounds.Sounds.Count + " sound(s) of " + done.Sounds.Names.Count +
                                " kinds.");
            if (done.Prompts != null && !done.Prompts.Empty)
                Ctx.Log.LogInfo("Replay prompts: the run recorded " + done.Prompts.Prompts.Count + " key prompt(s) and picture(s) without a key, and " + done.Prompts.HoldCount + " hold(s).");
            if (done.Menus != null && !done.Menus.Empty)
                Ctx.Log.LogInfo("Replay menus: the run recorded " + done.Menus.Count + " change(s): " + done.Menus.Of(MenuTrack.View).Count + " of the view, " +
                                done.Menus.Of(MenuTrack.Hover).Count + " under the cursor, " + done.Menus.Of(MenuTrack.Mat).Count + " on the mat, " +
                                done.Menus.Of(MenuTrack.Book).Count + " in the book.");
            if (done.Bag != null && !done.Bag.Empty)
                Ctx.Log.LogInfo("Replay inventory: the run recorded " + done.Bag.Parts.Count + " part(s) in " + done.Bag.Names.Count + " material(s), " + done.Bag.Count + " change(s).");
            if (done.Ui != null && !done.Ui.Empty)
                Ctx.Log.LogInfo("Replay cards: the run recorded " + done.Ui.States.Count + " state(s) of " + done.Ui.Widgets.Count + " piece(s), " + done.Ui.Count + " change(s).");
            if (done.Drawn != null && !done.Drawn.Empty)
                Ctx.Log.LogInfo("Replay options rows: the run recorded " + done.Drawn.Marks.Count + " mark(s) of ours in " + done.Drawn.Frames.Count + " change(s).");
            if (done.Signs != null)
                Ctx.Log.LogInfo("Replay icons: the run recorded " + done.Signs.Signs.Count + " icon(s) over buildings in " + done.Signs.Looks.Count + " look(s), " + done.Signs.WayCount + " place(s) on their way.");
            if (done.Bodies != null && !done.Bodies.Empty)
                Ctx.Log.LogInfo("Replay bodies: the run recorded " + done.Bodies.Bodies.Count + " dead body(ies) in " + done.Bodies.Keys + " bone key(s).");
            if (done.Actors == null || done.Actors.Empty) return;
            Ctx.Log.LogInfo("Replay actors: the run recorded " + done.Actors.Actors.Count + " actor(s) in " + done.Actors.Keys +
                            " key(s) and " + done.Actors.Breaks.Count + " break(s)" +
                            (done.Actors.FullAt >= 0f ? ", full at " + Format(done.Actors.FullAt) : "") +
                            (done.Actors.AnimalsFull ? ", the animals' share ran out" : "") + ".");
        }
    }
}
