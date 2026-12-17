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

        /// ENTER continues, A takes everything / nothing - wherever the key event arrives.
        private void FeatureKeys()
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.KeyDown) return;
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { e.Use(); AnswerFeatures("Enter"); }
            else if (e.keyCode == KeyCode.A && !e.control && !e.alt && !e.shift) { e.Use(); FeaturesAll(); }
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

        /// The box, centred over `area` (the tab's body, local coordinates).
        private void DrawFeatureBox(Rect area)
        {
            FeatureKeys();
            if (!FeatureBoxOn) return;   // answered by the key above
            OverlayFeatures feats = Ctx.Features;
            float bw = Mathf.Min(620f, area.width - 40f);
            float row = MenuRows.RowH, pad = 24f;
            float bh = pad + 36f + row * (1 + FeatureSet.Count) + 14f + 40f + pad * 0.5f;
            Rect box = new Rect((area.width - bw) * 0.5f, Mathf.Max(8f, (area.height - bh) * 0.25f), bw, bh);
            MenuRows.Fill(box, MenuRows.BoxBg);
            float x = box.x + pad, right = box.xMax - pad, y = box.y + pad;
            MenuRows.Text(new Rect(x, y, right - x, 30f), FeatTitle, 18, TextAnchor.MiddleLeft, MenuRows.White, false);
            y += 36f;

            // Spots: always there
            float sw = MenuRows.Width(FeatSpots, MenuRows.LabelSize, false);
            MenuRows.Text(new Rect(x, y, sw + 2f, row), FeatSpots, MenuRows.LabelSize, TextAnchor.MiddleLeft, MenuRows.White, false);
            MenuRows.Text(new Rect(x + sw + 14f, y + 1f, right - x - sw - 100f, row), FeatSpotsNote, 10, TextAnchor.MiddleLeft, MenuRows.Grey, false);
            MenuRows.Text(new Rect(right - 80f - MenuRows.Inset, y, 80f, row), FeatAlways, 10, TextAnchor.MiddleRight, MenuRows.Grey, false);
            y += row;

            for (int i = 0; i < FeatureSet.Count; i++)
            {
                Feature f = FeatureSet.At(i);
                bool on = feats.On(f);
                Rect r = new Rect(x, y, right - x, row);
                MenuRows.RowLine(x, y, right - x);
                bool hot = MenuRows.Hot(r);
                Color tint = hot ? MenuRows.Hover : MenuRows.White;
                float lw = MenuRows.Width(FeatNames[i], MenuRows.LabelSize, false);
                MenuRows.Text(new Rect(x, y, lw + 2f, row), FeatNames[i], MenuRows.LabelSize, TextAnchor.MiddleLeft, tint, false);
                MenuRows.Text(new Rect(x + lw + 14f, y + 1f, right - x - lw - 40f, row), FeatNotes[i], 10, TextAnchor.MiddleLeft, MenuRows.Grey, false);
                MenuRows.Tick(right - MenuRows.Inset, y + row * 0.5f, on, hot);
                if (MenuRows.Click(r))
                {
                    feats.Change(f, !on);
                    Ctx.Log.LogInfo("Settings: overlay feature " + FeatureSet.Name(f) + " " + (feats.On(f) ? "on" : "off") + ".");
                }
                y += row;
            }

            // footer: A EVERYTHING / NOTHING at the left, ENTER CONTINUE at the right
            y += 14f;
            GUIContent all = feats.AllOn ? FeatNothing : FeatEverything;
            float kw = MenuRows.KeyCap(x, y + 13f, FeatKeyA, MenuRows.White);
            Rect allR = new Rect(x, y, kw + 12f + MenuRows.Width(all, 15, false) + 4f, 26f);
            bool aHot = MenuRows.Hot(allR);
            MenuRows.Text(new Rect(x + kw + 12f, y, allR.width, 26f), all, 15, TextAnchor.MiddleLeft, aHot ? MenuRows.Hover : MenuRows.White, false);
            if (MenuRows.Click(allR)) FeaturesAll();

            float cw = MenuRows.Width(BoxContinue, 15, false), ew = MenuRows.Width(BoxEnter, 10, false) + 12f;
            Rect go = new Rect(right - cw - 12f - ew, y, cw + 12f + ew, 26f);
            bool hot2 = MenuRows.Hot(go);
            Color tint2 = hot2 ? MenuRows.Hover : MenuRows.White;
            MenuRows.KeyCap(go.x, y + 13f, BoxEnter, tint2);
            MenuRows.Text(new Rect(go.x + ew + 12f, y, cw + 2f, 26f), BoxContinue, 15, TextAnchor.MiddleLeft, tint2, false);
            if (MenuRows.Click(go)) AnswerFeatures("CONTINUE");
        }
    }
}
