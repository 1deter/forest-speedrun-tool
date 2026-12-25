using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Draws Core/Notice's lines (T-0761; mock docs/mocks/T-0712-notices.html,
    // drawn there for a 1080-high screen and scaled by the screen's height).
    //
    // Top centre, one dark strip a notice, newest lowest: a wide left edge
    // for the kind (none / red / yellow), WHAT in white capitals, the grey
    // why, a key cap and its word. A long grey part wraps inside the max
    // width (dynamic text: the game's own failure text). No running-out bar;
    // each fades in and out. A borderless window brought to the front:
    // IMGUI draws every window after all plain controls, so a plain box sat
    // under the F2 window. Measured when a notice or the screen changes,
    // never per frame (no allocation in OnGUI).
    // ------------------------------------------------------------------
    public sealed class NoticeView
    {
        private const int WindowId = 59_999;
        // The mock's sizes at 1080 px high.
        private const float RowH = 44f, Pad = 20f, Gap = 16f, Edge = 6f, Between = 6f, MaxW = 1150f, PadY = 11f;
        private const int WhatPx = 20, WhyPx = 18, CapPx = 14, SentencePx = 18;
        private static readonly Color Strip = new Color(0f, 0f, 0f, 0.78f);
        private static readonly Color Red = new Color(235f / 255f, 80f / 255f, 60f / 255f, 1f);
        private static readonly Color Yellow = MenuRows.Yellow;
        private static readonly Color Grey = new Color(0.706f, 0.706f, 0.706f, 1f);
        private static readonly Color CapText = Color.white;
        private static readonly Color CapEdge = new Color(0.53f, 0.53f, 0.53f, 1f);

        private readonly Notice _notice;
        private GUIStyle _what, _why, _cap, _sentence;
        private Texture2D _strip, _red, _yellow, _capEdge;
        private GUI.WindowFunction _fn;
        private int _forH = -1;
        private Font _font;
        private float _s = 1f;
        private string _keyFor = "";
        private string _keyName = "";

        // One per slot, matched to its entry by reference (the stack pools three).
        private sealed class Item
        {
            public NoticeStack.Entry E;
            public int Version = -1, ForH = -1;
            public string KeyName = "";
            public readonly GUIContent What = new GUIContent(""), Why = new GUIContent(""), Cap = new GUIContent(""), Word = new GUIContent("");
            public float W, H, WhatW, WhyW, WhyH, CapW, CapH, WordW;
        }
        private readonly Item[] _items = { new Item(), new Item(), new Item() };
        private readonly Item[] _order = new Item[NoticeRules.MaxShown];
        private int _n;
        private float _winW, _winH;

        public NoticeView(Notice notice) { _notice = notice; }

        public void Draw()
        {
            if (!_notice.Active) return;
            Ensure();
            NoticeStack stack = _notice.Stack;
            _n = 0;
            _winW = 0f;
            _winH = 0f;
            for (int i = 0; i < stack.Count && _n < _order.Length; i++)
            {
                Item it = ItemFor(stack[i]);
                if (it == null) continue;
                Measure(it);
                _order[_n++] = it;
                if (it.W > _winW) _winW = it.W;
                _winH += it.H + (_n > 1 ? Mathf.Round(Between * _s) : 0f);
            }
            if (_n == 0) return;
            if (_fn == null) _fn = DrawWindow;
            float x = Mathf.Round((Screen.width - _winW) * 0.5f);
            float tabs = _notice.TabsTop != null ? _notice.TabsTop() : 0f;
            float y = NoticePlace.Y(Screen.height, _winH, tabs);
            // the run's code first, then the timer's card, then the code again (moved under the card,
            // the stack could meet a code box dragged there): the code wins where both cannot be had
            y = ClearOf(_notice.KeepClear, x, y, tabs);
            if (_notice.KeepClearToo != null)
            {
                y = ClearOf(_notice.KeepClearToo, x, y, tabs);
                y = ClearOf(_notice.KeepClear, x, y, tabs);
            }
            GUI.Window(WindowId, new Rect(x, y, _winW, _winH), _fn, GUIContent.none, GUIStyle.none);
            GUI.BringWindowToFront(WindowId);
        }

        private float ClearOf(System.Func<Rect> box, float x, float y, float tabs)
        {
            if (box == null) return y;
            Rect c = box();
            return NoticePlace.Clear(Screen.height, x, y, _winW, _winH, c.x, c.y, c.width, c.height, tabs);
        }

        private void DrawWindow(int id)
        {
            StallWatch.At(StallWatch.Hook.Notice, -1);
            Color before = GUI.color;
            float now = Time.unscaledTime, y = 0f;
            for (int i = 0; i < _n; i++)
            {
                Item it = _order[i];
                NoticeStack.Entry e = it.E;
                float a = e.Pinned ? Mathf.Clamp01((now - e.Start) / NoticeRules.FadeIn) : NoticeRules.Alpha(now - e.Start, e.Until - e.Start);
                GUI.color = new Color(before.r, before.g, before.b, before.a * a);
                float x = Mathf.Round((_winW - it.W) * 0.5f);
                DrawRow(it, x, y);
                y += it.H + Mathf.Round(Between * _s);
            }
            GUI.color = before;
            StallWatch.Leave();
        }

        private void DrawRow(Item it, float x, float y)
        {
            NoticeStack.Entry e = it.E;
            WinPx.DrawTexture(new Rect(x, y, it.W, it.H), _strip);
            float edge = Mathf.Round(Edge * _s);
            if (e.Kind != NoticeKind.Happened)
                WinPx.DrawTexture(new Rect(x, y, edge, it.H), e.Kind == NoticeKind.NotDone ? _red : _yellow);
            float cx = x + edge + Mathf.Round(Pad * _s), gap = Mathf.Round(Gap * _s);
            if (e.Sentence)
            {
                WinPx.Label(new Rect(cx, y + Mathf.Round((it.H - it.WhyH) * 0.5f), it.WhyW, it.WhyH), it.What, _sentence);
                return;
            }
            WinPx.Label(new Rect(cx, y, it.WhatW, it.H), it.What, _what);
            cx += it.WhatW;
            if (it.WhyW > 0f)
            {
                cx += gap;
                WinPx.Label(new Rect(cx, y + Mathf.Round((it.H - it.WhyH) * 0.5f), it.WhyW, it.WhyH), it.Why, _why);
                cx += it.WhyW;
            }
            if (it.CapW > 0f)
            {
                cx += gap;
                float cy = y + Mathf.Round((it.H - it.CapH) * 0.5f), px = Mathf.Max(1f, Mathf.Round(_s));
                WinPx.DrawTexture(new Rect(cx, cy, it.CapW, px), _capEdge);
                WinPx.DrawTexture(new Rect(cx, cy + it.CapH - px, it.CapW, px), _capEdge);
                WinPx.DrawTexture(new Rect(cx, cy, px, it.CapH), _capEdge);
                WinPx.DrawTexture(new Rect(cx + it.CapW - px, cy, px, it.CapH), _capEdge);
                WinPx.Label(new Rect(cx, cy, it.CapW, it.CapH), it.Cap, _cap);
                cx += it.CapW + Mathf.Round((Gap - 6f) * _s);
                if (it.WordW > 0f) WinPx.Label(new Rect(cx, y, it.WordW, it.H), it.Word, _what);
            }
        }

        private Item ItemFor(NoticeStack.Entry e)
        {
            for (int i = 0; i < _items.Length; i++)
                if (ReferenceEquals(_items[i].E, e)) return _items[i];
            // A free item: one whose entry no longer shows.
            NoticeStack stack = _notice.Stack;
            for (int i = 0; i < _items.Length; i++)
            {
                bool used = false;
                for (int j = 0; j < stack.Count && !used; j++)
                    used = ReferenceEquals(_items[i].E, stack[j]);
                if (used) continue;
                _items[i].E = e;
                _items[i].Version = -1;
                return _items[i];
            }
            return null;
        }

        private string KeyName()
        {
            string k = _notice.WindowKey != null ? _notice.WindowKey() : "";
            if (!ReferenceEquals(k, _keyFor)) { _keyFor = k; _keyName = k.ToUpperInvariant(); }   // a pair: one cap with its plus
            return _keyName;
        }

        private void Measure(Item it)
        {
            NoticeStack.Entry e = it.E;
            string key = e.Go.Length > 0 ? KeyName() : "";
            if (it.Version == e.Version && it.ForH == _forH && it.KeyName == key) return;
            it.Version = e.Version;
            it.ForH = _forH;
            it.KeyName = key;
            float edge = Mathf.Round(Edge * _s), pad = Mathf.Round(Pad * _s), gap = Mathf.Round(Gap * _s);
            float rowH = Mathf.Round(RowH * _s), padY = Mathf.Round(PadY * _s);
            float maxW = Mathf.Min(Mathf.Round(MaxW * _s), Screen.width - 32f);
            float inner = maxW - edge - pad * 2f;
            it.WhatW = it.WhyW = it.WhyH = it.CapW = it.CapH = it.WordW = 0f;

            if (e.Sentence)
            {
                it.What.text = e.What;
                it.WhyW = Mathf.Min(Mathf.Ceil(_sentence.CalcSize(it.What).x) + 1f, inner);
                it.WhyH = Mathf.Ceil(_sentence.CalcHeight(it.What, it.WhyW));
                it.W = edge + pad * 2f + it.WhyW;
                it.H = Mathf.Max(rowH, it.WhyH + padY * 2f);
                return;
            }

            it.What.text = e.What.ToUpperInvariant();
            it.Why.text = e.Why;
            string cap = e.Go.Length > 0 ? key : e.Cap;
            it.Cap.text = cap;
            it.Word.text = cap.Length > 0 ? e.Word.ToUpperInvariant() : "";
            it.WhatW = Mathf.Ceil(_what.CalcSize(it.What).x) + 1f;
            float tail = 0f;
            if (cap.Length > 0)
            {
                Vector2 c = _cap.CalcSize(it.Cap);
                it.CapW = Mathf.Ceil(c.x);
                it.CapH = Mathf.Ceil(c.y);
                if (it.Word.text.Length > 0) it.WordW = Mathf.Ceil(_what.CalcSize(it.Word).x) + 1f;
                tail = gap + it.CapW + (it.WordW > 0f ? Mathf.Round((Gap - 6f) * _s) + it.WordW : 0f);
            }
            float whyRoom = inner - it.WhatW - tail - gap;
            if (e.Why.Length > 0)
            {
                float natural = Mathf.Ceil(_why.CalcSize(it.Why).x) + 1f;
                it.WhyW = Mathf.Max(Mathf.Min(natural, whyRoom), Mathf.Round(160f * _s));
                it.WhyH = Mathf.Ceil(_why.CalcHeight(it.Why, it.WhyW));
            }
            float content = it.WhatW + (it.WhyW > 0f ? gap + it.WhyW : 0f) + tail;
            it.W = edge + pad * 2f + content;
            it.H = Mathf.Max(rowH, it.WhyH + padY * 2f);
        }

        private void Ensure()
        {
            Font font = UiFont.Font != null ? UiFont.Font : GUI.skin.font;
            if (_what != null && Screen.height == _forH && ReferenceEquals(font, _font)) return;
            _forH = Screen.height;
            _font = font;
            // Never under 85 % of the mock: grey stays 15 px+ at 768 high (NoticePlace.Scale).
            _s = NoticePlace.Scale(Screen.height);
            if (_strip == null)
            {
                _strip = Solid(Strip);
                _red = Solid(Red);
                _yellow = Solid(Yellow);
                _capEdge = Solid(CapEdge);
            }
            _what = Style(font, WhatPx, FontStyle.Bold, Color.white, false, TextAnchor.MiddleLeft);
            _why = Style(font, WhyPx, FontStyle.Normal, Grey, true, TextAnchor.UpperLeft);
            _cap = Style(font, CapPx, FontStyle.Normal, CapText, false, TextAnchor.MiddleCenter);
            _cap.padding = new RectOffset(Mathf.RoundToInt(8f * _s), Mathf.RoundToInt(8f * _s), Mathf.RoundToInt(3f * _s), Mathf.RoundToInt(3f * _s));
            _sentence = Style(font, SentencePx, FontStyle.Normal, Color.white, true, TextAnchor.UpperLeft);
            for (int i = 0; i < _items.Length; i++) _items[i].ForH = -1;
        }

        private GUIStyle Style(Font font, int px, FontStyle fs, Color c, bool wrap, TextAnchor a)
        {
            GUIStyle st = new GUIStyle();
            st.font = font;
            st.fontSize = Mathf.Max(8, Mathf.RoundToInt(px * _s));
            st.fontStyle = fs;
            st.alignment = a;
            st.wordWrap = wrap;
            st.richText = false;
            st.clipping = TextClipping.Overflow;
            st.padding = new RectOffset(0, 0, 0, 0);
            st.normal.textColor = c;
            return st;
        }

        private static Texture2D Solid(Color c)
        {
            Texture2D t = new Texture2D(1, 1, TextureFormat.ARGB32, false, true);   // linear: as sRGB the display gamma lifted the colour once more (T-0905)
            t.hideFlags = HideFlags.HideAndDontSave;
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }
    }
}
