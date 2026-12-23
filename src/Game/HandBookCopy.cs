using System;
using System.Collections.Generic;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The survival book in the runner's hand while it opens and closes, on
    // the copy of the player (Game/ArmsReplica, T-1193; live 2026-12-22,
    // game-notes *The book and the inventory as a replay sees them*). It
    // hangs on the right hand with an animator of its own, so the copy has
    // it already; here it is switched on while the run drew it, posed by
    // the recorded state, on the page the runner had. The open book, which
    // is read, is another object (Game/BookStage).
    //
    // The object it moves by also carries the book's lights and stays on
    // while the open book is read, so it does here.
    // ------------------------------------------------------------------
    public sealed class HandBookCopy
    {
        private static readonly int[] NoHashes = new int[0];
        private static readonly float[] NoFloats = new float[0];

        private readonly ManualLogSource _log;
        private readonly FigureLook _look;
        private readonly GameObject _root, _hand;
        private readonly Renderer _picture;
        private readonly Material _rest;
        private readonly Animator _anim;
        private readonly AnimLayerState[] _pose = new AnimLayerState[1];
        private readonly Dictionary<string, Material> _pages = new Dictionary<string, Material>();
        private MenuTrack _set;
        private int _page = -1;

        public HandBookCopy(Transform player, Transform copy, FigureLook look, ManualLogSource log)
        {
            _look = look;
            _log = log;
            Transform moves;
            GameObject hand, real;
            if (!MenuWatch.Books(out moves, out hand, out real)) return;
            string path = BodyLook.Path(player, moves), to = BodyLook.Path(moves, hand.transform);
            Transform twin = path != null ? BodyLook.Find(copy, path) : null;
            Transform shown = twin != null && to != null ? BodyLook.Find(twin, to) : null;
            if (twin == null) return;
            // Off whatever it was on the watcher as the copy was made.
            _root = twin.gameObject;
            _root.SetActive(false);
            _anim = twin.GetComponent<Animator>();
            _picture = shown != null ? shown.GetComponent<Renderer>() : null;
            if (_picture == null) return;
            _hand = shown.gameObject;
            _hand.SetActive(false);
            _picture.enabled = true;
            _rest = _picture.sharedMaterial;
            if (_anim != null)
            {
                _anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                _anim.applyRootMotion = false;
                _anim.speed = 0f;
            }
        }

        /// The run that is shown from here on; null = none.
        public void Use(MenuTrack set)
        {
            if (ReferenceEquals(_set, set)) return;
            _set = set;
            _page = -1;
            if (_root == null) { if (set != null && set.Of(MenuTrack.Hand).Count > 0) Lost("the game's book was not found on the player"); return; }
            _root.SetActive(false);
            if (set == null || set.Of(MenuTrack.Hand).Count == 0) return;
            if (_picture == null || _anim == null) { Lost("the copy has no " + (_picture == null ? "picture of it" : "animator for it")); return; }
            FindPages();
        }

        private void Lost(string why)
        {
            if (_log != null) _log.LogWarning("Replay book: it does not open and close in the hand, " + why + ".");
        }

        // A picked page's material goes from the page to the book in the hand (IL).
        private void FindPages()
        {
            if (_pages.Count > 0) return;
            if (_rest != null) _pages[MenuTrack.PageName(_rest.name)] = _rest;
            Transform moves;
            GameObject hand, real;
            if (!MenuWatch.Books(out moves, out hand, out real) || real == null) return;
            Renderer[] all = real.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Material m = all[i].sharedMaterial;
                if (m != null && !_pages.ContainsKey(MenuTrack.PageName(m.name))) _pages[MenuTrack.PageName(m.name)] = m;
            }
        }

        /// As it was at t.
        public void Show(float t)
        {
            if (_root == null || _set == null) return;
            bool drawn = _set.HandAt(t, out _pose[0]) && _picture != null && _anim != null;
            bool on = drawn || _set.ValueAt(MenuTrack.Book, t).Length > 0;
            if (_root.activeSelf != on) _root.SetActive(on);
            if (_hand != null && _hand.activeSelf != drawn) _hand.SetActive(drawn);
            if (!drawn) return;
            Page(t);
            if (_anim.isActiveAndEnabled && _anim.HasState(0, _pose[0].Hash)) ArmsReplica.Pose(_anim, _pose, NoHashes, NoFloats);
        }

        private void Page(float t)
        {
            int at = _set.At(MenuTrack.HandPage, t);
            if (at == _page) return;
            _page = at;
            Material m = null;
            string name = at >= 0 ? _set.Of(MenuTrack.HandPage)[at].Value : "";
            if (name.Length > 0 && !_pages.TryGetValue(name, out m) && _log != null)
                _log.LogInfo("Replay book: the page " + name + " was not found, the book in the hand shows the watcher's.");
            if (m == null) m = _rest;
            if (ReferenceEquals(_picture.sharedMaterial, m)) return;
            _picture.sharedMaterial = m;
            _look.Restyle(_picture, _look.BlockOf(_picture));
        }
    }
}
