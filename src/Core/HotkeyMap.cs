using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Declarative, rebindable hotkey table.
    //
    // Every binding is backed by a BepInEx ConfigEntry, so keys persist in
    // BepInEx/config/com.deter.forestoverlay.cfg, can be edited by hand,
    // and show up in ConfigurationManager if the user has it. Rebinding
    // from our own settings panel just writes the same entry.
    //
    // Modules register their own keys, so the list can never drift from
    // the handlers - the settings panel and the startup log line are both
    // generated from this table.
    //
    // Rewired owns the game's own bindings. Plain Input.GetKeyDown still
    // sees raw keys, which is why the defaults are F-keys: they are
    // unlikely to collide with a game action.
    // ------------------------------------------------------------------
    public sealed class HotkeyMap
    {
        public sealed class Binding
        {
            public string Id;
            public string Description;
            public Action Action;
            public ConfigEntry<KeyCode> Entry;
            public KeyCode Default;

            /// Hold to restart (T-0516): set for a key that throws an
            /// attempt away. Past the settings' seconds into the attempt
            /// it fires only once held; the ring shows the hold.
            public HoldGuard Hold;
            /// The attempt's clock in ms, negative when none (then a tap fires).
            public Func<long> AttemptMs;
            /// The ring is red (Abort run), else the accent yellow.
            public bool Red;

            public KeyCode Key
            {
                get { return Entry != null ? Entry.Value : Default; }
                set { if (Entry != null) Entry.Value = value; }
            }
        }

        private readonly List<Binding> _bindings = new List<Binding>();
        private readonly ConfigFile _config;

        public IList<Binding> Bindings { get { return _bindings; } }

        /// Set while the settings panel is waiting for a key press.
        /// Dispatch is suppressed so the key being bound does not also
        /// fire the action it is being bound to.
        public Binding AwaitingRebind;

        // Another panel (the input overlay's + Key) waiting for a key press holds the
        // hotkeys off like a rebind, by re-asserting HoldCapture every frame. It is a
        // frame stamp, not a flag: if that module is disabled the hold lapses in two
        // frames instead of killing every hotkey until restart.
        private int _captureFrame = -10;

        public void HoldCapture() { _captureFrame = Time.frameCount; }

        // A text box outside the overlay's window (the live session's reply box)
        // re-asserts this every frame while it has the keys: no key that types
        // fires then (Data/HotkeyGate). A frame stamp, so it lapses by itself.
        private int _typingFrame = -10;

        public void HoldTyping() { _typingFrame = Time.frameCount; }
        public void ReleaseCapture() { _captureFrame = -10; }

        // The key a rebind just consumed. IMGUI delivers the KeyDown event
        // during OnGUI, which runs AFTER Update - so without this, the very
        // key you bound could still be seen by Input.GetKeyDown and fire
        // the action it was bound to. Binding the settings panel to F2 then
        // immediately closed the panel.
        //
        // Held until the key is physically released, which is correct
        // regardless of how the event and polling happen to interleave.
        private KeyCode _swallowed = KeyCode.None;

        public void Swallow(KeyCode key)
        {
            _swallowed = key;
        }

        // Hold to restart (T-0516, author 2026-12-12): both settings, in
        // Settings > Keys. Null without a config (the defaults hold).
        public const float DefaultHoldAfterSeconds = 30f;
        public const float DefaultHoldSeconds = 0.5f;
        public readonly ConfigEntry<float> HoldAfterSeconds;
        public readonly ConfigEntry<float> HoldSeconds;

        public HotkeyMap(ConfigFile config)
        {
            _config = config;
            if (config != null)
            {
                HoldAfterSeconds = config.Bind("Hotkeys", "holdAfterSeconds", DefaultHoldAfterSeconds,
                    "Hold to restart: this many seconds into an attempt (for Restart from checkpoint: after the checkpoint once it is passed), Restart, Abort run, the new-game F7 and Restart from checkpoint must be held.");
                HoldSeconds = config.Bind("Hotkeys", "holdSeconds", DefaultHoldSeconds,
                    "Hold to restart: how long the key must be held, in seconds (0: a tap always fires).");
            }
        }

        private float HoldAfterNow { get { return HoldAfterSeconds != null ? Mathf.Max(0f, HoldAfterSeconds.Value) : DefaultHoldAfterSeconds; } }
        private float HoldNow { get { return HoldSeconds != null ? Mathf.Clamp(HoldSeconds.Value, 0f, 5f) : DefaultHoldSeconds; } }

        public void Add(string id, KeyCode defaultKey, string description, Action action)
        {
            Binding b = new Binding();
            b.Id = id;
            b.Description = description;
            b.Action = action;
            b.Default = defaultKey;

            if (_config != null)
            {
                b.Entry = _config.Bind("Hotkeys", id, defaultKey, description);
            }

            _bindings.Add(b);
        }

        /// A key that throws an attempt away (T-0516): held past the
        /// settings' seconds into the attempt. `attemptMs` gives the
        /// attempt's clock (negative: none, a tap fires); `red` for Abort run.
        public void AddHeld(string id, KeyCode defaultKey, string description, Action action, Func<long> attemptMs, bool red)
        {
            Add(id, defaultKey, description, action);
            Binding b = _bindings[_bindings.Count - 1];
            b.Hold = new HoldGuard();
            b.AttemptMs = attemptMs;
            b.Red = red;
        }

        /// Fires the bindings pressed this frame. `windowOpen`: an overlay window is
        /// open; `typing`: text is going into a box or a dropdown's filter line.
        /// Which keys fire then is Data/HotkeyGate (only the window's own keys
        /// while it is open, no key that types while typing).
        public void Dispatch(bool windowOpen, bool typing)
        {
            typing = typing || Time.frameCount - _typingFrame <= 1;
            if (_swallowed != KeyCode.None && !Input.GetKey(_swallowed))
                _swallowed = KeyCode.None;

            if (AwaitingRebind != null || Time.frameCount - _captureFrame <= 1)
            {
                CancelHolds();
                return;
            }

            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _bindings.Count; i++)
            {
                Binding b = _bindings[i];
                if (b.Key == KeyCode.None) { if (b.Hold != null) b.Hold.Cancel(); continue; }
                if (b.Key == _swallowed) { if (b.Hold != null) b.Hold.Cancel(); continue; }
                bool allowed = Data.HotkeyGate.Allows(b.Id, windowOpen, typing, Data.HotkeyGate.TypesText((int)b.Key));
                if (b.Hold != null)
                {
                    if (!allowed) { b.Hold.Cancel(); continue; }
                    bool down = Input.GetKeyDown(b.Key);
                    b.Hold.AfterSeconds = HoldAfterNow;
                    b.Hold.HoldSeconds = HoldNow;
                    // The attempt's clock only when it decides (a key press).
                    double secs = down ? AttemptSeconds(b) : -1.0;
                    if (b.Hold.Step(down, Input.GetKey(b.Key), secs, dt)) b.Action();
                    continue;
                }
                if (!Input.GetKeyDown(b.Key)) continue;
                if (!allowed) continue;
                b.Action();
            }
        }

        private static double AttemptSeconds(Binding b)
        {
            if (b.AttemptMs == null) return -1.0;
            long ms;
            try { ms = b.AttemptMs(); }
            catch (Exception) { return -1.0; }   // unknown: a tap fires, as before the guard
            return ms < 0 ? -1.0 : ms / 1000.0;
        }

        private void CancelHolds()
        {
            for (int i = 0; i < _bindings.Count; i++)
                if (_bindings[i].Hold != null) _bindings[i].Hold.Cancel();
        }

        /// The binding whose ring shows now (a hold or its drain), or null.
        public Binding ShowingHold
        {
            get
            {
                for (int i = 0; i < _bindings.Count; i++)
                {
                    Binding b = _bindings[i];
                    if (b.Hold != null && b.Hold.Progress > 0f) return b;
                }
                return null;
            }
        }

        /// Returns the binding that already uses this key, if any. Used to
        /// warn about a clash rather than silently creating one.
        public Binding Conflict(KeyCode key, Binding ignoring)
        {
            if (key == KeyCode.None) return null;

            for (int i = 0; i < _bindings.Count; i++)
            {
                if (_bindings[i] == ignoring) continue;
                if (_bindings[i].Key == key) return _bindings[i];
            }
            return null;
        }

        /// The binding with this id, or null (its module is not loaded).
        public Binding Find(string id)
        {
            for (int i = 0; i < _bindings.Count; i++)
                if (string.Equals(_bindings[i].Id, id, StringComparison.Ordinal)) return _bindings[i];
            return null;
        }

        public void ResetToDefaults()
        {
            for (int i = 0; i < _bindings.Count; i++)
                _bindings[i].Key = _bindings[i].Default;
        }

        /// A key's name for a runner: the mouse buttons as people call them
        /// (Unity's Mouse3 is the 4th button, the thumb "back" one).
        public static string KeyName(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Mouse0: return "Left mouse";
                case KeyCode.Mouse1: return "Right mouse";
                case KeyCode.Mouse2: return "Middle mouse";
                case KeyCode.Mouse3: return "Mouse 4";
                case KeyCode.Mouse4: return "Mouse 5";
                case KeyCode.Mouse5: return "Mouse 6";
                case KeyCode.Mouse6: return "Mouse 7";
                default: return key.ToString();
            }
        }

        public string Describe()
        {
            string s = "";
            for (int i = 0; i < _bindings.Count; i++)
            {
                if (i > 0) s += " | ";
                s += _bindings[i].Key.ToString() + " " + _bindings[i].Description;
            }
            return s;
        }
    }
}
