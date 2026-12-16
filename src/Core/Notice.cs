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
            e.Why = e.Cap = e.Word = e.Go = "";
        }

        /// What happened (capitals) and why or what to do (grey, may be "").
        public void Show(NoticeKind kind, string what, string why)
        {
            Fill(kind, what, why, "", "", "", NoticeRules.Seconds(kind, why));
        }

        /// The same, staying at least `atLeast` seconds (a startup notice that
        /// may show during loading keeps its old time, T-0761 checker).
        public void Show(NoticeKind kind, string what, string why, float atLeast)
        {
            Fill(kind, what, why, "", "", "", Math.Max(atLeast, NoticeRules.Seconds(kind, why)));
        }

        /// The same, with the window key's cap and `word`: the key opens the
        /// window on tab `tabId` (a module's Id) while the notice shows.
        public void ShowGo(NoticeKind kind, string what, string why, string tabId, string word)
        {
            Fill(kind, what, why, "", tabId ?? "", word ?? "", NoticeRules.Seconds(kind, why));
        }

        /// ShowGo, staying at least `atLeast` seconds.
        public void ShowGo(NoticeKind kind, string what, string why, string tabId, string word, float atLeast)
        {
            Fill(kind, what, why, "", tabId ?? "", word ?? "", Math.Max(atLeast, NoticeRules.Seconds(kind, why)));
        }

        /// The same, with a fixed key cap (a key that is not ours, ESC).
        public void ShowKey(NoticeKind kind, string what, string why, string cap, string word)
        {
            Fill(kind, what, why, cap ?? "", "", word ?? "", NoticeRules.Seconds(kind, why));
        }

        /// A notice a key repeats (Compare to): stays RepeatSeconds from the last press.
        public void Repeat(string what, string why)
        {
            Fill(NoticeKind.Happened, what, why, "", "", "", NoticeRules.RepeatSeconds);
        }

        private void Fill(NoticeKind kind, string what, string why, string cap, string go, string word, float seconds)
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
            e.Kind = NoticeKind.Happened;
            e.Sentence = true;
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
                _stack.Expire(Time.unscaledTime);
                return _stack.Count > 0;
            }
        }

        /// The tab the window key opens now ("" = the window as usual).
        public string GoTab
        {
            get
            {
                if (WindowKey == null || WindowKey().Length == 0) return "";
                return _stack.GoTab(Time.unscaledTime);
            }
        }

        public NoticeStack Stack { get { return _stack; } }
    }
}
