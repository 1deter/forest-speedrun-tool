using System;
using System.Reflection;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The runner's pointer over their pause menu in a replay (T-1670). There the player has the
    // system's cursor with the game's own picture on it (PC tester, 2026-12-23: VirtualCursor.Awake
    // calls Cursor.SetCursor(_mouseIcon, (45, 24), Auto); the picture is NewHUD_pointhand). Windows
    // shows it 32 pixels high at any resolution, so it is here too. Drawn by a camera of its own that
    // sees nothing of the world.
    // ------------------------------------------------------------------
    public sealed class HandPointer
    {
        private const float Pixels = 32f, HotX = 45f, HotY = 24f;   // where it points, in the picture's pixels

        private GameObject _root;
        private Camera _cam;
        private Texture _hand;
        private Camera.CameraCallback _draw;
        private float _x, _y;
        private bool _on;

        /// It is drawn by Over instead, as something of ours lies over the camera's picture.
        public bool Above;

        public void Over()
        {
            if (!_on || _hand == null) return;
            GUI.DrawTexture(Place(Screen.width, Screen.height), _hand);
        }

        private Rect Place(float w, float h)
        {
            float scale = Pixels / _hand.height;
            return new Rect(Mathf.Round(w * 0.5f + _x * h - HotX * scale), Mathf.Round(h * 0.5f - _y * h - HotY * scale), _hand.width * scale, Pixels);
        }

        /// Null when it stands ready, else why there is none.
        public string Set(object hud, Camera under)
        {
            Clear();
            Type type = GameBridge.FindGameType("TheForest.UI.VirtualCursor");
            FieldInfo f = type != null ? type.GetField("_mouseIcon", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null;
            if (f == null) return "not found: VirtualCursor._mouseIcon";
            object of = null;
            if (!f.IsStatic)
            {
                Component own = ((Component)hud).GetComponentInChildren(type, true);
                of = own != null ? own : WakeNotes.One(type);
                if (of as UnityEngine.Object == null) return "not found: a VirtualCursor";
            }
            _hand = f.GetValue(of) as Texture;
            if (_hand == null) return "VirtualCursor has no picture";
            _root = new GameObject("ForestOverlay_HandPointer");
            _root.SetActive(false);
            _cam = _root.AddComponent<Camera>();
            _cam.cullingMask = 0;
            _cam.clearFlags = CameraClearFlags.Nothing;
            _cam.depth = under.depth + 0.5f;
            if (_draw == null) _draw = Drawn;
            return null;
        }

        public void Show(MenuTrack menus, float t, bool shown)
        {
            if (_root == null) return;
            Hook(shown && menus.CursorAt(t, out _x, out _y));
        }

        private void Hook(bool on)
        {
            if (on == _on) return;
            _on = on;
            if (_root != null) _root.SetActive(on);
            if (on) Camera.onPostRender += _draw;
            else Camera.onPostRender -= _draw;
        }

        private void Drawn(Camera of)
        {
            if (!ReferenceEquals(of, _cam) || _hand == null || Above) return;
            float w = _cam.pixelWidth, h = _cam.pixelHeight;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, w, h, 0f);
            Graphics.DrawTexture(Place(w, h), _hand);
            GL.PopMatrix();
        }

        public void Clear()
        {
            Hook(false);
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
            _cam = null;
            _hand = null;
        }
    }
}
