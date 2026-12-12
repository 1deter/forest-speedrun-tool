using System;
using System.Reflection;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Where the game draws its build number on the title screen, in screen
    // pixels, so the overlay's version line can sit beside it (T-0604;
    // docs/game-notes.md *The title screen's build number*; IL + bridge,
    // 2026-12-12).
    //
    // WHAT IT IS: two NGUI labels under the title's always-shown panel
    //   TitleSceneMain/TitleScreen/Early Access Blurb/Label - Build ID
    //     UILabel "BUILD ID:" (translated), pivot BottomRight
    //     /Label - Build ID
    //       UILabel "20229486" + TheForest.UI.SteamBuildIdLabel (its Start
    //       coroutine writes SteamManager.BuildId into _label), pivot
    //       BottomLeft, 18 units right of the caption
    // Montserrat-Regular 10, grey 0.5, alignment Automatic (the text sits at
    // the pivot), anchored to the title's UIRoot bottom right. The UI camera
    // is a PERSPECTIVE camera (fov 60, 790 units back): about 912 units are
    // visible top to bottom at every resolution, so a unit is
    // Screen.height / 912 pixels and the labels' place depends on the
    // aspect. Nothing is computed from that here: the printed text's corners
    // (pivot + printedSize, in the label's own space) go through the label's
    // camera every frame, so a resolution change, a tween or a game update
    // that moves them is followed.
    //
    // The labels are destroyed with the title menu as a load begins (within
    // 2 s of the slot pick), so there is no build number - and no version
    // line - on the loading screen.
    //
    // Found by the marker type (one FindObjectOfType, retried twice a second
    // while the title has none); read once a frame with garbage-free getters.
    // Missing members (a game update) = never found, said by Status.
    // ------------------------------------------------------------------
    public static class TitleBuildLabel
    {
        /// The game's build line on screen: its printed text in GUI pixels
        /// (top-left origin), its colour (alpha included) and font.
        public struct Line
        {
            public float Left, Right, Top, Bottom;
            public Color Colour;
            public Font Font;
        }

        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const float FindEvery = 0.5f;

        private static bool _resolved;
        private static Type _markerType, _labelType;
        private static FieldInfo _markerLabel;
        private static Func<object, Vector2> _printed, _pivot;
        private static Func<object, bool> _visible;
        private static Func<object, Color> _colour;
        private static Func<object, float> _alpha;
        private static Func<object, object> _camera, _font;

        private static Component _number, _caption;
        private static Font _labelFont;
        private static float _nextFind;
        private static int _frame = -1;
        private static bool _has;
        private static Line _line;

        /// What was found: "SteamBuildIdLabel + UILabel", or what is missing.
        public static string Status { get; private set; }

        /// The build line as drawn this frame. False away from the title
        /// screen, while its labels are hidden or gone (a load began), or
        /// when the game's types were not found.
        public static bool Read(out Line line)
        {
            int f = Time.frameCount;
            if (f != _frame)
            {
                _frame = f;
                _has = false;
                try { _has = ReadNow(out _line); }
                catch (Exception) { _has = false; }
            }
            line = _line;
            return _has;
        }

        private static bool ReadNow(out Line line)
        {
            line = default(Line);
            if (!PlayerRef.AtTitleScreen) { _number = null; _caption = null; return false; }
            if (!_resolved) Resolve();
            if (_markerType == null) return false;
            if (_number == null)
            {
                if (Time.unscaledTime < _nextFind) return false;
                _nextFind = Time.unscaledTime + FindEvery;
                Find();
                if (_number == null) return false;
            }
            if (!Shown(_number)) return false;
            bool caption = _caption != null && Shown(_caption);
            Component first = caption ? _caption : _number;
            Camera cam = _camera(first) as Camera;
            if (cam == null) return false;

            float l, r, t, b;
            Corners(_number, cam, out l, out r, out t, out b);
            if (caption)
            {
                float cl, cr, ct, cb;
                Corners(_caption, cam, out cl, out cr, out ct, out cb);
                l = Mathf.Min(l, cl); r = Mathf.Max(r, cr); t = Mathf.Min(t, ct); b = Mathf.Max(b, cb);
            }
            if (r - l < 1f || b - t < 1f) return false;
            Color c = _colour(first);
            c.a *= _alpha(first);
            line.Left = l; line.Right = r; line.Top = t; line.Bottom = b;
            line.Colour = c;
            line.Font = _labelFont;
            return c.a > 0.01f;
        }

        private static bool Shown(Component label)
        {
            return label.gameObject.activeInHierarchy && _visible(label);
        }

        // The printed text's corners: with alignment Automatic the text sits
        // at the widget's pivot, so in the label's own space it spans
        // -pivot * size .. (1 - pivot) * size whatever the widget's width.
        private static void Corners(Component label, Camera cam, out float left, out float right, out float top, out float bottom)
        {
            Vector2 size = _printed(label);
            Vector2 p = _pivot(label);
            Transform tr = label.transform;
            Vector3 a = cam.WorldToScreenPoint(tr.TransformPoint(new Vector3(-p.x * size.x, -p.y * size.y, 0f)));
            Vector3 c = cam.WorldToScreenPoint(tr.TransformPoint(new Vector3((1f - p.x) * size.x, (1f - p.y) * size.y, 0f)));
            left = a.x; right = c.x;
            bottom = Screen.height - a.y; top = Screen.height - c.y;
        }

        private static void Find()
        {
            _number = null; _caption = null; _labelFont = null;
            Component marker = UnityEngine.Object.FindObjectOfType(_markerType) as Component;
            if (marker == null) return;
            Component number = _markerLabel != null ? _markerLabel.GetValue(marker) as Component : null;
            if (number == null) number = marker.GetComponent(_labelType);
            if (number == null) return;
            _number = number;
            Transform parent = number.transform.parent;
            _caption = parent != null ? parent.GetComponent(_labelType) : null;
            _labelFont = _font != null ? _font(number) as Font : null;
        }

        /// Binds the game's members now and returns Status.
        public static string Resolve()
        {
            if (_resolved) return Status;
            _resolved = true;
            string missing = "";
            Type marker = GameBridge.FindGameType("TheForest.UI.SteamBuildIdLabel");
            Type label = GameBridge.FindGameType("UILabel");
            if (marker == null) missing += " SteamBuildIdLabel";
            if (label == null) missing += " UILabel";
            if (label != null)
            {
                _printed = FastField.InstanceProperty<Vector2>(Property(label, "printedSize", typeof(Vector2)));
                _pivot = FastField.InstanceProperty<Vector2>(Property(label, "pivotOffset", typeof(Vector2)));
                _visible = FastField.InstanceProperty<bool>(Property(label, "isVisible", typeof(bool)));
                _colour = FastField.InstanceProperty<Color>(Property(label, "color", typeof(Color)));
                _camera = FastField.InstanceProperty<object>(Property(label, "anchorCamera", typeof(Camera)));
                _font = FastField.InstanceProperty<object>(Property(label, "trueTypeFont", typeof(Font)));
                FieldInfo alpha = label.GetField("finalAlpha", Any);
                if (alpha != null && alpha.FieldType == typeof(float)) _alpha = FastField.Instance<float>(alpha);
                if (_printed == null) missing += " UILabel.printedSize";
                if (_pivot == null) missing += " UIWidget.pivotOffset";
                if (_visible == null) missing += " UIWidget.isVisible";
                if (_colour == null) missing += " UIWidget.color";
                if (_camera == null) missing += " UIRect.anchorCamera";
                if (_alpha == null) missing += " UIRect.finalAlpha";
            }
            if (missing.Length == 0)
            {
                _markerType = marker;
                _labelType = label;
                _markerLabel = marker.GetField("_label", Any);
            }
            Status = missing.Length == 0 ? "SteamBuildIdLabel + UILabel" : "missing:" + missing;
            return Status;
        }

        // Inherited members included (isVisible is UIWidget's, anchorCamera UIRect's).
        private static PropertyInfo Property(Type t, string name, Type type)
        {
            try
            {
                PropertyInfo p = t.GetProperty(name, Any);
                return p != null && p.PropertyType == type ? p : null;
            }
            catch (AmbiguousMatchException) { return null; }
        }
    }
}
