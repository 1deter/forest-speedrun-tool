using System.Text;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Checkpoint markers on the comparison line (T-0371; QA 2026-10-15,
    // from a surf run-line tool's dots): a dot with a dark ring where the
    // comparison run reached each split and its end, drawn with the line
    // (Game/DebugDraw RunLineBehaviour), and over it a small label with
    // that split's time - plus your delta once your run is past it. The
    // dots follow the line (shown with it, faded and culled by distance,
    // only the stretch in view with "only the next few seconds"); the
    // labels are drawn in DrawScreen from text cached when it changes,
    // nearest first, and ones that would overlap stack upwards
    // (Data/ReplayLabels.Stack). Times and decimals as the splits panel's.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private Attempt _markSource;
        private int _markCount;
        private readonly float[] _markT = new float[CheckpointMarks.Max];
        private readonly float[] _markDelta = new float[CheckpointMarks.Max];   // what each label's text was built with
        private readonly float[] _markSeg = new float[CheckpointMarks.Max];
        private readonly GUIContent[] _markText = NewContents(CheckpointMarks.Max);    // the split time, white
        private readonly GUIContent[] _markDText = NewContents(CheckpointMarks.Max);   // your delta, in the panel's colour
        private readonly SplitColour[] _markColour = new SplitColour[CheckpointMarks.Max];
        private readonly float[] _markTW = new float[CheckpointMarks.Max];            // measured widths, < 0 = measure
        private readonly float[] _markDW = new float[CheckpointMarks.Max];
        private readonly float[] _markFW = new float[CheckpointMarks.Max];            // width of the first row (the delta follows it)
        private readonly int[] _markRows = new int[CheckpointMarks.Max];              // rows of text (wrap layout, T-0406)
        private readonly GUIContent _markFirst = new GUIContent();
        private int _markDecimals = -1;
        private int _markSpecSeen = -1;   // the choice's version the texts were built for

        // Per repaint, nearest first (no allocation).
        private readonly int[] _markOrder = new int[CheckpointMarks.Max];
        private readonly float[] _markDist = new float[CheckpointMarks.Max];
        private readonly float[] _markFade = new float[CheckpointMarks.Max];
        private readonly float[] _markX = new float[CheckpointMarks.Max];
        // How many checkpoint labels this repaint placed (_markX / _markTop / ... by slot): the
        // extra lines' name tags move up past them (T-1149: "Last run" printed over a label).
        private int _markPlaced;
        private readonly float[] _markTop = new float[CheckpointMarks.Max];
        private readonly float[] _markW = new float[CheckpointMarks.Max];
        private readonly float[] _markH = new float[CheckpointMarks.Max];
        private readonly bool[] _markShown = new bool[CheckpointMarks.Max];
        private GUIStyle _markStyle, _markShadow;
        private float _markRowStep;

        // Is the dot hidden from the camera by scenery (T-0370): cached per
        // label, rechecked a few times a second so it does not flicker.
        private readonly bool[] _markHidden = new bool[CheckpointMarks.Max];
        private readonly float[] _markHiddenAt = new float[CheckpointMarks.Max];
        private const float HiddenEvery = 0.25f;

        /// From UpdateLines: the markers' places (when the comparison
        /// changes), which show, and their texts (when a delta, the
        /// decimals or the ahead-only stretch changes).
        private void UpdateLineMarks()
        {
            if (!ReferenceEquals(_markSource, _timer.ReferenceAttempt))
            {
                _markSource = _timer.ReferenceAttempt;
                _markCount = 0;
                _markDecimals = -1;
                if (_timer.ReferenceAttempt != null)
                {
                    _markCount = CheckpointMarks.Times(_timer.ReferenceAttempt.Splits, _timer.ReferenceAttempt.Duration, _markT);
                    int hint = 0;
                    for (int i = 0; i < _markCount; i++)
                    {
                        Vector3 p;
                        // Not found = no place on the line: never shown.
                        if (!RunCompare.PositionAt(_timer.ReferenceAttempt.Samples, _timer.ReferenceAttempt.Duration, _markT[i], ref hint, out p))
                        {
                            _markT[i] = float.NaN;
                            hint = 0;
                        }
                        p.y = GhostBody.OverGround(p.y, TerrainGround.At(p)) - GhostBody.LineDrop;   // on the line: at the feet, over sunk sand
                        _lines.MarkerPos[i] = p;
                        _markDelta[i] = float.NaN;
                        _markSeg[i] = float.NaN;
                    }
                }
                _lines.MarkerCount = _markCount;
            }

            MarkSpec spec = MarkDrawn;
            if (_markSpecSeen != _markSpecVer)
            {
                _markSpecSeen = _markSpecVer;
                _markDecimals = -1;   // the choice moved: every text is rebuilt below
            }

            bool running = _timer.Run.Recorder.State == RunRecorder.RunState.Running;
            bool windowed = !_camOn && _showLines && _lineAheadOn.Value;
            float from = running ? _timer.Run.Recorder.Elapsed : 0f;
            int td = _timer.TimeDecimals.Value, dd = _timer.DeltaPlaces;
            bool decimalsMoved = td * 10 + dd != _markDecimals;
            _markDecimals = td * 10 + dd;

            // Ahead-only: the last checkpoint you passed stays until the next.
            int lastPassed = windowed && !_camOn ? CheckpointMarks.LastPassed(_markCount, _timer.Times) : -1;
            float[] before = _timer.TimesBeforeLastRun;   // null: the line is another run than the one whose times show
            for (int i = 0; i < _markCount; i++)
            {
                // Off: no dots either (and so no labels).
                _lines.MarkerOn[i] = spec.Mode != MarkSpec.Kind.Off
                    && (CheckpointMarks.Shown(_markT[i], windowed, from, from + LineAhead)
                        || (i == lastPassed && CheckpointMarks.Shown(_markT[i], false, 0f, 0f)));

                // Your delta, once your run is past this split (not while
                // the replay camera plays: nobody is running then).
                float delta = float.NaN, seg = float.NaN;
                int row = CheckpointMarks.Row(i, _markCount, _timer.Times.Length);
                if (!_camOn && row >= 0 && !float.IsNaN(_timer.Times[row]))
                {
                    delta = SplitTable.Diff(_timer.Times[row], CheckpointMarks.Against(_markT[i], before, row));
                    // This stretch's delta, for the panel's gaining / losing
                    // shade (the first stretch is the delta itself).
                    int prev = i > 0 ? CheckpointMarks.Row(i - 1, _markCount, _timer.Times.Length) : -1;
                    if (prev >= 0 && !float.IsNaN(_timer.Times[prev]))
                        seg = SplitTable.Diff(delta, SplitTable.Diff(_timer.Times[prev], CheckpointMarks.Against(_markT[i - 1], before, prev)));
                }

                bool same = Same(delta, _markDelta[i]) && Same(seg, _markSeg[i]);
                if (same && !decimalsMoved) continue;
                _markDelta[i] = delta;
                _markSeg[i] = seg;
                // The chosen fields (Data/MarkLabels); "" = that piece is not drawn.
                _markText[i].text = MarkLabels.LabelText(spec, _timer.ReferenceAttempt, _markT, i, td);
                _markDText[i].text = MarkLabels.DeltaText(spec, delta, dd);
                // The panel's own rule for a delta's colour.
                _markColour[i] = SplitTable.ColourOf(delta, seg, float.NaN, float.NaN);
                _markTW[i] = -1f;
            }
        }

        private static bool Same(float a, float b)
        {
            return (float.IsNaN(a) && float.IsNaN(b)) || a == b;
        }

        private void ClearLineMarks()
        {
            _markSource = null;
            _markCount = 0;
            _markSpecSeen = -1;
            if (_lines != null) _lines.MarkerCount = 0;
        }

        /// From DrawScreen: the labels over the dots. Repaint only; the
        /// text is cached in UpdateLineMarks.
        private void DrawLineMarkLabels()
        {
            Event ev = Event.current;
            if (ev != null && ev.type == EventType.Repaint) _markPlaced = 0;
            if (_markCount == 0 || _lines == null || !_lines.Show || DrawTarget.Covered) { SayMarks(_markCount == 0 ? 1 : _lines == null || !_lines.Show ? 2 : 3, 0); return; }
            if (!MarkDrawn.Labels) { SayMarks(4, 0); return; }
            if (_lines.ReferenceCount - _lines.ReferenceStart < 2 || _lines.ReferenceOpacity <= 0.01f) { SayMarks(5, 0); return; }
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            Camera cam = DrawTarget.View();
            if (cam == null) return;
            if (_markStyle == null)
            {
                _markStyle = UiKit.Style(GUI.skin.label);
                _markStyle.alignment = TextAnchor.LowerLeft;
                _markStyle.wordWrap = false;
                _markStyle.clipping = TextClipping.Overflow;
                _markStyle.padding = new RectOffset(0, 0, 0, 0);
                _markShadow = UiKit.Style(_markStyle);
                SizeMarkStyle();
            }

            // Which are in view, nearest first (insertion into the order).
            Vector3 eye = cam.transform.position;
            float line = ReplayLabels.LineHeight * _labelS;
            float lift = (RunLineBehaviour.DotRadius + RunLineBehaviour.DotRing + 3f) * Screen.height / 1080f;
            int n = 0;
            for (int i = 0; i < _markCount; i++)
            {
                if (!_lines.MarkerOn[i]) { _markHiddenAt[i] = float.NegativeInfinity; continue; }
                // Nothing chosen has data at this checkpoint: no label.
                if (_markText[i].text.Length == 0 && _markDText[i].text.Length == 0) continue;
                float dist, fade, sx, sy;
                if (!MarkInView(i, cam, eye, out dist, out fade, out sx, out sy)) continue;
                Vector3 sp = new Vector3(sx, Screen.height - sy, 1f);

                int at = n++;
                while (at > 0 && _markDist[at - 1] > dist)
                {
                    CopySlot(at, at - 1);
                    at--;
                }
                _markOrder[at] = i;
                _markDist[at] = dist;
                _markFade[at] = fade;
                _markX[at] = sp.x;
                if (_markTW[i] < 0f)
                {
                    string t = _markText[i].text;
                    _markTW[i] = t.Length > 0 ? _markStyle.CalcSize(_markText[i]).x : 0f;
                    _markDW[i] = _markDText[i].text.Length > 0 ? _markStyle.CalcSize(_markDText[i]).x : 0f;
                    // Wrap: the text has several rows; the delta follows the first.
                    int nl = t.IndexOf('\n');
                    _markRows[i] = 1;
                    _markFW[i] = _markTW[i];
                    if (nl >= 0)
                    {
                        for (int k = 0; k < t.Length; k++) if (t[k] == '\n') _markRows[i]++;
                        _markFirst.text = t.Substring(0, nl);
                        _markFW[i] = _markStyle.CalcSize(_markFirst).x;
                    }
                }
                // A taller label grows upward from the dot, so its bottom row stays where one row sat.
                float lh = ReplayLabels.Height(_markRows[i]) * _labelS;
                _markH[at] = lh;
                _markTop[at] = Screen.height - sp.y - lift - lh;
                float fg = _markFW[i] > 0f && _markDW[i] > 0f ? DeltaGap * _labelS : 0f;
                _markW[at] = Mathf.Max(_markTW[i], _markFW[i] + fg + _markDW[i]) + ReplayLabels.Padding * _labelS;
                _markShown[at] = true;
            }
            SayMarks(n == 0 ? 6 : 0, n);
            if (n == 0) return;

            // The replay camera's labels (placed just before, this repaint)
            // are obstacles too: a checkpoint label moves up past them.
            ReplayLabels.Stack(_markX, _markTop, _markW, _markH, _markShown, n, ReplayLabels.Gap * _labelS,
                               _boxX, _boxTop, _labelW, _labelH, _boxShown, _labelCount);
            _markPlaced = n;
            for (int s = 0; s < n; s++)
            {
                int m = _markOrder[s];
                float a = _markFade[s] * Mathf.Clamp01(_lines.ReferenceOpacity);
                _markShadow.normal.textColor = new Color(0f, 0f, 0f, 0.85f * a);
                // The time, then your delta right after it in the panel's colour;
                // the pair centred on the dot, each piece wider than its text.
                // Wrap: the delta sits after the first row, the other rows under it.
                float tw = _markTW[m], dw = _markDW[m], fw = _markFW[m];
                float gap = fw > 0f && dw > 0f ? DeltaGap * _labelS : 0f;
                float x0 = _markX[s] - Mathf.Max(tw, fw + gap + dw) * 0.5f;
                if (tw > 0f) DrawMarkPiece(x0, _markTop[s], tw, _markH[s], _markText[m], Color.white, a);
                if (dw > 0f)
                {
                    Color c = SplitStyles.Palette[(int)_markColour[m]];
                    // The text is bottom-anchored and its rows step by the font's
                    // line height, not LineHeight: put the delta's bottom on row 1's
                    // (wrap drew it 1-2 px high, T-0406 in game).
                    float row1Bottom = _markTop[s] + _markH[s] - (_markRows[m] - 1) * _markRowStep;
                    DrawMarkPiece(x0 + fw + gap, row1Bottom - line, dw, line, _markDText[m], c, a);
                }
            }
        }

        // While a replay is watched: what the checkpoint labels do, logged when it changes (I-1269: round 49 read
        // no name in the world while watching). `why` 0 drawn, else the reason none is; `shown` how many are in view then.
        private int _marksSaid = -1;
        private static readonly string[] MarksWhy = { "drawn", "no checkpoints", "run lines not shown", "covered", "Checkpoints not at LABELS", "no compared line (LINES off?)", "none in view or none with text" };

        private void SayMarks(int why, int shown)
        {
            if (!_camOn) { _marksSaid = -1; return; }
            int key = why * 1000 + Mathf.Min(_markCount, 999);   // not the count in view: it moves with the camera
            if (key == _marksSaid) return;
            _marksSaid = key;
            StringBuilder sb = new StringBuilder("Replay labels: checkpoint labels ").Append(MarksWhy[why]).Append(" - ")
                .Append(_markCount).Append(" checkpoints, ").Append(shown).Append(" in view; texts:");
            for (int i = 0; i < _markCount && i < 6; i++)
                sb.Append(i == 0 ? " '" : " | '").Append(_markText[i].text.Replace('\n', ' ')).Append(_markDText[i].text.Length > 0 ? " " + _markDText[i].text : "").Append('\'');
            Ctx.Log.LogInfo(sb.ToString());   // log: Replay labels
        }

        /// Is checkpoint `i` in view, and how strongly: its distance, the
        /// fade (distance and behind-scenery) and its screen place (x, y down).
        /// Hidden drops one whose dot is behind scenery, Faint dims it,
        /// Drawn through shows it as ever (T-0370).
        private bool MarkInView(int i, Camera cam, Vector3 eye, out float dist, out float fade, out float x, out float y)
        {
            x = y = 0f;
            fade = 0f;
            dist = (_lines.MarkerPos[i] - eye).magnitude;
            fade = CheckpointMarks.Fade(dist, RunLineBehaviour.DrawDistance, RunLineBehaviour.FadeShare);
            if (fade <= 0.02f) return false;
            Vector3 sp = cam.WorldToScreenPoint(_lines.MarkerPos[i]);
            if (sp.z <= 0f || sp.x < -100f || sp.x > Screen.width + 100f || sp.y < -50f || sp.y > Screen.height + 50f) return false;
            if (_lines.Behind != RunLineBehaviour.BehindThrough)
            {
                float now = Time.unscaledTime;
                if (now - _markHiddenAt[i] >= HiddenEvery || now < _markHiddenAt[i])
                {
                    _markHiddenAt[i] = now;
                    _markHidden[i] = SightCheck.Blocked(eye, _lines.MarkerPos[i]);
                }
                if (_markHidden[i])
                {
                    if (_lines.Behind == RunLineBehaviour.BehindHidden) return false;
                    fade *= RunLineBehaviour.FaintShare;
                }
            }
            x = sp.x;
            y = Screen.height - sp.y;
            return true;
        }

        // The checkpoint dots: one textured disc each (a dark ring, a white
        // centre tinted to the line's colour), so the alpha is even - the
        // old four-ribbon dot blended denser in the middle (T-0384).
        private static Texture2D _dotTex;
        private const int DotTexSize = 32;

        private static Texture2D DotTexture()
        {
            if (_dotTex != null) return _dotTex;
            Texture2D t = new Texture2D(DotTexSize, DotTexSize, TextureFormat.ARGB32, false, true);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            float outer = DotTexSize * 0.5f;
            float inner = outer * RunLineBehaviour.DotRadius / (RunLineBehaviour.DotRadius + RunLineBehaviour.DotRing);
            float mid = (DotTexSize - 1) * 0.5f;
            for (int y = 0; y < DotTexSize; y++)
                for (int x = 0; x < DotTexSize; x++)
                {
                    float d = Mathf.Sqrt((x - mid) * (x - mid) + (y - mid) * (y - mid));
                    float a = Mathf.Clamp01(outer - d + 0.5f);
                    float c = Mathf.Clamp01(inner - d + 0.5f);
                    t.SetPixel(x, y, new Color(c, c, c, a));
                }
            t.Apply();
            _dotTex = t;
            return t;
        }

        /// From DrawScreen: the dots under the labels. Repaint only.
        private void DrawLineMarkDots()
        {
            if (_markCount == 0 || _lines == null || !_lines.Show || DrawTarget.Covered) return;
            if (MarkSettings.Mode == MarkSpec.Kind.Off) return;
            if (_lines.ReferenceCount - _lines.ReferenceStart < 2 || _lines.ReferenceOpacity <= 0.01f) return;
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;
            Camera cam = DrawTarget.View();
            if (cam == null) return;
            Vector3 eye = cam.transform.position;
            float size = 2f * (RunLineBehaviour.DotRadius + RunLineBehaviour.DotRing) * Screen.height / 1080f;
            Texture2D tex = DotTexture();
            Color keep = GUI.color;
            Color tint = RunLineBehaviour.ReferenceColour;
            float baseA = tint.a * Mathf.Clamp01(_lines.ReferenceOpacity);
            for (int i = 0; i < _markCount; i++)
            {
                if (!_lines.MarkerOn[i]) continue;
                float dist, fade, sx, sy;
                if (!MarkInView(i, cam, eye, out dist, out fade, out sx, out sy)) continue;
                tint.a = baseA * fade;
                GUI.color = tint;
                WinPx.DrawTexture(new Rect(sx - size * 0.5f, sy - size * 0.5f, size, size), tex);
            }
            GUI.color = keep;
        }

        private const float DeltaGap = 6f;

        // The text's size on this screen, and the step between wrapped rows at it.
        private void SizeMarkStyle()
        {
            _markStyle.fontSize = LabelPx;
            _markShadow.fontSize = LabelPx;
            _markRowStep = _markStyle.CalcSize(new GUIContent("A\nA")).y - _markStyle.CalcSize(new GUIContent("A")).y;
        }

        private void DrawMarkPiece(float x, float top, float w, float h, GUIContent text, Color colour, float alpha)
        {
            colour.a = alpha;
            _markStyle.normal.textColor = colour;
            Rect r = new Rect(x, top, w + 40f, h);   // wider than the text: never clipped
            WinPx.Label(new Rect(r.x + LabelShadow, r.y + LabelShadow, r.width, r.height), text, _markShadow);
            WinPx.Label(r, text, _markStyle);
        }

        private void CopySlot(int to, int from)
        {
            _markOrder[to] = _markOrder[from];
            _markDist[to] = _markDist[from];
            _markFade[to] = _markFade[from];
            _markX[to] = _markX[from];
            _markTop[to] = _markTop[from];
            _markW[to] = _markW[from];
            _markH[to] = _markH[from];
            _markShown[to] = _markShown[from];
        }
    }
}
