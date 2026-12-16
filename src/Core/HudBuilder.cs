using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Collects the HUD text for one refresh.
    //
    // WHY THIS EXISTS: OnGUI runs several times per frame, so building
    // strings there is the documented cause of the ~1/sec GC spike this
    // project already hit once. Modules therefore write their lines here
    // on the throttled Tick (10 Hz), OnGUI only reads the cached result,
    // and the GUIContent objects are reused between refreshes instead of
    // being reallocated.
    //
    // Each Pair is matched to its Settings switch (Data/HudLines) by the
    // module writing it (Source, set by the host) and its label, so a
    // module needs no change for its lines to be switchable.
    //
    // A value that offers the trend colour (HudLines.Trend, T-0023) is
    // written with its number too (the Pair overload); with Trend on in
    // Edit HUD its tracker (Data/HudTrend) reads it on this tick, and the
    // column / a placed value draws the slot in TrendAt's colour.
    // ------------------------------------------------------------------
    public sealed class HudBuilder
    {
        private readonly List<GUIContent> _lines = new List<GUIContent>();
        private int _count;

        // What each slot's Pair text was built from: the same label, value
        // and wording at the same slot keep the text as it is, so an
        // unchanged line costs no string (the label padding was one new
        // string per line, ten times a second).
        private readonly List<string> _builtLabel = new List<string>();
        private readonly List<string> _builtValue = new List<string>();
        private readonly List<bool> _builtCompact = new List<bool>();
        private readonly List<int> _builtText = new List<int>();   // HudWidgets.TextVersion it was built with

        // The HUD customiser's view of a slot (Core/HudWidgets): which
        // HudLines entry wrote it (-1: not a switchable line), its label,
        // and what the column / a widget shows: the value only, with the
        // runner's text around it (T-0018).
        private readonly List<int> _lineIndex = new List<int>();
        private readonly List<GUIContent> _labelC = new List<GUIContent>();
        private readonly List<GUIContent> _valueC = new List<GUIContent>();
        private readonly List<int> _trend = new List<int>();   // TrendState, or -1: no trend colour
        // A placed value draws its heading on its own line (T-0757): the
        // value with only the text after it, and a colour the module gives
        // (the live delta's ahead / behind; alpha 0: none).
        private readonly List<GUIContent> _bareC = new List<GUIContent>();
        private readonly List<Color> _tint = new List<Color>();
        private static readonly Color NoTint = new Color(0f, 0f, 0f, 0f);

        // A slot whose number rolls when it changes (a tracked item, T-0752):
        // the number, and the runner's text before and after it; null = a plain slot.
        private readonly List<RollingNumber> _roll = new List<RollingNumber>();
        private readonly List<GUIContent> _preC = new List<GUIContent>();
        private readonly List<GUIContent> _sufC = new List<GUIContent>();
        private readonly RollingNumber[] _rolls = new RollingNumber[HudLines.All.Length];   // by HudLines index
        private readonly bool[] _rollSeen = new bool[HudLines.All.Length];

        // One tracker per HudLines entry that offers the trend colour.
        private readonly TrendTracker[] _trackers = new TrendTracker[HudLines.All.Length];

        public int Count { get { return _count; } }

        /// The [HUD] switches; null = everything shown, normal wording.
        public HudSettings Settings;

        /// Id of the module contributing now (ModuleHost sets it).
        public string Source;

        /// Fewer words: modules that word their lines read this.
        public bool Compact { get { return Settings != null && Settings.Compact; } }

        /// Whether a line of the contributing module is on - for a module
        /// that would rather not build a line nobody sees.
        public bool Shows(string label)
        {
            return Settings == null || Settings.Shows(HudLines.Find(Source, label));
        }

        public void Begin()
        {
            _count = 0;
        }

        // Reuses the GUIContent at this slot when one already exists, so a
        // steady-state HUD allocates nothing after the first few frames.
        public void Line(string text)
        {
            if (text == null) text = "";

            if (_count < _lines.Count)
            {
                _lines[_count].text = text;
                _builtLabel[_count] = null;   // not a Pair's text
                _lineIndex[_count] = -1;
                _trend[_count] = -1;
                _roll[_count] = null;
                _tint[_count] = NoTint;
            }
            else
            {
                _lines.Add(new GUIContent(text));
                _builtLabel.Add(null);
                _builtValue.Add(null);
                _builtCompact.Add(false);
                _builtText.Add(-1);
                _lineIndex.Add(-1);
                _labelC.Add(new GUIContent(""));
                _valueC.Add(new GUIContent(""));
                _trend.Add(-1);
                _roll.Add(null);
                _preC.Add(new GUIContent(""));
                _sufC.Add(new GUIContent(""));
                _bareC.Add(new GUIContent(""));
                _tint.Add(NoTint);
            }

            _count++;
        }

        public void Pair(string label, string value)
        {
            int idx = HudLines.Find(Source, label);
            if (Settings != null && !Settings.Shows(idx)) return;
            PairAt(idx, label, value);
        }

        /// A value shown whatever the runner's switch: the practice file's
        /// title (T-0739, rule 12's label - always in the HUD).
        public void PairAlways(string label, string value)
        {
            PairAt(HudLines.Find(Source, label), label, value);
        }

        /// A count that rolls when it changes (a tracked item): `value` is its
        /// text (the number), `name` what a row beside it is called. The
        /// runner's text before and after it is drawn around the rolling digits.
        public void PairRoll(string label, string name, string value, int number)
        {
            int idx = HudLines.Find(Source, label);
            if (Settings != null && !Settings.Shows(idx)) { if (idx >= 0) _rollSeen[idx] = false; return; }   // ticked again: the current number at once
            int slot = PairAt(idx, label, value);
            if (idx < 0) return;
            RollingNumber r = _rolls[idx];
            if (r == null) _rolls[idx] = r = new RollingNumber();
            if (!_rollSeen[idx]) { r.Reset(number); _rollSeen[idx] = true; }
            else r.Set(number, Time.unscaledTime);
            _roll[slot] = r;
            if (name != null && !string.Equals(_labelC[slot].text, name)) _labelC[slot].text = name;
            string pre = Widgets != null ? Widgets.BeforeOf(idx) : "", suf = Widgets != null ? Widgets.AfterOf(idx) : "";
            if (!string.Equals(_preC[slot].text, pre)) _preC[slot].text = pre;
            if (!string.Equals(_sufC[slot].text, suf)) _sufC[slot].text = suf;
        }

        /// A line that is not on screen for a while rolls again from its next number (a new reading, not a step).
        public void ForgetRoll(string module, string label)
        {
            int idx = HudLines.Find(module, label);
            if (idx >= 0) _rollSeen[idx] = false;
        }

        /// A slot's rolling number, or null (a plain line).
        public RollingNumber RollAt(int index) { return _roll[index]; }
        /// The runner's text before / after a rolling slot's number.
        public GUIContent PrefixAt(int index) { return _preC[index]; }
        public GUIContent SuffixAt(int index) { return _sufC[index]; }

        /// A value drawn in `colour` where it is placed on its own (T-0757:
        /// the live delta in the timer's ahead / behind colour).
        public void Pair(string label, string value, Color colour)
        {
            int idx = HudLines.Find(Source, label);
            if (Settings != null && !Settings.Shows(idx)) return;
            int slot = PairAt(idx, label, value);
            _tint[slot] = colour;
        }

        /// A value that rises and falls, with the number it shows: coloured
        /// by its trend when the runner switched that on (T-0023).
        public void Pair(string label, string value, float number)
        {
            int idx = HudLines.Find(Source, label);
            if (Settings != null && !Settings.Shows(idx)) return;
            int slot = PairAt(idx, label, value);
            if (idx < 0 || !HudLines.All[idx].Trend) return;
            TrendTracker t = _trackers[idx];
            if (Widgets == null || !Widgets.TrendOn(idx))
            {
                if (t != null) t.Reset();
                return;
            }
            if (t == null) _trackers[idx] = t = new TrendTracker();
            _trend[slot] = (int)t.Update(number, Time.unscaledTime);
        }

        // The slot's text (kept when nothing changed); returns the slot.
        private int PairAt(int idx, string label, string value)
        {
            if (label == null) label = "";
            if (value == null) value = "";
            bool compact = Compact;
            int text = Widgets != null ? Widgets.TextVersion : 0;
            int slot = _count;
            if (slot < _lines.Count && _builtLabel[slot] != null && _builtCompact[slot] == compact && _lineIndex[slot] == idx &&
                _builtText[slot] == text && string.Equals(_builtLabel[slot], label) && string.Equals(_builtValue[slot], value))
            {
                _trend[slot] = -1;
                _tint[slot] = NoTint;
                _count++;
                return slot;
            }
            Line(HudLines.Pair(label, value, compact));
            _builtLabel[slot] = label;
            _builtValue[slot] = value;
            _builtCompact[slot] = compact;
            _builtText[slot] = text;
            _lineIndex[slot] = idx;
            _labelC[slot].text = label;
            // The value only (author, 2026-10-05), unless the label is what
            // tells it apart: a line that gathers several labelled values
            // (100% totals) or one with no switch of its own.
            string shown = value.Trim();
            if (label.Length > 0 && (idx < 0 || HudLines.All[idx].Label == null)) shown = label + " " + shown;
            _valueC[slot].text = Widgets != null ? Widgets.Decorate(idx, shown) : shown;
            _bareC[slot].text = Widgets != null ? Widgets.DecorateAfter(idx, shown) : shown;
            _trend[slot] = -1;
            _tint[slot] = NoTint;
            return slot;
        }

        /// The HudLines index of the line a slot holds, or -1.
        public int LineIndex(int index) { return _lineIndex[index]; }
        public GUIContent LabelAt(int index) { return _labelC[index]; }
        /// What the column and a widget show for a slot.
        public GUIContent ValueAt(int index) { return _valueC[index]; }
        /// What a placed value shows under its heading: the value and the text after it.
        public GUIContent BareAt(int index) { return _bareC[index]; }
        /// A slot's own colour (alpha 0: none).
        public Color TintAt(int index) { return _tint[index]; }
        /// A slot's trend (TrendState as int), or -1: drawn in its normal colour.
        public int TrendAt(int index) { return _trend[index]; }

        /// The HUD customiser: which values are placed on their own, and
        /// the runner's text around each.
        public HudWidgets Widgets;

        public GUIContent At(int index)
        {
            return _lines[index];
        }
    }
}
