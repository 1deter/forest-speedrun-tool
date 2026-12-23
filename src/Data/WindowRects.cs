namespace ForestOverlay.Data
{
    /// A window rectangle in window units (no Unity type, so it is testable).
    public struct WinRect
    {
        public float X, Y, W, H;
        public WinRect(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; }
    }

    public enum WindowMode { Normal, Edit, Ask }

    /// The F2 window has three looks (T-0498): its normal size, the narrow
    /// HUD-edit panel and the small one-time question. Each keeps its own
    /// rectangle, so the order the looks come and go in cannot lose one:
    /// editing wins over the question, the question over the normal window.
    public sealed class WindowRects
    {
        /// The space left around the normal window on every side (window units).
        public const float FitMargin = 24f;

        /// The normal window sizes itself to the screen like the game's own
        /// menus (author, 2026-12-11, T-0545 slice 2), in window units;
        /// never smaller than a usable minimum.
        public static WinRect Fit(float screenW, float screenH)
        {
            float w = screenW - FitMargin * 2f, h = screenH - FitMargin * 2f;
            if (w < 320f) w = 320f;
            if (h < 240f) h = 240f;
            return new WinRect(FitMargin, FitMargin, w, h);
        }

        /// The Runs tab's body width from which the board and the picked run
        /// sit side by side; narrower, the picked run goes under the board.
        public const float SideBySideMin = 1000f;

        public static bool SideBySide(float bodyWidth) { return bodyWidth >= SideBySideMin; }

        private WinRect _normal, _edit, _ask;
        private bool _editPlaced, _askPlaced;
        private WindowMode _now = WindowMode.Normal;

        public WindowMode Now { get { return _now; } }

        public static WindowMode Pick(bool editing, bool asking)
        {
            return editing ? WindowMode.Edit : asking ? WindowMode.Ask : WindowMode.Normal;
        }

        /// The black backing over the game while the overlay is open from the
        /// pause menu: never in Edit HUD, whose point is the game as it looks
        /// in play (T-0805, mock T-0712-edithud).
        public static bool Backing(bool overPause, WindowMode look)
        {
            return overPause && look != WindowMode.Edit;
        }

        /// True when the look changed: `rect` (the window as it is now, drag
        /// included) is kept for the look being left and `next` is the one
        /// being entered. Whether that one still needs placing: NeedsPlacing.
        public bool Switch(WindowMode to, WinRect rect, out WinRect next)
        {
            if (to == _now) { next = rect; return false; }
            Store(_now, rect);
            if (_now == WindowMode.Edit) _editPlaced = false;   // the HUD column may have moved
            _now = to;
            next = Get(to);
            return true;
        }

        /// The look in use has no rectangle of its own yet.
        public bool NeedsPlacing
        {
            get { return _now == WindowMode.Edit ? !_editPlaced : _now == WindowMode.Ask && !_askPlaced; }
        }

        public void Placed()
        {
            if (_now == WindowMode.Edit) _editPlaced = true;
            else if (_now == WindowMode.Ask) _askPlaced = true;
        }

        /// The question's rectangle for its size `w` x `h`: first shown (`fresh`) or on a screen of
        /// another size, centred at `top`; else where the runner left it (its rows changed). A box
        /// placed on a wide screen sat off a narrower one (T-1049). `clearOf`: the right end of what it
        /// must not cover (the title's menu, AskBoxLayout.TitleMenuRight), 0 for nothing: centred it
        /// moves right only as far as that needs, and never off the screen (author, 2026-12-23, T-0938).
        public static WinRect Question(WinRect now, bool fresh, bool screenChanged, float screenW, float top, float w, float h, float clearOf)
        {
            if (!fresh && !screenChanged) return new WinRect(now.X, now.Y, w, h);
            float x = (screenW - w) * 0.5f;
            float last = screenW - w - AskBoxLayout.EdgeGap;
            if (clearOf > x && last > x) x = clearOf < last ? clearOf : last;
            return new WinRect(x, top, w, h);
        }

        /// The box still stands where it was put at (`x`, `y`): the runner has not dragged it (whole pixels round it by a part of a unit).
        public static bool Undragged(WinRect now, float x, float y)
        {
            return System.Math.Abs(now.X - x) < 1.5f && System.Math.Abs(now.Y - y) < 1.5f;
        }

        private void Store(WindowMode m, WinRect r)
        {
            if (m == WindowMode.Edit) _edit = r;
            else if (m == WindowMode.Ask) _ask = r;
            else _normal = r;
        }

        private WinRect Get(WindowMode m)
        {
            return m == WindowMode.Edit ? _edit : m == WindowMode.Ask ? _ask : _normal;
        }
    }
}
