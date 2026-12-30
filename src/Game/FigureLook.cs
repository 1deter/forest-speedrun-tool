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
    // The game's own materials, one to one, solid at every opacity. WHY not
    // see-through: the game draws its sky and water over whatever is not in
    // the depth buffer, so a see-through ghost lost its head against the sky
    // and its hair everywhere (live, two materials tried, 2026-12-22). A blue
    // tint instead read as a fault (the author, 2026-12-23).
    // ------------------------------------------------------------------
    public sealed class FigureLook
    {
        /// Live: the view camera's mask is -134218019, everything but these and layer 1, which its ParticleCam draws.
        private const int HiddenLayers = (1 << 5) | (1 << 8) | (1 << 27);
        /// In the camera's mask; where the hidden parts go for the outside view.
        private const int ShownLayer = 18;

        /// The game's own view leaves this layer out (the head and more).
        public static bool HiddenInFirstPerson(int layer) { return ((1 << layer) & HiddenLayers) != 0; }

        // The preview's materials (Plain, DepthOnly).
        private const int DepthQueue = 3899, PlainQueue = 3900;

        private sealed class Part
        {
            public Renderer R;
            public int Layer;
            public ShadowCastingMode Shadows;
            public bool Hair;
            public MaterialPropertyBlock Block;   // null = it had none
        }

        private readonly List<Part> _parts = new List<Part>();
        private readonly List<Light> _lights = new List<Light>();
        private readonly List<bool> _lightOn = new List<bool>();
        private static Shader _plainShader;
        private static Material _depth;
        private static readonly int ColourId = Shader.PropertyToID("_Color");

        private bool _outside, _lit = true, _dirty = true;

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
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                rs[i].GetPropertyBlock(block);
                p.Block = block.isEmpty ? null : block;
                _parts.Add(p);
            }
            Light[] ls = root.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < ls.Length; i++) { _lights.Add(ls[i]); _lightOn.Add(ls[i].enabled); }
            _dirty = true;
        }

        /// Lets go of what was destroyed since.
        public void Prune()
        {
            for (int i = _parts.Count - 1; i >= 0; i--) if (_parts[i].R == null) _parts.RemoveAt(i);
            for (int i = _lights.Count - 1; i >= 0; i--) if (_lights[i] == null) { _lights.RemoveAt(i); _lightOn.RemoveAt(i); }
        }

        /// The renderer got another material or wounds (T-1184): `block` is its own
        /// property block now (null = none).
        public void Restyle(Renderer r, MaterialPropertyBlock block)
        {
            r.SetPropertyBlock(block);
            for (int i = 0; i < _parts.Count; i++)
            {
                Part p = _parts[i];
                if (!ReferenceEquals(p.R, r)) continue;
                p.Block = block;
                return;
            }
        }

        /// The renderer's own property block; null = none.
        public MaterialPropertyBlock BlockOf(Renderer r)
        {
            for (int i = 0; i < _parts.Count; i++) if (ReferenceEquals(_parts[i].R, r)) return _parts[i].Block;
            return null;
        }

        /// One of its lights on or off by the run (T-1183); it shines while `lit` too.
        public void SetLight(Light light, bool on)
        {
            for (int i = 0; i < _lights.Count; i++)
            {
                if (!ReferenceEquals(_lights[i], light)) continue;
                _lightOn[i] = on;
                light.enabled = on && _lit;
                return;
            }
            light.enabled = on;
        }

        /// Whether the light is meant to shine (Set may hold all of them off).
        public bool LightOn(Light light)
        {
            for (int i = 0; i < _lights.Count; i++) if (ReferenceEquals(_lights[i], light)) return _lightOn[i];
            return light.enabled;
        }

        /// Other parts are on now (a held item changed).
        public void Changed() { _dirty = true; }

        /// `outside`: seen from outside (head, hair) or first person.
        /// `lit`: its own lights shine (a torch, a flare).
        public void Set(bool outside, bool lit)
        {
            if (_outside == outside && _lit == lit && !_dirty) return;
            if (_dirty || _lit != lit)
                for (int i = 0; i < _lights.Count; i++) if (_lights[i] != null) _lights[i].enabled = lit && _lightOn[i];
            _outside = outside; _lit = lit; _dirty = false;
            for (int i = 0; i < _parts.Count; i++)
            {
                Part p = _parts[i];
                if (p.R == null) continue;
                Apply(p);
            }
        }

        private void Apply(Part p)
        {
            GameObject g = p.R.gameObject;
            g.layer = _outside && ((1 << p.Layer) & HiddenLayers) != 0 ? ShownLayer : p.Layer;
            if (p.Hair) p.R.shadowCastingMode = _outside ? ShadowCastingMode.On : p.Shadows;
        }

        /// The colour of the renderer's first material as its shader reads it. False when it takes none.
        public static bool MaterialColour(Renderer r, out Vector4 colour)
        {
            Material own = r.sharedMaterial;
            bool has = own != null && own.HasProperty(ColourId);
            colour = has ? (Vector4)Linear(own.GetColor(ColourId)) : Vector4.one;
            return has;
        }

        /// The block's _Color, as the shader reads it. In this Unity a slot the game filled with
        /// SetColor stays a colour: SetVector on it turns the value linear once more (live
        /// 2026-12-22: 0.67 read back as 0.406), on a new one it does not. So it is read back.
        /// True when it read back off and was written as a colour (a guard the replay's copies count;
        /// a pale copy was never measured).
        public static bool SetShaderColour(MaterialPropertyBlock block, Vector4 v) { return SetShaderColour(block, ColourId, v); }

        public static bool SetShaderColour(MaterialPropertyBlock block, int id, Vector4 v)
        {
            block.SetVector(id, v);
            if (!Off(block.GetVector(id), v)) return false;
            Color c = new Color(v.x, v.y, v.z, v.w);
            block.SetColor(id, QualitySettings.activeColorSpace == ColorSpace.Linear ? c.gamma : c);
            return true;
        }

        private static bool Off(Vector4 a, Vector4 b)
        {
            return Mathf.Abs(a.x - b.x) > 0.005f || Mathf.Abs(a.y - b.y) > 0.005f || Mathf.Abs(a.z - b.z) > 0.005f;
        }

        private static Color Linear(Color c)
        {
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
        }

        /// For the Views preview, whose camera cannot draw the game's own
        /// materials: a plain one with this one's texture and colour (a
        /// property block's colour, if it has one: the skin's is there).
        /// Null without the shader or the source.
        public static Material Plain(Material own, MaterialPropertyBlock block)
        {
            if (own == null) return null;
            if (_plainShader == null) _plainShader = Shader.Find("Transparent/Diffuse");
            if (_plainShader == null) return null;
            Material m = new Material(_plainShader);
            m.hideFlags = HideFlags.HideAndDontSave;
            m.renderQueue = PlainQueue;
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
            // A cutout (hair) is whole where its texture passes the cutoff.
            float cutoff = own.renderQueue >= (int)RenderQueue.AlphaTest && own.HasProperty("_Cutoff") ? own.GetFloat("_Cutoff") : 1f;
            c.a = 1f / Mathf.Clamp(cutoff, 0.2f, 1f);
            m.color = c;
            return m;
        }

        /// Writes depth and no colour, just before Plain.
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

        public void Destroy()
        {
            _parts.Clear();
            _lights.Clear();
            _lightOn.Clear();
        }
    }
}
