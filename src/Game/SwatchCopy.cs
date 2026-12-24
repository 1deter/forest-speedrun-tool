using System;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The colour swatch of the options' GHOST BUILDING TINT row in a replay (T-2030). It is no piece of the
    // interface: two cubes in the ghost buildings' material, drawn by a camera of the pause menu's own
    // (CameraGhostTint; game-notes, *The swatch*). So here: two cubes with the same meshes and copies of the
    // materials in the RUN's colour, on the card of Game/UiStage, beside the copy of the row's box, seen by
    // a camera that stands to the card's as the game's stands to the menu's. The game's own cubes,
    // materials and setting are only read.
    // ------------------------------------------------------------------
    public sealed class SwatchCopy
    {
        private const int Layer = 31;   // nothing of the game's is on it. The view camera draws it too, but they are 5 cm at the world's origin
        private static readonly int TintId = Shader.PropertyToID("_TintColor");

        private readonly GameObject[] _cubes = new GameObject[2];
        private readonly Material[] _mats = new Material[2];
        private readonly Vector3[] _from = new Vector3[2], _size = new Vector3[2];   // from the box and against its scale, along the menu's axes
        private GameObject _look;

        /// The row a piece of the menu belongs to when that shows a swatch, else null.
        public static Transform RowOf(Transform piece, Transform menu)
        {
            for (Transform t = piece.parent; t != null && t != menu; t = t.parent)
                if (t.Find("Cube") != null && t.Find("Cube (1)") != null) return t;
            return null;
        }

        /// `box`: the game's own box of the row, in the menu or in the game's model of the options pages. `none` says why there is no copy.
        public static SwatchCopy Make(Transform box, Transform root, Transform body, Camera card, out string none)
        {
            none = null;
            object hud = UiWatch.Hud();
            GameObject menu = hud as UnityEngine.Object != null ? UiWatch.RootOf(hud, UiTrack.Pause) : null;
            Camera eye = menu != null ? UiWatch.EyeOf(hud, UiTrack.Pause) : null;
            if (eye == null) { none = "no pause menu"; return null; }
            Camera own = null;
            Camera[] all = menu.GetComponentsInChildren<Camera>(true);
            for (int i = 0; i < all.Length && own == null; i++) if (all[i].name == "CameraGhostTint") own = all[i];
            if (own == null) { none = "no CameraGhostTint"; return null; }
            Transform row = RowOf(box, menu.transform), top = box;
            while (top != menu.transform && top.parent != null) top = top.parent;   // the menu, or the model's own top
            float unit = box.lossyScale.x;
            if (row == null || Mathf.Abs(unit) < 1e-9f) { none = "no row or a box without a size"; return null; }

            SwatchCopy s = new SwatchCopy();
            try
            {
                Quaternion level = Quaternion.Inverse(top.rotation);
                for (int i = 0; i < 2; i++)
                {
                    Transform t = row.Find(i == 0 ? "Cube" : "Cube (1)");
                    MeshFilter mesh = t.GetComponent<MeshFilter>();
                    Renderer drawn = t.GetComponent<Renderer>();
                    Material mat = drawn != null ? drawn.sharedMaterial : null;   // never .material: the game's cube would get one of its own
                    if (mesh == null || mesh.sharedMesh == null || mat == null || !mat.HasProperty(TintId)) { none = "no mesh or material on " + t.name; s.Clear(); return null; }
                    s._from[i] = level * (t.position - box.position) / unit;
                    s._size[i] = t.lossyScale / unit;
                    GameObject g = s._cubes[i] = new GameObject("ForestOverlay_Swatch");
                    g.SetActive(false);
                    g.layer = Layer;
                    g.transform.SetParent(body, false);
                    g.transform.localRotation = level * t.rotation;
                    g.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                    MeshRenderer r = g.AddComponent<MeshRenderer>();
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    r.sharedMaterial = s._mats[i] = new Material(mat);
                }
                s._look = new GameObject("ForestOverlay_SwatchCamera");
                s._look.SetActive(false);
                s._look.transform.SetParent(root, false);
                Camera cam = s._look.AddComponent<Camera>();
                cam.CopyFrom(own);
                Quaternion turn = Quaternion.Inverse(eye.transform.rotation);
                cam.transform.localPosition = turn * (own.transform.position - eye.transform.position);
                cam.transform.localRotation = turn * own.transform.rotation;
                cam.cullingMask = 1 << Layer;
                cam.depth = card.depth + 0.25f;   // over the menu, under the hand (Game/HandPointer)
                cam.enabled = true;   // with its object
                return s;
            }
            catch (Exception) { s.Clear(); throw; }
        }

        /// The colour as OptionRows.SwatchColour gives it; null = not drawn.
        public void Colour(float[] c)
        {
            bool on = c != null;
            for (int i = 0; i < 2; i++)
            {
                if (on) _mats[i].SetColor(TintId, new Color(c[0], c[1], c[2], i == 0 ? 1f : c[3]));
                if (_cubes[i].activeSelf != on) _cubes[i].SetActive(on);
            }
            if (_look.activeSelf != on) _look.SetActive(on);
        }

        /// Beside the box, which stands at `box` on the card in `scale` of its size.
        public void Place(Vector3 box, float scale)
        {
            for (int i = 0; i < 2; i++)
            {
                _cubes[i].transform.localPosition = box + _from[i] * scale;
                _cubes[i].transform.localScale = _size[i] * scale;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < 2; i++)
            {
                if (_cubes[i] != null) UnityEngine.Object.Destroy(_cubes[i]);
                if (_mats[i] != null) UnityEngine.Object.Destroy(_mats[i]);
            }
            if (_look != null) UnityEngine.Object.Destroy(_look);
        }
    }
}
