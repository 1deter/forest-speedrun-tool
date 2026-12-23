using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The gamepad for the overlay's menus (T-0700). IMGUI gets no pad events,
    // so the pad is read as the game reads it: Rewired's player by action, of
    // the game's own Menu map (docs/game-notes.md *Gamepad maps*): A = Take,
    // B = Back, D-pad and left stick up / down = Vertical. The overlay's
    // window holds the Menu input state, the pause and title menus have it.
    // Keys and the mouse can be bound to the same actions, so the player is
    // asked only while the game says a pad is in use (Input.IsGamePad) and
    // no mouse button or typed key is down. The bridge's injected input
    // counts without a pad. Not seen with a real pad yet.
    // ------------------------------------------------------------------
    public static class PadInput
    {
        private static readonly PadNav Nav = new PadNav();
        private static readonly string[] Names = { "Vertical", "Vertical", "Take", "Back" };
        private static readonly int[] Signs = { 1, -1, 1, 1 };
        private static readonly int[] Actions = new int[4];
        private static readonly bool[] Held = new bool[4];
        private static bool _bound, _tried, _said;
        private static Func<bool> _isPad;
        private static int _frame = -100;

        /// Reads the pad once a frame, whoever asks first; a menu that takes steps asks every frame.
        public static void Poll(ManualLogSource log)
        {
            int f = Time.frameCount;
            if (f == _frame) return;
            bool fresh = f != _frame + 1;
            _frame = f;
            if (!Bind(log)) return;
            bool pad = PadInUse();
            GameActions.HeldFor(Actions, Signs, pad, Held);
            Nav.Frame(Held[0], Held[1], Held[2], Held[3], Time.unscaledTime, fresh);
            if (pad && !_said && Nav.Peek != PadKey.None)
            {
                _said = true;
                log.LogInfo("PadInput: a gamepad moves the overlay's menus (first step " + Nav.Peek + ").");
            }
        }

        /// This frame's step; taking it keeps it from every other menu.
        public static PadKey Peek { get { return _frame == Time.frameCount ? Nav.Peek : PadKey.None; } }
        public static PadKey Take() { return _frame == Time.frameCount ? Nav.Take() : PadKey.None; }

        private static bool Bind(ManualLogSource log)
        {
            if (_bound) return true;
            GameActions.Ensure(log);
            if (!GameActions.Ready) return false;
            for (int i = 0; i < Names.Length; i++) Actions[i] = GameActions.Table.IndexOf(Names[i]);
            _bound = true;
            return true;
        }

        private static bool PadInUse()
        {
            if (!_tried)
            {
                _tried = true;
                try
                {
                    Type input = GameBridge.FindGameType("TheForest.Utils.Input");
                    PropertyInfo p = input == null ? null : input.GetProperty("IsGamePad", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    MethodInfo get = p == null ? null : p.GetGetMethod(true);
                    if (get != null) _isPad = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), get);
                }
                catch (Exception) { _isPad = null; }
            }
            if (_isPad == null) return false;
            try { if (!_isPad()) return false; }
            catch (Exception) { return false; }
            for (int i = 0; i < 3; i++) if (UnityEngine.Input.GetMouseButton(i)) return false;
            return UnityEngine.Input.inputString.Length == 0 && !UnityEngine.Input.GetKey(KeyCode.UpArrow) && !UnityEngine.Input.GetKey(KeyCode.DownArrow);
        }
    }
}
