using System;
using System.Collections.Generic;
using System.Globalization;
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
    // the texts are the run's, not the watcher's. The watcher's own book is
    // not touched.
    //
    // Not in it: the book while it opens and closes (the animated one in the
    // hands), the page's bars and the map's cells, which show as the
    // watcher's book has them.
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

        public void Set(MenuTrack set, ManualLogSource log)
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
            if (!PlaceAt(t, out p, out r)) { Off(); return; }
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
        }

        // Between two places close in time it goes evenly; after a longer stay it was where it was last.
        private bool PlaceAt(float t, out Vector3 p, out Turn r)
        {
            List<MenuTrack.Change> c = _set.Of(MenuTrack.Place);
            int at = _set.At(MenuTrack.Place, t);
            p = Vector3.zero;
            r = Turn.None;
            if (at < 0 || !MenuTrack.ReadPlace(c[at].Value, out p, out r)) return false;
            r = r.Unit();
            Vector3 q;
            Turn s;
            if (at + 1 >= c.Count || c[at + 1].T - c[at].T > 0.25f || !MenuTrack.ReadPlace(c[at + 1].Value, out q, out s)) return true;
            float f = Mathf.Clamp01((t - c[at].T) / Mathf.Max(0.001f, c[at + 1].T - c[at].T));
            p = Vector3.Lerp(p, q, f);
            r = Turn.Between(r, s.Unit(), f).Unit();
            return true;
        }

        // The texts as they were at t: on from what is shown, from the start again after a jump back.
        private void Say(float t)
        {
            int at = _set.At(MenuTrack.Words, t);
            if (at == _said) return;
            List<MenuTrack.Change> c = _set.Of(MenuTrack.Words);
            for (int i = at > _said ? _said + 1 : 0; i <= at; i++)
            {
                string v = c[i].Value;
                int eq = v.IndexOf('=');
                int n;
                if (eq > 0 && int.TryParse(v.Substring(0, eq), NumberStyles.None, CultureInfo.InvariantCulture, out n) && n < _words.Length && _words[n] != null)
                    _words[n].text = v.Substring(eq + 1);
            }
            _said = at;
        }

        private void Off()
        {
            if (_root.activeSelf) _root.SetActive(false);
        }

        public void Clear()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = _book = null;
            _set = null;
        }
    }
}
