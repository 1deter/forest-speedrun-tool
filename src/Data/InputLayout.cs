using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    /// One tile of the old input overlay's layout: a key (a Unity KeyCode
    /// name), the mouse box ("Mouse") or the wheel ("Wheel"). Read only, to
    /// move an old layout's keys into the key list (Data/KeyBlock.InputKeyList, T-0746).
    public sealed class InputTile
    {
        public string Key = "";
        /// "" for the key's own tile; else the game action a per-action tile was for (T-0409).
        public string Act = "";
        /// Top-left in reference pixels.
        public float X, Y;
        public float Scale = 1f;
        public bool Shown = true;
    }

    // ------------------------------------------------------------------
    // The input overlay's OLD layout (T-0302): a list of tiles, one line in
    // the `[Inputs] Layout` entry:
    //   W,88,780,1,1;LeftShift,40,876,1,0;Mouse,360,828,1,1
    //   key, x, y, scale, shown(1/0), [action]
    // The overlay no longer places tiles on their own (T-0746: one block shaped
    // like a keyboard). The entry stays readable: the first time, its keys go
    // into the key list (Data/KeyBlock.InputKeyList.FromLayout) and profile files that hold
    // it still convert. Forgiving: a bad tile is skipped, numbers clamped,
    // a second tile for the same key dropped. Pure; linked into the tests.
    // ------------------------------------------------------------------
    public sealed class InputLayout
    {
        public const string SplitMarker = "!split";
        public const string MouseKey = "Mouse", WheelKey = "Wheel";
        public const float MinScale = 0.5f, MaxScale = 3f;
        public const int MaxTiles = 64, MaxKeyLength = 24;

        public readonly List<InputTile> Tiles = new List<InputTile>();

        /// True when the line carried the "!split" marker (kept when formatted).
        public bool Split;

        public InputTile Find(string key)
        {
            return Find(key, "");
        }

        public InputTile Find(string key, string act)
        {
            for (int i = 0; i < Tiles.Count; i++)
                if (string.Equals(Tiles[i].Key, key, StringComparison.Ordinal) && string.Equals(Tiles[i].Act, act, StringComparison.Ordinal)) return Tiles[i];
            return null;
        }

        /// Adds a tile at (x, y); null when the key is bad, already there or the list is full.
        public InputTile Add(string key, string act, float x, float y)
        {
            if (act == null) act = "";
            if (!ValidKey(key) || (act.Length > 0 && !ValidKey(act)) || Tiles.Count >= MaxTiles || Find(key, act) != null) return null;
            InputTile t = new InputTile();
            t.Key = key;
            t.Act = act;
            t.X = x;
            t.Y = y;
            Tiles.Add(t);
            return t;
        }

        public static bool ValidKey(string key)
        {
            if (string.IsNullOrEmpty(key) || key.Length > MaxKeyLength) return false;
            for (int i = 0; i < key.Length; i++)
            {
                char c = key[i];
                if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '_') return false;
            }
            return true;
        }

        public static float ClampScale(float s)
        {
            if (float.IsNaN(s)) return 1f;
            return s < MinScale ? MinScale : s > MaxScale ? MaxScale : s;
        }

        /// A layout string saved at another reference screen, its positions converted (T-0327).
        public static string ConvertPositions(string text, int fw, int fh, int tw, int th)
        {
            InputLayout l = Parse(text);
            for (int i = 0; i < l.Tiles.Count; i++)
            {
                l.Tiles[i].X = ProfileUnits.Convert(l.Tiles[i].X, ProfileUnit.X, fw, fh, tw, th);
                l.Tiles[i].Y = ProfileUnits.Convert(l.Tiles[i].Y, ProfileUnit.Y, fw, fh, tw, th);
                // Sizes follow the screen's height, as the other profile sizes do.
                l.Tiles[i].Scale = ClampScale(ProfileUnits.Convert(l.Tiles[i].Scale * 1000f, ProfileUnit.Size, fw, fh, tw, th) / 1000f);
            }
            return l.Format();
        }

        public static InputLayout Parse(string text)
        {
            InputLayout l = new InputLayout();
            if (string.IsNullOrEmpty(text)) return l;
            string[] tiles = text.Split(';');
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i].Trim() == SplitMarker) { l.Split = true; continue; }
                string[] f = tiles[i].Trim().Split(',');
                if (f.Length < 3 || !ValidKey(f[0].Trim())) continue;
                float x, y;
                if (!Num(f[1], out x) || !Num(f[2], out y)) continue;
                string act = f.Length > 5 ? f[5].Trim() : "";
                InputTile t = l.Add(f[0].Trim(), act, Clamp(x), Clamp(y));
                if (t == null) continue;
                float s;
                if (f.Length > 3 && Num(f[3], out s)) t.Scale = ClampScale(s);
                if (f.Length > 4) t.Shown = f[4].Trim() != "0";
            }
            return l;
        }

        private static float Clamp(float v)
        {
            return v < 0f ? 0f : v > 20000f ? 20000f : v;
        }

        private static bool Num(string s, out float v)
        {
            return float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }

        public string Format()
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < Tiles.Count; i++)
            {
                InputTile t = Tiles[i];
                if (i > 0) sb.Append(';');
                sb.Append(t.Key).Append(',')
                  .Append(Math.Round(t.X).ToString("0", CultureInfo.InvariantCulture)).Append(',')
                  .Append(Math.Round(t.Y).ToString("0", CultureInfo.InvariantCulture)).Append(',')
                  .Append(Math.Round(t.Scale, 2).ToString("0.##", CultureInfo.InvariantCulture)).Append(',')
                  .Append(t.Shown ? '1' : '0');
                if (t.Act.Length > 0) sb.Append(',').Append(t.Act);
            }
            if (Split) sb.Append(Tiles.Count > 0 ? ";" : "").Append(SplitMarker);
            return sb.ToString();
        }
    }
}
