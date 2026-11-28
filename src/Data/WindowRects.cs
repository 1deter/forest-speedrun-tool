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
        private WinRect _normal, _edit, _ask;
        private bool _editPlaced, _askPlaced;
        private WindowMode _now = WindowMode.Normal;

        public WindowMode Now { get { return _now; } }

        public static WindowMode Pick(bool editing, bool asking)
        {
            return editing ? WindowMode.Edit : asking ? WindowMode.Ask : WindowMode.Normal;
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

        /// The question's rectangle for a new size, where the runner left it.
        public static WinRect Resized(WinRect r, float w, float h)
        {
            return new WinRect(r.X, r.Y, w, h);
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
