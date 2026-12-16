using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Draws a Data/RollingNumber (T-0752): digits right-aligned to a rect's
    // right edge; one that changes slides down and out while the new one
    // comes from above, clipped to the row. HUD draws only (CrispText);
    // nothing allocates (shared cells, ten cached digit texts).
    // ------------------------------------------------------------------
    public static class RollDraw
    {
        private static readonly RollCell[] Cells = new RollCell[RollingNumber.MaxDigits];
        private static readonly GUIContent[] Digit = MakeDigits();

        private static GUIContent[] MakeDigits()
        {
            GUIContent[] d = new GUIContent[10];
            for (int i = 0; i < 10; i++) d[i] = new GUIContent(i.ToString());
            return d;
        }

        /// The width the number takes now (the longer of its old and new while it rolls).
        /// A line: the text before, the rolling number, the text after, left to right from r.x.
        public static void DrawLine(Rect r, GUIContent before, RollingNumber n, GUIContent after, GUIStyle style, float now, bool outlined)
        {
            float x = r.x;
            if (before != null && before.text.Length > 0)
            {
                float bw = CrispText.CalcSize(style, before).x;
                Text(new Rect(x, r.y, bw, r.height), before, style, outlined);
                x += bw;
            }
            float nw = Width(n, style, now);
            Draw(new Rect(x, r.y, nw, r.height), n, style, now, outlined);
            x += nw;
            if (after != null && after.text.Length > 0)
                Text(new Rect(x, r.y, Mathf.Max(0f, r.xMax - x), r.height), after, style, outlined);
        }

        private static void Text(Rect r, GUIContent c, GUIStyle style, bool outlined)
        {
            if (outlined) CrispText.LabelOutlined(r, c, style);
            else CrispText.Label(r, c, style);
        }

        public static float Width(RollingNumber n, GUIStyle style, float now)
        {
            int cnt = n.Fill(now, Cells);
            return cnt * CrispText.CalcSize(style, Digit[0]).x;
        }

        /// `r`: the row; the number ends at r.xMax.
        public static void Draw(Rect r, RollingNumber n, GUIStyle style, float now, bool outlined = false)
        {
            int cnt = n.Fill(now, Cells);
            float dw = CrispText.CalcSize(style, Digit[0]).x;
            float x = r.xMax - cnt * dw;
            bool rolling = n.Rolling(now);
            if (rolling) WinPx.BeginGroup(r);
            for (int i = 0; i < cnt; i++)
            {
                RollCell c = Cells[i];
                float cx = rolling ? x - r.x + i * dw : x + i * dw;
                float top = rolling ? 0f : r.y;
                if (c.Old == c.New)
                {
                    if (c.New >= 0) Text(new Rect(cx, top, dw, r.height), Digit[c.New], style, outlined);
                    continue;
                }
                float h = r.height;
                if (c.Old >= 0) Text(new Rect(cx, top + c.Offset * h, dw, h), Digit[c.Old], style, outlined);
                if (c.New >= 0) Text(new Rect(cx, top + (c.Offset - 1f) * h, dw, h), Digit[c.New], style, outlined);
            }
            if (rolling) WinPx.EndGroup();
        }
    }
}
