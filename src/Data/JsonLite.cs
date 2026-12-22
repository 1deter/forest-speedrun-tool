using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // A small JSON reader and string writer for speedrun.com's answers
    // (T-1010). Their shape is nested (data.ruleset.run-times[],
    // data[].values.values{}), which the field scrapers of SiteProtocol and
    // ReleaseJson cannot walk. net35: no System.Text.Json. A value is an
    // object (Dictionary<string, object>), an array (List<object>), a
    // string, a double, a bool or null. Bad text parses to null, never
    // throws. Linked into the tests.
    // ------------------------------------------------------------------
    public static class JsonLite
    {
        /// The value `text` holds, or null when it is not JSON.
        public static object Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            int i = 0;
            try
            {
                object v = Value(text, ref i, 0);
                Space(text, ref i);
                return i == text.Length ? v : null;
            }
            catch (FormatException) { return null; }
            catch (OverflowException) { return null; }   // a number past double's range (Mono's double.Parse throws)
            catch (ArgumentOutOfRangeException) { return null; }
            catch (IndexOutOfRangeException) { return null; }
        }

        /// The value at a path of object keys under `v` ("data", "ruleset"), or null.
        public static object At(object v, params string[] path)
        {
            for (int k = 0; k < path.Length; k++)
            {
                Dictionary<string, object> o = v as Dictionary<string, object>;
                if (o == null || !o.TryGetValue(path[k], out v)) return null;
            }
            return v;
        }

        public static string Str(object v, params string[] path) { return At(v, path) as string; }

        public static Dictionary<string, object> Obj(object v, params string[] path) { return At(v, path) as Dictionary<string, object>; }

        public static List<object> Arr(object v, params string[] path) { return At(v, path) as List<object>; }

        public static bool Bool(object v, params string[] path) { object b = At(v, path); return b is bool && (bool)b; }

        /// `s` as a JSON string literal, quotes included.
        public static string Quote(string s)
        {
            StringBuilder sb = new StringBuilder((s ?? "").Length + 2);
            sb.Append('"');
            foreach (char c in s ?? "")
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }

        private const int MaxDepth = 64;

        private static void Space(string t, ref int i)
        {
            while (i < t.Length && (t[i] == ' ' || t[i] == '\t' || t[i] == '\n' || t[i] == '\r')) i++;
        }

        private static object Value(string t, ref int i, int depth)
        {
            if (depth > MaxDepth) throw new FormatException("too deep");
            Space(t, ref i);
            if (i >= t.Length) throw new FormatException("end");
            char c = t[i];
            if (c == '{') return Object(t, ref i, depth);
            if (c == '[') return Array(t, ref i, depth);
            if (c == '"') return String(t, ref i);
            if (Word(t, ref i, "true")) return true;
            if (Word(t, ref i, "false")) return false;
            if (Word(t, ref i, "null")) return null;
            return Number(t, ref i);
        }

        private static bool Word(string t, ref int i, string w)
        {
            if (string.CompareOrdinal(t, i, w, 0, w.Length) != 0) return false;
            i += w.Length;
            return true;
        }

        private static Dictionary<string, object> Object(string t, ref int i, int depth)
        {
            Dictionary<string, object> o = new Dictionary<string, object>();
            i++;
            Space(t, ref i);
            if (t[i] == '}') { i++; return o; }
            while (true)
            {
                Space(t, ref i);
                if (t[i] != '"') throw new FormatException("key");
                string key = String(t, ref i);
                Space(t, ref i);
                if (t[i] != ':') throw new FormatException(":");
                i++;
                o[key] = Value(t, ref i, depth + 1);
                Space(t, ref i);
                if (t[i] == ',') { i++; continue; }
                if (t[i] == '}') { i++; return o; }
                throw new FormatException("object");
            }
        }

        private static List<object> Array(string t, ref int i, int depth)
        {
            List<object> a = new List<object>();
            i++;
            Space(t, ref i);
            if (t[i] == ']') { i++; return a; }
            while (true)
            {
                a.Add(Value(t, ref i, depth + 1));
                Space(t, ref i);
                if (t[i] == ',') { i++; continue; }
                if (t[i] == ']') { i++; return a; }
                throw new FormatException("array");
            }
        }

        private static string String(string t, ref int i)
        {
            StringBuilder sb = new StringBuilder();
            i++;
            while (true)
            {
                char c = t[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                char e = t[i++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        sb.Append((char)int.Parse(t.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        i += 4;
                        break;
                    default: throw new FormatException("escape");
                }
            }
        }

        private static double Number(string t, ref int i)
        {
            int start = i;
            while (i < t.Length && "+-0123456789.eE".IndexOf(t[i]) >= 0) i++;
            if (i == start) throw new FormatException("value");
            double d = double.Parse(t.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
            if (double.IsInfinity(d) || double.IsNaN(d)) throw new FormatException("range");   // .NET reads 1e999 as infinity, Mono throws: one answer
            return d;
        }
    }
}
