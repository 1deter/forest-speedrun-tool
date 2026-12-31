using System;
using System.Collections.Generic;
using System.Reflection;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // One mouse sensitivity on the game's CONTROLS page (T-2841; author,
    // 2026-12-31: one row, a SEPARATE X AND Y tick splits it; decisions.md
    // *One mouse sensitivity, and distance per 360*). The page has no free
    // row (live, tester-2 2026-12-31, tasks/notes/mouse-sensitivity-results.md):
    //   JOINED - the X row is renamed MOUSE SENSITIVITY and the Y row stays
    //     active but shows nothing (a row switched off stores its slider
    //     only with X's next change; an active one stores at once), so the
    //     tick row is drawn in Y's place. The keys' step from X goes to the
    //     row after Y and back (with Y's row off they stuck there, live).
    //   APART - X and Y as the game has them, the tick row under them.
    // Under the tick row stand the overlay's unit row and DPI row (T-2842),
    // so every row below Y and the ALLOWED DEVICES panel move down: by the
    // extra rows while joined, by one more apart. A moved row never moves
    // back by itself (live), so Restore puts all back: the menu closing, the
    // module gone, Uninstall.
    // The module decides which and draws the tick row; this only moves and
    // hides the game's pieces and says where the tick row goes.
    // ------------------------------------------------------------------
    public static partial class OptionMenus
    {
        public const string JoinedTitle = "MOUSE SENSITIVITY";
        private const string DevicesPanel = "Panel - Devices";

        private static int _sensFor = -1;                 // Sliders.Count the pair was looked up for
        private static int _sx = -1, _sy = -1;
        private static int _sensState;                    // 0 the game's own, 1 joined, 2 apart
        private static Behaviour _yLabel;                 // Y's name label, off while joined
        private static Component _xLabel;                 // X's name label, renamed while joined
        private static Component _xLabelW, _yLabelW;      // the same as widgets with corners
        private static string _xTitle;
        private static Type _navType;
        private static FieldInfo _navUp, _navDown;
        private static Component _xNav, _afterNav;        // X's UIKeyNavigation; the one Y's onDown points at
        private static GameObject _xDown, _afterUp;       // as the game made them
        private static bool _navSet;
        private static readonly List<Transform> Moved = new List<Transform>();
        private static readonly List<Vector3> MovedFrom = new List<Vector3>();
        private static bool _sensSaid, _sensFailed;

        /// The two sensitivity rows' slider indexes; false when the menu has not both under one parent.
        public static bool SensitivityPair(out int x, out int y)
        {
            EnsureRows();
            if (_sensFor != Sliders.Count)
            {
                _sensFor = Sliders.Count;
                _sx = _sy = -1;
                for (int i = 0; i < Sliders.Count; i++)
                {
                    if (Sliders[i].Spec.Key == GameSliders.MouseX) _sx = i;
                    else if (Sliders[i].Spec.Key == GameSliders.MouseY) _sy = i;
                }
                if (_sx >= 0 && _sy >= 0 && (Sliders[_sx].Holder == null || Sliders[_sy].Holder == null || Sliders[_sx].Holder.parent != Sliders[_sy].Holder.parent)) _sx = _sy = -1;
            }
            x = _sx; y = _sy;
            return _sx >= 0 && _sy >= 0 && !_sensFailed;
        }

        /// The page as one row (joined) or as X and Y (apart), with room under them for the overlay's own rows:
        /// the tick row and `extra` more (the unit row, the DPI row; T-2842). Joined, the tick row takes Y's
        /// place, so the rows below move down by `extra`; apart, by one more. Called each draw while both rows
        /// show; does its work once per change.
        public static void LayOutSensitivity(bool joined, int extra)
        {
            int x, y;
            if (!SensitivityPair(out x, out y) || !SliderShown(x) || !SliderShown(y)) return;
            int want = joined ? 1 : 2, down = (joined ? 0 : 1) + (extra < 0 ? 0 : extra);
            try
            {
                if (_sensState != want || _sensDown != down)
                {
                    RestoreSensitivity();
                    FindSensitivityPieces(x, y);
                    if (joined) Join();
                    if (down > 0) MoveDown(x, y, down);
                    _sensState = want;
                    _sensDown = down;
                    if (!_sensSaid)
                    {
                        _sensSaid = true;
                        _log.LogInfo("OptionMenus: the CONTROLS page shows " + (joined ? "one MOUSE SENSITIVITY row (the game's X and Y set together)" : "X and Y sensitivity apart") + ", " + Moved.Count + " pieces below moved down " + down + " row(s) for the overlay's rows" + " (first of this start).");
                    }
                }
                if (joined)
                {
                    // each draw: the game may write its own title or switch the label on again
                    if (_yLabel != null && _yLabel.enabled) _yLabel.enabled = false;
                    if (_xLabel != null && _getLabel != null && _setLabel != null && _getLabel(_xLabel) != JoinedTitle) _setLabel(_xLabel, JoinedTitle);
                    HideSlider(y);
                    BoxCollider g = Sliders[y].Grip;
                    if (g != null && (g.size.x != 0f || g.size.y != 0f)) g.size = new Vector3(0f, 0f, Sliders[y].GripSize.z);
                }
            }
            catch (Exception ex)
            {
                _sensFailed = true;   // the game's own two rows from here on
                _log.LogWarning("OptionMenus: could not lay out the sensitivity rows, the game's own stay: " + ex.Message);
                try { RestoreSensitivity(); } catch (Exception) { }
            }
        }

        private static void FindSensitivityPieces(int x, int y)
        {
            Transform xl = Sliders[x].Holder.Find("Label"), yl = Sliders[y].Holder.Find("Label");
            _xLabel = xl == null || _labelType == null ? null : xl.GetComponent(_labelType);
            _yLabel = yl == null || _labelType == null ? null : yl.GetComponent(_labelType) as Behaviour;
            _xLabelW = _xLabel;
            _yLabelW = _yLabel;
            if (_navType == null)
            {
                _navType = GameBridge.FindGameType("UIKeyNavigation");
                _navUp = _navType == null ? null : _navType.GetField("onUp", Any);
                _navDown = _navType == null ? null : _navType.GetField("onDown", Any);
            }
        }

        private static void Join()
        {
            if (_xLabel != null && _getLabel != null) _xTitle = _getLabel(_xLabel);
            // the keys: X's down is whatever Y's down was, and that row's up is X
            if (_navType == null || _navUp == null || _navDown == null) return;
            Component xn = Sliders[_sx].Slider.GetComponent(_navType), yn = Sliders[_sy].Slider.GetComponent(_navType);
            if (xn == null || yn == null) return;
            GameObject after = _navDown.GetValue(yn) as GameObject;
            Component an = after == null ? null : after.GetComponent(_navType);
            if (an == null) return;
            _xNav = xn; _afterNav = an;
            _xDown = _navDown.GetValue(xn) as GameObject;
            _afterUp = _navUp.GetValue(an) as GameObject;
            _navDown.SetValue(xn, after);
            _navUp.SetValue(an, Sliders[_sx].Slider.gameObject);
            _navSet = true;
        }

        // Every row under the two rows' parent that stands below Y, and the devices panel beside it, `rows` rows down.
        private static void MoveDown(int x, int y, int rows)
        {
            Transform xl = Sliders[x].Holder.Find("Label"), yl = Sliders[y].Holder.Find("Label");
            if (xl == null || yl == null) return;
            Transform parent = Sliders[y].Holder.parent;
            // the rows all stand at one position, the offset is in their children (live): the pitch is the labels'
            float pitch = parent.InverseTransformPoint(xl.position).y - parent.InverseTransformPoint(yl.position).y;
            if (!MouseSensitivity.PitchOk(pitch)) { _log.LogWarning("OptionMenus: the sensitivity rows stand " + pitch.ToString("0.0") + " apart, not a row: nothing is moved and the tick row is left out."); return; }
            float yAt = parent.InverseTransformPoint(yl.position).y;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c == Sliders[x].Holder || c == Sliders[y].Holder || !c.name.StartsWith(GameSliders.RowPrefix, StringComparison.Ordinal)) continue;
                Transform l = c.Find("Label");
                if (l == null || parent.InverseTransformPoint(l.position).y > yAt - pitch * 0.5f) continue;
                Shift(c, pitch * rows);
            }
            Transform page = parent.parent, dev = page == null ? null : page.Find(DevicesPanel);
            if (dev != null) Shift(dev, pitch * rows * parent.localScale.y);
        }

        private static void Shift(Transform t, float down)
        {
            Moved.Add(t);
            MovedFrom.Add(t.localPosition);
            Vector3 p = t.localPosition;
            p.y -= down;
            t.localPosition = p;
        }

        /// Whether the rows below were moved as asked, so every row of the overlay's has its place.
        public static bool SensitivityMoved { get { return _sensState != 0 && (_sensDown == 0 || Moved.Count > 0); } }

        private static int _sensDown;   // rows the pieces below Y stand lower by

        /// The page as the game made it: moved rows back, Y's label on, X's title and the keys' steps as they were.
        private static void RestoreSensitivity()
        {
            for (int i = 0; i < Moved.Count; i++)
            {
                try { if (Moved[i] != null) Moved[i].localPosition = MovedFrom[i]; }
                catch (Exception) { }
            }
            Moved.Clear();
            MovedFrom.Clear();
            try
            {
                if (_sensState == 1)
                {
                    if (_yLabel != null) _yLabel.enabled = true;
                    if (_xLabel != null && _xTitle != null && _setLabel != null) _setLabel(_xLabel, _xTitle);
                    if (_navSet)
                    {
                        if (_xNav != null) _navDown.SetValue(_xNav, _xDown);
                        if (_afterNav != null) _navUp.SetValue(_afterNav, _afterUp);
                    }
                }
            }
            catch (Exception) { }
            _navSet = false;
            _xNav = _afterNav = null;
            _xDown = _afterUp = null;
            _xTitle = null;
            _yLabel = null;
            _xLabel = _xLabelW = _yLabelW = null;
            _sensState = 0;
            _sensDown = 0;
            _sensFor = -1;
        }

        /// Where the overlay's own row `n` goes (0 the tick row, then the unit row, the DPI row), IMGUI pixels:
        /// from Y's place on while joined, from the row under Y while apart; from the name labels' left to the
        /// box's right. False while it has no place (not laid out, or the rows below could not be moved for it).
        public static bool SensitivityRow(int n, out Rect row)
        {
            row = new Rect();
            int x, y;
            if (_sensState == 0 || n < 0 || !SensitivityPair(out x, out y) || !SliderShown(x) || !SliderShown(y)) return false;
            int slot = (_sensState == 1 ? 0 : 1) + n;         // rows under X's, Y's own being 0
            if (slot > 0 && (Moved.Count == 0 || slot > _sensDown)) return false;
            Rect bx, by, lx;
            if (!SliderBox(x, out bx) || !SliderBox(y, out by)) return false;
            Camera cam = Cam();
            float left = by.x;
            if (cam != null && _xLabelW != null && RectOf(cam, _xLabelW, out lx) && lx.x < by.x) left = lx.x;
            row = new Rect(left, by.y + (by.y - bx.y) * slot, by.xMax - left, by.height);
            return true;
        }

        /// Sets slider row i without a log line, whatever it shows (Y while joined follows X each draw).
        public static bool FollowSlider(int i, float value)
        {
            if (!SliderShown(i)) return false;
            try
            {
                if (Mathf.Abs(_getSlider(Sliders[i].Slider) - value) < 0.00001f) return false;
                _sliderValue.SetValue(Sliders[i].Slider, value, null);
                return true;
            }
            catch (Exception ex) { _log.LogWarning("OptionMenus: could not set " + Sliders[i].Spec.Key + ": " + ex.Message); return false; }
        }
    }
}
