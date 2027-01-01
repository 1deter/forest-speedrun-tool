using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // WATCH shows the bombs a run threw and what blew up (T-1190;
    // decisions.md *Replays: bombs, bodies, prompts and menus*): copies
    // that can hurt nobody (Game/PropStage), only for a run that recorded
    // them (Data/PropTrack) and only while the replay is on.
    //
    // Arrows, spears, molotovs, flares, dropped items and logs with them
    // (T-1195).
    //
    // The dead bodies too (T-1191; Game/BodyStage), under `ReplayActors`.
    // And WATCH plays the run's sounds again (T-1196; Game/SoundStage).
    //
    // In FIRST PERSON the key prompts the runner saw (T-1192; Game/
    // PromptStage); the live body's own are hidden in every view, whatever
    // the run recorded. And the survival book as they read it (T-1193;
    // Game/BookStage). What they did in the inventory is recorded too
    // (T-1194) and what its screen showed (T-1291; Game/BagStage), with the cursor.
    //
    // No setting on screen: `[Runs] ReplayProps`, `ReplaySounds`, `ReplayPrompts`, `ReplayBook` and
    // `ReplayInventory` in the
    // config file turn them off (a row would need a mock first).
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private ConfigEntry<bool> _replayPropsCfg;
        private readonly PropStage _props = new PropStage();
        private Attempt _propsFor;
        private ConfigEntry<bool> _replaySoundsCfg;
        private readonly SoundStage _sounds = new SoundStage();
        private Attempt _soundsFor;
        private readonly BodyStage _bodies = new BodyStage();
        private Attempt _bodiesFor;
        private ConfigEntry<bool> _replayPromptsCfg;
        private readonly PromptStage _prompts = new PromptStage();
        private Attempt _promptsFor;
        private readonly PauseShow _pauseShow = new PauseShow();   // the blur and the cursor of the pause menu (T-1670)
        private readonly SignStage _signs = new SignStage();   // the game's icons over buildings (T-1551)
        private Attempt _signsFor;
        private UiStage _hud = new UiStage();       // the count over a blueprint, the HUD's icons (T-1520)
        private UiStage _hudNext = new UiStage();   // the same for the run whose start is about to load (T-2616)
        private Attempt _hudFor;
        private ConfigEntry<bool> _replayBookCfg;
        private readonly BookStage _book = new BookStage();
        private Attempt _bookFor;
        private ConfigEntry<bool> _replayBagCfg;
        private readonly BagStage _bag = new BagStage();
        private Attempt _bagFor;

        private void InitReplayProps(ModuleContext ctx)
        {
            _replayPropsCfg = ctx.Config.Bind("Runs", "ReplayProps", true,
                "Replays: WATCH shows what a run threw, shot and dropped and its explosions, as copies that do no damage.");
            _replaySoundsCfg = ctx.Config.Bind("Runs", "ReplaySounds", true,
                "Replays: WATCH plays the sounds a run recorded: steps, swings, hits, voices, the cannibals.");
            _replayPromptsCfg = ctx.Config.Bind("Runs", "ReplayPrompts", true,
                "Replays: WATCH shows the key prompts the runner saw, with their hold bars, and what the HUD showed at a building (counts, keys), in first person; and the game's lines at the bottom left (what to gather, items taken) in every view. Also the runner's pause menu and the game's icons over buildings, in first person.");
            _replayBookCfg = ctx.Config.Bind("Runs", "ReplayBook", true,
                "Replays: WATCH shows the survival book as the runner had it: open in first person, opening and closing in the hand in every view.");
            _replayBagCfg = ctx.Config.Bind("Runs", "ReplayInventory", true,
                "Replays: WATCH shows the inventory as the runner had it open, in first person. The watcher's own is not touched.");
        }

        // The HUD's copies (some 70 ms with a pause menu) before the start loads: the game keeps its HUD in a Quick
        // load, and the frame the replay begins in is long as it is (T-2616). After a Full load they are made as ever.
        private void PrepareReplayHud(Attempt src)
        {
            _hudNext.Clear();
            if (_fromTitle || src == null || !_replayPromptsCfg.Value || src.Ui == null || !src.Ui.HasAny(true)) return;
            WatchCost.From();
            try { _hudNext.Set(src.Ui, true, Ctx.Log); }
            catch (System.Exception e)
            {
                _hudNext.Clear();
                Ctx.Log.LogInfo("Replay cards: made as the replay begins, not before it, " + e.GetType().Name + ": " + e.Message);
            }
            WatchCost.Lap("HUD and pause menu, before the load");
        }

        /// WATCH started, or it switched to another run.
        private void StartReplayProps(Attempt src)
        {
            EndReplayProps();
            if (src == null) return;
            if (_replayPropsCfg.Value && src.Props != null && !src.Props.Empty)
            {
                _propsFor = src;
                try { _props.Set(src.Props, Ctx.Log); }
                catch (System.Exception e) { StopReplayProps("setting them up failed", e); }
            }
            WatchCost.Lap("things");
            if (_replayActorsCfg.Value && src.Bodies != null && !src.Bodies.Empty)
            {
                _bodiesFor = src;
                try { _bodies.Set(src.Bodies, Ctx.Log); }
                catch (System.Exception e) { StopReplayBodies("setting them up failed", e); }
            }
            WatchCost.Lap("bodies");
            if (_replayPromptsCfg.Value && src.Prompts != null && !src.Prompts.Empty)
            {
                _promptsFor = src;
                try { _prompts.Set(src.Prompts, Ctx.Log); }
                catch (System.Exception e) { StopReplayPrompts("setting them up failed", e); }
            }
            WatchCost.Lap("key prompts");
            if (_replayPromptsCfg.Value && src.Signs != null)
            {
                _signsFor = src;
                try { _signs.Set(src.Signs, Ctx.Log); }
                catch (System.Exception e) { StopReplaySigns("setting them up failed", e); }
            }
            WatchCost.Lap("icons over buildings");
            if (_replayPromptsCfg.Value && src.Ui != null && src.Ui.HasAny(true))
            {
                _hudFor = src;
                try
                {
                    if (_hudNext.StillGood(src.Ui)) { UiStage made = _hudNext; _hudNext = _hud; _hud = made; }
                    else _hud.Set(src.Ui, true, Ctx.Log);
                }
                catch (System.Exception e) { StopReplayHud("setting it up failed", e); }
                WatchCost.Lap("HUD cards");
                if (src.Menus != null && _hud.Has(UiTrack.Pause)) _pauseShow.Set(src.Menus, _replayCam.Camera, Ctx.Log);
            }
            _hudNext.Clear();
            WatchCost.Lap("HUD and pause menu");
            if (_replayBookCfg.Value && src.Menus != null && !src.Menus.Empty)
            {
                _bookFor = src;
                try { _book.Set(src.Menus, src.Ui, Ctx.Log); }
                catch (System.Exception e) { StopReplayBook("setting it up failed", e); }
            }
            WatchCost.Lap("book");
            if (_replayBagCfg.Value && src.Bag != null && !src.Bag.Empty)
            {
                _bagFor = src;
                try { _bag.Set(src.Bag, src.Menus, src.Ui, Ctx.Log); }
                catch (System.Exception e) { StopReplayBag("setting it up failed", e); }
            }
            WatchCost.Lap("inventory");
            if (_replaySoundsCfg.Value && src.Sounds != null && !src.Sounds.Empty)
            {
                _soundsFor = src;
                _sounds.Set(src.Sounds, _propsFor != null ? _props : null, Ctx.Log);
            }
        }

        /// Every frame of WATCH, at the clock's time.
        private void TickReplayProps(Attempt src, float t, float played)
        {
            if (src == null || GameLoading.Now) return;
            // Under the watcher's own Esc menu nothing of the runner's interface shows: it lay over that one's (T-2250).
            bool own = MenuClose.PauseMenuOpen(), eyes = _camView == ReplayView.FirstPerson && !own;
            if (ReferenceEquals(_propsFor, src))
            {
                try { _props.Show(t, played); }
                catch (System.Exception e) { StopReplayProps("a frame failed", e); }
            }
            WatchCost.Lap("things shown");
            if (ReferenceEquals(_bodiesFor, src))
            {
                Transform cam = _replayCam.Camera != null ? _replayCam.Camera.transform : null;
                try { _bodies.Show(t, cam != null ? cam.position : PlayerPosition()); }
                catch (System.Exception e) { StopReplayBodies("a frame failed", e); }
            }
            WatchCost.Lap("bodies shown");
            if (ReferenceEquals(_promptsFor, src))
            {
                try { _prompts.Show(t, eyes, _replayCam.Camera); }
                catch (System.Exception e) { StopReplayPrompts("a frame failed", e); }
            }
            WatchCost.Lap("key prompts shown");
            if (ReferenceEquals(_signsFor, src))
            {
                try { _signs.Show(t, _camView == ReplayView.FirstPerson, _replayCam.Camera); }
                catch (System.Exception e) { StopReplaySigns("a frame failed", e); }
            }
            WatchCost.Lap("icons over buildings shown");
            if (ReferenceEquals(_hudFor, src))
            {
                try
                {
                    bool menu = eyes && _hud.Has(UiTrack.Pause);
                    if (menu && _pauseShow.At(t)) DrawTarget.CoveredFrame = Time.frameCount;
                    SetReplayRows(src, t, menu && _pauseShow.At(t));
                    _pauseShow.Show(t, menu);
                    _hud.Show(t, eyes, _replayCam.Camera, own ? 0f : LinesAlphaNow(), _pauseShow.At(t));
                }
                catch (System.Exception e) { StopReplayHud("a frame failed", e); }
            }
            WatchCost.Lap("HUD and pause menu shown");
            if (ReferenceEquals(_bookFor, src))
            {
                try { _book.Show(t, _camView == ReplayView.FirstPerson, _replayCam.Camera); }
                catch (System.Exception e) { StopReplayBook("a frame failed", e); }
            }
            WatchCost.Lap("book shown");
            if (ReferenceEquals(_bagFor, src))
            {
                _screenFx.BagBlood = _bag.Blood;
                try { _bag.Show(t, _camView == ReplayView.FirstPerson); }
                catch (System.Exception e) { StopReplayBag("a frame failed", e); }
                if (_bag.Up) DrawTarget.CoveredFrame = Time.frameCount;   // no words or dots of ours at places in the world over it (I-1728)
            }
            WatchCost.Lap("inventory shown");
            if (!ReferenceEquals(_soundsFor, src)) return;
            try { _sounds.Show(t, played); }
            catch (System.Exception e)
            {
                Ctx.Log.LogWarning("Replay sounds: stopped, a frame failed: " + e.GetType().Name + ": " + e.Message);
                EndReplaySounds();
            }
        }

        // The replay goes on without them.
        private void StopReplayProps(string what, System.Exception e)
        {
            Ctx.Log.LogWarning("Replay props: not shown, " + what + ": " + e.GetType().Name + ": " + e.Message);
            _propsFor = null;
            _props.Clear();
        }

        /// WATCH ended, however it did.
        private void EndReplayProps()
        {
            EndReplaySounds();
            EndReplayBodies();
            EndReplayPrompts();
            EndReplaySigns();
            EndReplayHud();
            EndReplayBook();
            EndReplayBag();
            LoosePrefabs.Forget();
            if (_propsFor == null) return;
            _propsFor = null;
            _props.Clear();
        }

        private void StopReplayBodies(string what, System.Exception e)
        {
            Ctx.Log.LogWarning("Replay bodies: not shown, " + what + ": " + e.GetType().Name + ": " + e.Message);
            EndReplayBodies();
        }

        private void EndReplayBodies()
        {
            if (_bodiesFor == null) return;
            _bodiesFor = null;
            _bodies.Clear();
        }

        private void StopReplayPrompts(string what, System.Exception e)
        {
            Ctx.Log.LogWarning("Replay prompts: not shown, " + what + ": " + e.GetType().Name + ": " + e.Message);
            EndReplayPrompts();
        }

        private void EndReplayPrompts()
        {
            if (_promptsFor == null) return;
            _promptsFor = null;
            _prompts.Clear();
        }

        private void StopReplaySigns(string what, System.Exception e)
        {
            Ctx.Log.LogWarning("Replay icons: not shown, " + what + ": " + e.GetType().Name + ": " + e.Message);
            EndReplaySigns();
        }

        private void EndReplaySigns()
        {
            if (_signsFor == null) return;
            _signsFor = null;
            _signs.Clear();
        }

        private void StopReplayHud(string what, System.Exception e)
        {
            e = e.InnerException ?? e;
            Ctx.Log.LogWarning("Replay cards: a building's count and keys and the lines at the bottom left are not shown, " + what + ": " + e.GetType().Name + ": " + e.Message);
            EndReplayHud();
        }

        private void EndReplayHud()
        {
            if (_hudFor == null) return;
            _hudFor = null;
            _pauseShow.Clear();
            _hud.Clear();
        }

        private void StopReplayBook(string what, System.Exception e)
        {
            Ctx.Log.LogWarning("Replay book: not shown, " + what + ": " + e.GetType().Name + ": " + e.Message);
            EndReplayBook();
        }

        private void EndReplayBook()
        {
            if (_bookFor == null) return;
            _bookFor = null;
            _book.Clear();
        }

        private void StopReplayBag(string what, System.Exception e)
        {
            Ctx.Log.LogWarning("Replay inventory: not shown, " + what + ": " + e.GetType().Name + ": " + e.Message);
            EndReplayBag();
        }

        private void EndReplayBag()
        {
            if (_bagFor == null) return;
            _bagFor = null;
            _bag.Clear();
        }

        private bool _endHushed;

        private void HushRun()
        {
            _sounds.Hush();
            if (_props != null) _props.Hush();
            if (_arms != null && _arms.Fx != null) _arms.Fx.Quiet();
        }

        private void EndReplaySounds()
        {
            if (_soundsFor == null) return;
            _soundsFor = null;
            _sounds.Clear();
        }
    }
}
