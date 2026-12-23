using System;
using System.Collections.Generic;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's icons over buildings and blueprints as the runner saw them, in FIRST PERSON of
    // their replay (T-1551; Data/SignTrack). Drawn right after the HUD's camera, where the game's
    // own layer draws them, with the same picture shader (its colours count twice, 0.5 = as it is)
    // and in the same order: farther ones over nearer ones.
    //
    // NONE TWICE: a building that stands in the watcher's world has the game's own icon. While these
    // show, the game's layer is held off (Game/HudMarks); its icons, the watcher's settings and every
    // other view stay as they are. A run from before has none recorded: nothing is touched.
    // ------------------------------------------------------------------
    public sealed class SignStage
    {
        private const int AtOnce = 512;
        private const int Searches = 2;     // of the game's pictures in one replay, at its start and once when one is missed: each is about 25 ms

        private readonly HudMarks _marks = new HudMarks();
        private readonly Dictionary<string, Texture> _pictures = new Dictionary<string, Texture>();
        private readonly int[] _on = new int[AtOnce];
        private readonly int[] _order = new int[AtOnce];
        private readonly Vector3[] _at = new Vector3[AtOnce];
        private SignSet _set;
        private ManualLogSource _log;
        private Camera.CameraCallback _draw;
        private Camera _hud, _view;
        private float _t;
        private int _searched, _missing, _frame;
        private float _searchNext;
        private bool _hooked, _said;

        public void Set(SignSet set, ManualLogSource log)
        {
            Clear();
            _log = log;
            _set = set;
            _searched = _missing = 0;
            _said = false;
            for (int i = 0; i < set.Looks.Count; i++)
                for (int k = 0; k < set.Looks[i].Length; k++) _pictures[set.Looks[i][k].Texture] = null;
            Search();
            log.LogInfo("Replay icons: ready, " + set.Signs.Count + " icon(s) over buildings, " + _pictures.Count + " picture(s), " + _missing + " not in the game yet.");
        }

        // A picture comes into memory with the first building that has it, so one may be missing at the start.
        private void Search()
        {
            _missing = 0;
            foreach (KeyValuePair<string, Texture> p in _pictures) if (p.Value == null) _missing++;
            if (_missing == 0 || _searched >= Searches) return;
            _searched++;
            _searchNext = Time.unscaledTime + 5f;
            UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(typeof(Texture2D));
            for (int i = 0; i < all.Length && _missing > 0; i++)
            {
                string name = all[i].name;
                Texture had;
                if (!_pictures.TryGetValue(name, out had) || had != null) continue;
                _pictures[name] = (Texture)all[i];
                _missing--;
            }
        }

        /// Every frame of the replay, the view as it is flown.
        public void Show(float t, bool shown, Camera view)
        {
            if (_set == null) return;
            _marks.Hide(shown, _log);
            _t = t;
            _frame = Time.frameCount;
            _view = view;
            if (shown && _hud == null) _hud = UiWatch.HudCamera();
            Hook(shown && _hud != null && view != null && !MenuClose.PauseMenuOpen());
        }

        private void Hook(bool on)
        {
            if (on == _hooked) return;
            _hooked = on;
            if (_draw == null) _draw = Drawn;
            if (on) Camera.onPostRender += _draw;
            else Camera.onPostRender -= _draw;
        }

        private void Drawn(Camera of)
        {
            if (!ReferenceEquals(of, _hud) || Time.frameCount != _frame) return;   // a loading screen: no frame of the replay
            try { Draw(); }
            catch (Exception e)
            {
                Hook(false);
                if (_log != null) _log.LogWarning("Replay icons: not shown, drawing them failed: " + e.GetType().Name + ": " + e.Message);
                _set = null;
                _marks.Hide(false, _log);
            }
        }

        private void Draw()
        {
            if (_view == null) return;
            int all = _set.ShownAt(_t, _on), n = 0;
            for (int i = 0; i < all; i++)
            {
                Vector3 at = _view.WorldToViewportPoint(_set.Signs[_on[i]].At(_t));
                if (at.z <= 0f || at.x < -0.5f || at.x > 1.5f || at.y < -0.5f || at.y > 1.5f) continue;
                int k = n++;
                for (; k > 0 && _at[k - 1].z > at.z; k--) { _at[k] = _at[k - 1]; _order[k] = _order[k - 1]; }
                _at[k] = at;
                _order[k] = _on[i];
            }
            if (n == 0) return;
            float w = _hud.pixelWidth, h = _hud.pixelHeight;
            GL.PushMatrix();
            try
            {
                GL.LoadPixelMatrix(0f, w, h, 0f);
                for (int i = 0; i < n; i++)
                {
                    SignPiece[] pieces = _set.Looks[_set.Signs[_order[i]].Look];
                    for (int k = 0; k < pieces.Length; k++)
                    {
                        SignPiece p = pieces[k];
                        Texture picture;
                        if (!_pictures.TryGetValue(p.Texture, out picture)) continue;
                        if (picture == null)
                        {
                            if (Time.unscaledTime < _searchNext) continue;
                            if (_searched < Searches) Search();
                            else if (!_said) Say();
                            if (!_pictures.TryGetValue(p.Texture, out picture) || picture == null) continue;
                        }
                        Rect box = new Rect(_at[i].x * w + p.X * h, h - _at[i].y * h - (p.Y + p.H) * h, p.W * h, p.H * h);
                        Graphics.DrawTexture(box, picture, Whole, 0, 0, 0, 0, new Color32((byte)(p.Color >> 24), (byte)(p.Color >> 16), (byte)(p.Color >> 8), (byte)p.Color));
                    }
                }
            }
            finally { GL.PopMatrix(); }
        }

        private static readonly Rect Whole = new Rect(0f, 0f, 1f, 1f);

        private void Say()
        {
            _said = true;
            string names = "";
            foreach (KeyValuePair<string, Texture> p in _pictures) if (p.Value == null) names += " " + p.Key;
            _log.LogWarning("Replay icons: some are not shown, pictures not in the game:" + names + ".");
        }

        public void Clear()
        {
            Hook(false);
            _marks.Hide(false, _log);
            _pictures.Clear();
            _set = null;
            _hud = _view = null;
        }
    }
}
