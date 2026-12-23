using System;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // A mode's keys (T-0776, Data/KeyModes): the binds a mode reads while it
    // is open - the zone editor's, the replay's, flying's - in the order its
    // module names them. Registered once (Register), then read by index:
    // Held / Pressed go through HotkeyMap.IsHeld / IsPressed, so a pair
    // ("Shift + Tab") needs its held key and wins over the single key.
    // A bind the map does not have (its module not loaded) reads its
    // default key, so a mode works the same without its rows on KEYS.
    // ------------------------------------------------------------------
    public sealed class ModeKeys
    {
        private readonly string[] _ids;
        private readonly KeyCode[] _helds, _keys;
        private readonly string[] _descriptions;
        private readonly HotkeyMap.Binding[] _binds;
        private HotkeyMap _map;

        /// Held, as a delegate made once (FreeCamBehaviour.KeyHeld).
        public readonly Func<int, bool> HeldFn;

        public ModeKeys(string[] ids, KeyCode[] helds, KeyCode[] keys, string[] descriptions)
        {
            _ids = ids;
            _helds = helds;
            _keys = keys;
            _descriptions = descriptions;
            _binds = new HotkeyMap.Binding[ids.Length];
            HeldFn = Held;
        }

        public int Count { get { return _ids.Length; } }

        /// Adds every bind to the map (RegisterHotkeys); the module reads them itself. A bind
        /// already there (fly's, registered by each module that flies) is shared, not added twice:
        /// it shows while any of their features is on.
        public void Register(HotkeyMap map)
        {
            for (int i = 0; i < _ids.Length; i++)
            {
                HotkeyMap.Binding there = map.Find(_ids[i]);
                if (there == null) map.Add(_ids[i], _helds[i], _keys[i], _descriptions[i], Nothing);
                else map.Share(there);
            }
            _map = map;
            for (int i = 0; i < _ids.Length; i++) _binds[i] = null;
        }

        private static void Nothing() { }

        /// The bind, or null when it is not in the map.
        public HotkeyMap.Binding Bind(int i)
        {
            if (_binds[i] == null && _map != null) _binds[i] = _map.Find(_ids[i]);
            return _binds[i];
        }

        /// "Tab", "Shift + Tab": the bound key as a runner reads it ("" unbound). The same string
        /// until the bind changes (callers cache by reference).
        public string Name(int i)
        {
            HotkeyMap.Binding b = Bind(i);
            return b != null ? b.Name : DefaultName(i);
        }

        private string[] _defaultNames;

        private string DefaultName(int i)
        {
            if (_defaultNames == null) _defaultNames = new string[_ids.Length];
            if (_defaultNames[i] == null) _defaultNames[i] = HotkeyMap.Name(_helds[i], _keys[i]);
            return _defaultNames[i];
        }

        public bool Held(int i)
        {
            HotkeyMap.Binding b = Bind(i);
            if (b != null) return _map.IsHeld(b);
            return _keys[i] != KeyCode.None && Input.GetKey(_keys[i]) && (_helds[i] == KeyCode.None || Input.GetKey(_helds[i]));
        }

        public bool Pressed(int i)
        {
            HotkeyMap.Binding b = Bind(i);
            if (b != null) return _map.IsPressed(b);
            return _keys[i] != KeyCode.None && Input.GetKeyDown(_keys[i]) && (_helds[i] == KeyCode.None || Input.GetKey(_helds[i]));
        }
    }
}
