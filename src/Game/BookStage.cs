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
    // Which of its parts are drawn (page, ticks, what the cursor was on),
    // the texts, and what moves or lights up in it (the top tabs; Data/BookMoves)
    // are the run's, not the watcher's, and so is the cursor
    // (Game/CursorStage). The watcher's own book is
    // not touched.
    //
    // Not in it: the book while it opens and closes (the animated one in the
    // hands); the map's cells and the page's lights show as the watcher's
    // book has them, and in a run from before T-2256 all that moves in it too.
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
        private BookMoves _moves;       // null = none in the run
        private Transform[] _movers;    // what BookMoves.Movers names
        private BookPose[] _at;         // where each is put now
        private Renderer[] _lit;        // what BookMoves.Lit names
        private Material[] _own;        // what those wear in the watcher's book
        private string[] _ink;
        private Renderer[] _tinted;     // those the game coloured (T-2258)
        private BookTint[] _tint;       // as they are now
        private MaterialPropertyBlock _block;
        private static readonly int OutlineId = Shader.PropertyToID("_OutlineColor");
        private readonly Dictionary<string, Material> _inks = new Dictionary<string, Material>();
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
            SetMoves(set, book);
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
            log.LogInfo("Replay book: copy made, " + _parts.Length + " renderer(s), " + _words.Length + " text(s), " + set.Of(MenuTrack.Book).Count + " change(s) recorded, " +
                        (_moves == null ? "nothing that moves" : _movers.Length + " part(s) placed, " + _lit.Length + " lit, " + _tinted.Length + " coloured") + ".");
        }

        // Before the copy is stripped: the numbers count its objects as the game's book has them.
        private void SetMoves(MenuTrack set, GameObject book)
        {
            _moves = null;
            BookMoves m = new BookMoves(set);
            if (m.Objects == 0) return;
            Transform[] all = _book.GetComponentsInChildren<Transform>(true);
            if (m.Objects != all.Length)
            {
                _log.LogWarning("Replay book: its tabs do not move, the run's book has " + m.Objects + " object(s) and this one " + all.Length + ".");
                return;
            }
            _movers = new Transform[m.Movers.Count];
            _at = new BookPose[_movers.Length];
            for (int i = 0; i < _movers.Length; i++) _movers[i] = Under(all, m.Movers[i]);
            _lit = new Renderer[m.Lit.Count];
            _own = new Material[_lit.Length];
            _ink = new string[_lit.Length];
            for (int i = 0; i < _lit.Length; i++)
            {
                Transform t = Under(all, m.Lit[i]);
                _lit[i] = t != null ? t.GetComponent<Renderer>() : null;
                _own[i] = _lit[i] != null ? _lit[i].sharedMaterial : null;
            }
            FindInks(m.Inks(), book);
            _tinted = new Renderer[m.Tinted.Count];
            _tint = new BookTint[_tinted.Length];
            for (int i = 0; i < _tinted.Length; i++)
            {
                Transform t = Under(all, m.Tinted[i]);
                _tinted[i] = t != null ? t.GetComponent<Renderer>() : null;
            }
            _moves = m;
        }

        // Never the book itself: that one is held by BookStage.
        private static Transform Under(Transform[] all, int n) { return n > 0 && n < all.Length ? all[n] : null; }

        // The materials by name: those the book wears, those its links can put on, then any that is loaded.
        private void FindInks(List<string> names, GameObject book)
        {
            _inks.Clear();
            for (int i = 0; i < _parts.Length; i++) if (_parts[i] != null) Ink(names, _parts[i].sharedMaterial);
            Type link = GameBridge.FindGameType("SelectPageNumber");
            if (link != null)
            {
                Component[] links = book.GetComponentsInChildren(link, true);
                foreach (FieldInfo f in link.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                    if (typeof(Material).IsAssignableFrom(f.FieldType))
                        for (int i = 0; i < links.Length; i++) Ink(names, f.GetValue(links[i]) as Material);
            }
            string missing = "";
            for (int i = 0; i < names.Count; i++)
            {
                if (_inks.ContainsKey(names[i])) continue;
                Material m = ActorReplica.MaterialNamed(names[i]);
                if (m != null) _inks[names[i]] = m;
                else missing += (missing.Length > 0 ? ", " : "") + names[i];
            }
            if (missing.Length > 0) _log.LogWarning("Replay book: material(s) not found, those parts keep their own: " + missing + ".");
        }

        private void Ink(List<string> names, Material m)
        {
            if (m == null) return;
            string name = MenuTrack.PageName(m.name);
            if (names.Contains(name) && !_inks.ContainsKey(name)) _inks[name] = m;
        }

        // Each frame it is up: what moves goes on between two changes.
        private void Move(float t)
        {
            if (_moves == null) return;
            for (int i = 0; i < _movers.Length; i++)
            {
                if (_movers[i] == null) continue;
                BookPose p = _moves.PoseAt(i, t);
                if (p.Same(_at[i])) continue;
                _at[i] = p;
                _movers[i].localPosition = p.P;
                _movers[i].localRotation = new Quaternion(p.R.X, p.R.Y, p.R.Z, p.R.W);
                _movers[i].localScale = p.S;
            }
            for (int i = 0; i < _lit.Length; i++)
            {
                if (_lit[i] == null) continue;
                string name = _moves.InkAt(i, t);
                if (ReferenceEquals(name, _ink[i])) continue;
                _ink[i] = name;
                Material m;
                bool own = _own[i] != null && MenuTrack.PageName(_own[i].name) == name;   // several may have one name
                _lit[i].sharedMaterial = !own && _inks.TryGetValue(name, out m) ? m : _own[i];
            }
        }

        private void Tint(float t)
        {
            if (_moves == null) return;
            for (int i = 0; i < _tinted.Length; i++)
            {
                if (_tinted[i] == null) continue;
                BookTint c = _moves.TintAt(i, t);
                if (c.Same(_tint[i])) continue;
                _tint[i] = c;
                if (!c.Any) { _tinted[i].SetPropertyBlock(null); continue; }
                if (_block == null) _block = new MaterialPropertyBlock();
                _block.Clear();
                if (c.Fill) FigureLook.SetShaderColour(_block, new Vector4(c.R, c.G, c.B, c.A));
                if (c.Outline) FigureLook.SetShaderColour(_block, OutlineId, new Vector4(c.LineR, c.LineG, c.LineB, c.LineA));
                _tinted[i].SetPropertyBlock(_block);
            }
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
            int at = _set.BookAt(t);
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
            Move(t);
            Tint(t);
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
            _moves = null;
            _cursor.Clear();
            _set = null;
        }
    }
}
