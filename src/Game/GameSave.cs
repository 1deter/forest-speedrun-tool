using System;
using System.IO;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's own save into its current slot, as a player saving at a
    // shelter (T-0469, author 2026-12-02: a run spot's start state is
    // "save now, then use it" - the game's save, never our capture).
    //
    // WHAT (IL, proved on the bridge 2026-12-02): ShelterTrigger.Update's
    // Save calls PlayerStats.JustSave - the pause menu and the save slot
    // screen open, its OnSlotSelected / OnSlotCanceled listeners are added;
    // the slot button calls SaveSlotSelectionScreen.OnSlotSelection(slot) -
    // for the game's current slot (a continued game) it confirms at once
    // (OnSlotConfirmed: InitType Continue, the slot set, OnSlotSelected),
    // otherwise when the slot holds a save it shows "overwrite?" first,
    // which this answers yes. PlayerStats.OnSaveSlotSelectedRoutine then
    // writes the slot over a few frames: the thumbnail, LevelSerializer.
    // Checkpoint (__RESUME__, the old one kept as __RESUME__prev, Steam
    // Cloud too), the difficulty, `info`; the inventory is enabled again
    // last - that is the end this waits for.
    //
    // The game's own refusals, checked first: a dead player
    // (OnSaveSlotSelected), the overlook area (the routine saves nothing:
    // "It is not possible to save the game while in the overlook area"), a
    // multiplayer client (JustSave saves only the character). A game with
    // no slot (a run start or the title-screen practice load set it to
    // none) is refused: the save would go to a slot the runner picks.
    // ------------------------------------------------------------------
    public sealed class GameSave
    {
        private const float Timeout = 30f;
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly ManualLogSource _log;
        private bool _bindTried, _bound;
        private FieldInfo _stats, _inventory, _dead, _hudGui, _slotScreenGo, _confirmPanel, _playerName;
        private PropertyInfo _overlook, _slot, _boltRunning, _boltServer, _isDeserializing;
        private MethodInfo _justSave, _onSlotSelection, _onSlotConfirmed, _slotPath;
        private Type _screenType;

        private Action<string> _done;
        private bool _busy;
        private float _since;
        private string _file = "", _slotName = "";
        private DateTime _before;

        public GameSave(ManualLogSource log) { _log = log; }

        private const string NotReached = "the game's save could not be reached - restart the game; if it stays, tell the author";
        private const string NotOpened = "the game's save screen did not open - try again";

        public bool Busy { get { return _busy; } }

        /// The game's current slot, "Slot 3"; "" with none (or unbound).
        public string SlotName()
        {
            Bind();
            try
            {
                object v = _slot != null ? _slot.GetValue(null, null) : null;
                return v != null && Convert.ToInt32(v) > 0 ? v.ToString().Replace("Slot", "Slot ") : "";
            }
            catch (Exception) { return ""; }
        }

        private void Bind()
        {
            if (_bindTried) return;
            _bindTried = true;
            try
            {
                Type lp = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                Type ps = GameBridge.FindGameType("PlayerStats");
                Type scene = GameBridge.FindGameType("TheForest.Utils.Scene");
                Type hud = GameBridge.FindGameType("HudGui");
                Type setup = GameBridge.FindGameType("TheForest.Utils.GameSetup");
                Type slots = GameBridge.FindGameType("TheForest.Utils.SaveSlotUtils");
                Type ls = GameBridge.FindGameType("LevelSerializer");
                _screenType = GameBridge.FindGameType("TheForest.UI.SaveSlotSelectionScreen");
                if (lp != null)
                {
                    _stats = lp.GetField("Stats", Stat);
                    _inventory = lp.GetField("Inventory", Stat);
                    _overlook = lp.GetProperty("IsInOverlookArea", Stat);
                }
                if (ps != null)
                {
                    _dead = ps.GetField("Dead", Inst);
                    _justSave = ps.GetMethod("JustSave", Inst, null, Type.EmptyTypes, null);
                }
                if (scene != null) _hudGui = scene.GetField("HudGui", Stat);
                if (hud != null) _slotScreenGo = hud.GetField("SaveSlotSelectionScreen", Inst);
                if (setup != null) _slot = setup.GetProperty("Slot", Stat);
                if (_screenType != null && _slot != null)
                {
                    _onSlotSelection = _screenType.GetMethod("OnSlotSelection", Inst, null, new[] { _slot.PropertyType }, null);
                    _onSlotConfirmed = _screenType.GetMethod("OnSlotConfirmed", Inst, null, Type.EmptyTypes, null);
                    _confirmPanel = _screenType.GetField("_confirmPanel", Inst);
                }
                if (slots != null) _slotPath = slots.GetMethod("GetLocalSlotPath", Stat, null, Type.EmptyTypes, null);
                if (ls != null)
                {
                    _playerName = ls.GetField("PlayerName", Stat);
                    _isDeserializing = ls.GetProperty("IsDeserializing", Stat);
                }
                Type bolt = FindAnyType("BoltNetwork");
                if (bolt != null)
                {
                    _boltRunning = bolt.GetProperty("isRunning", Stat);
                    _boltServer = bolt.GetProperty("isServer", Stat);
                }
            }
            catch (Exception ex) { _log.LogWarning("Game save: binding failed: " + ex.Message); }
            _bound = _stats != null && _inventory != null && _dead != null && _justSave != null && _hudGui != null &&
                     _slotScreenGo != null && _slot != null && _onSlotSelection != null && _onSlotConfirmed != null &&
                     _slotPath != null;
            if (!_bound)
                _log.LogWarning("Game save: the game's save members were not all found - the spot editor cannot save.");
        }

        /// Starts the game's save into its current slot; `done` gets null
        /// once the slot's __RESUME__ is freshly written, else why not.
        /// Returns null when started, else why the game cannot save now.
        public string Start(Action<string> done)
        {
            Bind();
            // Runner lines say what happened and what to do; the detail
            // goes to the log under "Game save error:" (T-0543).
            if (!_bound)
            {
                _log.LogWarning("Game save error: the game's save members were not all bound (see the Game save: lines at load).");
                return NotReached;
            }
            if (_busy) return "the game is already saving";
            if (PlayerRef.AtTitleScreen) return "load a save first";
            try
            {
                if (_isDeserializing != null && (bool)_isDeserializing.GetValue(null, null)) return "the game is still loading";
                if (_boltRunning != null && (bool)_boltRunning.GetValue(null, null) &&
                    _boltServer != null && !(bool)_boltServer.GetValue(null, null))
                    return "only the host can save";
                object stats = _stats.GetValue(null);
                if (stats == null) return "no player";
                if ((bool)_dead.GetValue(stats)) return "you are dead";
                if (_overlook != null && (bool)_overlook.GetValue(null, null)) return "the game cannot save in the overlook area";
                object slot = _slot.GetValue(null, null);
                if (Convert.ToInt32(slot) <= 0) return "no save slot - load a save from the title screen";
                _slotName = slot.ToString().Replace("Slot", "Slot ");
                string name = _playerName != null ? _playerName.GetValue(null) as string ?? "" : "";
                _file = (_slotPath.Invoke(null, null) as string ?? "") + name + "__RESUME__";
                _before = File.Exists(_file) ? File.GetLastWriteTimeUtc(_file) : DateTime.MinValue;

                object hud = _hudGui.GetValue(null);
                GameObject go = hud != null ? _slotScreenGo.GetValue(hud) as GameObject : null;
                if (go == null)
                {
                    _log.LogWarning("Game save error: no slot screen (HUD " + (hud == null ? "missing" : "has no slot screen object") + ").");
                    return NotOpened;
                }

                string menu = MenuClose.IfOpen();   // JustSave toggles the pause menu
                if (menu.Length > 0) _log.LogInfo("Game save: " + menu + ".");
                _justSave.Invoke(stats, null);   // the pause menu + the slot screen, as at a shelter
                Component screen = go.GetComponent(_screenType) ?? go.GetComponentInChildren(_screenType, true);
                if (screen == null)
                {
                    _log.LogWarning("Game save error: the slot screen has no " + _screenType.Name + " component.");
                    return NotOpened;
                }
                _onSlotSelection.Invoke(screen, new[] { slot });   // the slot's button
                GameObject confirm = _confirmPanel != null ? _confirmPanel.GetValue(screen) as GameObject : null;
                if (confirm != null && confirm.activeSelf) _onSlotConfirmed.Invoke(screen, null);   // "overwrite?" - yes
            }
            catch (Exception ex)
            {
                _log.LogWarning("Game save error: " + (ex.InnerException ?? ex));
                return "the game could not save - try again; if it keeps failing, tell the author";
            }

            _busy = true;
            _done = done;
            _since = Time.realtimeSinceStartup;
            _log.LogInfo("Game save: saving into " + _slotName + " the game's own way (as at a shelter).");
            return null;
        }

        /// Once a frame (SavestateModule.Tick): the save routine's end.
        public void Tick()
        {
            if (!_busy) return;
            float took = Time.realtimeSinceStartup - _since;
            bool enabled = InventoryEnabled();
            if (enabled)
            {
                DateTime now = File.Exists(_file) ? File.GetLastWriteTimeUtc(_file) : DateTime.MinValue;
                if (now > _before)
                {
                    Finish(null, "saved " + _slotName + " in " + took.ToString("0.0") + " s (" +
                                 SavestateBridge.Kb((int)Math.Min(new FileInfo(_file).Length, int.MaxValue)) + ")");
                    return;
                }
                if (took > 2f) { Finish("the game did not save", null); return; }
            }
            if (took > Timeout) Finish("the save did not finish within " + Timeout.ToString("0") + " s", null);
        }

        private void Finish(string error, string note)
        {
            _busy = false;
            if (error == null) _log.LogInfo("Game save: " + note + ".");
            else _log.LogWarning("Game save: " + _slotName + " failed - " + error + ".");
            Action<string> done = _done;
            _done = null;
            if (done == null) return;
            try { done(error); }
            catch (Exception ex) { _log.LogWarning("Game save: continuation failed: " + ex.Message); }
        }

        private bool InventoryEnabled()
        {
            try
            {
                Behaviour inv = _inventory.GetValue(null) as Behaviour;
                return inv != null && inv.enabled;
            }
            catch (Exception) { return false; }
        }

        private static Type FindAnyType(string name)
        {
            Assembly[] all = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < all.Length; i++)
            {
                try
                {
                    Type t = all[i].GetType(name, false);
                    if (t != null) return t;
                }
                catch (Exception) { }
            }
            return null;
        }
    }
}
