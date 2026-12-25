using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // What one frame of the overlay draws, in screen pixels (T-2553): every
    // text with its field, its letters, its size and colour, and every flat
    // fill and frame. scripts/page_measure.py finds cut text, overlaps and
    // uneven gaps in it and compares it with the mock. Dev build only.
    //
    // HOW: Arm patches the few methods all of the overlay's text goes
    // through (WinPx in the F2 window, CrispText in the HUD); the next whole
    // frame is written down; Save takes the patches off and writes the file.
    // Nothing is patched otherwise. Called over the bridge:
    //   call static:ForestOverlay.Core.TextProbe Arm
    //   wait 0.3
    //   call static:ForestOverlay.Core.TextProbe Save <file>
    // ------------------------------------------------------------------
    public static class TextProbe
    {
        private static Harmony _harmony;
        private static int _frame;
        private static int _count;
        private static bool _window;            // inside a GUI.Window of ours: its scale can be 1 as the HUD's (the menu 768 high, the typed line 1080, a notice always)
        private static bool _inputs;            // the input display draws: its key letters are a picture of keys, no hints
        private static FieldInfo _covers;       // MainWindowModule._fullscreenNow: the menu fills the screen, opaque
        private static readonly StringBuilder Rows = new StringBuilder();
        private static readonly GUIContent One = new GUIContent();
        private static PropertyInfo _visible;   // UnityEngine.GUIClip.visibleRect, internal

        /// The number of methods it reads from; the frame after the next draw is taken.
        public static int Arm()
        {
            Off();
            Rows.Length = 0;
            _count = 0;
            _frame = 0;
            _window = _inputs = false;
            Type menu = typeof(ForestOverlay.Modules.MainWindowModule);
            _covers = AccessTools.Field(menu, "_fullscreenNow");
            MethodInfo contents = AccessTools.Method(menu, "DrawContentsWatched");
            Type clip = typeof(GUI).Assembly.GetType("UnityEngine.GUIClip");
            _visible = clip != null ? clip.GetProperty("visibleRect", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null;
            _harmony = new Harmony(OverlayPlugin.PluginGuid + ".textprobe");
            Type r = typeof(Rect), s = typeof(string), c = typeof(GUIContent), g = typeof(GUIStyle);
            int n = 0;
            if (contents == null || _covers == null) { Rows.Append("error\tthe menu's window is not where it was\n"); return 0; }
            MethodInfo box = AccessTools.Method(menu, "DrawBoxAloneContents"), line = AccessTools.Method(typeof(ForestOverlay.Modules.CommandLineModule), "Draw", new[] { typeof(int) });
            MethodInfo notice = AccessTools.Method(typeof(NoticeView), "DrawWindow"), keys = AccessTools.Method(typeof(ForestOverlay.Modules.InputOverlayModule), "DrawScreen");
            if (box == null || line == null || notice == null || keys == null) { Rows.Append("error\ta window that is measured is not where it was\n"); return 0; }
            _harmony.Patch(contents, Own("WindowPrefix"), null, null, Own("WindowDone"), null);
            foreach (MethodInfo m in new[] { box, line, notice }) _harmony.Patch(m, Own("OtherWindowPrefix"), null, null, Own("WindowDone"), null);
            _harmony.Patch(keys, Own("InputsPrefix"), null, null, Own("InputsDone"), null);
            n += Patch(typeof(WinPx), "Label", "TextPrefix", r, s, g);
            n += Patch(typeof(WinPx), "Label", "TextPrefix", r, c, g);
            n += Patch(typeof(WinPx), "Button", "TextPrefix", r, s, g);
            n += Patch(typeof(WinPx), "Button", "TextPrefix", r, c, g);
            n += Patch(typeof(WinPx), "Box", "TextPrefix", r, s, g);
            n += Patch(typeof(WinPx), "Box", "TextPrefix", r, c, g);
            n += Patch(typeof(WinPx), "TextField", "FieldPrefix", r, s, typeof(int), g);
            n += Patch(typeof(CrispText), "Label", "HudPrefix", r, c, g);
            n += Patch(typeof(CrispText), "LabelPlain", "HudPrefix", r, c, g);
            n += Patch(typeof(CrispText), "LabelOutlined", "HudPrefix", r, c, g);
            n += Patch(typeof(WinPx), "DrawTexture", "FillPrefix", r, typeof(Texture));
            n += Patch(typeof(WinPx), "Frame", "FramePrefix", r, typeof(float), typeof(Texture));
            return n;
        }

        /// Writes what was drawn; how many rows, -1 when no whole frame came.
        public static int Save(string path)
        {
            bool taken = _frame > 0 && Time.frameCount > _frame;
            Off();
            if (!taken) return -1;
            File.WriteAllText(path, "screen\t" + Screen.width + "\t" + Screen.height + "\t" + (_visible != null ? "clip" : "noclip") + "\n" + Rows, new UTF8Encoding(false));
            Rows.Length = 0;
            return _count;
        }

        private static void Off()
        {
            if (_harmony != null) _harmony.UnpatchSelf();
            _harmony = null;
        }

        private static int Patch(Type type, string method, string prefix, params Type[] args)
        {
            MethodInfo m = type.GetMethod(method, BindingFlags.Static | BindingFlags.Public, null, args, null);
            if (m == null) return 0;
            _harmony.Patch(m, Own(prefix));
            return 1;
        }

        private static HarmonyMethod Own(string name) { return new HarmonyMethod(typeof(TextProbe).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)); }

        /// The menu over the whole screen is opaque, its ground no fill of ours: a "cover" row says that what came before
        /// it (the HUD) can't be seen.
        private static void WindowPrefix(object __instance)
        {
            _window = true;
            try
            {
                if (Taking() && (bool)_covers.GetValue(__instance)) Row("cover", new Rect(0f, 0f, Screen.width, Screen.height), new Rect(0f, 0f, Screen.width, Screen.height), 0f, "---", Color.black, "");
            }
            catch (Exception e) { Failed(e); }
        }

        private static void OtherWindowPrefix() { _window = true; }
        private static void WindowDone() { _window = false; }   // a finalizer: also when the menu threw
        private static void InputsPrefix() { _inputs = true; }
        private static void InputsDone() { _inputs = false; }

        private static bool Taking()
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.Repaint) return false;
            if (_frame == 0) _frame = Time.frameCount + 1;   // this one may be half drawn
            return Time.frameCount == _frame;
        }

        private static void TextPrefix(Rect __0, object __1, GUIStyle __2) { Text("text", __0, __1, __2); }
        private static void FieldPrefix(Rect __0, string __1, GUIStyle __3) { Text("field", __0, __1, __3); }

        private static void HudPrefix(Rect __0, GUIContent __1, GUIStyle __2)
        {
            if (WinPx.K == 1f) Text("text", __0, __1, __2);   // in the window it goes on to WinPx
        }

        private static void FillPrefix(Rect __0) { Shape("fill", __0); }
        private static void FramePrefix(Rect __0) { Shape("frame", __0); }

        private static void Text(string kind, Rect r, object what, GUIStyle s)
        {
            try
            {
                if (!Taking() || s == null) return;
                GUIContent c = what as GUIContent;
                if (c == null) { One.text = what as string ?? ""; c = One; }
                if (string.IsNullOrEmpty(c.text)) return;
                float k = Hud ? GUI.matrix.m00 : WinPx.K;
                RectOffset p = s.padding;
                float room = r.width - p.left - p.right, high = r.height - p.top - p.bottom;
                Vector2 size = WinPx.CalcSize(s, c);
                float w = size.x - p.left - p.right, h = size.y - p.top - p.bottom;
                bool wraps = s.wordWrap && w > room;
                if (wraps) { w = room; h = WinPx.CalcHeight(s, c, r.width) - p.top - p.bottom; }
                int a = (int)s.alignment;
                Rect ink = new Rect(TextInk.Start(r.x + p.left, room, w, a % 3) + s.contentOffset.x,
                                    TextInk.Start(r.y + p.top, high, h, a / 3) + s.contentOffset.y, w, h);
                Color tint = GUI.color * s.normal.textColor;
                Row(kind, Px(r), Px(ink), CrispText.BaseSize(s) * k, (wraps ? "w" : "-") + (s.clipping == TextClipping.Clip ? "c" : "-") + "lmr"[a % 3] + (_inputs ? "i" : ""), tint, c.text);
            }
            catch (Exception e) { Failed(e); }
        }

        private static void Shape(string kind, Rect r)
        {
            try
            {
                if (Taking() && GUI.color.a > 0f) Row(kind, Px(r), Px(r), 0f, "---", GUI.color, "");
            }
            catch (Exception e) { Failed(e); }
        }

        private static void Failed(Exception e)
        {
            Rows.Append("error\t").Append(TextInk.OneLine(e.Message)).Append('\n');
        }

        /// Outside the windows at scale 1: drawn through the HUD's matrix, in no group.
        private static bool Hud { get { return !_window && WinPx.K == 1f; } }

        /// A rect as it is handed to WinPx, on the screen: units in the window, the HUD's own under its matrix.
        private static Rect Px(Rect r) { return Screened(Hud ? r : new Rect(r.x * WinPx.K, r.y * WinPx.K, r.width * WinPx.K, r.height * WinPx.K)); }

        private static Rect Screened(Rect r)
        {
            if (Hud)   // no group, a scale and a shift
            {
                Matrix4x4 m = GUI.matrix;
                return new Rect(r.x * m.m00 + m.m03, r.y * m.m11 + m.m13, r.width * m.m00, r.height * m.m11);
            }
            Vector2 at = GUIUtility.GUIToScreenPoint(new Vector2(r.x, r.y));
            return new Rect(at.x, at.y, r.width, r.height);
        }

        private static void Row(string kind, Rect field, Rect ink, float size, string how, Color c, string text)
        {
            _count++;
            Rect clip = _visible != null && !Hud ? Screened((Rect)_visible.GetValue(null, null)) : new Rect(0f, 0f, Screen.width, Screen.height);
            Rows.Append(kind);
            Add(field); Add(ink); Add(clip);
            Rows.Append('\t').Append(N(size)).Append('\t').Append(how);
            Rows.Append('\t').Append(N(c.r * 255f)).Append('\t').Append(N(c.g * 255f)).Append('\t').Append(N(c.b * 255f)).Append('\t').Append(c.a.ToString("0.00", CultureInfo.InvariantCulture));
            Rows.Append('\t').Append(TextInk.OneLine(text)).Append('\n');
        }

        private static void Add(Rect r)
        {
            Rows.Append('\t').Append(N(r.x)).Append('\t').Append(N(r.y)).Append('\t').Append(N(r.width)).Append('\t').Append(N(r.height));
        }

        private static string N(float v) { return v.ToString("0.#", CultureInfo.InvariantCulture); }
    }
}
