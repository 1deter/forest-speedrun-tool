using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The keys a mode reads (T-0776; ui-pass *The closing review* rounds
    // 5-6: "every key the tool reads can be rebound", "a mode owns its keys
    // while it is open, so one key can serve two modes; ESC is the one
    // fixed key"). A bind belongs to a mode by its hotkey id's prefix:
    //
    //   zone.    the zone editor        replay.  the replay camera
    //   fly.     flying the view (freecam, the zone editor, the replay's
    //            free view)
    //   view.    aiming at a drawn shape in freecam / noclip (T-1066: hide,
    //            undo); read with fly., never with zone. or replay.
    //
    // Every other bind is global (fired by Core/HotkeyMap.Dispatch). A mode
    // bind is never dispatched: its module reads it while the mode is open,
    // and meanwhile a global bind on the same key is held off (the mode
    // owns it). So two binds clash only when they can be read at the same
    // time: the same mode, or flying with the zone editor or the replay
    // (both fly the view). A mode key never clashes with a global one.
    //
    // Pure: tested without Unity.
    // ------------------------------------------------------------------
    public static class KeyModes
    {
        public const int Global = 0, Zone = 1, Replay = 2, Fly = 3, View = 4;
        public const int Count = 5;

        /// The id prefixes by mode (Global has none).
        private static readonly string[] Prefixes = { null, "zone.", "replay.", "fly.", "view." };

        /// The mode a bind belongs to, by its hotkey id.
        public static int Of(string id)
        {
            if (string.IsNullOrEmpty(id)) return Global;
            for (int m = 1; m < Count; m++)
                if (id.StartsWith(Prefixes[m], StringComparison.Ordinal)) return m;
            return Global;
        }

        public static bool IsMode(string id) { return Of(id) != Global; }

        /// Can binds of these two modes be read at the same moment? The same
        /// mode, or flying inside the zone editor or the replay.
        public static bool Together(int a, int b)
        {
            if (a == b) return true;
            if (a == Global || b == Global) return false;
            return a == Fly || b == Fly;
        }

        /// Does a bind of `bindMode` count while a key of `mode` is matched (Data/KeyChord.Fires)? One of
        /// a feature that is off (`shown` false) never fires, so its pair holds no other key off either;
        /// a mode's key works whenever its mode reads it.
        public static bool Counts(int mode, int bindMode, bool shown)
        {
            return Together(mode, bindMode) && (shown || bindMode != Global);
        }

        /// The clash marks of Settings > KEYS: `keys[i]` is row i's bind code
        /// (Data/KeyChord.ClashCode, 0 none), `modes[i]` its mode; true where
        /// another row read at the same time has the same bind.
        public static bool[] Flags(int[] keys, int[] modes)
        {
            bool[] f = new bool[keys == null ? 0 : keys.Length];
            for (int i = 0; i < f.Length; i++)
            {
                if (keys[i] == 0) continue;
                for (int j = 0; j < f.Length; j++)
                    if (j != i && keys[j] == keys[i] && Together(modes[i], modes[j])) { f[i] = true; break; }
            }
            return f;
        }

        /// Is a global bind on `key` held off now? True when an open mode
        /// reads a bind on that key (`modeKeys[i]` the key of bind i, 0 none;
        /// `modes[i]` its mode; `open[m]` mode m is open). Global binds
        /// (mode 0) never hold one another off.
        public static bool Owned(int key, int[] modeKeys, int[] modes, int count, bool[] open)
        {
            if (key == 0) return false;
            for (int i = 0; i < count; i++)
            {
                int m = modes[i];
                if (m == Global || !open[m]) continue;
                if (modeKeys[i] == key) return true;
            }
            return false;
        }
    }
}
