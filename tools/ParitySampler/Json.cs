using System;
using System.Globalization;
using System.Text;

namespace ParitySampler
{
    /// A tiny JSON writer (net35 has none): one record = one line.
    /// Floats round-trip ("R"); NaN / Infinity become strings.
    internal sealed class Json
    {
        private readonly StringBuilder _sb = new StringBuilder(4096);
        private bool _comma;

        public override string ToString() { return _sb.ToString(); }
        public int Length { get { return _sb.Length; } }

        public Json Obj() { Sep(); _sb.Append('{'); _comma = false; return this; }
        public Json EndObj() { _sb.Append('}'); _comma = true; return this; }
        public Json Arr() { Sep(); _sb.Append('['); _comma = false; return this; }
        public Json EndArr() { _sb.Append(']'); _comma = true; return this; }

        public Json Key(string k)
        {
            Sep();
            Str(k);
            _sb.Append(':');
            _comma = false;
            return this;
        }

        public Json Null() { Sep(); _sb.Append("null"); _comma = true; return this; }
        public Json Bool(bool b) { Sep(); _sb.Append(b ? "true" : "false"); _comma = true; return this; }
        public Json Int(long v) { Sep(); _sb.Append(v.ToString(CultureInfo.InvariantCulture)); _comma = true; return this; }

        public Json Num(double v)
        {
            Sep();
            if (double.IsNaN(v) || double.IsInfinity(v)) Str(v.ToString(CultureInfo.InvariantCulture));
            else _sb.Append(v.ToString("R", CultureInfo.InvariantCulture));
            _comma = true;
            return this;
        }

        public Json Num(float v)
        {
            Sep();
            if (float.IsNaN(v) || float.IsInfinity(v)) Str(v.ToString(CultureInfo.InvariantCulture));
            else _sb.Append(v.ToString("R", CultureInfo.InvariantCulture));
            _comma = true;
            return this;
        }

        public Json Val(string s)
        {
            Sep();
            if (s == null) _sb.Append("null"); else Str(s);
            _comma = true;
            return this;
        }

        public Json KV(string k, string v) { return Key(k).Val(v); }
        public Json KV(string k, long v) { return Key(k).Int(v); }
        public Json KV(string k, double v) { return Key(k).Num(v); }
        public Json KV(string k, float v) { return Key(k).Num(v); }
        public Json KV(string k, bool v) { return Key(k).Bool(v); }

        /// Splices an already-serialized JSON value.
        public Json Raw(string json) { Sep(); _sb.Append(json); _comma = true; return this; }

        private void Sep()
        {
            if (_comma) _sb.Append(',');
        }

        private void Str(string s)
        {
            _sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': _sb.Append("\\\""); break;
                    case '\\': _sb.Append("\\\\"); break;
                    case '\n': _sb.Append("\\n"); break;
                    case '\r': _sb.Append("\\r"); break;
                    case '\t': _sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) _sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else _sb.Append(c);
                        break;
                }
            }
            _sb.Append('"');
        }
    }
}
