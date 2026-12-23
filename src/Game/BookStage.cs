using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The survival book a run's runner read, in FIRST PERSON of its replay
    // (T-1193; Data/MenuTrack): a copy of the game's open book with nothing
    // but its renderers, texts and lights, held where the runner held it.
    // Which of its parts are drawn (page, ticks, what the cursor was on) and
    // the texts are the run's, not the watcher's, and so is the cursor
    // (Game/CursorStage). The watcher's own book is
    // not touched.
    //
    // Not in it: the book while it opens and closes (the animated one in the
    // hands); the page's bars, the map's cells, pin and compass, a lit tab's
    // colour and the page's lights show as the watcher's book has them.
    // ------------------------------------------------------------------
    public sealed class BookStage
    {
        private MenuTrack _set;
        private GameObject _root, _book;
        private Renderer[] _parts;
        private bool[] _on;
        private TextMesh[] _words;
        private int _bits, _said;       // the changes shown now, -1 = none
        private bool _wrong;
        private ManualLogSource _log;
        private readonly CursorStage _cursor = new CursorStage();

        public void Set(MenuTrack set, UiTrack pictures, ManualLogSource log)
        {
            Clear();
            if (set == null || set.Of(MenuTrack.Book).Count == 0) return;
            _log = log;
            string why;
            GameObject book = RealBook(out why);
            if (book == null) { log.LogWarning("Replay book: not shown, " + why + "."); return; }
            _root = new GameObject("ForestOverlay_Book");
            _root.SetActive(false);
            // Under a switched-off parent none of its scripts wakes before it is gone.
            _book = (GameObject)UnityEngine.Object.Instantiate(book, _root.transform);
            _book.name = "ForestOverlay_BookCopy";
            _book.transform.localScale = book.transform.lossyScale;   // still under the player until it was first opened
            // Its parts as the recorder counts them, before anything goes.
            _parts = _book.GetComponentsInChildren<Renderer>(true);
            _words = _book.GetComponentsInChildren<TextMesh>(true);
            _on = new bool[_parts.Length];
            ArmsReplica.Strip(_book);
            int left = ArmsReplica.Remaining(_book);
            if (left > 0) { log.LogWarning("Replay book: not shown, " + left + " component(s) could not be removed."); Clear(); return; }
            Animator[] anims = _book.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < anims.Length; i++) anims[i].enabled = false;
            // Every object on, so that the parts alone say what shows; a light burns with the page it is on.
            Light[] lights = _book.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < lights.Length; i++) if (!Under(lights[i].transform, _book.transform)) lights[i].enabled = false;
            Transform[] all = _book.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < _parts.Length; i++) if (_parts[i] != null) _parts[i].enabled = false;
            for (int i = 0; i < all.Length; i++) all[i].gameObject.SetActive(true);
            _bits = _said = -1;
            _wrong = false;
            _set = set;
            string none = null;
            if (set.Of(MenuTrack.Cursor).Count > 0)   // a run from before it was kept has none
                try { none = _cursor.Set("BookCam", 3f, pictures); }
                catch (Exception e) { _cursor.Clear(); none = e.GetType().Name + ": " + e.Message; }
            if (none != null) log.LogWarning("Replay book: the runner's cursor is not shown, " + none + ".");
            log.LogInfo("Replay book: copy made, " + _parts.Length + " renderer(s), " + _words.Length + " text(s), " + set.Of(MenuTrack.Book).Count + " change(s) recorded.");
        }

        // On, itself and all above it up to the book.
        private static bool Under(Transform t, Transform book)
        {
            for (; t != null && t != book; t = t.parent) if (!t.gameObject.activeSelf) return false;
            return true;
        }

        private static GameObject RealBook(out string why)
        {
            why = "the game's book was not found";
            Type type = GameBridge.FindGameType("survivalBookController");
            FieldInfo real = type != null ? type.GetField("survivalBookReal", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) : null;
            GameObject player = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "GameObject") as GameObject;
            Component c = real != null && player != null ? player.GetComponentInChildren(type, true) : null;
            return c != null ? real.GetValue(c) as GameObject : null;
        }

        /// The book at t, before the eyes `view`; `shown` false = another view than first person.
        public void Show(float t, bool shown, Camera view)
        {
            if (_set == null || _root == null) return;
            int at = _set.At(MenuTrack.Book, t);
            string bits = shown && view != null && !_wrong && at >= 0 ? _set.Of(MenuTrack.Book)[at].Value : "";
            if (bits.Length == 0) { Off(); return; }
            Vector3 p;
            Turn r;
            if (!_set.PlaceAt(t, out p, out r)) { Off(); return; }
            if (at != _bits)
            {
                _bits = at;
                if (!MenuTrack.ReadBits(bits, _on))
                {
                    // Another book than this game's (an update): nothing rather than the wrong page.
                    _wrong = true;
                    _log.LogWarning("Replay book: not shown, the run's book has other parts (" + bits.Substring(0, Math.Min(8, bits.Length)) + ") than this one (" + _on.Length + ").");
                    Off();
                    return;
                }
                for (int i = 0; i < _parts.Length; i++) if (_parts[i] != null && _parts[i].enabled != _on[i]) _parts[i].enabled = _on[i];
            }
            Say(t);
            Transform eye = view.transform, b = _root.transform;
            b.position = eye.TransformPoint(p);
            b.rotation = eye.rotation * new Quaternion(r.X, r.Y, r.Z, r.W);
            if (_book.transform.localPosition != Vector3.zero) _book.transform.localPosition = Vector3.zero;
            if (_book.transform.localRotation != Quaternion.identity) _book.transform.localRotation = Quaternion.identity;
            if (!_root.activeSelf) _root.SetActive(true);
            _cursor.Show(_set, t, true);
        }

        // The texts as they were at t: on from what is shown, from the start again after a jump back.
        private void Say(float t)
        {
            int at = _set.At(MenuTrack.Words, t);
            if (at == _said) return;
            KeyList<MenuTrack.Change> c = _set.Of(MenuTrack.Words);
            for (int i = at > _said ? _said + 1 : 0; i <= at; i++)
            {
                int n;
                string text;
                if (MenuTrack.ReadWords(c[i].Value, out n, out text) && n < _words.Length && _words[n] != null) _words[n].text = text;
            }
            _said = at;
        }

        private void Off()
        {
            if (_root.activeSelf) _root.SetActive(false);
            _cursor.Show(_set, 0f, false);
        }

        public void Clear()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = _book = null;
            _cursor.Clear();
            _set = null;
        }
    }
}
