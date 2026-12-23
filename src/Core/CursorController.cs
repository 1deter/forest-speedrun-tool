using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Frees the mouse for our own windows.
    //
    // HOW THE OLD VERSION FAILED
    // v0.4.0 wrote Cursor.lockState/Cursor.visible directly, in LateUpdate
    // and again in OnGUI, hoping to get the last word in the frame. The
    // symptom was a cursor that was visible but pinned to screen centre
    // and flickering. The reason is in TheForest.UI.VirtualCursor.LateUpdate:
    //
    //     if (TheForest.Utils.Input.IsMouseLocked) {
    //         if (Cursor.lockState != Locked) Cursor.lockState = Locked;
    //         if (Cursor.visible)             Cursor.visible   = false;
    //         ...
    //     }
    //
    // Setting lockState = Locked warps the pointer to the centre of the
    // screen. Our OnGUI override ran afterwards and could restore
    // visibility, but it could not un-warp a cursor that had already been
    // recentred that frame - so the pointer was redrawn, every frame, in
    // the middle of the screen. No amount of ordering fixes that.
    //
    // WHAT THIS DOES INSTEAD
    // Flips the game's own master switch, TheForest.Utils.Input.IsMouseLocked,
    // which is exactly what the ESC menu does (and why the ESC menu has
    // always worked). With it false, VirtualCursor takes its other branch
    // and sets lockState = None / visible = true itself, every frame, for
    // us. We stop fighting the game and let it do the work.
    //
    // Input.LockMouse()/UnLockMouse() were both confirmed from IL to be
    // plain one-line flag setters with no other side effects.
    //
    // The flag is re-asserted from Update() rather than LateUpdate(),
    // because Unity runs every Update before any LateUpdate - that
    // guarantees VirtualCursor.LateUpdate observes our value regardless of
    // script execution order, which is otherwise undefined between two
    // MonoBehaviours.
    // ------------------------------------------------------------------
    public sealed class CursorController
    {
        private readonly ManualLogSource _log;

        private PropertyInfo _isMouseLockedProp;
        private MethodInfo _lockMouse;
        private MethodInfo _unlockMouse;
        private bool _resolved;

        private bool _active;
        private bool _hadLockedCursor = true;
        private bool _hadPauseMenu;
        private bool _lockedByUs;   // EnsureLocked or Release locked the pointer and HandBack has not settled it yet (T-1293, T-1016)

        public CursorController(ManualLogSource log)
        {
            _log = log;
        }

        private void Resolve()
        {
            if (_resolved) return;
            _resolved = true;

            Type t = GameBridge.FindGameType("TheForest.Utils.Input");
            if (t == null)
            {
                _log.LogWarning("TheForest.Utils.Input not found - falling back to direct Cursor writes.");
                return;
            }

            BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            _isMouseLockedProp = t.GetProperty("IsMouseLocked", flags);
            _lockMouse = t.GetMethod("LockMouse", flags, null, Type.EmptyTypes, null);
            _unlockMouse = t.GetMethod("UnLockMouse", flags, null, Type.EmptyTypes, null);

            _log.LogInfo("Cursor: IsMouseLocked:" + (_isMouseLockedProp != null) +
                         " LockMouse:" + (_lockMouse != null) +
                         " UnLockMouse:" + (_unlockMouse != null));
        }

        private bool ReadGameLocked()
        {
            if (_isMouseLockedProp == null) return true;
            try { return (bool)_isMouseLockedProp.GetValue(null, null); }
            catch (Exception) { return true; }
        }

        private void WriteGameLocked(bool locked)
        {
            try
            {
                MethodInfo m = locked ? _lockMouse : _unlockMouse;
                if (m != null) { m.Invoke(null, null); return; }

                if (_isMouseLockedProp != null && _isMouseLockedProp.CanWrite)
                    _isMouseLockedProp.SetValue(null, locked, null);
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not set IsMouseLocked: " + ex.Message);
            }
        }

        // Called every frame from Update() while any panel wants the mouse.
        public void Acquire()
        {
            Resolve();
            CursorShield.Want();   // the inventory and the book lock the pointer whatever the flag says (T-1110)

            if (!_active)
            {
                _hadLockedCursor = ReadGameLocked();
                _hadPauseMenu = MenuClose.PauseMenuOpen();
                _active = true;
            }

            if (_isMouseLockedProp != null)
            {
                // Cheap enough to re-assert unconditionally; this is what
                // survives the game re-locking on view changes.
                if (ReadGameLocked()) WriteGameLocked(false);
                return;
            }

            // Fallback only.
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
        }

        /// Keeps the pointer captured while the player is held with no
        /// window open (freecam). LockView frees the mouse as a side effect,
        /// which would leave a loose cursor over a view you steer with it.
        /// Called every frame, but only writes when the game has lost it.
        public void EnsureLocked()
        {
            Resolve();
            if (_isMouseLockedProp == null) return;
            if (ReadGameLocked()) return;
            WriteGameLocked(true);
            _lockedByUs = true;
        }

        /// Every frame, after Acquire / Release: once no view is flown any more, a pointer
        /// EnsureLocked took, or Release locked again, goes back to the game's menu that needs it
        /// (Data/CursorHandback), however the view or the window ended. `inPlay`: the game's player is there.
        public void HandBack(bool flying, bool inPlay)
        {
            if (!_lockedByUs) return;   // the usual frame
            MouseHandback next = CursorHandback.Next(flying, PlayerRef.AtTitleScreen,
                MenuClose.PauseMenuOpen() || MenuClose.InventoryOrBookOpen(), inPlay);
            if (next == MouseHandback.Wait) return;
            _lockedByUs = false;
            if (next != MouseHandback.Free || !ReadGameLocked()) return;
            WriteGameLocked(false);
            _log.LogInfo("Cursor: the mouse is the game menu's again.");
        }

        public void Release()
        {
            if (!_active) return;
            _active = false;

            if (_isMouseLockedProp != null)
            {
                // Restore whatever the game had before we interfered, so
                // closing a panel in a menu does not re-lock the pointer -
                // unless the pause menu opened or closed while we held the
                // mouse (T-0024, author: F2, Esc, F2 left the pause menu
                // with no cursor - the snapshot said "locked"). The game's
                // own pause open frees the mouse and its close locks it.
                bool pauseNow = MenuClose.PauseMenuOpen();
                bool relock = pauseNow ? false : (_hadPauseMenu || _hadLockedCursor);
                // The snapshot can be another place's: a death or a quit under the open window ends at
                // the title, where nothing would free it again. HandBack, right after, settles it by
                // where the runner is now (T-1016).
                if (relock) { WriteGameLocked(true); _lockedByUs = true; }
                return;
            }

            Cursor.lockState = _hadLockedCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !_hadLockedCursor;
        }
    }
}
