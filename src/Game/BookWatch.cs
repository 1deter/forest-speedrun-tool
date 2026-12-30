using System;
using System.Collections.Generic;
using System.Text;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What moves and lights up in the open book of a timed run (T-2256;
    // Data/BookMoves), for MenuWatch: the top tabs rise under the cursor.
    //
    // NOT BY WHAT MOVES THEM, which is not known: everything that is drawn,
    // and what it hangs on up to the book, is looked at, and one that is not
    // where it was is written. So the map's pin and compass are in it too.
    // The links and tabs (SelectPageNumber) are also written as they first
    // show: a watcher's book that was never opened had its tabs up
    // (picture in tasks/notes/pc-2026-12-23-tester-1bm).
    //
    // COST: only while the open book is read, thirty times a second.
    // ------------------------------------------------------------------
    internal sealed class BookWatch
    {
        private const float Step = 1f / 30f;

        private Transform[] _all = new Transform[0];
        private GameObject[] _go = new GameObject[0];
        private bool[] _active = new bool[0];    // on, with all it hangs on
        private int[] _up = new int[0];          // the number of the one it hangs on
        private int[] _of = new int[0];          // the number of each renderer's object
        private Renderer[] _parts = new Renderer[0];
        private bool[] _link = new bool[0];
        private readonly List<int> _on = new List<int>(), _onParts = new List<int>();   // what is looked at now
        private bool[] _listed = new bool[0];

        // Of the run:
        private MenuTrack _set;
        private bool[] _seen = new bool[0], _told = new bool[0], _toldInk = new bool[0];
        private BookPose[] _was = new BookPose[0];
        private float[] _toldAt = new float[0];
        private Material[] _ink = new Material[0];
        private BookTint[] _tint = new BookTint[0];
        private static readonly int ColourId = Shader.PropertyToID("_Color"), OutlineId = Shader.PropertyToID("_OutlineColor");
        private MaterialPropertyBlock _block;
        private float _last, _before;   // when it was last read, and that also after a new page; -1 = not yet

        private readonly StringBuilder _olds = new StringBuilder(), _news = new StringBuilder();

        /// The game's book is another one than before.
        public void Look(GameObject book, Renderer[] parts, Type link)
        {
            _parts = parts;
            _on.Clear();
            _onParts.Clear();
            _all = book.GetComponentsInChildren<Transform>(true);
            Dictionary<Transform, int> at = new Dictionary<Transform, int>(_all.Length);
            for (int i = 0; i < _all.Length; i++) at[_all[i]] = i;
            _go = new GameObject[_all.Length];
            for (int i = 0; i < _all.Length; i++) _go[i] = _all[i].gameObject;
            _active = new bool[_all.Length];
            _up = new int[_all.Length];
            _link = new bool[_all.Length];
            _listed = new bool[_all.Length];
            for (int i = 1; i < _all.Length; i++) _up[i] = at[_all[i].parent];
            _of = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++) _of[i] = at[parts[i].transform];
            if (link != null)
            {
                Component[] links = book.GetComponentsInChildren(link, true);
                for (int i = 0; i < links.Length; i++) _link[at[links[i].transform]] = true;
                for (int i = 1; i < _all.Length; i++) if (_link[_up[i]]) _link[i] = true;   // one comes after what it hangs on
                for (int i = 0; i < links.Length; i++)
                    for (int n = _up[at[links[i].transform]]; n > 0 && !_link[n]; n = _up[n]) _link[n] = true;   // the tab may be what it hangs on
            }
            _set = null;
        }

        /// Which parts are drawn now, of an open book; true = others than `drawn` said.
        /// Only what hangs on an open page is asked: the closed ones, nearly all of the book, cost no call into the game.
        public bool Shown(bool[] drawn)
        {
            if (_active.Length > 0) _active[0] = true;
            for (int i = 1; i < _all.Length; i++) _active[i] = _active[_up[i]] && _go[i] != null && _go[i].activeSelf;   // one comes after what it hangs on
            bool other = false;
            for (int i = 0; i < drawn.Length; i++)
            {
                bool now = _active[_of[i]] && _parts[i] != null && _parts[i].enabled;
                if (now == drawn[i]) continue;
                drawn[i] = now;
                other = true;
            }
            return other;
        }

        /// Other parts are drawn.
        public void Drawn(bool[] drawn)
        {
            for (int i = 0; i < _on.Count; i++) _listed[_on[i]] = false;
            _on.Clear();
            _onParts.Clear();
            for (int i = 0; i < drawn.Length; i++)
            {
                if (!drawn[i]) continue;
                _onParts.Add(i);
                for (int n = _of[i]; n > 0 && !_listed[n]; n = _up[n]) { _listed[n] = true; _on.Add(n); }
            }
            _last = -1f;   // read at once
        }

        /// The changes since the last time into `set`.
        public void Read(MenuTrack set, float t)
        {
            if (!ReferenceEquals(set, _set)) Start(set);
            if (_last >= 0f && t < _last + Step) return;
            float before = _before;
            _last = _before = t;
            _olds.Length = _news.Length = 0;
            for (int i = 0; i < _on.Count; i++)
            {
                int n = _on[i];
                Transform at = _all[n];
                if (at == null) continue;
                BookPose now;
                Quaternion q = at.localRotation;
                now.P = at.localPosition;
                now.S = at.localScale;
                now.R = new Turn(q.x, q.y, q.z, q.w);
                bool first = !_seen[n];
                if (!first && now.Same(_was[n])) continue;
                if (!first && before >= 0f && (!_told[n] || _toldAt[n] < before)) BookMoves.AddPose(_olds, _all.Length, n, _was[n]);   // it stood there until then
                _seen[n] = true;
                _was[n] = now;
                if (first && !_link[n]) continue;
                _told[n] = true;
                _toldAt[n] = t;
                BookMoves.AddPose(_news, _all.Length, n, now);
            }
            if (_olds.Length > 0) set.Set(before, MenuTrack.Lies, _olds.ToString());
            if (_news.Length > 0) set.Set(t, MenuTrack.Lies, _news.ToString());
            ReadInk(set, t, before);
            ReadTints(set, t);
        }

        // The links and the plans light up by a property block's colour, not the material's (live 2026-12-30, game-notes).
        // All of it zero = the block sets none: this Unity can't tell the two apart.
        private void ReadTints(MenuTrack set, float t)
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            for (int i = 0; i < _onParts.Count; i++)
            {
                int k = _onParts[i];
                if (_parts[k] == null) continue;
                _parts[k].GetPropertyBlock(_block);
                Vector4 c = _block.isEmpty ? Vector4.zero : _block.GetVector(ColourId), line = _block.isEmpty ? Vector4.zero : _block.GetVector(OutlineId);
                BookTint now;
                now.R = c.x; now.G = c.y; now.B = c.z; now.A = c.w;
                now.LineR = line.x; now.LineG = line.y; now.LineB = line.z; now.LineA = line.w;
                if (now.Same(_tint[k])) continue;
                _tint[k] = now;
                set.Set(t, MenuTrack.Tint, BookMoves.TintText(_all.Length, _of[k], now));
            }
        }

        private void ReadInk(MenuTrack set, float t, float before)
        {
            for (int pass = 0; pass < 2; pass++)   // what they were before what they are: the lines stand in their order in time
                for (int i = 0; i < _onParts.Count; i++)
                {
                    int k = _onParts[i];
                    if (_parts[k] == null) continue;
                    Material now = _parts[k].sharedMaterial, was = _ink[k];
                    if (now == null || ReferenceEquals(now, was)) continue;
                    if (pass == 0)
                    {
                        if (was == null || _toldInk[k] || before < 0f) continue;
                        _toldInk[k] = true;
                        set.Set(before, MenuTrack.Ink, BookMoves.InkText(_all.Length, _of[k], MenuTrack.PageName(was.name)));
                        continue;
                    }
                    _ink[k] = now;
                    if (was == null && !_link[_of[k]]) continue;
                    _toldInk[k] = true;   // a link's or tab's is written as it first shows: it may be lit already
                    set.Set(t, MenuTrack.Ink, BookMoves.InkText(_all.Length, _of[k], MenuTrack.PageName(now.name)));
                }
        }

        private void Start(MenuTrack set)
        {
            _set = set;
            _last = _before = -1f;
            _seen = new bool[_all.Length];
            _told = new bool[_all.Length];
            _was = new BookPose[_all.Length];
            _toldAt = new float[_all.Length];
            _ink = new Material[_parts.Length];
            _tint = new BookTint[_parts.Length];
            _toldInk = new bool[_parts.Length];
        }
    }
}
