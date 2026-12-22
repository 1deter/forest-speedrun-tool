using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // How a copy of the player's body (Game/ArmsReplica) looks from outside
    // (T-0979, live 2026-12-22): in first person the game hides the head and
    // more on layers its view camera leaves out (5, 8, 27; char_head1_geo is
    // on 27), and the hair and beard only cast a shadow. The ghost's figure
    // needs them; the first-person replay must not have them (its camera
    // sits 5 cm from the head joint). So every renderer keeps what it had
    // and Set switches between the two.
    //
    // Opacity: whole = the game's own materials, one to one. Below, each
    // renderer gets a see-through material (Transparent/Diffuse with its
    // texture and colour) and, where it has one submesh, a depth-only pass
    // before it, so the far arm does not show through the chest. Made on
    // first use, for the renderers that are on. Late in the queue: a see-
    // through material at its usual place lost the head against the sky and
    // what stood in water (live, Sprites/Default at 3000).
    // ------------------------------------------------------------------
    public sealed class FigureLook
    {
        /// Live: the view camera's mask is -134218017, everything but these.
        private const int HiddenLayers = (1 << 5) | (1 << 8) | (1 << 27);
        /// In the camera's mask; where the hidden parts go for the outside view.
        private const int ShownLayer = 18;

        private const int DepthQueue = 3899, FadeQueue = 3900;

        private sealed class Part
        {
            public Renderer R;
            public int Layer;
            public ShadowCastingMode Shadows;
            public bool Hair;
            public bool Mesh;              // a mesh, not particles or a trail
            public Material[] Own;
            public MaterialPropertyBlock Block;   // null = it had none
            public Material[] Faded;       // null until needed
            public bool FadedOn;
        }

        private readonly List<Part> _parts = new List<Part>();
        private readonly List<Light> _lights = new List<Light>();
        private readonly List<bool> _lightOn = new List<bool>();
        private static Shader _fadeShader;
        private static Material _depth;
        private static readonly int ColourId = Shader.PropertyToID("_Color");

        private bool _outside, _lit = true, _dirty = true;
        private float _opacity = 1f;

        /// Every renderer and light under `root` (the body, or a held model
        /// copied later).
        public void Add(GameObject root)
        {
            Renderer[] rs = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                Part p = new Part();
                p.R = rs[i];
                p.Layer = rs[i].gameObject.layer;
                p.Shadows = rs[i].shadowCastingMode;
                p.Hair = rs[i].name.StartsWith("char_Hair", StringComparison.Ordinal) || rs[i].name.StartsWith("char_Beard", StringComparison.Ordinal);
                p.Mesh = rs[i] is SkinnedMeshRenderer || rs[i] is MeshRenderer;
                _parts.Add(p);
            }
            Light[] ls = root.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < ls.Length; i++) { _lights.Add(ls[i]); _lightOn.Add(ls[i].enabled); }
            _dirty = true;
        }

        /// Other parts are on now (a held item changed).
        public void Changed() { _dirty = true; }

        /// `outside`: seen from outside (head, hair) or first person.
        /// `lit`: its own lights shine (a torch, a flare).
        public void Set(bool outside, float opacity, bool lit)
        {
            if (!outside || opacity >= GhostBody.SolidFrom) opacity = 1f;
            if (_outside == outside && _lit == lit && _opacity == opacity && !_dirty) return;
            bool whole = _dirty || _outside != outside || (_opacity >= 1f) != (opacity >= 1f);
            if (_dirty || _lit != lit)
                for (int i = 0; i < _lights.Count; i++) if (_lights[i] != null) _lights[i].enabled = lit && _lightOn[i];
            _outside = outside; _lit = lit; _opacity = opacity; _dirty = false;
            for (int i = 0; i < _parts.Count; i++)
            {
                Part p = _parts[i];
                if (p.R == null) continue;
                if (whole) Apply(p);
                if (p.FadedOn) Alpha(p);
            }
        }

        private void Apply(Part p)
        {
            GameObject g = p.R.gameObject;
            g.layer = _outside && ((1 << p.Layer) & HiddenLayers) != 0 ? ShownLayer : p.Layer;
            if (p.Hair) p.R.shadowCastingMode = _outside ? ShadowCastingMode.On : p.Shadows;
            bool faded = _outside && _opacity < 1f && p.Mesh;
            // Only what is on now gets materials made (334 renderers, about ten on).
            if (faded && p.Faded == null && (!p.R.enabled || !g.activeInHierarchy || !MakeFaded(p))) faded = false;
            if (faded == p.FadedOn) return;
            p.FadedOn = faded;
            if (faded)
            {
                p.R.SetPropertyBlock(null);   // its colour would win over the material's
                p.R.sharedMaterials = p.Faded;
            }
            else
            {
                p.R.sharedMaterials = p.Own;
                if (p.Block != null) p.R.SetPropertyBlock(p.Block);
            }
        }

        private void Alpha(Part p)
        {
            for (int i = 0; i < p.Own.Length; i++)
            {
                Material m = p.Faded[i];
                if (m == null) continue;
                Color c = m.color;
                c.a = _opacity;
                m.color = c;
            }
        }

        private static bool MakeFaded(Part p)
        {
            Material depth = DepthOnly();
            Material[] own = p.R.sharedMaterials;
            if (own.Length == 0) return false;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            p.R.GetPropertyBlock(block);
            bool pre = depth != null && own.Length == 1 && !p.Hair && SubMeshes(p.R) == 1;
            Material[] faded = new Material[own.Length + (pre ? 1 : 0)];
            for (int i = 0; i < own.Length; i++)
            {
                faded[i] = Faded(own[i], block);
                if (own[i] != null && faded[i] == null)
                {
                    for (int k = 0; k < i; k++) if (faded[k] != null) UnityEngine.Object.Destroy(faded[k]);
                    return false;
                }
            }
            if (pre) faded[own.Length] = depth;
            p.Own = own;
            p.Block = block.isEmpty ? null : block;
            p.Faded = faded;
            return true;
        }

        /// A see-through material with this one's texture and colour (a
        /// property block's colour, if it has one: the skin's is there).
        /// Null without the shader or the source.
        public static Material Faded(Material own, MaterialPropertyBlock block)
        {
            if (own == null) return null;
            if (_fadeShader == null) _fadeShader = Shader.Find("Transparent/Diffuse");
            if (_fadeShader == null) return null;
            Material m = new Material(_fadeShader);
            m.hideFlags = HideFlags.HideAndDontSave;
            m.renderQueue = FadeQueue;
            if (own.HasProperty("_MainTex"))
            {
                m.mainTexture = own.mainTexture;
                m.mainTextureOffset = own.mainTextureOffset;
                m.mainTextureScale = own.mainTextureScale;
            }
            Color c = own.HasProperty(ColourId) ? own.GetColor(ColourId) : Color.white;
            Vector4 v = block != null && !block.isEmpty ? block.GetVector(ColourId) : Vector4.zero;
            if (v.x + v.y + v.z > 0f)
            {
                // A block holds the colour as the shader reads it.
                c = new Color(v.x, v.y, v.z, 1f);
                if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.gamma;
            }
            c.a = 1f;
            m.color = c;
            return m;
        }

        /// Writes depth and no colour, just before the see-through pass.
        public static Material DepthOnly()
        {
            if (_depth != null) return _depth;
            Shader s = Shader.Find("Hidden/Internal-Colored");
            if (s == null) return null;
            _depth = new Material(s);
            _depth.hideFlags = HideFlags.HideAndDontSave;
            _depth.renderQueue = DepthQueue;
            _depth.SetInt("_SrcBlend", (int)BlendMode.Zero);
            _depth.SetInt("_DstBlend", (int)BlendMode.One);
            _depth.SetInt("_Cull", (int)CullMode.Back);
            _depth.SetInt("_ZWrite", 1);
            _depth.SetInt("_ZTest", (int)CompareFunction.LessEqual);
            return _depth;
        }

        /// How many pieces its mesh has; 0 without one (particles, a line).
        internal static int SubMeshes(Renderer r)
        {
            SkinnedMeshRenderer s = r as SkinnedMeshRenderer;
            if (s != null) return s.sharedMesh != null ? s.sharedMesh.subMeshCount : 0;
            MeshFilter f = r.GetComponent<MeshFilter>();
            return f != null && f.sharedMesh != null ? f.sharedMesh.subMeshCount : 0;
        }

        /// The materials made here (the renderers go with the copy).
        public void Destroy()
        {
            for (int i = 0; i < _parts.Count; i++)
            {
                Material[] f = _parts[i].Faded;
                if (f == null) continue;
                for (int k = 0; k < f.Length; k++)
                    if (f[k] != null && !ReferenceEquals(f[k], _depth)) UnityEngine.Object.Destroy(f[k]);
            }
            _parts.Clear();
            _lights.Clear();
            _lightOn.Clear();
        }
    }
}
