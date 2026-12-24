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
            /// The overlay features that use it (FeatureSet.Bit, or-ed; 0 = always): with all of them off the
            /// key does nothing and is listed nowhere (T-0786). Several for a shared bind (Share, T-1251).
            public int Features;
            /// The mode that reads it (Data/KeyModes, by the id's prefix, T-0776):
            /// Global binds are dispatched; a mode's are read by its module.
            public int Mode;
            /// The bind's config text (Data/KeyChord): "F2", or "LeftShift + Backslash"
            /// with a held key (T-0777). A string since T-0777; the KeyCode values
            /// written before read as single keys.
            public ConfigEntry<string> Entry;
            /// A command line's own bind (AddOwn), which has no config entry: its key was changed.
            public Action Changed;
            public KeyCode Default;
            /// The default's held key (None: a single key).
            public KeyCode DefaultHeld;

            /// Hold to restart (T-0516): set for a key that throws an
            /// attempt away. Past the settings' seconds into the attempt
            /// it fires only once held; the ring shows the hold.
            public HoldGuard Hold;
            /// The attempt's clock in ms, negative when none (then a tap fires).
            public Func<long> AttemptMs;
            /// The ring is red (Abort run), else the accent yellow.
            public bool Red;

            /// The command line's `do` (T-2192): why the action would do nothing now, for a key that is
            /// silent then (null: it can, or says it itself), and what to run in place of Action (null: Action).
            public Func<string> NotNow;
            public Action Typed;

            // The parsed entry, redone only when its text changes (by reference).
            private string _parsedFrom;
            private KeyCode _key, _held;
            private string _name = "";
            private bool _parsed;

            private void Sync()
            {
                if (Entry == null)
                {
                    if (_parsed) return;
                    _parsed = true;
                    _key = Default;
                    _held = DefaultHeld;
                    _name = Name(_held, _key);
                    return;
                }
                string text = Entry.Value;
                if (_parsed && ReferenceEquals(text, _parsedFrom)) return;
                _parsed = true;
                _parsedFrom = text;
                if (!Parse(text, out _held, out _key)) { _held = DefaultHeld; _key = Default; }
                _name = Name(_held, _key);
            }

            /// The key that fires the bind (None: unbound).
            public KeyCode Key { get { Sync(); return _key; } }

            /// The key that must be down with it (None: a single key).
            public KeyCode Held { get { Sync(); return _key == KeyCode.None ? KeyCode.None : _held; } }

            /// As a runner reads it: "F2", "Shift + \"; "" when unbound. The same
            /// string until the bind changes (callers cache by reference).
            public string Name { get { Sync(); return _name; } }

            public bool IsDefault { get { return Key == Default && Held == (Default == KeyCode.None ? KeyCode.None : DefaultHeld); } }

            /// Binds the key, with a held key or None.
            public void Set(KeyCode held, KeyCode key)
            {
                if (key == KeyCode.None) held = KeyCode.None;
                if (Entry != null) Entry.Value = Text(held, key);
                else if (Changed == null || key != Key || held != Held)
                {
                    _parsed = true; _held = held; _key = key; _name = Name(held, key);
                    // a line's key: the one it has is the one it was given, there is no default to go back to
                    if (Changed != null) { Default = key; DefaultHeld = held; Changed(); }
                }
            }

            public void SetDefault() { Set(DefaultHeld, Default); }
        }

        /// The config text of a bind (Data/KeyChord.Join).
        public static string Text(KeyCode held, KeyCode key)
        {
            return KeyChord.Join(held == KeyCode.None ? "" : held.ToString(), key.ToString());
        }

        /// Reads a bind's config text; false when a name is not a key.
        public static bool Parse(string text, out KeyCode held, out KeyCode key)
        {
            int h, k;
            bool ok = KeyChord.Parse(text, Code, out h, out k);
            held = (KeyCode)h;
            key = (KeyCode)k;
            return ok;
        }

        private static readonly Func<string, int> Code = name => { KeyCode c; return TryKey(name, out c) ? (int)c : -1; };

        private static bool TryKey(string name, out KeyCode key)
        {
            key = KeyCode.None;
            try { key = (KeyCode)Enum.Parse(typeof(KeyCode), name, true); }
            catch (ArgumentException) { return false; }
            catch (OverflowException) { return false; }
            return Enum.IsDefined(typeof(KeyCode), key);
        }

        /// A bind as a runner reads it: "Shift + \"; "" when unbound (allocates: callers cache).
        public static string Name(KeyCode held, KeyCode key)
        {
            if (key == KeyCode.None) return "";
            return KeyChord.Name(held == KeyCode.None ? "" : held.ToString(), key.ToString());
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
        private bool TypingNow { get { return Time.frameCount - _typingFrame <= 1; } }

        /// Its letter is going into a text line now (HoldTyping): a key a module reads itself is not down.
        private bool TypedAway(Binding b) { return TypingNow && Data.HotkeyGate.TypesText((int)b.Key); }
        public void ReleaseCapture() { _captureFrame = -10; }

        // A replay showing re-asserts this every frame: the restart keys do nothing
        // (Data/HotkeyGate.Restarts), the overlay's window open or not. A frame stamp, so it lapses by itself.
        private int _noRestartFrame = -10;

        public void HoldRestarts() { _noRestartFrame = Time.frameCount; }

        /// A replay shows, or its start loads: what restarts waits.
        public bool RestartsHeld { get { return Time.frameCount - _noRestartFrame <= 1; } }

        /// What the command line's `do` needs besides the key's action (Binding.NotNow, Typed).
        public void ForLine(string id, Func<string> notNow, Action typed)
        {
            Binding b = Find(id);
            if (b == null) return;
            b.NotNow = notNow;
            b.Typed = typed;
        }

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

        /// The feature of the module whose keys are being registered (ModuleHost sets it around RegisterHotkeys).
        public Data.Feature Registering;

        /// A second feature that uses the keys being registered (None: no other): REPLAY's are Timing's and Online's.
        public Data.Feature RegisteringAlso;

        private int FeaturesNow { get { return Registering == Data.Feature.None ? 0 : Data.FeatureSet.Bit(Registering) | Data.FeatureSet.Bit(RegisteringAlso); } }

        /// A bind registered before is also this registration's (fly's: freecam, the zone editor, a replay):
        /// it shows while any of their features is on.
        public void Share(Binding b)
        {
            if (b == null || b.Features == 0) return;
            b.Features = FeaturesNow == 0 ? 0 : b.Features | FeaturesNow;
        }

        /// Whether any of a set of features shows (ModuleHost sets it; null: all do).
        public Func<int, bool> FeaturesShown;

        /// A bind of a feature that is off does nothing (T-0786).
        public bool Shown(Binding b)
        {
            return b == null || b.Features == 0 || FeaturesShown == null || FeaturesShown(b.Features);
        }

        public void Add(string id, KeyCode defaultKey, string description, Action action)
        {
            Add(id, KeyCode.None, defaultKey, description, action);
        }

        /// A bind whose default carries a held key (`defaultHeld` + `defaultKey`, T-0777).
        public void Add(string id, KeyCode defaultHeld, KeyCode defaultKey, string description, Action action)
        {
            Binding b = new Binding();
            b.Id = id;
            b.Description = description;
            b.Action = action;
            b.Default = defaultKey;
            b.DefaultHeld = defaultKey == KeyCode.None ? KeyCode.None : defaultHeld;
            b.Mode = KeyModes.Of(id);
            b.Features = FeaturesNow;

            if (_config != null)
            {
                // A string since T-0777: a KeyCode written before ("F2") reads as a single key.
                b.Entry = _config.Bind("Hotkeys", id, Text(b.DefaultHeld, defaultKey),
                    description + " (a key, or a held key + a key: LeftShift + Backslash)");
                MigrateDefault(b);
            }

            _bindings.Add(b);
        }

        /// The ids of the binds a runner makes on the command line (T-1442).
        public const string OwnPrefix = "cmd.";

        /// Goes up when an own bind comes or goes: a list of the binds is made again.
        public int Version { get; private set; }

        /// A bind the runner made: `description` is its line. Not kept in the config (its owner keeps it).
        /// Never from inside Dispatch, which walks the list.
        public Binding AddOwn(string id, KeyCode held, KeyCode key, string description, Action action)
        {
            Binding b = new Binding { Id = id, Description = description, Action = action, Default = key, DefaultHeld = held, Mode = KeyModes.Of(id) };
            _bindings.Add(b);
            Version++;
            return b;
        }

        public void RemoveOwn(Binding b)
        {
            if (_bindings.Remove(b)) Version++;
        }

        /// Where the migrated binds are logged (ModuleHost sets it; null: not logged).
        public BepInEx.Logging.ManualLogSource Log;

        // The binds already checked against an old default (Data/BindMigration, T-0783).
        private ConfigEntry<string> _migrated;

        // A stored bind still on its old default moves to the new one, once per bind.
        private void MigrateDefault(Binding b)
        {
            string old = BindMigration.OldDefault(b.Id);
            if (old == null) return;
            if (_migrated == null)
                _migrated = _config.Bind("Hotkeys", "migratedDefaults", "",
                    "The binds already moved off a default that changed (one time each; a bind changed by hand is never moved).");
            if (BindMigration.Done(_migrated.Value, b.Id)) return;
            string stored = b.Entry.Value;
            string now = BindMigration.Apply(stored, old, Text(b.DefaultHeld, b.Default), Code);
            _migrated.Value = BindMigration.MarkDone(_migrated.Value, b.Id);
            if (ReferenceEquals(now, stored)) return;
            b.Entry.Value = now;
            if (Log != null) Log.LogInfo("Hotkeys: " + b.Id + " moved from the old default " + old + " to the new default " + (b.Default == KeyCode.None ? "unbound" : now) + ".");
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

        // Every bind's key and held key as ints for Data/KeyChord.Fires, refilled per check (no allocation
        // once the arrays fit). Only the binds read together with the asking one's mode count
        // (Data/KeyModes.Counts); the rest read as none.
        private int[] _keys = new int[0], _helds = new int[0], _allKeys = new int[0], _modes = new int[0];
        private static readonly Func<int, bool> KeyDown = IsKeyDown;
        private static bool IsKeyDown(int code) { return Input.GetKey((KeyCode)code); }

        private void FillKeys(int mode)
        {
            int n = _bindings.Count;
            if (_keys.Length != n) { _keys = new int[n]; _helds = new int[n]; _allKeys = new int[n]; _modes = new int[n]; }
            for (int i = 0; i < n; i++)
            {
                Binding b = _bindings[i];
                _modes[i] = b.Mode;
                _allKeys[i] = (int)b.Key;
                bool with = KeyModes.Counts(mode, b.Mode, Shown(b));
                _keys[i] = with ? _allKeys[i] : 0;
                _helds[i] = with ? (int)b.Held : 0;
            }
        }

        // A mode is open while its module re-asserts it each frame (a frame stamp, as HoldCapture:
        // it lapses by itself). Meanwhile a global bind on a key the mode reads does not fire.
        private readonly int[] _modeFrame = new int[KeyModes.Count];
        private readonly bool[] _modeOpen = new bool[KeyModes.Count];

        /// The mode's keys are being read this frame (the zone editor, the replay, flying).
        public void HoldMode(int mode)
        {
            if (mode > KeyModes.Global && mode < KeyModes.Count) _modeFrame[mode] = Time.frameCount;
        }

        public bool ModeOpen(int mode)
        {
            return mode > KeyModes.Global && mode < KeyModes.Count && _modeFrame[mode] > 0 && Time.frameCount - _modeFrame[mode] <= 1;
        }

        // A pair only with its held key down; a single key not while a pair on it has its held key down.
        private bool HeldFits(int i)
        {
            return KeyChord.Fires(i, _keys, _helds, _bindings.Count, KeyDown);
        }

        private bool HeldFits(Binding b)
        {
            int i = _bindings.IndexOf(b);
            if (i < 0) return b.Held == KeyCode.None || KeyChord.HeldDown((int)b.Held, KeyDown);
            FillKeys(b.Mode);
            return HeldFits(i);
        }

        /// The bind is held down now: its key, with its held key for a pair; a single key
        /// not while a pair on it is held (T-0777). For the keys a module reads itself
        /// (paint, peek, the live session's click). A mode's key works whenever its mode reads
        /// it: whatever opened the mode, no tick can leave it open with dead keys (T-1251).
        public bool IsHeld(Binding b)
        {
            if (b == null || b.Key == KeyCode.None || (b.Mode == KeyModes.Global && !Shown(b)) || !Input.GetKey(b.Key) || TypedAway(b)) return false;
            return HeldFits(b);
        }

        /// The bind was pressed this frame (as IsHeld).
        public bool IsPressed(Binding b)
        {
            if (b == null || b.Key == KeyCode.None || (b.Mode == KeyModes.Global && !Shown(b)) || !Input.GetKeyDown(b.Key) || TypedAway(b)) return false;
            return HeldFits(b);
        }

        /// Fires the bindings pressed this frame. `windowOpen`: an overlay window is
        /// open; `typing`: text is going into a box or a dropdown's filter line.
        /// Which keys fire then is Data/HotkeyGate (only the window's own keys
        /// while it is open, no key that types while typing). A pair fires only with
        /// its held key down, and wins over a single key on its key (Data/KeyChord).
        public void Dispatch(bool windowOpen, bool typing)
        {
            typing = typing || TypingNow;
            if (_swallowed != KeyCode.None && !Input.GetKey(_swallowed))
                _swallowed = KeyCode.None;

            if (AwaitingRebind != null || Time.frameCount - _captureFrame <= 1)
            {
                CancelHolds();
                return;
            }

            FillKeys(KeyModes.Global);
            for (int m = 0; m < KeyModes.Count; m++) _modeOpen[m] = ModeOpen(m);
            float dt = Time.unscaledDeltaTime;
            bool noRestart = RestartsHeld;
            for (int i = 0; i < _bindings.Count; i++)
            {
                Binding b = _bindings[i];
                if (b.Mode != KeyModes.Global) continue;   // read by its mode's module (T-0776)
                if (!Shown(b)) { if (b.Hold != null) b.Hold.Cancel(); continue; }
                KeyCode key = (KeyCode)_keys[i];
                if (key == KeyCode.None) { if (b.Hold != null) b.Hold.Cancel(); continue; }
                if (key == _swallowed) { if (b.Hold != null) b.Hold.Cancel(); continue; }
                if (noRestart && Data.HotkeyGate.Restarts(b.Id)) { if (b.Hold != null) b.Hold.Cancel(); continue; }
                // An open mode owns its keys (ui-pass round 5): Space pauses a replay, it does nothing else.
                if (KeyModes.Owned(_keys[i], _allKeys, _modes, _bindings.Count, _modeOpen)) { if (b.Hold != null) b.Hold.Cancel(); continue; }
                bool allowed = Data.HotkeyGate.Allows(b.Id, windowOpen, typing, Data.HotkeyGate.TypesText(_keys[i]));
                if (b.Hold != null)
                {
                    if (!allowed) { b.Hold.Cancel(); continue; }
                    bool held = Input.GetKey(key) && HeldFits(i);
                    bool down = held && Input.GetKeyDown(key);
                    b.Hold.AfterSeconds = HoldAfterNow;
                    b.Hold.HoldSeconds = HoldNow;
                    // The attempt's clock only when it decides (a key press).
                    double secs = down ? AttemptSeconds(b) : -1.0;
                    if (b.Hold.Step(down, held, secs, dt)) b.Action();
                    continue;
                }
                if (!Input.GetKeyDown(key)) continue;
                if (!allowed) continue;
                if (!HeldFits(i)) continue;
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

        /// Returns the global binding that already uses this key (alone or as a pair's key),
        /// if any. Used to warn about a clash rather than silently creating one (a mode's
        /// keys are read only while the game's input is held, T-0776).
        public Binding Conflict(KeyCode key, Binding ignoring)
        {
            if (key == KeyCode.None) return null;

            for (int i = 0; i < _bindings.Count; i++)
            {
                if (_bindings[i] == ignoring || _bindings[i].Mode != KeyModes.Global) continue;
                if (_bindings[i].Key == key) return _bindings[i];
            }
            return null;
        }

        /// The binding on exactly this bind (the same held key, either side, and key), if any,
        /// among the binds read together with `ignoring`'s mode (Data/KeyModes: a mode key
        /// never clashes with a global one or another mode's, flying aside).
        public Binding Conflict(KeyCode held, KeyCode key, Binding ignoring)
        {
            if (key == KeyCode.None) return null;
            int mode = ignoring != null ? ignoring.Mode : KeyModes.Global;
            int code = KeyChord.ClashCode((int)held, (int)key);
            for (int i = 0; i < _bindings.Count; i++)
            {
                Binding b = _bindings[i];
                if (b == ignoring || !KeyModes.Together(mode, b.Mode)) continue;
                if (KeyChord.ClashCode((int)b.Held, (int)b.Key) == code) return b;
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
                _bindings[i].SetDefault();
        }

        /// A key's name for a runner: the mouse buttons as people call them
        /// (Unity's Mouse3 is the 4th button, the thumb "back" one).
        public static string KeyName(KeyCode key)
        {
            // As a runner says it: "Keypad *", "[", "1" (T-0582; Data/KeyNames).
            return KeyNames.Runner(key.ToString());
        }

        public string Describe()
        {
            string s = "";
            for (int i = 0; i < _bindings.Count; i++)
            {
                if (i > 0) s += " | ";
                s += Text(_bindings[i].Held, _bindings[i].Key) + " " + _bindings[i].Description;
            }
            return s;
        }
    }
}
