using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The first-open box "Overlay features" (T-0786; mock docs/mocks/T-0712-first-open.html
    // first, all, empty): the first time the practice file's menu opens, one box over the
    // real Practice page - Spots always, a tick each for Timing, Views, 100%, Paint, Game and
    // Online (all off), A = everything / nothing, ENTER continues; never shown again. The
    // ticks work at once (the tabs behind follow them); the same ticks live on Settings >
    // GENERAL. The run file has none of this (no practice file: no box, nothing hidden).
    // ------------------------------------------------------------------
    public sealed partial class MainWindowModule
    {
        private static readonly GUIContent FeatTitle = new GUIContent("Overlay features");
        private static readonly GUIContent FeatSpots = new GUIContent("Spots");
        private static readonly GUIContent FeatSpotsNote = new GUIContent(FeatureSet.Note(Feature.None));
        private static readonly GUIContent FeatAlways = new GUIContent("ALWAYS");
        private static readonly GUIContent FeatKeyA = new GUIContent("A");
        private static readonly GUIContent FeatEverything = new GUIContent("EVERYTHING");
        private static readonly GUIContent FeatNothing = new GUIContent("NOTHING");
        private static readonly GUIContent[] FeatNames = FeatureContents(false);
        private static readonly GUIContent[] FeatNotes = FeatureContents(true);

        private static GUIContent[] FeatureContents(bool notes)
        {
            GUIContent[] a = new GUIContent[FeatureSet.Count];
            for (int i = 0; i < a.Length; i++)
            {
                Feature f = FeatureSet.At(i);
                a[i] = new GUIContent(notes ? FeatureSet.Note(f) : FeatureSet.Name(f));
            }
            return a;
        }

        /// The box shows: practice file loaded, not answered, no send question before it.
        private bool FeatureBoxOn
        {
            get { return Ctx != null && Ctx.Features != null && PracticePack.Loaded && !Ctx.Features.Asked && !Asking; }
        }

        /// ENTER continues, A takes everything / nothing - wherever the key event arrives, and only
        /// while the box is on (the practice file loaded, not answered): the run file's keys are
        /// never read (FeatureBox.Decide, tested).
        private void FeatureKeys()
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.KeyDown) return;
            FeatureBoxKey k = FeatureBox.Decide(FeatureBoxOn, e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter,
                                                e.keyCode == KeyCode.A, e.control || e.alt || e.shift, GUIUtility.keyboardControl != 0);
            if (k == FeatureBoxKey.Answer) { e.Use(); AnswerFeatures("Enter"); }
            else if (k == FeatureBoxKey.Toggle) { e.Use(); FeaturesAll(); }
        }

        // The shade over the page behind the box (the mock's .shade, 72%); the page is not drawn
        // while the box is up, so no click, wheel or key reaches it (T-0786, I-0223).
        private static readonly Color FeatShade = new Color(0f, 0f, 0f, 0.72f);
        private static readonly Color FeatNote = new Color(0.659f, 0.659f, 0.659f, 1f);   // #a8a8a8, as the mock's tag
        private const int FeatNoteSize = 12;
        private float _featNameW = -1f;

        private void DrawFeatureShade(Rect r) { MenuRows.Fill(r, FeatShade); }

        /// The page under the box (T-0812): drawn on a repaint only and disabled, so it
        /// is seen dimmed but takes nothing; then the shade over it.
        private bool _pageUnderFailed;

        private void DrawPageUnderBox(OverlayModule tab, Rect r, bool shade)
        {
            if (FeatureBox.DrawPageUnder(Event.current != null && Event.current.type == EventType.Repaint))
            {
                bool was = GUI.enabled;
                GUI.enabled = false;
                try { if (!_pageUnderFailed) DrawTabPage(tab, r); }
                catch (System.Exception ex)
                {
                    _pageUnderFailed = true;   // once: the box goes on over a plain shade
                    Ctx.Log.LogWarning("Settings: the page under the features box failed (" + ex.Message + ") - not drawn again.");
                }
                finally { GUI.enabled = was; }
            }
            if (shade) DrawFeatureShade(r);
        }

        /// One left edge for every note: the widest name and a gap.
        private float FeatNoteX()
        {
            if (_featNameW < 0f)
            {
                float w = MenuRows.Width(FeatSpots, MenuRows.LabelSize, false);
                for (int i = 0; i < FeatNames.Length; i++) w = Mathf.Max(w, MenuRows.Width(FeatNames[i], MenuRows.LabelSize, false));
                _featNameW = w + 14f;
            }
            return _featNameW;
        }

        private void FeaturesAll()
        {
            OverlayFeatures f = Ctx.Features;
            bool to = !f.AllOn;
            f.SetAll(to);
            Ctx.Log.LogInfo("Settings: overlay features box - " + (to ? "everything" : "nothing") + " ticked.");
        }

        private void AnswerFeatures(string by)
        {
            OverlayFeatures f = Ctx.Features;
            f.Answered();
            Ctx.Log.LogInfo("Settings: overlay features box answered (" + by + "), timing " + Onoff(f, Feature.Timing) + ", views " + Onoff(f, Feature.Views)
                            + ", 100% " + Onoff(f, Feature.Collect) + ", paint " + Onoff(f, Feature.Paint) + ", game " + Onoff(f, Feature.Game) + ", online " + Onoff(f, Feature.Online) + ".");
        }

        private static string Onoff(OverlayFeatures f, Feature x) { return f.On(x) ? "on" : "off"; }

        /// The page under the first-open box is Practice (the mock and T-0786), whatever tab was last in use: the
        /// box is modal and shown once, so nothing is lost by it (T-0906).
        private void PracticeUnderBox(System.Collections.Generic.List<OverlayModule> tabs)
        {
            if (!FeatureBoxOn) return;
            for (int i = 0; i < tabs.Count; i++)
                if (tabs[i].Id == "practice") { _active = i; return; }
        }

        /// The box, centred over `area` (the tab's body, local coordinates).
        private void DrawFeatureBox(Rect area)
        {
            if (!FeatureBoxOn) return;
            FeatureKeys();
            if (!FeatureBoxOn) return;   // answered by the key above
            OverlayFeatures feats = Ctx.Features;
            float bw = FeatureBox.Width(area.width);
            // The mock's box (T-0712-first-open .fbox, measured at 1920 x 1080: 760 x 464 px): a 1 px edge and 32 px of
            // padding (33 to the content), the title line 28 + 14, seven 44 px rows, 26, the 22 px footer line (T-0906).
            float row = MenuRows.RowH, pad = MenuFrame.Units(33f), titleH = MenuFrame.Units(28f), footH = MenuFrame.Units(22f);
            float bh = MenuFrame.Units(FeatureBox.HeightPx(FeatureSet.Count));   // 464 px
            Rect box = new Rect((area.width - bw) * 0.5f, Mathf.Max(8f, (area.height - bh) * 0.25f), bw, bh);
            MenuRows.Fill(box, MenuRows.BoxBg);
            MenuRows.Frame(box, MenuRows.BoxEdge);   // the mock's 1 px grey edge (T-0812)
            float x = box.x + pad, right = box.xMax - pad, y = box.y + pad;
            MenuRows.Text(new Rect(x, y, right - x, titleH), FeatTitle, 18, TextAnchor.MiddleLeft, MenuRows.White, false);
            y += MenuFrame.Units(42f);

            // Spots: always there
            float sw = MenuRows.Width(FeatSpots, MenuRows.LabelSize, false);
            MenuRows.Text(new Rect(x, y, sw + 2f, row), FeatSpots, MenuRows.LabelSize, TextAnchor.MiddleLeft, MenuRows.White, false);
            float nx = x + FeatNoteX();
            MenuRows.Text(new Rect(nx, y + 1f, right - nx - 100f, row), FeatSpotsNote, FeatNoteSize, TextAnchor.MiddleLeft, FeatNote, false);
            MenuRows.Text(new Rect(right - 80f, y, 80f, row), FeatAlways, 10, TextAnchor.MiddleRight, MenuRows.Grey, false);
            y += row;

            for (int i = 0; i < FeatureSet.Count; i++)
            {
                Feature f = FeatureSet.At(i);
                bool on = feats.On(f);
                Rect r = new Rect(x, y, right - x, row);
                MenuRows.RowLine(x, y, right - x);
                // no hover light: the mock has none on a row (T-0906)
                Color tint = MenuRows.White;
                float lw = MenuRows.Width(FeatNames[i], MenuRows.LabelSize, false);
                MenuRows.Text(new Rect(x, y, lw + 2f, row), FeatNames[i], MenuRows.LabelSize, TextAnchor.MiddleLeft, tint, false);
                MenuRows.Text(new Rect(nx, y + 1f, right - nx - 40f, row), FeatNotes[i], FeatNoteSize, TextAnchor.MiddleLeft, FeatNote, false);
                MenuRows.Tick(right, y + row * 0.5f, on, false);   // its right edge on the content's (the mock's 33 px)
                if (MenuRows.Click(r))
                {
                    feats.Change(f, !on);
                    Ctx.Log.LogInfo("Settings: overlay feature " + FeatureSet.Name(f) + " " + (feats.On(f) ? "on" : "off") + ".");
                }
                y += row;
            }

            // footer: A EVERYTHING / NOTHING at the left, ENTER CONTINUE at the right
            y += MenuFrame.Units(26f);
            GUIContent all = feats.AllOn ? FeatNothing : FeatEverything;
            float kw = MenuRows.Width(FeatKeyA, 10, false) + 12f;
            Rect allR = new Rect(x, y, kw + 12f + MenuRows.Width(all, 15, false) + 4f, footH);
            Color allTint = MenuRows.Hint(true, MenuRows.Hot(allR));
            MenuRows.KeyCap(x, y + footH * 0.5f, FeatKeyA, allTint);
            MenuRows.Text(new Rect(x + kw + 12f, y, allR.width, footH), all, 15, TextAnchor.MiddleLeft, allTint, false);
            if (MenuRows.Click(allR)) FeaturesAll();

            float cw = MenuRows.Width(BoxContinue, 15, false), ew = MenuRows.Width(BoxEnter, 10, false) + 12f;
            Rect go = new Rect(right - cw - 12f - ew, y, cw + 12f + ew, footH);
            bool hot2 = MenuRows.Hot(go);
            Color tint2 = hot2 ? MenuRows.Hover : MenuRows.White;
            MenuRows.KeyCap(go.x, y + footH * 0.5f, BoxEnter, tint2);
            MenuRows.Text(new Rect(go.x + ew + 12f, y, cw + 2f, footH), BoxContinue, 15, TextAnchor.MiddleLeft, tint2, false);
            if (MenuRows.Click(go)) AnswerFeatures("CONTINUE");
        }
    }
}
