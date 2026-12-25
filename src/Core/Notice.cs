using System;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The on-screen notices: short lines at the top centre for a few seconds.
    //
    // For what a runner must see when the window is CLOSED - a death
    // revive or F7 whose restore was refused otherwise only reached the
    // log (author, v0.22.1). With the window open a message belongs beside
    // the button that caused it, so modules show one only when no panel is
    // open. Drawn by Core/NoticeView; the text is set when it changes,
    // never built in OnGUI.
    //
    // The form (T-0761, docs/ui-pass.md 6.2, mock docs/mocks/T-0712-notices.html):
    // one line in up to three parts, always in this order - what happened
    // (a few white capitals), why or what to do (grey), and a key cap + word
    // only when the key goes straight there. The kind is the left edge:
    // none = it happened, red = it did not (the words say NOT), yellow =
    // something waits. Up to three stack (Data/NoticeStack); each fades.
    // A sentence (Show(text, seconds)) stays allowed for a text with no
    // short form: the practice file's lines until system 8, Dev lines.
    // ------------------------------------------------------------------
    public sealed class Notice
    {
        private readonly NoticeStack _stack = new NoticeStack();

        /// The window key (F2, as bound): the cap of a notice that opens a
        /// tab. Set once the host has its keys; "" = no cap and no jump.
        public Func<string> WindowKey;   // the window bind's name ("" unbound; "Shift + F2" a pair, T-0777)

        private bool _held;

        /// The game is starting: notices wait, unseen, until Release - one shown from the plugin's
        /// load was over before the title screen was up (T-1053).
        public void Hold() { _held = true; }
        public bool Held { get { return _held; } }

        /// The title screen is up: what waited shows now, each for its whole time.
        public void Release()
        {
            if (!_held) return;
            _held = false;
            _stack.Restart(Time.unscaledTime);
        }

        /// Where the open menu's tab names begin, in screen pixels (0 = no menu up): set by
        /// the window module; the notices stay clear of it (Data/NoticePlace).
        public Func<float> TabsTop;

        /// A box the notices never cover, in screen pixels (width 0 = none now): the run's code,
        /// set by run mode (T-2544; Data/NoticePlace.Clear).
        public Func<Rect> KeepClear;

        /// A second such box: the timer's card (T-2552), so a notice never runs under it.
        public Func<Rect> KeepClearToo;

        /// A sentence, drawn as it is, for `seconds` (no short form).
        public void Show(string text, float seconds)
        {
            text = text ?? "";
            if (text.Length == 0) return;
            NoticeStack.Entry e = _stack.Add(text, Time.unscaledTime, seconds, false);
            if (e == null) return;
            e.Kind = NoticeKind.Happened;
            e.Sentence = true;
            e.What = text;
            e.Why = e.Cap = e.Word = e.Go = e.GoRow = "";
            e.GoPage = -1;
        }

        /// What happened (capitals) and why or what to do (grey, may be "").
        public void Show(NoticeKind kind, string what, string why)
        {
            Fill(kind, what, why, "", "", "", -1, "", NoticeRules.Seconds(kind, why));
        }

        /// The same, staying at least `atLeast` seconds (a startup notice that
        /// may show during loading keeps its old time, T-0761 checker).
        public void Show(NoticeKind kind, string what, string why, float atLeast)
        {
            Fill(kind, what, why, "", "", "", -1, "", Math.Max(atLeast, NoticeRules.Seconds(kind, why)));
        }

        /// The same, with the window key's cap and `word`: the key opens the
        /// window on tab `tabId` (a module's Id) while the notice shows.
        public void ShowGo(NoticeKind kind, string what, string why, string tabId, string word)
        {
            Fill(kind, what, why, "", tabId ?? "", word ?? "", -1, "", NoticeRules.Seconds(kind, why));
        }

        /// ShowGo to a setting (T-0784): the key opens tab `tabId` on page `page` (-1 = the tab's
        /// own choice), with row `row` scrolled into view and lit a moment (Data/RowLight).
        public void ShowAt(NoticeKind kind, string what, string why, string tabId, string word, int page, string row)
        {
            Fill(kind, what, why, "", tabId ?? "", word ?? "", page, row ?? "", NoticeRules.Seconds(kind, why));
        }

        /// ShowAt, staying at least `atLeast` seconds.
        public void ShowAt(NoticeKind kind, string what, string why, string tabId, string word, int page, string row, float atLeast)
        {
            Fill(kind, what, why, "", tabId ?? "", word ?? "", page, row ?? "", Math.Max(atLeast, NoticeRules.Seconds(kind, why)));
        }

        /// ShowGo, staying at least `atLeast` seconds.
        public void ShowGo(NoticeKind kind, string what, string why, string tabId, string word, float atLeast)
        {
            Fill(kind, what, why, "", tabId ?? "", word ?? "", -1, "", Math.Max(atLeast, NoticeRules.Seconds(kind, why)));
        }

        /// The same, with a fixed key cap (a key that is not ours, ESC).
        public void ShowKey(NoticeKind kind, string what, string why, string cap, string word)
        {
            Fill(kind, what, why, cap ?? "", "", word ?? "", -1, "", NoticeRules.Seconds(kind, why));
        }

        /// A notice a key repeats (Compare to): stays RepeatSeconds from the last press.
        public void Repeat(string what, string why)
        {
            Fill(NoticeKind.Happened, what, why, "", "", "", -1, "", NoticeRules.RepeatSeconds);
        }

        private void Fill(NoticeKind kind, string what, string why, string cap, string go, string word, int page, string row, float seconds)
        {
            what = what ?? "";
            NoticeStack.Entry e = _stack.Add(KeyOf(kind, what), Time.unscaledTime, seconds, false);
            if (e == null) return;
            e.Kind = kind;
            e.Sentence = false;
            e.What = what;
            e.Why = why ?? "";
            e.Cap = cap;
            e.Go = go;
            e.GoPage = go.Length > 0 ? page : -1;
            e.GoRow = go.Length > 0 ? row : "";
            e.Word = word;
        }

        // The same headline of the same kind is the same notice: it replaces itself.
        private static string KeyOf(NoticeKind kind, string what) { return (int)kind + "|" + what; }

        /// A line that stays until Clear (the restart hold's): it keeps its slot.
        public void Pin(string text)
        {
            text = text ?? "";
            if (text.Length == 0) return;
            NoticeStack.Entry e = _stack.Add(text, Time.unscaledTime, 0f, true);
            if (e == null) return;
            e.Kind = NoticeKind.Waits;   // waits on the runner, in capitals like the rest (T-0815)
            e.Sentence = false;
            e.What = text;
            e.Why = e.Cap = e.Word = e.Go = "";
        }

        /// Takes a pinned (or any) line with this text down, if it shows.
        public void Clear(string text) { _stack.Remove(text ?? ""); }

        /// True while a line with this text shows (a pinned line's check).
        public bool Showing(string text) { return _stack.Has(text ?? ""); }

        /// True while anything shows.
        public bool Active
        {
            get
            {
                if (_held) return false;
                _stack.Expire(Time.unscaledTime);
                return _stack.Count > 0;
            }
        }

        /// The tab the window key opens now ("" = the window as usual).
        public string GoTab
        {
            get
            {
                if (_held || WindowKey == null || WindowKey().Length == 0) return "";
                return _stack.GoTab(Time.unscaledTime);
            }
        }

        /// The page the window key opens the tab on (-1 = the tab's own choice).
        public int GoPage
        {
            get
            {
                NoticeStack.Entry e = _stack.Going(Time.unscaledTime);
                return e != null ? e.GoPage : -1;
            }
        }

        /// The row the window key lights there ("" = none).
        public string GoRow
        {
            get
            {
                NoticeStack.Entry e = _stack.Going(Time.unscaledTime);
                return e != null ? e.GoRow : "";
            }
        }

        public NoticeStack Stack { get { return _stack; } }
    }
}
