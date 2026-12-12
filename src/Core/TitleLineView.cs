using BepInEx.Logging;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The version line on the title screen (T-0604): the HUD is hidden
    // there, and "FOREST OVERLAY V0.24.n" sits beside the game's build
    // number at the bottom right, in the game's own font, colour and size
    // (Data/TitleLine places it, Game/TitleBuildLabel says where the build
    // number is). Drawn in screen pixels, outside the HUD's scale. It goes
    // with the build number: hidden, faded or gone (a load began), so is
    // the line.
    // ------------------------------------------------------------------
    public sealed class TitleLineView
    {
        private const float SayMissingAfter = 5f;

        private readonly ManualLogSource _log;
        private readonly GUIContent _text;
        private GUIStyle _style;
        private Vector2 _size;
        private float _descent;
        private float _missingSince = -1f;
        private bool _said;

        /// Where the line was drawn last (screen pixels) and at what size:
        /// for a check over the bridge.
        public Rect Last;
        public Rect LastBuild;
        public int LastFontPx;

        public TitleLineView(ManualLogSource log, string version)
        {
            _log = log;
            _text = new GUIContent(TitleLine.Text(version));
        }

        public void Draw()
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            TitleBuildLabel.Line build;
            if (!TitleBuildLabel.Read(out build)) { Missing(); return; }
            _missingSince = -1f;

            int px = TitleLine.FontPx(build.Bottom - build.Top);
            Font font = build.Font != null ? build.Font : UiFont.Font;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label);
                _style.padding = new RectOffset(0, 0, 0, 0);
                _style.margin = new RectOffset(0, 0, 0, 0);
                _style.wordWrap = false;
                _style.richText = false;
                _style.alignment = TextAnchor.UpperLeft;
                _style.clipping = TextClipping.Overflow;
                _style.fontStyle = FontStyle.Normal;
            }
            if (_style.fontSize != px || !ReferenceEquals(_style.font, font))
            {
                _style.font = font;
                _style.fontSize = px;
                _size = _style.CalcSize(_text);
                // The base line sits `ascent` under the box's top.
                Font used = font != null ? font : GUI.skin.font;
                float ascent = used != null && used.fontSize > 0 ? used.ascent * (float)px / used.fontSize : px;
                _descent = Mathf.Max(0f, _size.y - ascent);
            }
            if (_style.normal.textColor != build.Colour) _style.normal.textColor = build.Colour;

            TitleLine.Spot spot = TitleLine.Place(build.Left, build.Right, build.Top, build.Bottom, _size.x, _size.y, _descent, px);
            Rect r = new Rect(spot.X, spot.Y, _size.x, _size.y);
            WinPx.Label(r, _text, _style);
            Last = r;
            LastBuild = Rect.MinMaxRect(build.Left, build.Top, build.Right, build.Bottom);
            LastFontPx = px;
            if (!_said)
            {
                _said = true;
                _log.LogInfo("TitleLine: beside the game's build number (" + px + " px at " + Screen.width + "x" + Screen.height +
                             (spot.Above ? ", above it: no room to its left)" : ")"));
            }
        }

        // No build number to sit beside: said once, when the title screen has
        // been up a while without one (a game update; a load is not it - the
        // menu is gone then and the line with it).
        private void Missing()
        {
            if (_said || !PlayerRef.AtTitleScreen) { _missingSince = -1f; return; }
            if (_missingSince < 0f) { _missingSince = Time.unscaledTime; return; }
            if (Time.unscaledTime - _missingSince < SayMissingAfter) return;
            _said = true;
            _log.LogWarning("TitleLine: the game's build number was not found (" + TitleBuildLabel.Resolve() +
                            ") - no version line on the title screen");
        }
    }
}
