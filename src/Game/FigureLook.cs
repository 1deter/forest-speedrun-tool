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
    // Opacity: 100 = the game's own materials, one to one. Below, they are
    // tinted towards a ghostly blue (Data/GhostBody.Tint) and stay solid. WHY
    // not see-through: the game draws its sky and water over whatever is not
    // in the depth buffer, so a see-through ghost lost its head against the
    // sky and its hair everywhere (live, two materials tried, 2026-12-22).
    // The tint goes in the renderer's property block, on top of what the game
    // has there (the skin's colour, blood).
    // ------------------------------------------------------------------
    public sealed class FigureLook
    {
        /// Live: the view camera's mask is -134218017, everything but these.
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
            public bool HasColour;         // a mesh whose material takes a tint
            public Vector4 Colour;         // its colour as the shader reads it
            public MaterialPropertyBlock Block;   // null = it had none
            public bool Tinted;
        }

        private readonly List<Part> _parts = new List<Part>();
        private readonly List<Light> _lights = new List<Light>();
        private readonly List<bool> _lightOn = new List<bool>();
        private static Shader _plainShader;
        private static MaterialPropertyBlock _scratch;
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
                p.HasColour = (rs[i] is SkinnedMeshRenderer || rs[i] is MeshRenderer) && ColourOf(rs[i], out p.Colour);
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
        /// property block now (null = none); the tint goes back over it.
        public void Restyle(Renderer r, MaterialPropertyBlock block)
        {
            r.SetPropertyBlock(block);
            for (int i = 0; i < _parts.Count; i++)
            {
                Part p = _parts[i];
                if (!ReferenceEquals(p.R, r)) continue;
                p.Block = block;
                p.HasColour = (r is SkinnedMeshRenderer || r is MeshRenderer) && ColourOf(r, out p.Colour);
                p.Tinted = false;
                _dirty = true;
                return;
            }
        }

        /// The renderer's own property block, without the tint; null = none.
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
        public void Set(bool outside, float opacity, bool lit)
        {
            if (!outside || opacity >= GhostBody.SolidFrom) opacity = 1f;
            if (_outside == outside && _lit == lit && _opacity == opacity && !_dirty) return;
            if (_dirty || _lit != lit)
                for (int i = 0; i < _lights.Count; i++) if (_lights[i] != null) _lights[i].enabled = lit && _lightOn[i];
            _outside = outside; _lit = lit; _opacity = opacity; _dirty = false;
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
            bool tinted = p.HasColour && _outside && _opacity < 1f;
            if (tinted) Tint(p.R, p.Block, p.Colour, _opacity);
            else if (p.Tinted) p.R.SetPropertyBlock(p.Block);
            p.Tinted = tinted;
        }

        /// The colour a renderer's shader reads: its property block's, else its
        /// first material's. False when it takes none.
        public static bool ColourOf(Renderer r, out Vector4 colour)
        {
            colour = Vector4.one;
            Material own = r.sharedMaterial;
            if (own == null || !own.HasProperty(ColourId)) return false;
            if (_scratch == null) _scratch = new MaterialPropertyBlock();
            _scratch.Clear();
            r.GetPropertyBlock(_scratch);
            Vector4 v = _scratch.isEmpty ? Vector4.zero : _scratch.GetVector(ColourId);
            colour = v.x + v.y + v.z > 0f ? v : (Vector4)Linear(own.GetColor(ColourId));
            return true;
        }

        /// The colour of the renderer's first material as its shader reads it. False when it takes none.
        public static bool MaterialColour(Renderer r, out Vector4 colour)
        {
            Material own = r.sharedMaterial;
            bool has = own != null && own.HasProperty(ColourId);
            colour = has ? (Vector4)Linear(own.GetColor(ColourId)) : Vector4.one;
            return has;
        }

        /// `colour` tinted for `opacity` in the renderer's block, the rest of `own` (null = none) kept.
        public static void Tint(Renderer r, MaterialPropertyBlock own, Vector4 colour, float opacity)
        {
            if (own != null) r.SetPropertyBlock(own);
            if (_scratch == null) _scratch = new MaterialPropertyBlock();
            _scratch.Clear();
            if (own != null) r.GetPropertyBlock(_scratch);
            SetShaderColour(_scratch, Tinted(colour, opacity));
            r.SetPropertyBlock(_scratch);
        }

        /// The block's _Color, as the shader reads it. In this Unity a slot the game filled with
        /// SetColor stays a colour: SetVector on it turns the value linear once more (live
        /// 2026-12-22: 0.67 read back as 0.406), on a new one it does not. So it is read back.
        /// True when it read back off and was written as a colour (a guard the replay's copies count;
        /// a pale copy was never measured).
        public static bool SetShaderColour(MaterialPropertyBlock block, Vector4 v)
        {
            block.SetVector(ColourId, v);
            if (!Off(block.GetVector(ColourId), v)) return false;
            Color c = new Color(v.x, v.y, v.z, v.w);
            block.SetColor(ColourId, QualitySettings.activeColorSpace == ColorSpace.Linear ? c.gamma : c);
            return true;
        }

        private static bool Off(Vector4 a, Vector4 b)
        {
            return Mathf.Abs(a.x - b.x) > 0.005f || Mathf.Abs(a.y - b.y) > 0.005f || Mathf.Abs(a.z - b.z) > 0.005f;
        }

        private static Vector4 Tinted(Vector4 c, float opacity)
        {
            Vector3 t = GhostBody.Tint(opacity);
            return new Vector4(c.x * t.x, c.y * t.y, c.z * t.z, c.w);
        }

        /// The same for a material's own colour (the preview's).
        public static Color Tinted(Color c, float opacity)
        {
            Vector4 v = Tinted((Vector4)Linear(c), opacity);
            Color t = new Color(v.x, v.y, v.z, 1f);
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) t = t.gamma;
            t.a = c.a;
            return t;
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
