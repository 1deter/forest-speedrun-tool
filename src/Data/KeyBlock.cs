using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForestOverlay.Data
{
    /// Where a key sits on a standard ANSI keyboard, in key units: `X` from
    /// the left edge of the main block, `Row` 0 (numbers) to 4 (space), `W` its width.
    public struct KeySpot
    {
        public string Key;
        public float X, W;
        public int Row;

        public KeySpot(string key, float x, int row, float w)
        {
            Key = key; X = x; Row = row; W = w;
        }
    }

    // ------------------------------------------------------------------
    // The keyboard the input overlay's block is shaped like (T-0746; mock
    // docs/mocks/T-0712-edithud.html rev 3b): every key the runner can add,
    // where it sits on an ANSI keyboard - the Q row starts at 1.5, the A row
    // at 1.75, Shift at 0 and 2.25 wide, the space row below. The bottom row
    // is the compact one the mock draws (Ctrl, Alt, a 3.5 wide Space, Alt,
    // Ctrl) so a few keys make a block of a few keys. Keys are Unity
    // KeyCode names. Pure; linked into the tests.
    // ------------------------------------------------------------------
    public static class KeyboardGrid
    {
        public const int Rows = 5;

        private static readonly KeySpot[] Spots = Build();

        private static KeySpot[] Build()
        {
            List<KeySpot> l = new List<KeySpot>();
            l.Add(new KeySpot("BackQuote", 0f, 0, 1f));
            string digits = "1234567890";
            for (int i = 0; i < digits.Length; i++) l.Add(new KeySpot("Alpha" + digits[i], 1f + i, 0, 1f));
            l.Add(new KeySpot("Minus", 11f, 0, 1f));
            l.Add(new KeySpot("Equals", 12f, 0, 1f));
            l.Add(new KeySpot("Backspace", 13f, 0, 2f));

            l.Add(new KeySpot("Tab", 0f, 1, 1.5f));
            Letters(l, "QWERTYUIOP", 1.5f, 1);
            l.Add(new KeySpot("LeftBracket", 11.5f, 1, 1f));
            l.Add(new KeySpot("RightBracket", 12.5f, 1, 1f));
            l.Add(new KeySpot("Backslash", 13.5f, 1, 1.5f));

            l.Add(new KeySpot("CapsLock", 0f, 2, 1.75f));
            Letters(l, "ASDFGHJKL", 1.75f, 2);
            l.Add(new KeySpot("Semicolon", 10.75f, 2, 1f));
            l.Add(new KeySpot("Quote", 11.75f, 2, 1f));
            l.Add(new KeySpot("Return", 12.75f, 2, 2.25f));

            l.Add(new KeySpot("LeftShift", 0f, 3, 2.25f));
            Letters(l, "ZXCVBNM", 2.25f, 3);
            l.Add(new KeySpot("Comma", 9.25f, 3, 1f));
            l.Add(new KeySpot("Period", 10.25f, 3, 1f));
            l.Add(new KeySpot("Slash", 11.25f, 3, 1f));
            l.Add(new KeySpot("RightShift", 12.25f, 3, 2.75f));

            l.Add(new KeySpot("LeftControl", 0f, 4, 1.25f));
            l.Add(new KeySpot("LeftAlt", 1.25f, 4, 1.25f));
            l.Add(new KeySpot("Space", 2.5f, 4, 3.5f));
            l.Add(new KeySpot("RightAlt", 6f, 4, 1.25f));
            l.Add(new KeySpot("RightControl", 7.25f, 4, 1.25f));

            // The arrows sit apart from the main block, as on a keyboard.
            l.Add(new KeySpot("UpArrow", 16.5f, 3, 1f));
            l.Add(new KeySpot("LeftArrow", 15.5f, 4, 1f));
            l.Add(new KeySpot("DownArrow", 16.5f, 4, 1f));
            l.Add(new KeySpot("RightArrow", 17.5f, 4, 1f));
            return l.ToArray();
        }

        private static void Letters(List<KeySpot> l, string letters, float x, int row)
        {
            for (int i = 0; i < letters.Length; i++) l.Add(new KeySpot(letters[i].ToString(), x + i, row, 1f));
        }

        public static int Count { get { return Spots.Length; } }

        public static bool Find(string key, out KeySpot spot)
        {
            for (int i = 0; i < Spots.Length; i++)
                if (string.Equals(Spots[i].Key, key, StringComparison.Ordinal)) { spot = Spots[i]; return true; }
            spot = new KeySpot();
            return false;
        }

        public static bool Has(string key)
        {
            KeySpot s;
            return Find(key, out s);
        }

        /// The words on a key: capitals, short.
        public static string LabelFor(string key)
        {
            switch (key)
            {
                case "LeftShift": case "RightShift": return "SHIFT";
                case "LeftControl": case "RightControl": return "CTRL";
                case "LeftAlt": case "RightAlt": return "ALT";
                case "Space": return "SPACE";
                case "Return": return "ENTER";
                case "Backspace": return "BKSP";
                case "CapsLock": return "CAPS";
                case "Tab": return "TAB";
                case "UpArrow": return "UP";
                case "DownArrow": return "DOWN";
                case "LeftArrow": return "LEFT";
                case "RightArrow": return "RIGHT";
                case "BackQuote": return "`";
                case "Minus": return "-";
                case "Equals": return "=";
                case "LeftBracket": return "[";
                case "RightBracket": return "]";
                case "Backslash": return "\\";
                case "Semicolon": return ";";
                case "Quote": return "'";
                case "Comma": return ",";
                case "Period": return ".";
                case "Slash": return "/";
                case "Mouse0": return "M1";
                case "Mouse1": return "M2";
                case "Mouse2": return "M3";
            }
            if (key.Length == 6 && key.StartsWith("Alpha", StringComparison.Ordinal)) return key.Substring(5);
            return key.ToUpperInvariant();
        }
    }

    /// One drawn key of the block, in key units from the block's top left.
    public sealed class BlockCell
    {
        /// The KeyCode name read for it (the mouse tiles: Mouse0, Mouse2, Mouse1).
        public string Key = "";
        public float X, Y, W, H;
        public bool Mouse;
    }

    // ------------------------------------------------------------------
    // The input overlay's block (T-0746): the runner's keys at their keyboard
    // places, normalised to the keys present (the empty rows and columns
    // around them go), then the mouse as M1 / M3 / M2 square tiles of the
    // keys' size stacked flush against the right of the keys - no dead space.
    // Pure; linked into the tests.
    // ------------------------------------------------------------------
    public sealed class KeyBlock
    {
        /// The keys' pitch in reference pixels at size 100 %, and the gap between two keys.
        public const float Pitch = 48f, Gap = 4f;
        public const float MinPitch = 24f, MaxPitch = 96f;
        public const int MouseTiles = 3;

        public readonly List<BlockCell> Cells = new List<BlockCell>();
        /// The block's size in key units.
        public float Width, Height;

        /// The mouse tiles from the top: M1, M3 (the wheel's button), M2.
        public static readonly string[] MouseKeys = { "Mouse0", "Mouse2", "Mouse1" };

        public static KeyBlock Build(IList<string> keys, bool mouse)
        {
            KeyBlock b = new KeyBlock();
            float minX = float.MaxValue;
            int minRow = int.MaxValue;
            List<KeySpot> spots = new List<KeySpot>();
            if (keys != null)
                for (int i = 0; i < keys.Count; i++)
                {
                    KeySpot s;
                    if (!KeyboardGrid.Find(keys[i], out s)) continue;
                    bool dup = false;
                    for (int k = 0; k < spots.Count; k++) if (spots[k].Key == s.Key) dup = true;
                    if (dup) continue;
                    spots.Add(s);
                    if (s.X < minX) minX = s.X;
                    if (s.Row < minRow) minRow = s.Row;
                }
            float right = 0f, rightTop = 0f;
            int maxRow = -1;
            bool anyTop = false;
            for (int i = 0; i < spots.Count; i++)
            {
                KeySpot s = spots[i];
                BlockCell c = new BlockCell();
                c.Key = s.Key;
                c.X = s.X - minX;
                c.Y = s.Row - minRow;
                c.W = s.W;
                c.H = 1f;
                b.Cells.Add(c);
                if (c.X + c.W > right) right = c.X + c.W;
                if (c.Y < MouseTiles && c.X + c.W > rightTop) { rightTop = c.X + c.W; anyTop = true; }
                if (c.Y > maxRow) maxRow = (int)c.Y;
            }
            b.Width = right;
            b.Height = maxRow + 1;
            if (mouse)
            {
                // Flush against the keys of the rows the mouse stands in; none there: against all.
                float mx = anyTop ? rightTop : right;
                for (int j = 0; j < MouseTiles; j++)
                {
                    BlockCell c = new BlockCell();
                    c.Key = MouseKeys[j];
                    c.X = mx;
                    c.Y = j;
                    c.W = 1f;
                    c.H = 1f;
                    c.Mouse = true;
                    b.Cells.Add(c);
                }
                if (mx + 1f > b.Width) b.Width = mx + 1f;
                if (b.Height < MouseTiles) b.Height = MouseTiles;
            }
            return b;
        }

        public bool IsEmpty { get { return Cells.Count == 0; } }

        /// A cell's rectangle inside a block drawn at `pitch` pixels a key unit:
        /// the gap sits between keys, none outside.
        public static void CellRect(BlockCell c, float pitch, float gap, out float x, out float y, out float w, out float h)
        {
            x = c.X * pitch;
            y = c.Y * pitch;
            w = c.W * pitch - gap;
            h = c.H * pitch - gap;
        }

        /// The remove mark of a key tile in Edit HUD (T-0841, forest-ux I-0253): a square at the
        /// tile's top-right corner, inside it sideways and raised by `lift` (the gap above the tile,
        /// so it never reaches another tile), so a short tile's label stays clear (T-0847); about
        /// a third of the short side, never under `minSide`, never larger than the tile.
        public static void CrossRect(float x, float y, float w, float h, float minSide, float lift,
                                     out float cx, out float cy, out float side)
        {
            float shortSide = w < h ? w : h;
            side = shortSide * 0.35f;
            if (side < minSide) side = minSide;
            if (side > shortSide) side = shortSide;
            if (lift < 0f) lift = 0f;
            if (lift > side * 0.5f) lift = side * 0.5f;
            cx = x + w - side;
            cy = y - lift;
        }

        /// How solid a key is drawn. A pressed key has its colour's own opacity, apart from the
        /// Opacity row (author, 2026-12-16; T-1106: at 80 its text fell under 4.5:1 on Red and
        /// Blue); no picker sets it yet (I-0172), so it is the colour as it is.
        public static float Alpha(bool down, float opacity) { return down ? 1f : opacity; }

        /// Where a key tile's label (and its action name under it) go: the tile's height below
        /// `top` (the remove mark's part on the tile while Edit HUD's Inputs page is open, else
        /// 0), the label in the upper 62 %, the name from 55 % for 40 % (T-0847: the mark never
        /// sits over the words).
        public static void LabelBands(float y, float h, float top, bool names,
                                      out float labelY, out float labelH, out float nameY, out float nameH)
        {
            if (top < 0f) top = 0f;
            if (top > h * 0.5f) top = h * 0.5f;
            float room = h - top;
            labelY = y + top;
            labelH = names ? room * 0.62f : room;
            nameY = y + top + room * 0.55f;
            nameH = names ? room * 0.4f : 0f;
        }

        /// The block's width at this pitch, the gap in step with it.
        public float WidthAt(float pitch) { return PixelWidth(pitch, Gap * pitch / Pitch); }

        /// The block's pixel size at `pitch` (the last gap is not drawn).
        public float PixelWidth(float pitch, float gap) { return Width * pitch - gap; }
        public float PixelHeight(float pitch, float gap) { return Height * pitch - gap; }

        public static float ClampPitch(float p)
        {
            if (float.IsNaN(p)) return Pitch;
            return p < MinPitch ? MinPitch : p > MaxPitch ? MaxPitch : p;
        }

        /// Where the block goes while it was never placed: bottom centre, clear
        /// of the game's messages at the bottom left (T-0325).
        public static void DefaultOrigin(float vw, float vh, float w, float h, out float x, out float y)
        {
            x = Math.Max(0f, (vw - w) * 0.5f);
            y = Math.Max(0f, vh - h - Math.Max(16f, vh * 0.03f));
        }

        /// The block's top in a replay (T-1601): its own, or as high as it must go to end
        /// `clear` above the screen's bottom edge (the room of the replay's bar and key row).
        public static float LiftedY(float y, float h, float vh, float clear)
        {
            return Math.Min(y, vh - clear - h);
        }

        /// The new key pitch from dragging an edge or a corner of the block's
        /// frame (EditRows.FrameEdges: 1 right, 4 left, 2 bottom, 8 top): the
        /// block grows by the same ratio on both sides, a corner follows the
        /// axis moved further. `dx` / `dy` are the mouse's move since the grab.
        public static float PitchFromEdges(float startPitch, float startW, float startH, int edges, float dx, float dy)
        {
            float fx = 1f, fy = 1f;
            bool hx = (edges & 5) != 0, hy = (edges & 10) != 0;
            if (hx && startW > 1f) fx = ((edges & 1) != 0 ? startW + dx : startW - dx) / startW;
            if (hy && startH > 1f) fy = ((edges & 2) != 0 ? startH + dy : startH - dy) / startH;
            float f = !hy ? fx : !hx ? fy : (Math.Abs(fx - 1f) >= Math.Abs(fy - 1f) ? fx : fy);
            float p = ClampPitch(startPitch * f);
            return (float)Math.Round(p);
        }
    }

    // ------------------------------------------------------------------
    // The runner's key list (T-0746): one line in `[Inputs] Keys`, key names
    // separated by ',' ("W,A,S,D,LeftShift"). "" = never set (the first run
    // takes the keys of the old layout or the defaults), "-" = set and empty.
    // Only keys the keyboard grid knows are kept; order is the order added.
    // Pure; linked into the tests.
    // ------------------------------------------------------------------
    public static class InputKeyList
    {
        public const int MaxKeys = 100;
        public const string EmptyMark = "-";

        /// The key names in `text` that have a place on the keyboard, once each.
        public static List<string> Parse(string text)
        {
            List<string> l = new List<string>();
            if (string.IsNullOrEmpty(text)) return l;
            string[] f = text.Split(',');
            for (int i = 0; i < f.Length && l.Count < MaxKeys; i++)
            {
                string k = f[i].Trim();
                if (KeyboardGrid.Has(k) && !l.Contains(k)) l.Add(k);
            }
            return l;
        }

        public static bool IsUnset(string text)
        {
            return text == null || text.Trim().Length == 0;
        }

        public static string Format(IList<string> keys)
        {
            if (keys == null || keys.Count == 0) return EmptyMark;
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < keys.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(keys[i]);
            }
            return sb.ToString();
        }

        /// Adds `key`: 0 added, 1 already there, 2 no place on the keyboard, 3 the list is full.
        public static int Add(List<string> keys, string key)
        {
            if (!KeyboardGrid.Has(key)) return 2;
            if (keys.Contains(key)) return 1;
            if (keys.Count >= MaxKeys) return 3;
            keys.Add(key);
            return 0;
        }

        public static bool Remove(List<string> keys, string key)
        {
            return keys.Remove(key);
        }

        /// The keys of an old layout (the tiles of a key's own, not a per-action
        /// tile) that have a keyboard place, in the layout's order.
        public static List<string> FromLayout(InputLayout layout)
        {
            List<string> l = new List<string>();
            if (layout == null) return l;
            for (int i = 0; i < layout.Tiles.Count; i++)
            {
                InputTile t = layout.Tiles[i];
                if (t.Act.Length > 0 || !KeyboardGrid.Has(t.Key) || l.Contains(t.Key)) continue;
                l.Add(t.Key);
            }
            return l;
        }

        /// An old layout with an M1 or M2 tile shown: the mouse buttons stay on.
        public static bool LayoutHadMouse(InputLayout layout)
        {
            if (layout == null) return false;
            for (int i = 0; i < layout.Tiles.Count; i++)
            {
                InputTile t = layout.Tiles[i];
                if (t.Shown && t.Act.Length == 0 && (t.Key == "Mouse0" || t.Key == "Mouse1")) return true;
            }
            return false;
        }

        /// Where the old layout's top left was (the block starts there); false when it had no tile.
        public static bool LayoutOrigin(InputLayout layout, out float x, out float y)
        {
            x = 0f; y = 0f;
            bool any = false;
            if (layout == null) return false;
            for (int i = 0; i < layout.Tiles.Count; i++)
            {
                InputTile t = layout.Tiles[i];
                if (t.Act.Length > 0 || !(KeyboardGrid.Has(t.Key) || t.Key == InputLayout.MouseKey || t.Key.StartsWith("Mouse", StringComparison.Ordinal))) continue;
                if (!any || t.X < x) x = t.X;
                if (!any || t.Y < y) y = t.Y;
                any = true;
            }
            return any;
        }

        /// True when DEFAULT KEYS would change something (I-0100): other keys (their order aside), or the mouse off.
        public static bool DiffersFrom(IList<string> keys, IList<string> defaults, bool mouse)
        {
            if (!mouse || keys.Count != defaults.Count) return true;
            for (int i = 0; i < defaults.Count; i++) if (!keys.Contains(defaults[i])) return true;
            return false;
        }

        /// A key the block has no place for (I-0103). `code`: the KeyCode's name.
        public static string CannotShow(string code)
        {
            return KeyNames.Runner(code) + " cannot be shown: the block has the main keys, the arrows and the mouse.";
        }

        /// The game's own keys for moving, jumping, sprinting and crouching,
        /// from its shipped default bindings; the usual four when the table is
        /// not read yet. The mouse is the Mouse buttons tick, not a key here.
        public static List<string> Defaults(InputActionTable table)
        {
            List<string> l = new List<string>();
            if (table != null)
            {
                for (int i = 0; i < DefaultActions.Length; i++)
                    table.KeysOf(DefaultActions[i], l);
                for (int i = l.Count - 1; i >= 0; i--)
                    if (!KeyboardGrid.Has(l[i])) l.RemoveAt(i);
            }
            if (l.Count == 0)
                for (int i = 0; i < Fallback.Length; i++) l.Add(Fallback[i]);
            return l;
        }

        /// What Tick keeps up while the overlay is off (T-0837): the key list is read and ADD KEY
        /// listens when its Edit HUD page is open, so an off overlay's KEYS rows can be tuned; the
        /// keys are sampled only while it is on or a replay asks for it.
        public static bool PageNeedsKeys(bool on, bool replayAsks, bool pageOpen)
        {
            return !on && !replayAsks && pageOpen;
        }

        public static readonly string[] DefaultActions = { "Vertical", "Horizontal", "Jump", "Run", "Crouch" };
        public static readonly string[] Fallback = { "W", "A", "S", "D", "LeftShift", "Space", "LeftControl" };
    }
}
