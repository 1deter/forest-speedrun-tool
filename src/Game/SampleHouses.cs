using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The built house and the blueprint of Views' REPLAY preview (T-0980):
    // the game's log cabin and a shelter still to be built, copied like a
    // replay's (Game/ReplayBuildings) and scaled like the ghost beside them.
    // With no game loaded (the title screen) plain grey ones with a gable
    // stand in: the mock's. The blueprint is plain blue here: the game's
    // blueprint material is all but black on the preview's dark ground.
    // ------------------------------------------------------------------
    public sealed class SampleHouses
    {
        // BuildingTypes names: Built, Placed (PreviewRigMath.ReplayHouse 0 and 1).
        private static readonly string[] Kinds = { "LogCabinMed", "Shelter" };
        private static readonly float[] Yaw = { 12f, -20f };
        private static readonly Color Grey = new Color(0.55f, 0.58f, 0.55f, 1f);

        private readonly int _layer;
        private readonly BuildingMaterials _mats = new BuildingMaterials();
        private readonly BuildingModel[] _models = new BuildingModel[2];
        private readonly GameObject[] _plain = new GameObject[2];
        private readonly Material[] _plainMats = new Material[2];
        private Mesh _gable;
        private bool _tried;      // the game's models were asked for once with a game loaded
        private bool _coloured;

        public SampleHouses(int layer) { _layer = layer; }

        public void Hide()
        {
            for (int k = 0; k < 2; k++)
            {
                if (_models[k] != null) _models[k].Show(BuildingLook.None, _mats);
                if (_plain[k] != null) _plain[k].SetActive(false);
            }
        }

        /// Both at `opacity`; `drawn[k]` false = neither could be made, its box stays.
        public void Show(Transform parent, float opacity, bool[] drawn)
        {
            if (!_coloured) { _coloured = true; _mats.SetBlueprint(false); }
            if (!_tried) MakeModels(parent);
            _mats.Opacity(opacity);
            for (int k = 0; k < 2; k++)
            {
                drawn[k] = true;
                if (_models[k] != null && _models[k].Holder != null)
                {
                    _models[k].Show(k == 0 ? BuildingLook.Plain : BuildingLook.Blueprint, _mats);
                    continue;
                }
                if (_plain[k] == null) MakePlain(k, parent);
                if (_plain[k] == null) { drawn[k] = false; continue; }
                Color c = k == 0 ? Grey : ReplayBehaviour.PlacedColour;
                if (k == 1) c.a *= opacity;   // the finished one is solid, as in a replay
                _plainMats[k].color = c;
                _plain[k].SetActive(true);
            }
        }

        private void MakeModels(Transform parent)
        {
            string why;
            Dictionary<string, GameObject> prefabs = BuildingPrefabs.Read(out why);
            if (prefabs == null) return;   // the title screen: asked again at the next render
            _tried = true;
            for (int k = 0; k < 2; k++)
            {
                GameObject prefab;
                why = "not among the game's blueprints";
                if (prefabs.TryGetValue(Kinds[k], out prefab)) _models[k] = BuildingModel.Copy(Kinds[k], prefab, parent, out why);
                if (_models[k] == null)
                {
                    // log: Preview
                    if (Core.PreviewRig.Log != null) Core.PreviewRig.Log("Preview: a plain house stands in for " + Kinds[k] + " (" + why + ").");
                    continue;
                }
                float cx, cy, cz, sx, sy, sz;
                PreviewRigMath.ReplayHouse(k, out cx, out cy, out cz, out sx, out sy, out sz);
                BuildingModel m = _models[k];
                m.SetLayer(_layer);
                Transform t = m.Holder.transform;
                t.localScale = Vector3.one * PreviewRigMath.FigureScale;
                t.localRotation = Quaternion.Euler(0f, Yaw[k], 0f);
                t.localPosition = Vector3.zero;
                // Its middle over the sample's place, its lowest point on the ground.
                m.Show(k == 0 ? BuildingLook.Plain : BuildingLook.Blueprint, _mats);
                Bounds b = m.Bounds();
                Vector3 at = parent.position;
                t.localPosition = new Vector3(cx - (b.center.x - at.x), -(b.min.y - at.y), cz - (b.center.z - at.z));
            }
        }

        private void MakePlain(int k, Transform parent)
        {
            Shader s = Shader.Find("Transparent/Diffuse");
            Material depth = FigureLook.DepthOnly();
            if (s == null || depth == null) return;
            if (_gable == null) _gable = Gable();
            Material m = new Material(s);
            m.hideFlags = HideFlags.HideAndDontSave;
            m.renderQueue = 3900;   // after FigureLook.DepthOnly
            _plainMats[k] = m;
            GameObject g = new GameObject("PlainHouse");
            g.hideFlags = HideFlags.HideAndDontSave;
            g.layer = _layer;
            g.transform.SetParent(parent, false);
            float cx, cy, cz, sx, sy, sz;
            PreviewRigMath.ReplayHouse(k, out cx, out cy, out cz, out sx, out sy, out sz);
            g.transform.localPosition = new Vector3(cx, 0f, cz);
            g.transform.localRotation = Quaternion.Euler(0f, Yaw[k], 0f);
            g.transform.localScale = new Vector3(sx, sy, sz);
            g.AddComponent<MeshFilter>().sharedMesh = _gable;
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { m, depth };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _plain[k] = g;
        }

        // A house 1 x 1 x 1 on the ground: walls to 0.65, a gable along z.
        // Every face has its own corners, so each is shaded flat.
        private static Mesh Gable()
        {
            const float w = 0.5f, wall = 0.65f;
            Vector3 a = new Vector3(-w, 0f, -w), b = new Vector3(w, 0f, -w), c = new Vector3(w, wall, -w), d = new Vector3(-w, wall, -w), top = new Vector3(0f, 1f, -w);
            Vector3 back = new Vector3(0f, 0f, 1f);
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();
            Quad(v, t, a, d, c, b);                                     // front
            Tri(v, t, d, top, c);
            Quad(v, t, b + back, c + back, d + back, a + back);         // back
            Tri(v, t, c + back, top + back, d + back);
            Quad(v, t, a + back, d + back, d, a);                       // left
            Quad(v, t, b, c, c + back, b + back);                       // right
            Quad(v, t, d, d + back, top + back, top);                   // the roof's two sides
            Quad(v, t, top, top + back, c + back, c);
            Mesh m = new Mesh();
            m.hideFlags = HideFlags.HideAndDontSave;
            m.vertices = v.ToArray();
            m.triangles = t.ToArray();
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static void Tri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c)
        {
            int o = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            t.Add(o); t.Add(o + 1); t.Add(o + 2);
        }

        private static void Quad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Tri(v, t, a, b, c);
            Tri(v, t, a, c, d);
        }

        public void Clear()
        {
            for (int k = 0; k < 2; k++)
            {
                if (_models[k] != null) _models[k].Destroy();
                _models[k] = null;
                if (_plain[k] != null) Object.Destroy(_plain[k]);
                _plain[k] = null;
                if (_plainMats[k] != null) Object.Destroy(_plainMats[k]);
                _plainMats[k] = null;
            }
            if (_gable != null) Object.Destroy(_gable);
            _gable = null;
            _mats.Destroy();
            _tried = false;
            _coloured = false;
        }
    }
}
