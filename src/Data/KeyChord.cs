using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A key bind that may carry a held key (T-0777, the closing review of
    // the UI pass): "LeftShift + Backslash" fires on \ only while Shift is
    // down. Any key can be the held one. Pure: key codes are Unity's
    // KeyCode values as ints and names are KeyCode names, so this is
    // tested without Unity; Core/HotkeyMap does the KeyCode side.
    //
    //   - the config text: "F2" (a single key, every value before T-0777
    //     reads as one) or "LeftShift + Backslash" (held first);
    //   - the match: a pair fires only while its held key is down; a
    //     single key does not fire while a pair on the same key has its
    //     held key down (the pair wins);
    //   - the capture: the first key down waits; a second key while it is
    //     still down makes the pair, its release alone binds it single.
    //
    // Shift, Ctrl, Alt, Cmd and Windows are one held key whichever side:
    // stored as the left one, either side matches, named without a side.
    // ------------------------------------------------------------------
    public static class KeyChord
    {
        /// What the config text puts between the held key and the key.
        public const string Joiner = " + ";

        // Unity KeyCode values.
        public const int RightShift = 303, LeftShift = 304, RightControl = 305, LeftControl = 306,
                         RightAlt = 307, LeftAlt = 308, RightCommand = 309, LeftCommand = 310,
                         LeftWindows = 311, RightWindows = 312;

        /// The held key as stored: a right-side modifier as its left one.
        public static int HeldSide(int code)
        {
            switch (code)
            {
                case RightShift: return LeftShift;
                case RightControl: return LeftControl;
                case RightAlt: return LeftAlt;
                case RightCommand: return LeftCommand;
                case RightWindows: return LeftWindows;
            }
            return code;
        }

        /// The other side of a (left) modifier, 0 for any other key.
        public static int Twin(int held)
        {
            switch (held)
            {
                case LeftShift: return RightShift;
                case LeftControl: return RightControl;
                case LeftAlt: return RightAlt;
                case LeftCommand: return RightCommand;
                case LeftWindows: return RightWindows;
            }
            return 0;
        }

        /// The modifiers (either side) a capture looks at when its first key
        /// comes while one is already down: 303..312.
        public static bool IsModifier(int code) { return code >= RightShift && code <= RightWindows; }

        // ---- the config text ----

        /// Splits the config text into its key names: "F2" -> ("", "F2"),
        /// "LeftShift + Backslash" -> ("LeftShift", "Backslash"). Spaces
        /// around either name are trimmed; "" -> ("", ""). False when it
        /// is not one or two names (then both are "").
        public static bool Split(string text, out string held, out string key)
        {
            held = "";
            key = "";
            if (text == null) return true;
            int plus = text.IndexOf('+');
            if (plus < 0)
            {
                string only = text.Trim();
                if (only.IndexOf(' ') >= 0) return false;
                key = only;
                return true;
            }
            if (text.IndexOf('+', plus + 1) >= 0) return false;
            string h = text.Substring(0, plus).Trim(), k = text.Substring(plus + 1).Trim();
            if (h.Length == 0 || k.Length == 0 || h.IndexOf(' ') >= 0 || k.IndexOf(' ') >= 0) return false;
            held = h;
            key = k;
            return true;
        }

        /// The config text of a bind: "F2", or "LeftShift + Backslash" with a held key.
        /// Reads a bind's config text with `code` naming a key (-1: not a key).
        /// False when a name is not a key; then both are 0. The held key reads
        /// on its left side ("RightShift + X" is Shift + X).
        public static bool Parse(string text, Func<string, int> code, out int held, out int key)
        {
            held = 0;
            key = 0;
            string h, k;
            if (!Split(text, out h, out k)) return false;
            if (k.Length == 0) return true;
            int kc = code(k);
            if (kc < 0) return false;
            int hc = 0;
            if (h.Length > 0) { hc = code(h); if (hc < 0) return false; }
            key = kc;
            held = HeldSide(hc);
            return true;
        }

        public static string Join(string held, string key)
        {
            if (string.IsNullOrEmpty(held) || held == "None") return key ?? "";
            return held + Joiner + key;
        }

        // ---- the name a runner reads ----

        /// The held key's name: "Shift" for either Shift (likewise Ctrl,
        /// Alt, Cmd, Windows), else the key as a runner says it.
        public static string HeldName(string code)
        {
            switch (code)
            {
                case "LeftShift": case "RightShift": return "Shift";
                case "LeftControl": case "RightControl": return "Ctrl";
                case "LeftAlt": case "RightAlt": return "Alt";
                case "LeftCommand": case "RightCommand": case "LeftApple": case "RightApple": return "Cmd";
                case "LeftWindows": case "RightWindows": return "Windows";
            }
            return KeyNames.Runner(code);
        }

        /// A bind as a runner reads it: "\", "Shift + \"; "" when unbound.
        public static string Name(string heldCode, string keyCode)
        {
            if (string.IsNullOrEmpty(keyCode) || keyCode == "None") return "";
            string key = KeyNames.Runner(keyCode);
            if (string.IsNullOrEmpty(heldCode) || heldCode == "None") return key;
            return HeldName(heldCode) + Joiner + key;
        }

        /// A row waiting for its second key: "Shift + ...".
        public static string Waiting(string heldCode)
        {
            return HeldName(heldCode) + Joiner + "...";
        }

        // ---- the match ----

        /// One code per bind for the clash marks (Data/KeyClash): 0 when
        /// unbound; the same pair whichever side of a modifier.
        public static int ClashCode(int held, int key)
        {
            if (key == 0) return 0;
            return (HeldSide(held) << 10) | key;
        }

        /// True when the held key is down (either side of a modifier); no held key: true.
        public static bool HeldDown(int held, Func<int, bool> down)
        {
            if (held == 0) return true;
            if (down(held)) return true;
            int twin = Twin(held);
            return twin != 0 && down(twin);
        }

        /// May bind `self` fire, its key being pressed (or held)? A pair: only
        /// while its held key is down. A single key: not while another bind
        /// on the same key has its held key down (the pair wins). `keys`
        /// and `helds` are every bind's key and held key (0 none), `count` long.
        public static bool Fires(int self, int[] keys, int[] helds, int count, Func<int, bool> down)
        {
            if (helds[self] != 0) return HeldDown(helds[self], down);
            int key = keys[self];
            for (int j = 0; j < count; j++)
            {
                if (j == self || helds[j] == 0 || keys[j] != key) continue;
                if (HeldDown(helds[j], down)) return false;
            }
            return true;
        }
    }

    /// A row waiting for its key (T-0777): the first key down waits; another
    /// key while it is still down binds the pair; its release alone binds it.
    /// Feed it each key-down (repeats and the same key twice are ignored)
    /// and, while one waits, whether it is still down.
    public sealed class KeyCapture
    {
        public enum Result { Waiting, Single, Pair }

        /// The first key, down and waiting (0 none).
        public int Pending { get; private set; }

        public void Reset() { Pending = 0; }

        /// A key went down. `heldNow`: a modifier already down when nothing
        /// waits (pressed before the row was clicked), else 0. On Pair,
        /// `held` and `key` are the bind (the held key on its left side).
        public Result Down(int code, int heldNow, out int held, out int key)
        {
            held = 0;
            key = 0;
            if (code == 0) return Result.Waiting;
            if (Pending == 0)
            {
                if (heldNow != 0 && KeyChord.HeldSide(heldNow) != KeyChord.HeldSide(code))
                {
                    held = KeyChord.HeldSide(heldNow);
                    key = code;
                    return Result.Pair;
                }
                Pending = code;
                return Result.Waiting;
            }
            if (KeyChord.HeldSide(code) == KeyChord.HeldSide(Pending)) return Result.Waiting;   // a repeat
            held = KeyChord.HeldSide(Pending);
            key = code;
            Pending = 0;
            return Result.Pair;
        }

        /// While a key waits: `stillDown` false means it was let go alone, so
        /// it binds single (`key`).
        public Result Poll(bool stillDown, out int key)
        {
            key = 0;
            if (Pending == 0 || stillDown) return Result.Waiting;
            key = Pending;
            Pending = 0;
            return Result.Single;
        }
    }
}
