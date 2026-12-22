using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The ghost's figure for Views' PREVIEW (T-0979): a still of the
    // player's own model. A short-lived ArmsReplica stands idle, each of its
    // renderers that is on is baked to a plain mesh (BakeMesh: skinned now,
    // on the CPU - a skinned renderer switched on for one hand-made render
    // may not have been skinned yet), and the copy goes. With no player (the
    // title screen) or a failed copy, a plain grey body of simple shapes
    // stands in: the mock's.
    //
    // Drawn with the see-through materials of Game/FigureLook on the
    // preview's layer under its own light: the sample stands 4 km up, in
    // whatever light the game has there.
    // ------------------------------------------------------------------
    public sealed class FigureModel
    {
        private readonly int _layer;
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<Material> _mats = new List<Material>();
        private Animator _madeFrom;    // the player the still is of
        private Animator _failedFor;   // the player a copy could not be made of
        private float _alpha = -1f;

        /// Feet at its origin, facing +z, Data/GhostBody.Height tall.
        public GameObject Root;
        /// The player's model, not the stand-in.
        public bool Real { get { return Root != null && !ReferenceEquals(_madeFrom, null); } }

        public FigureModel(int layer) { _layer = layer; }

        /// The still, made when there is none yet or the player is another
        /// one (a load). The last player's stays at the title screen.
        public void Ensure(Transform parent)
        {
            Animator live = AnimReader.PlayerAnimator();
            if (live != null && live != _madeFrom && live != _failedFor)
            {
                Clear();
                if (Bake(live, parent)) return;
                _failedFor = live;
            }
            if (Root == null) StandIn(parent);
        }

        public void Opacity(float a)
        {
            if (a == _alpha) return;
            _alpha = a;
            for (int i = 0; i < _mats.Count; i++)
            {
                if (_mats[i] == null) continue;
                Color c = _mats[i].color;
                c.a = a;
                _mats[i].color = c;
            }
        }

        private bool Bake(Animator live, Transform parent)
        {
            float t0 = Time.realtimeSinceStartup;
            string why;
            ArmsReplica r = ArmsReplica.Build(null, out why);
            if (r == null) { Say("Preview: the ghost's figure is a stand-in (" + why + ")."); return false; }
            int shown = 0;
            try
            {
                NewRoot(parent);
                r.Look.Set(true, 1f, false);
                r.Place(new Vector3(0f, PreviewBase - 50f, 0f), 0f);
                r.Walk(0f, 0f, 0f, 0.1f);
                Vector3 feet = r.Holder.transform.position - new Vector3(0f, GhostBody.FeetBelow, 0f);
                Renderer[] rs = r.Body.GetComponentsInChildren<Renderer>(false);
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                for (int i = 0; i < rs.Length; i++)
                {
                    Renderer s = rs[i];
                    if (!s.enabled || s.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
                    Mesh mesh = null;
                    Vector3 scale = Vector3.one;
                    SkinnedMeshRenderer skin = s as SkinnedMeshRenderer;
                    if (skin != null)
                    {
                        if (skin.sharedMesh == null) continue;
                        mesh = new Mesh();
                        mesh.hideFlags = HideFlags.HideAndDontSave;
                        skin.BakeMesh(mesh);   // its vertices carry the scale already
                        _meshes.Add(mesh);
                    }
                    else if (s is MeshRenderer)
                    {
                        MeshFilter f = s.GetComponent<MeshFilter>();
                        mesh = f != null ? f.sharedMesh : null;
                        scale = s.transform.lossyScale;
                    }
                    if (mesh == null || mesh.vertexCount == 0) continue;
                    block.Clear();
                    s.GetPropertyBlock(block);
                    Material[] own = s.sharedMaterials;
                    bool hair = s.name.StartsWith("char_Hair", StringComparison.Ordinal) || s.name.StartsWith("char_Beard", StringComparison.Ordinal);
                    Material depth = own.Length == 1 && mesh.subMeshCount == 1 && !hair ? FigureLook.DepthOnly() : null;
                    Material[] mats = new Material[own.Length + (depth != null ? 1 : 0)];
                    bool ok = own.Length > 0;
                    for (int m = 0; m < own.Length; m++)
                    {
                        mats[m] = FigureLook.Faded(own[m], block);
                        if (mats[m] != null) _mats.Add(mats[m]);
                        else ok = false;
                    }
                    if (!ok) continue;
                    if (depth != null) mats[own.Length] = depth;
                    GameObject g = Piece(s.name, mesh, mats);
                    g.transform.localPosition = s.transform.position - feet;
                    g.transform.localRotation = s.transform.rotation;
                    g.transform.localScale = scale;
                    shown++;
                }
            }
            catch (Exception ex) { why = ex.GetType().Name + " " + ex.Message; shown = 0; }
            r.Show(false);
            r.Destroy();
            if (shown == 0)
            {
                Clear();
                Say("Preview: the ghost's figure is a stand-in (" + (why ?? "nothing to bake") + ").");
                return false;
            }
            _madeFrom = live;
            Say("Preview: the ghost's figure made from the player, " + shown + " parts, " +
                ((Time.realtimeSinceStartup - t0) * 1000f).ToString("0.0") + " ms.");
            return true;
        }

        private static float PreviewBase { get { return Core.PreviewRig.BaseY; } }

        private static void Say(string text)
        {
            // log: Preview
            if (Core.PreviewRig.Log != null) Core.PreviewRig.Log(text);
        }

        private void NewRoot(Transform parent)
        {
            Root = new GameObject("GhostFigure");
            Root.hideFlags = HideFlags.HideAndDontSave;
            Root.layer = _layer;
            Root.transform.SetParent(parent, false);
            // over the viewer's shoulder, soft enough that the texture reads
            GameObject g = new GameObject("GhostFigureLight");
            g.hideFlags = HideFlags.HideAndDontSave;
            g.transform.SetParent(Root.transform, false);
            g.transform.localRotation = Quaternion.Euler(35f, 30f, 0f);
            Light l = g.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1f;
            l.color = Color.white;
            l.shadows = LightShadows.None;
            l.cullingMask = 1 << _layer;
            _alpha = -1f;
        }

        private GameObject Piece(string name, Mesh mesh, Material[] mats)
        {
            GameObject g = new GameObject(name);
            g.hideFlags = HideFlags.HideAndDontSave;
            g.layer = _layer;
            g.transform.SetParent(Root.transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return g;
        }

        // Centre x y z and size x y z of the stand-in's parts, for a body 1 high.
        private static readonly float[] Shapes =
        {
            0f, 0.92f, 0f, 0.13f, 0.15f, 0.14f,       // head (a sphere)
            0f, 0.66f, 0f, 0.24f, 0.34f, 0.13f,       // body
            -0.16f, 0.65f, 0f, 0.07f, 0.34f, 0.08f,   // arms
            0.16f, 0.65f, 0f, 0.07f, 0.34f, 0.08f,
            -0.065f, 0.24f, 0f, 0.1f, 0.48f, 0.11f,   // legs
            0.065f, 0.24f, 0f, 0.1f, 0.48f, 0.11f,
        };

        private void StandIn(Transform parent)
        {
            NewRoot(parent);
            _madeFrom = null;
            Shader shader = Shader.Find("Hidden/Internal-Colored");
            Material depth = FigureLook.DepthOnly();
            if (shader == null || depth == null) return;
            Material grey = new Material(shader);
            grey.hideFlags = HideFlags.HideAndDontSave;
            grey.renderQueue = 3900;   // after FigureLook.DepthOnly
            grey.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            grey.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            grey.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Back);
            grey.SetInt("_ZWrite", 0);
            grey.color = new Color(0.91f, 0.91f, 0.91f, 1f);
            _mats.Add(grey);
            Material[] mats = { grey, depth };
            for (int i = 0; i + 5 < Shapes.Length; i += 6)
            {
                GameObject tmp = GameObject.CreatePrimitive(i == 0 ? PrimitiveType.Sphere : PrimitiveType.Cube);
                Mesh mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                UnityEngine.Object.DestroyImmediate(tmp);
                GameObject g = Piece("StandIn", mesh, mats);
                g.transform.localPosition = new Vector3(Shapes[i], Shapes[i + 1], Shapes[i + 2]) * GhostBody.Height;
                g.transform.localScale = new Vector3(Shapes[i + 3], Shapes[i + 4], Shapes[i + 5]) * GhostBody.Height;
            }
        }

        public void Clear()
        {
            if (Root != null) UnityEngine.Object.Destroy(Root);
            Root = null;
            for (int i = 0; i < _meshes.Count; i++) if (_meshes[i] != null) UnityEngine.Object.Destroy(_meshes[i]);
            for (int i = 0; i < _mats.Count; i++) if (_mats[i] != null) UnityEngine.Object.Destroy(_mats[i]);
            _meshes.Clear();
            _mats.Clear();
            _madeFrom = null;
            _alpha = -1f;
        }
    }
}
