using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A key as a runner says it (T-0582): "Keypad *" for KeypadMultiply,
    // "[" for LeftBracket, "1" for Alpha1 - never Unity's enum name. Takes
    // the KeyCode's name so it stays pure (linked into the tests);
    // Core/HotkeyMap.KeyName passes key.ToString().
    // ------------------------------------------------------------------
    public static class KeyNames
    {
        public static string Runner(string code)
        {
            if (string.IsNullOrEmpty(code)) return "";
            switch (code)
            {
                case "None": return "(unbound)";
                case "KeypadMultiply": return "Keypad *";
                case "KeypadPlus": return "Keypad +";
                case "KeypadMinus": return "Keypad -";
                case "KeypadDivide": return "Keypad /";
                case "KeypadPeriod": return "Keypad .";
                case "KeypadEnter": return "Keypad Enter";
                case "KeypadEquals": return "Keypad =";
                case "LeftBracket": return "[";
                case "RightBracket": return "]";
                case "Minus": return "-";
                case "Equals": return "=";
                case "Plus": return "+";
                case "Semicolon": return ";";
                case "Colon": return ":";
                case "Quote": return "'";
                case "DoubleQuote": return "\"";
                case "Comma": return ",";
                case "Period": return ".";
                case "Slash": return "/";
                case "Backslash": return "\\";
                case "BackQuote": return "`";
                case "Hash": return "#";
                case "Asterisk": return "*";
                case "Return": return "Enter";
                case "Escape": return "Esc";
                case "Space": return "Space";
                case "Backspace": return "Backspace";
                case "UpArrow": return "Up";
                case "DownArrow": return "Down";
                case "LeftArrow": return "Left";
                case "RightArrow": return "Right";
                case "LeftControl": return "Left Ctrl";
                case "RightControl": return "Right Ctrl";
                case "LeftShift": return "Left Shift";
                case "RightShift": return "Right Shift";
                case "LeftAlt": return "Left Alt";
                case "RightAlt": return "Right Alt";
                case "Mouse0": return "Left mouse";
                case "Mouse1": return "Right mouse";
                case "Mouse2": return "Middle mouse";
            }
            if (code.Length == 6 && code.StartsWith("Alpha", System.StringComparison.Ordinal)) return code.Substring(5);
            if (code.Length == 7 && code.StartsWith("Keypad", System.StringComparison.Ordinal) && char.IsDigit(code[6]))
                return "Keypad " + code.Substring(6);
            if (code.Length == 6 && code.StartsWith("Mouse", System.StringComparison.Ordinal) && char.IsDigit(code[5]))
                return "Mouse " + (code[5] - '0' + 1);
            return SplitCamel(code);   // PageUp -> Page Up, CapsLock -> Caps Lock, F7 -> F7
        }

        /// "PageUp" -> "Page Up".
        private static string SplitCamel(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < key.Length; i++)
            {
                char c = key[i];
                if (i > 0 && char.IsUpper(c) && (char.IsLower(key[i - 1]) || (i + 1 < key.Length && char.IsLower(key[i + 1]) && char.IsUpper(key[i - 1]))))
                    sb.Append(' ');
                sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
