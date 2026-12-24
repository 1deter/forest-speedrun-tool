using System;
using System.Reflection;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Closes the game's pause menu or inventory on a reset (runner Tom,
    // v0.24.112: F7 with the ESC menu open "half-loads the savestate
    // until you close the menu").
    //
    // WHY (bridge, 2026-09-26): the pause menu and the inventory both set
    // Time.timeScale to 0. A Quick load runs over frames of game time
    // (the hands are put away, the keepers wait), so it sat "busy" for as
    // long as the menu stayed open - 120 s and counting - and finished
    // within a second of the menu closing. The options screens (graphics,
    // audio...) are children of HudGui.PauseMenu, so closing the pause
    // menu closes them too.
    //
    // WHAT (IL): the game's own closes. PlayerInventory.TogglePauseMenu
    // (the ESC key's path; from the Pause view it calls HudGui
    // .TogglePauseMenu(false): view World, input state back, PauseMenu
    // off, timeScale 1, view unlocked, blur off). PlayerInventory.Close
    // for the inventory and a storage (Loot) view. The book has its own
    // close (BookClose).
    // ------------------------------------------------------------------
    public static class MenuClose
    {
        private static FieldInfo _inventory;     // static LocalPlayer.Inventory
        private static PropertyInfo _view;       // PlayerInventory.CurrentView
        private static Func<object, int> _viewNow;   // the same with no garbage: asked every frame in run mode
        private static int _pause = -1;
        private static MethodInfo _togglePause;  // PlayerInventory.TogglePauseMenu()
        private static MethodInfo _close;        // PlayerInventory.Close()
        private static object _pauseView, _inventoryView, _lootView, _worldView, _bookView;
        private static PropertyInfo _boltRunning;
        private static bool _boltLooked;
        private static bool _resolved;

        /// True while the game's pause menu (ESC) is the current view.
        public static bool PauseMenuOpen()
        {
            try
            {
                if (!Resolve() || _pauseView == null) return false;
                object inv = _inventory.GetValue(null);
                return inv != null && _viewNow(inv) == _pause;
            }
            catch (Exception) { return false; }
        }

        /// True in the two views whose pointer is the game's own sprite (Game/CursorShield).
        public static bool InventoryOrBookOpen()
        {
            try
            {
                if (!Resolve()) return false;
                object inv = _inventory.GetValue(null);
                object view = inv != null ? _view.GetValue(inv, null) : null;
                return view != null && (Equals(view, _inventoryView) || Equals(view, _bookView));
            }
            catch (Exception) { return false; }
        }

        /// True when the player is in the World view: F2 may pause the game like Esc (T-0622).
        public static bool CanPause()
        {
            try
            {
                if (!Resolve() || _togglePause == null || _worldView == null) return false;
                object inv = _inventory.GetValue(null);
                return inv != null && Equals(_view.GetValue(inv, null), _worldView);
            }
            catch (Exception) { return false; }
        }

        /// The Esc key's own path (PlayerInventory.TogglePauseMenu on LocalPlayer.Inventory):
        /// from World it pauses (timeScale 0 in single player, view Pause, the menu up), from
        /// Pause it unpauses; proved live 2026-12-12 (docs/game-notes.md *Pausing from code*).
        /// False when it could not be called.
        public static bool TogglePause()
        {
            try
            {
                if (!Resolve() || _togglePause == null) return false;
                object inv = _inventory.GetValue(null);
                if (inv == null) return false;
                _togglePause.Invoke(inv, null);
                return true;
            }
            catch (Exception) { return false; }
        }

        /// True in a multiplayer game (BoltNetwork.isRunning): the pause does not stop time there.
        public static bool Multiplayer()
        {
            try
            {
                if (!_boltLooked)
                {
                    _boltLooked = true;
                    Assembly[] all = AppDomain.CurrentDomain.GetAssemblies();
                    for (int i = 0; i < all.Length && _boltRunning == null; i++)
                    {
                        Type t = null;
                        try { t = all[i].GetType("BoltNetwork", false); } catch (Exception) { }
                        if (t != null) _boltRunning = t.GetProperty("isRunning", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    }
                }
                return _boltRunning != null && (bool)_boltRunning.GetValue(null, null);
            }
            catch (Exception) { return false; }
        }

        /// True while the pause menu or the inventory is the current view
        /// (what IfOpen would close) - a checkpoint capture skips rather
        /// than close a menu in the middle of a run.
        public static bool AnyOpen()
        {
            try
            {
                if (!Resolve()) return false;
                object inv = _inventory.GetValue(null);
                if (inv == null) return false;
                object view = _view.GetValue(inv, null);
                return view != null && (Equals(view, _pauseView) || Equals(view, _inventoryView) || Equals(view, _lootView));
            }
            catch (Exception) { return false; }
        }

        /// Closes the pause menu or the inventory when one is open. Says
        /// what it did; "" when neither was.
        public static string IfOpen()
        {
            try
            {
                if (!Resolve()) return "";
                object inv = _inventory.GetValue(null);
                if (inv == null) return "";
                object view = _view.GetValue(inv, null);

                if (Equals(view, _pauseView) && _togglePause != null)
                {
                    _togglePause.Invoke(inv, null);
                    return "closed the pause menu" + TimeNote();
                }
                if ((Equals(view, _inventoryView) || Equals(view, _lootView)) && _close != null)
                {
                    _close.Invoke(inv, null);
                    return "closed the inventory" + TimeNote();
                }
                return "";
            }
            catch (Exception ex)
            {
                return "closing the game's menu failed: " + (ex.InnerException ?? ex).Message;
            }
        }

        // The restore needs game time; say so if the close left it stopped.
        private static string TimeNote()
        {
            return Time.timeScale > 0f ? "" : " (time still stopped: timeScale 0)";
        }

        private static bool Resolve()
        {
            if (_resolved) return _inventory != null && _view != null;
            _resolved = true;
            const BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            Type inv = GameBridge.FindGameType("TheForest.Items.Inventory.PlayerInventory");
            if (local == null || inv == null) return false;

            _inventory = local.GetField("Inventory", stat);
            _view = inv.GetProperty("CurrentView", inst);
            _viewNow = FastField.InstanceProperty<int>(_view);
            _togglePause = inv.GetMethod("TogglePauseMenu", inst, null, Type.EmptyTypes, null);
            _close = inv.GetMethod("Close", inst, null, Type.EmptyTypes, null);
            Type views = inv.GetNestedType("PlayerViews", BindingFlags.Public | BindingFlags.NonPublic);
            if (views != null)
            {
                if (Enum.IsDefined(views, "Pause")) { _pauseView = Enum.Parse(views, "Pause"); _pause = Convert.ToInt32(_pauseView); }
                if (Enum.IsDefined(views, "Book")) _bookView = Enum.Parse(views, "Book");
                if (Enum.IsDefined(views, "World")) _worldView = Enum.Parse(views, "World");
                if (Enum.IsDefined(views, "Inventory")) _inventoryView = Enum.Parse(views, "Inventory");
                if (Enum.IsDefined(views, "Loot")) _lootView = Enum.Parse(views, "Loot");
            }
            return _inventory != null && _view != null;
        }
    }
}
