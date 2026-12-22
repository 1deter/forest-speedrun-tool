using System;
using System.Collections.Generic;
using System.Reflection;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The runner's cursor in a replay's book and bag (T-1194; Data/MenuTrack): a copy
    // of the picture the game itself uses in the bag and the book
    // (HudGui.MouseSprite), drawn by a camera of its own far below the
    // world. The watcher's cursor and the game's camera are not touched.
    // ------------------------------------------------------------------
    public sealed class CursorStage
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Vector3 Place = new Vector3(0f, -2200f, 0f);   // the prompts' copies are at -2000

        private GameObject _root;
        private Transform _sprite;
        private Camera _cam;
        private float _depth;
        private UiTrack _set;
        private readonly List<Behaviour> _pictures = new List<Behaviour>();
        private readonly List<int> _numbers = new List<int>();   // of each in _set; -1 = the run never drew it

        /// `camera` is the field of the game's camera that draws it, `depth` how
        /// far before that VirtualCursor.LateUpdate puts it (IL: BookCam 3 in the
        /// book, GuiCamC 1 in the bag): as far here, so it is as large.
        /// Null when it stands ready, else why there is none.
        public string Set(string camera, float depth, UiTrack pictures)
        {
            Clear();
            _depth = depth;
            object hud = GameBridge.ReadStaticField("TheForest.Utils.Scene", "HudGui");
            Transform model = Part(hud, "MouseSprite") as Transform;
            Camera game = Part(hud, camera) as Camera;
            Type panel = GameBridge.FindGameType("UIPanel"), widget = GameBridge.FindGameType("UIWidget");
            if (model == null || game == null || panel == null || widget == null)
                return "not found: " + (model == null ? "HudGui.MouseSprite " : "") + (game == null ? "its camera " : "") + (panel == null || widget == null ? "NGUI" : "");

            _root = new GameObject("ForestOverlay_Cursor");
            _root.SetActive(false);
            _root.transform.position = Place;
            _root.layer = model.gameObject.layer;
            // Under the switched-off root nothing of it runs before it is bare.
            GameObject go = (GameObject)UnityEngine.Object.Instantiate(model.gameObject, _root.transform);
            MonoBehaviour[] scripts = go.GetComponentsInChildren<MonoBehaviour>(true);
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < scripts.Length; i++)
                    if (scripts[i] != null && !widget.IsInstanceOfType(scripts[i])) UnityEngine.Object.DestroyImmediate(scripts[i]);
            _root.AddComponent(panel);
            go.name = "ForestOverlay_CursorCopy";
            _sprite = go.transform;
            _sprite.localRotation = Quaternion.identity;
            _sprite.localScale = model.lossyScale;
            go.SetActive(true);
            // Which of its pictures it is (arrow, hand) the run says, where it holds that.
            _set = pictures != null && pictures.Has(UiTrack.Cursor) ? pictures : null;
            if (_set != null)
            {
                List<Component> found = new List<Component>();
                List<uint> paths = new List<uint>();
                UiWatch.Walk(_sprite, found, paths);
                for (int i = 0; i < found.Count; i++)
                {
                    for (Transform t = found[i].transform; t != _sprite; t = t.parent) t.gameObject.SetActive(true);
                    int at = -1;
                    for (int k = 0; k < _set.Widgets.Count; k++) if (_set.Widgets[k].Card == UiTrack.Cursor && _set.Widgets[k].Path == paths[i]) at = k;
                    _pictures.Add((Behaviour)found[i]);
                    _numbers.Add(at);
                }
            }

            GameObject eye = new GameObject("ForestOverlay_CursorCamera");
            eye.transform.SetParent(_root.transform, false);
            _cam = eye.AddComponent<Camera>();
            _cam.CopyFrom(game);
            _cam.transform.localPosition = Vector3.zero;
            _cam.transform.localRotation = Quaternion.identity;
            _cam.enabled = true;   // with its object
            return null;
        }

        public void Show(MenuTrack menus, float t, bool shown)
        {
            if (_root == null) return;
            float x = 0f, y = 0f;
            bool on = shown && menus.CursorAt(t, out x, out y);
            if (_root.activeSelf != on) _root.SetActive(on);
            for (int i = 0; on && i < _pictures.Count; i++)
            {
                bool drawn = _numbers[i] >= 0 && _set.StateAt(_numbers[i], t) >= 0;
                if (_pictures[i].enabled != drawn) _pictures[i].enabled = drawn;
            }
            // From the middle in screen heights: the same spot of the page at any width.
            if (on) _sprite.position = _cam.ViewportToWorldPoint(new Vector3(0.5f + x * Screen.height / Screen.width, 0.5f + y, _depth));
        }

        public void Clear()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
            _sprite = null;
            _set = null;
            _pictures.Clear();
            _numbers.Clear();
            _cam = null;
        }

        private static object Part(object hud, string field)
        {
            FieldInfo f = hud as UnityEngine.Object != null ? hud.GetType().GetField(field, Inst) : null;
            object v = f != null ? f.GetValue(hud) : null;
            return v as UnityEngine.Object != null ? v : null;
        }
    }
}
