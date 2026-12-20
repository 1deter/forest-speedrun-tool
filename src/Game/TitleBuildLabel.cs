using System;
using System.Reflection;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The overlay's version line on the title screen, drawn by the game's
    // own menu: a copy of the game's "BUILD ID:" label with the overlay's
    // text, to its left (T-0604; docs/game-notes.md *The title screen's
    // build number*; IL + bridge, 2026-12-12).
    //
    // WHY A COPY: the build number is NGUI text seen through the title's
    // perspective UI camera, so its strokes come out soft and heavy. An
    // IMGUI label in the same font, size and colour is crisp and thin
    // beside it (tried; synthetic bold did not match either). A copy of
    // the label is the same widget in the same panel and draw call: the
    // same pixels by construction, at every resolution.
    //
    // WHAT IS COPIED: the caption of the two labels under the title's
    // always-shown panel
    //   TitleSceneMain/TitleScreen/Early Access Blurb/Label - Build ID
    //     UILabel "BUILD ID:" + UiTranslationLabel, pivot BottomRight (the
    //     text ends at the widget's right side), anchored to the title's
    //     UIRoot: left / right relative 1, absolute -276 / -95
    //     /Label - Build ID
    //       UILabel "20229486" + TheForest.UI.SteamBuildIdLabel (the marker
    //       this is found by; field _label)
    // The copy (CopyName, a sibling of the caption) loses the cloned number
    // and every component but its Transform and UILabel, takes the
    // overlay's text, and has its two side anchors moved left by the
    // caption's printed width plus the gap (Data/TitleLine.Beside). NGUI
    // then keeps it there itself: the anchors update every frame, as the
    // caption's do, so a resolution change needs nothing from here. Only
    // the caption's printed width is watched (a language change).
    //
    // IT GOES WITH THE MENU: the title's menu is destroyed as a load begins
    // (within 2.5 s of the slot pick) and rebuilt on a return to the title,
    // so the copy is gone and made again with it - once per title visit;
    // a copy already under the panel is adopted, never doubled.
    //
    // Missing members or an unexpected label (a game update) = no line;
    // Status says what was not found.
    // ------------------------------------------------------------------
    public static class TitleBuildLabel
    {
        /// The copy's GameObject name, under the caption's panel.
        public const string CopyName = "Label - ForestOverlay Version";

        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const float FindEvery = 0.5f;

        private static bool _resolved;
        private static Type _markerType, _labelType;
        private static FieldInfo _markerLabel, _leftAnchor, _rightAnchor, _absolute, _target;
        private static PropertyInfo _text, _fontSize;
        private static MethodInfo _resetAnchors, _updateAnchors;
        private static Func<object, Vector2> _printed;

        private static Component _caption, _copyLabel;
        private static GameObject _copy;
        private static float _nextFind;
        private static float _placedFor = -1f;
        private static string _textSet;

        /// What was found: "SteamBuildIdLabel + UILabel", or what is missing.
        public static string Status { get; private set; }

        /// Once a frame. On the title screen: makes the version line when
        /// the game's build number is there (made = true that frame), keeps
        /// it beside the caption and shown or hidden. True while the line
        /// exists. May throw on a game it does not know: the caller turns
        /// the line off (Drop).
        public static bool Keep(string text, bool show, out bool made)
        {
            made = false;
            if (!PlayerRef.AtTitleScreen) { Forget(); return false; }
            if (!_resolved) Resolve();
            if (_markerType == null) return false;
            if (_copy == null)
            {
                Forget();
                if (Time.unscaledTime < _nextFind) return false;
                _nextFind = Time.unscaledTime + FindEvery;
                if (!Find() || !Make(text)) return false;
                made = true;
            }
            if (_caption == null) { Drop(); return false; }

            bool want = show && _caption.gameObject.activeSelf;
            if (_copy.activeSelf != want) _copy.SetActive(want);
            if (want)
            {
                // the overlay key was rebound while the title shows (T-1018): the text follows
                if (!string.Equals(text, _textSet)) { _text.SetValue(_copyLabel, text, null); _textSet = text; }
                float width = _printed(_caption).x;
                if (width != _placedFor && !Place(width)) return false;
            }
            return true;
        }

        /// Removes the line (an error, or the caption went without it).
        public static void Drop()
        {
            try { if (_copy != null) UnityEngine.Object.Destroy(_copy); }
            catch (Exception) { }
            Forget();
        }

        private static void Forget()
        {
            _copy = null; _copyLabel = null; _caption = null; _placedFor = -1f; _textSet = null;
        }

        // The caption: the label the build number hangs under.
        private static bool Find()
        {
            Component marker = UnityEngine.Object.FindObjectOfType(_markerType) as Component;
            if (marker == null) return false;
            Component number = _markerLabel != null ? _markerLabel.GetValue(marker) as Component : null;
            if (number == null) number = marker.GetComponent(_labelType);
            Transform parent = number != null ? number.transform.parent : null;
            Component caption = parent != null ? parent.GetComponent(_labelType) : null;
            if (caption == null || parent.parent == null) return Unknown("the build number's caption label");
            _caption = caption;
            return true;
        }

        private static bool Make(string text)
        {
            Transform panel = _caption.transform.parent;
            Transform old = panel.Find(CopyName);
            GameObject copy = old != null ? old.gameObject
                                          : UnityEngine.Object.Instantiate(_caption.gameObject, panel, false) as GameObject;
            if (copy == null) return Unknown("a copy of the caption");
            copy.name = CopyName;
            // The cloned number (its SteamBuildIdLabel would write the build
            // id again): off now, so the panel never draws it, gone at the
            // end of the frame.
            Transform tr = copy.transform;
            for (int i = tr.childCount - 1; i >= 0; i--)
            {
                GameObject child = tr.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
            // UiTranslationLabel would put "BUILD ID:" back on a language
            // change: only the label stays.
            Component[] all = copy.GetComponents<Component>();
            Component label = null;
            for (int i = 0; i < all.Length; i++)
            {
                Component c = all[i];
                if (c == null || c is Transform) continue;
                if (label == null && _labelType.IsInstanceOfType(c)) { label = c; continue; }
                UnityEngine.Object.Destroy(c);
            }
            if (label == null)
            {
                UnityEngine.Object.Destroy(copy);
                return Unknown("the copy's label");
            }
            _copy = copy;
            _copyLabel = label;
            _text.SetValue(label, text, null);
            _textSet = text;
            return Place(_printed(_caption).x);
        }

        // The copy's side anchors: the caption's, moved left past its text.
        private static bool Place(float captionTextWidth)
        {
            object capRight = _rightAnchor.GetValue(_caption);
            object left = _leftAnchor.GetValue(_copyLabel), right = _rightAnchor.GetValue(_copyLabel);
            if (capRight == null || left == null || right == null ||
                (_target.GetValue(left) as Transform) == null || (_target.GetValue(right) as Transform) == null)
            {
                Drop();
                return Unknown("the caption's side anchors");
            }
            TitleLine.Sides sides = TitleLine.Beside((int)_absolute.GetValue(capRight), captionTextWidth,
                                                     (int)_fontSize.GetValue(_caption, null));
            _absolute.SetValue(left, sides.Left);
            _absolute.SetValue(right, sides.Right);
            _resetAnchors.Invoke(_copyLabel, null);
            _updateAnchors.Invoke(_copyLabel, null);
            _placedFor = captionTextWidth;
            return true;
        }

        // The game is not as known: no line from now on, Status says why.
        private static bool Unknown(string what)
        {
            _markerType = null;
            Status = "missing: " + what;
            return false;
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
                _text = Property(label, "text", typeof(string));
                _fontSize = Property(label, "fontSize", typeof(int));
                _leftAnchor = label.GetField("leftAnchor", Any);
                _rightAnchor = label.GetField("rightAnchor", Any);
                Type anchor = _leftAnchor != null ? _leftAnchor.FieldType : null;
                _absolute = anchor != null ? anchor.GetField("absolute", Any) : null;
                _target = anchor != null ? anchor.GetField("target", Any) : null;
                _resetAnchors = label.GetMethod("ResetAnchors", Any, null, Type.EmptyTypes, null);
                _updateAnchors = label.GetMethod("UpdateAnchors", Any, null, Type.EmptyTypes, null);
                if (_printed == null) missing += " UILabel.printedSize";
                if (_text == null || !_text.CanWrite) missing += " UILabel.text";
                if (_fontSize == null) missing += " UILabel.fontSize";
                if (_leftAnchor == null || _rightAnchor == null || _rightAnchor.FieldType != anchor) missing += " UIRect.leftAnchor/rightAnchor";
                if (_absolute == null || _absolute.FieldType != typeof(int)) missing += " AnchorPoint.absolute";
                if (_target == null || _target.FieldType != typeof(Transform)) missing += " AnchorPoint.target";
                if (_resetAnchors == null) missing += " UIRect.ResetAnchors";
                if (_updateAnchors == null) missing += " UIRect.UpdateAnchors";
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

        // Inherited members included.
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
