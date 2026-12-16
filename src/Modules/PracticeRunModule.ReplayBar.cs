using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The replay bar (T-0369; QA 2026-10-15, from a replay viewer's
    // transport bar): while the replay camera plays, at the bottom of the
    // screen with no F2 window open; no block behind it (author, 2026-12-16,
    // docs/ui-pass.md *In-world modes carry no background blocks*): the text
    // outlined (CrispText through UiText), the timeline a dark track with a
    // thin edge, its marks and playhead a 1 px black edge, the views as
    // outlined words, the greys a step lighter, the last line 28 px (1080 p)
    // from the bottom. The replay time / duration, play or paused, the speed and the view in a line; a timeline with
    // the playhead, a tall tick at each checkpoint the watched run reached
    // and a small one at each recorded interaction; the values the runner
    // picked (Data/ReplayValues, default the site's Basic) and, for a
    // recording, the keys held (Data/KeyTrack) - T-0344; buttons to play /
    // pause, step 1 s, change the speed and the view; a key hint. The
    // mouse is free while it shows (WantsMouse; the player is held anyway):
    // a click or drag on the timeline seeks. The keys keep working, Esc /
    // the key / the Runs tab button still stop it. Drawn in DrawScreen
    // inside the scaled HUD matrix, from text cached in RefreshCameraText.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private const float BarMaxW = 760f, BarPad = 8f, BarLine = 24f, TimelineH = 24f;

        private bool _barScrub;
        private float _barH = 130f;
        private readonly GUIContent _barInfo = new GUIContent("");
        // The watched run's chosen values at the playhead (T-0386, T-0344).
        private readonly GUIContent _barStats = new GUIContent("");
        private readonly ReplayValues.Cache _valuesCache = new ReplayValues.Cache();
        // A recording's keys held at the playhead (T-0344).
        private readonly GUIContent _barKeys = new GUIContent("");
        private readonly KeyTrack.Cache _keysCache = new KeyTrack.Cache();
        // The key line names the bound keys (T-0776): rebuilt when a bind's name changes, not per frame.
        private readonly GUIContent _barHint = new GUIContent("");
        private readonly string[] _hintReplay = new string[ReplayBar.KeyCount];
        private readonly string[] _hintFly = new string[8];
        private static readonly int[] HintFlyKeys = { FlyKeys.Forward, FlyKeys.Left, FlyKeys.Back, FlyKeys.Right, FlyKeys.Down, FlyKeys.Up, FlyKeys.Look, FlyKeys.Fast };

        private void SyncBarHint()
        {
            bool changed = _barHint.text.Length == 0;
            for (int i = 0; i < ReplayBar.KeyCount; i++)
            {
                string n = _replayKeys.Name(i);
                if (!ReferenceEquals(n, _hintReplay[i])) { _hintReplay[i] = n; changed = true; }
            }
            for (int i = 0; i < HintFlyKeys.Length; i++)
            {
                string n = _replayFly.Name(HintFlyKeys[i]);
                if (!ReferenceEquals(n, _hintFly[i])) { _hintFly[i] = n; changed = true; }
            }
            if (!changed) return;
            _barHint.text = ReplayBar.Hint(_hintReplay, _hintFly);
            _cameraHelp.text = ReplayBar.Help(_hintReplay, _hintFly);   // the Runs tab's help names the same keys
        }

        private string PauseKeyName()
        {
            string n = _replayKeys.Name(ReplayBar.Pause);
            return n.Length == 0 ? "-" : n;
        }

        private static readonly Color BarTrack = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Color BarEdge = new Color(1f, 1f, 1f, 0.35f);
        private static readonly Color BarPlayed = new Color(0.35f, 0.75f, 1f, 0.9f);
        private static readonly Color BarCheckpoint = new Color(1f, 0.85f, 0.3f, 1f);
        private static readonly Color BarEvent = new Color(1f, 1f, 1f, 0.65f);

        // The key line's grey, a step lighter than UiText.Dim's (bare over the world);
        // rebuilt on a palette switch only.
        private GUIStyle _barDim;
        private object _barDimFor;

        private GUIStyle BarDim()
        {
            if (_barDim != null && ReferenceEquals(_barDimFor, UiKit.Palette)) return _barDim;
            _barDimFor = UiKit.Palette;
            _barDim = UiKit.Style(UiText.Dim);
            _barDim.normal.textColor = Color.Lerp(UiKit.SoftColour, Color.white, 0.4f);
            return _barDim;
        }

        /// The bar shows (and claims the mouse) while the replay camera plays
        /// and no F2 window is open: the window owns the screen then.
        private bool BarShowing
        {
            get { return _camOn && Watched != null && Host != null && Host.UiVisible && !Host.AnyPanelOpen(); }
        }

        /// From DrawScreen, inside the scaled matrix.
        private void DrawReplayBar()
        {
            if (!BarShowing) { _barScrub = false; return; }
            Event e = Event.current;
            if (e == null) return;
            _timer.Styles.Ensure();
            UiScale ui = HudUi;

            float w = Mathf.Min(ui.VW - 16f, BarMaxW);
            float x = Mathf.Round((ui.VW - w) * 0.5f);
            float y = Mathf.Max(0f, Mathf.Round(ui.VH - _barH - ui.VH * 28f / 1080f));
            float inner = w - BarPad * 2f;
            float left = x + BarPad;

            float cy = y + BarPad;
            cy += UiText.Draw(left, cy, inner, _barInfo);
            if (_barStats.text.Length > 0) cy += UiText.Draw(left, cy, inner, _barStats);
            if (_barKeys.text.Length > 0) cy += UiText.Draw(left, cy, inner, _barKeys);

            DrawTimeline(new Rect(left, cy + 2f, inner, TimelineH), e);
            cy += TimelineH + 8f;

            // Buttons: one row when it fits, else they wrap.
            float bx = left, right = left + inner;
            if (WinPx.Button(BarSlot(ref bx, ref cy, 84f, left, right), _clock.Paused ? "Play" : "Pause"))
            {
                _clock.TogglePause();
                Ctx.Log.LogInfo("Replay camera: bar " + (_clock.Paused ? "paused" : "playing") + " at " + _clock.T.ToString("0.00") + " s.");
            }
            if (WinPx.Button(BarSlot(ref bx, ref cy, 56f, left, right), "-1 s")) BarStep(-1f);
            if (WinPx.Button(BarSlot(ref bx, ref cy, 56f, left, right), "+1 s")) BarStep(1f);
            if (WinPx.Button(BarSlot(ref bx, ref cy, 68f, left, right), "slower")) { _clock.Slower(); BarSpeedLog(); }
            if (WinPx.Button(BarSlot(ref bx, ref cy, 68f, left, right), "faster")) { _clock.Faster(); BarSpeedLog(); }

            // The views as words (mock T-0712-modes.html .rb .vw): outlined, grey,
            // the picked one white and underlined in yellow; a click picks.
            ReplayView v = _camView;
            BarViewStyles();
            bx += 16f;
            for (int i = 0; i < ViewOrder.Length; i++)
            {
                Rect r = BarSlot(ref bx, ref cy, _viewW[i], left, right);
                if (BarViewWord(r, i, ViewOrder[i] == v, e)) v = ViewOrder[i];
            }
            if (v != _camView) SetView(v);
            cy += BarLine + 2f;

            SyncBarHint();   // reference checks only: no allocation unless a bind changed
            cy += UiText.Draw(left, cy, inner, _barHint, BarDim());
            // No bottom pad: the last line's bottom is the decided 28 px (1080 p) from the edge.
            if (e.type == EventType.Repaint) _barH = cy - y;
        }

        private static readonly ReplayView[] ViewOrder = { ReplayView.Chase, ReplayView.FirstPerson, ReplayView.Trajectory, ReplayView.Free };
        private static readonly GUIContent[] ViewWords = { new GUIContent("chase"), new GUIContent("first person"), new GUIContent("trajectory"), new GUIContent("free") };
        private static readonly Color BarViewOff = new Color(0xcf / 255f, 0xcf / 255f, 0xcf / 255f, 1f);
        private static readonly Color BarViewMark = new Color(1f, 0.85f, 0.3f, 1f);
        private readonly float[] _viewW = new float[4];
        private GUIStyle _viewOn, _viewOff;
        private object _viewFor;

        // The view words' styles and widths: rebuilt on a palette switch only.
        private void BarViewStyles()
        {
            if (_viewOn != null && ReferenceEquals(_viewFor, UiKit.Palette)) return;
            _viewFor = UiKit.Palette;
            _viewOn = UiKit.Style(UiText.Plain);
            _viewOn.wordWrap = false;
            _viewOn.alignment = TextAnchor.MiddleCenter;
            _viewOn.normal.textColor = Color.white;
            _viewOff = UiKit.Style(_viewOn);
            _viewOff.normal.textColor = BarViewOff;
            for (int i = 0; i < ViewWords.Length; i++)
                _viewW[i] = Mathf.Ceil(CrispText.CalcSize(_viewOn, ViewWords[i]).x) + 12f;
        }

        // One view word: outlined text (CrispText), white when picked or hovered, the pick
        // underlined in yellow with a black edge; true on a click.
        private bool BarViewWord(Rect r, int i, bool on, Event e)
        {
            bool hover = r.Contains(e.mousePosition);
            if (e.type == EventType.MouseDown && e.button == 0 && hover)
            {
                e.Use();
                return true;
            }
            if (e.type != EventType.Repaint) return false;
            CrispText.Label(r, ViewWords[i], on || hover ? _viewOn : _viewOff);
            if (on)
            {
                float uw = _viewW[i] - 12f, ux = Mathf.Round(r.x + (r.width - uw) * 0.5f), uy = r.yMax - 1f;
                Texture2D white = Texture2D.whiteTexture;
                Color before = GUI.color;
                GUI.color = Color.black;
                WinPx.DrawTexture(new Rect(ux - 1f, uy - 1f, uw + 2f, 4f), white);
                GUI.color = BarViewMark;
                WinPx.DrawTexture(new Rect(ux, uy, uw, 2f), white);
                GUI.color = before;
            }
            return false;
        }

        // The next control's rect, wrapping to a new row when it would pass `right`.
        private static Rect BarSlot(ref float bx, ref float cy, float bw, float left, float right)
        {
            if (bx > left && bx + bw > right) { bx = left; cy += BarLine + 2f; }
            Rect r = new Rect(bx, cy, bw, BarLine - 2f);
            bx += bw + 6f;
            return r;
        }

        private void BarStep(float seconds)
        {
            _clock.Seek(seconds);
            _camSnap = true;
            Ctx.Log.LogInfo("Replay camera: bar step " + seconds.ToString("+0;-0") + " s, at " + _clock.T.ToString("0.00") + " s.");
        }

        private void BarSpeedLog()
        {
            Ctx.Log.LogInfo("Replay camera: bar speed x" + _clock.Speed.ToString("0.##") + ".");
        }

        private void DrawTimeline(Rect r, Event e)
        {
            float duration = Mathf.Max(0.01f, _clock.Duration);
            Attempt src = Watched;

            // Input first, so a click lands where the playhead is drawn after.
            Rect hit = new Rect(r.x - 6f, r.y - 2f, r.width + 12f, r.height + 4f);
            if (e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition))
            {
                _barScrub = true;
                BarSeekTo(e.mousePosition.x, r, duration);
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && _barScrub)
            {
                BarSeekTo(e.mousePosition.x, r, duration);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && _barScrub)
            {
                _barScrub = false;
                Ctx.Log.LogInfo("Replay camera: bar seek to " + _clock.T.ToString("0.00") + " s.");
                e.Use();
            }
            if (e.type != EventType.Repaint) return;

            Texture2D white = Texture2D.whiteTexture;
            Color before = GUI.color;
            float mid = r.y + r.height * 0.5f;
            GUI.color = BarTrack;
            WinPx.DrawTexture(new Rect(r.x, mid - 3f, r.width, 6f), white);
            GUI.color = BarEdge;   // a thin edge round the track
            WinPx.DrawTexture(new Rect(r.x - 1f, mid - 4f, r.width + 2f, 1f), white);
            WinPx.DrawTexture(new Rect(r.x - 1f, mid + 3f, r.width + 2f, 1f), white);
            WinPx.DrawTexture(new Rect(r.x - 1f, mid - 3f, 1f, 6f), white);
            WinPx.DrawTexture(new Rect(r.x + r.width, mid - 3f, 1f, 6f), white);

            float head = Mathf.Round(ReplayBar.PixelOf(_clock.T, duration, r.x, r.width));
            GUI.color = BarPlayed;
            WinPx.DrawTexture(new Rect(r.x, mid - 3f, Mathf.Max(0f, head - r.x), 6f), white);

            // Interactions: small ticks, one per pixel column. Each mark gets a 1 px
            // black edge (a first pass under them all) so it reads over snow or sky.
            if (_replayMarkersCfg == null || _replayMarkersCfg.Value)
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    GUI.color = pass == 0 ? Color.black : BarEvent;
                    float grow = pass == 0 ? 1f : 0f;
                    float lastCol = float.NaN;
                    for (int i = 0; i < src.Events.Count; i++)
                    {
                        float col = Mathf.Round(ReplayBar.PixelOf(src.Events[i].T, duration, r.x, r.width));
                        if (col == lastCol) continue;
                        lastCol = col;
                        WinPx.DrawTexture(new Rect(col - grow, mid - 5f - grow, 1f + grow * 2f, 10f + grow * 2f), white);
                    }
                }
            }

            // Checkpoints the watched run reached (its end is the timeline's end); a recording has none.
            float[] cps = _watchTake ? null : ReplayBar.TickTimes(src.Splits, _timer.SplitRows);
            if (cps != null)
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    GUI.color = pass == 0 ? Color.black : BarCheckpoint;
                    float grow = pass == 0 ? 1f : 0f;
                    for (int i = 0; i < cps.Length; i++)
                    {
                        float t = cps[i];
                        if (float.IsNaN(t) || t < 0f || t > duration) continue;
                        float col = Mathf.Round(ReplayBar.PixelOf(t, duration, r.x, r.width));
                        WinPx.DrawTexture(new Rect(col - 1f - grow, r.y + 1f - grow, 2f + grow * 2f, r.height - 2f + grow * 2f), white);
                    }
                }
            }

            GUI.color = Color.black;
            WinPx.DrawTexture(new Rect(head - 2f, r.y - 2f, 5f, r.height + 4f), white);
            GUI.color = Color.white;
            WinPx.DrawTexture(new Rect(head - 1f, r.y - 1f, 3f, r.height + 2f), white);
            GUI.color = before;
        }

        private void BarSeekTo(float mouseX, Rect r, float duration)
        {
            _clock.T = ReplayBar.TimeAt(mouseX, r.x, r.width, duration);
            _camSnap = true;
        }
    }
}
