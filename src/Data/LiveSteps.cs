using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The steps panel of a live session (T-0499, author 2026-11-30): deter
    // sends a numbered list, the current step is highlighted, and each
    // step has answer buttons (Done / Can't / Help by default, or the
    // dev's own) plus an optional free-text reply. Pure, so it is tested;
    // Modules/LiveLinkModule draws it. Both directions ride the existing
    // bridge relay: the dev's `steps` / `step` / `stepsoff` commands come
    // in on /in, the runner's answers go out as `reply ...` lines on /out.
    //
    //   steps Walk to the cave | Open the map ~ Done,Can't | Say what you see ~ Done
    //   step 2
    //   stepsoff
    // Replies: `reply step 2 "Open the map": Done`, `reply step 2: free text`
    // ------------------------------------------------------------------
    public sealed class LiveSteps
    {
        public const int MaxSteps = 12;
        public const int MaxButtons = 4;
        public const int MaxStepText = 200;
        public const int MaxButtonText = 16;
        public const int MaxReply = 200;
        public static readonly string[] DefaultButtons = { "Done", "Can't", "Help" };

        public sealed class Step
        {
            public string Text;
            public string[] Buttons;
            public string Answer;   // the runner's button, null until answered
        }

        private readonly List<Step> _steps = new List<Step>();
        private int _current;       // 0-based

        public int Count { get { return _steps.Count; } }
        public int Current { get { return _current; } }
        public bool Active { get { return _steps.Count > 0; } }
        /// Bumped on every change, so the drawing rebuilds its text only then.
        public int Version { get { return _version; } }
        private int _version;
        public Step this[int i] { get { return _steps[i]; } }

        public void Clear()
        {
            _steps.Clear();
            _current = 0;
            _version++;
        }

        /// Parses `Step one | Step two ~ Yes,No | ...` and replaces the list
        /// (current = the first). False with the reason when nothing usable.
        public bool Set(string text, out string why)
        {
            why = null;
            List<Step> parsed = new List<Step>();
            string[] items = (text ?? "").Split('|');
            for (int i = 0; i < items.Length && parsed.Count < MaxSteps; i++)
            {
                string item = items[i].Trim();
                if (item.Length == 0) continue;
                Step s = new Step();
                s.Buttons = DefaultButtons;
                string[] b = TrailingButtons(item, out item);
                if (b != null) s.Buttons = b;
                if (item.Length == 0) continue;
                s.Text = Cut(item, MaxStepText);
                parsed.Add(s);
            }
            if (parsed.Count == 0) { why = "steps <step> | <step> ~ Button,Button | ..."; return false; }
            _steps.Clear();
            _steps.AddRange(parsed);
            _current = 0;
            _version++;
            return true;
        }

        /// The ` ~ a,b` button list at the very end of an item, with `rest` the
        /// text before it; null (rest = the whole item) when the item does not
        /// end in one. A `~` inside the text ("Press ~ to open the console") is
        /// text: the list must be 1-4 labels of at most two short words each.
        public static string[] TrailingButtons(string item, out string rest)
        {
            rest = item;
            int tilde = item.LastIndexOf(" ~ ", StringComparison.Ordinal);
            if (tilde <= 0) return null;
            string[] parts = item.Substring(tilde + 3).Split(',');
            List<string> r = new List<string>();
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i].Trim();
                if (p.Length == 0) continue;
                if (p.Length > MaxButtonText || p.Split(' ').Length > 2) return null;
                r.Add(p);
            }
            if (r.Count == 0 || r.Count > MaxButtons) return null;
            rest = item.Substring(0, tilde).Trim();
            return r.ToArray();
        }

        private static string Cut(string s, int max)
        {
            return s.Length > max ? s.Substring(0, max) : s;
        }

        /// Makes step n (1-based) the current one. False when out of range.
        public bool SetCurrent(int n)
        {
            if (n < 1 || n > _steps.Count) return false;
            _current = n - 1;
            _version++;
            return true;
        }

        /// The runner pressed a button on the current step: records it and
        /// moves to the next step when it is "Done" (any other answer stays
        /// put: the dev decides with `step n`). Returns the reply line for
        /// the dev.
        public string Answer(string button)
        {
            if (!Active) return null;
            Step s = _steps[_current];
            s.Answer = button;
            _version++;
            string line = "reply step " + (_current + 1) + " \"" + s.Text + "\": " + button;
            if (string.Equals(button, DefaultButtons[0], StringComparison.OrdinalIgnoreCase) && _current < _steps.Count - 1)
                _current++;
            return line;
        }

        /// The runner's typed reply on the current step (or without a panel).
        /// Null when it is empty.
        public string Reply(string text)
        {
            string t = (text ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            if (t.Length == 0) return null;
            t = Cut(t, MaxReply);
            return Active ? "reply step " + (_current + 1) + ": " + t : "reply: " + t;
        }
    }
}
