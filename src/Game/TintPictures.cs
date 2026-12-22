using System;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The ghost building tint list's pictures (T-1030): the game's own swatch cube in each tint. The game has
    // no per-tint picture (its two cubes only show the current pick), so ours renders the same cube per tint:
    // the row's cube mesh (sharedMesh) with a copy of its material (sharedMaterial; never .material, that would
    // clone the game's own and the row's cube would stop following SetGhostTint), seen by a camera of ours at the
    // pose and field of view of the game's CameraGhostTint. Rendered over black and over white into a
    // RenderTexture (the ghost shader writes no alpha), read back, keyed (Data/TintArtMath) into a linear
    // Texture2D (gotcha 132: a RenderTexture drawn as is shows darker). Made when the list opens: the colour
    // follows the world's ambient, so it differs by time of day, as the game's own row does.
    // Anything missing -> null and a reason; the list then shows TINT 1-4 as words.
    // ------------------------------------------------------------------
    internal static class TintPictures
    {
        /// The row's cubes drawn in a picture, by name: both, as the closed row shows them (author's card, 2026-12-20).
        /// Both carry the tint: Cube at full strength, Cube (1) at the ghost opacity. { "Cube" } for the first alone.
        private static readonly string[] Cubes = { "Cube", "Cube (1)" };

        private const string CameraName = "CameraGhostTint";
        private const int Layer = 31;                   // the last of Unity's layers, as the Views preview uses; our camera sees only it
        private const int Size = 64;                    // a picture's height in pixels; its width is TintArtMath.Shape times it
        private static readonly int TintId = Shader.PropertyToID("_TintColor");

        /// One texture per tint (`tints` as the game's GhostTints, raised as the closed row shows them), null with
        /// `why` set when a piece is missing.
        public static Texture2D[] Make(Transform holder, Color[] tints, out string why)
        {
            why = null;
            GameObject root = null;
            RenderTexture rt = null;
            Material[][] mats = null;
            Texture2D[] result = null;
            try
            {
                if (holder == null || tints == null || tints.Length == 0) { why = "no row or tints"; return null; }
                Camera game = FindCamera(holder);
                if (game == null) { why = "no " + CameraName; return null; }
                int n = Cubes.Length;
                Mesh[] mesh = new Mesh[n];
                Material[] shared = new Material[n];
                Vector3[] pos = new Vector3[n], scale = new Vector3[n];
                Quaternion[] rot = new Quaternion[n];
                float[] pts = new float[n * 24];
                Quaternion inv = Quaternion.Inverse(game.transform.rotation);
                for (int c = 0; c < n; c++)
                {
                    Transform t = holder.Find(Cubes[c]);
                    MeshFilter mf = t == null ? null : t.GetComponent<MeshFilter>();
                    Renderer rd = t == null ? null : t.GetComponent<Renderer>();
                    if (mf == null || rd == null || mf.sharedMesh == null || rd.sharedMaterial == null || !rd.sharedMaterial.HasProperty(TintId))
                    { why = "no " + Cubes[c] + " mesh or material"; return null; }
                    mesh[c] = mf.sharedMesh; shared[c] = rd.sharedMaterial;
                    pos[c] = inv * (t.position - game.transform.position);   // unscaled: the camera sits under the UI root's 0.0025 scale, the cube's size is in world units (as BuildWatch.LocalBox)
                    rot[c] = inv * t.rotation;
                    scale[c] = t.lossyScale;
                    Bounds b = mesh[c].bounds;
                    for (int k = 0; k < 8; k++)
                    {
                        Vector3 corner = b.center + new Vector3((k & 1) == 0 ? -b.extents.x : b.extents.x, (k & 2) == 0 ? -b.extents.y : b.extents.y, (k & 4) == 0 ? -b.extents.z : b.extents.z);
                        Vector3 p = pos[c] + rot[c] * Vector3.Scale(scale[c], corner);
                        int o = c * 24 + k * 3;
                        pts[o] = p.x; pts[o + 1] = p.y; pts[o + 2] = p.z;
                    }
                }
                float fov = game.fieldOfView, aspect = game.aspect > 0.1f ? game.aspect : (float)Screen.width / Mathf.Max(1, Screen.height);
                float sx, sy, tx, ty;
                float shape = TintArtMath.Shape(pts, fov, aspect);
                int w = Mathf.RoundToInt(Size * shape);
                if (!TintArtMath.Crop(pts, fov, aspect, shape, out sx, out sy, out tx, out ty)) { why = "the cube is not in view of " + CameraName; return null; }

                root = new GameObject("ForestOverlay_TintPictures");
                root.hideFlags = HideFlags.HideAndDontSave;
                root.layer = Layer;
                root.transform.position = new Vector3(500f, 4000f, 0f);   // high up and away from the world (and from the Views sample)
                GameObject cg = new GameObject("TintCamera");
                cg.hideFlags = HideFlags.HideAndDontSave;
                cg.layer = Layer;
                cg.transform.parent = root.transform;
                cg.transform.localPosition = Vector3.zero;
                cg.transform.localRotation = Quaternion.identity;
                Camera cam = cg.AddComponent<Camera>();
                cam.enabled = false;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.cullingMask = 1 << Layer;
                cam.renderingPath = RenderingPath.Forward;
                cam.allowHDR = false;
                cam.allowMSAA = false;
                cam.useOcclusionCulling = false;
                cam.nearClipPlane = game.nearClipPlane;
                cam.farClipPlane = game.farClipPlane;
                cam.fieldOfView = fov;
                cam.aspect = aspect;
                Matrix4x4 crop = Matrix4x4.identity;
                crop.m00 = sx; crop.m03 = tx; crop.m11 = sy; crop.m13 = ty;
                cam.projectionMatrix = crop * Matrix4x4.Perspective(fov, aspect, cam.nearClipPlane, cam.farClipPlane);

                mats = new Material[tints.Length][];
                MeshRenderer[] rend = new MeshRenderer[n];
                for (int c = 0; c < n; c++)
                {
                    GameObject g = new GameObject("TintCube");
                    g.hideFlags = HideFlags.HideAndDontSave;
                    g.layer = Layer;
                    g.transform.parent = root.transform;
                    g.transform.localPosition = pos[c];
                    g.transform.localRotation = rot[c];
                    g.transform.localScale = scale[c];
                    g.AddComponent<MeshFilter>().sharedMesh = mesh[c];
                    rend[c] = g.AddComponent<MeshRenderer>();
                    rend[c].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rend[c].receiveShadows = false;
                }
                for (int i = 0; i < tints.Length; i++)
                {
                    mats[i] = new Material[n];
                    for (int c = 0; c < n; c++)
                    {
                        mats[i][c] = new Material(shared[c]);
                        mats[i][c].hideFlags = HideFlags.HideAndDontSave;
                        // both cubes in choice i's colour, raised as the closed row shows them: Cube at alpha 1, Cube (1)
                        // keeping the opacity it has now (SetGhostTint gives GhostClearAlphaMenu c with a = opacity)
                        float a = c == 0 ? 1f : shared[c].GetColor(TintId).a;
                        mats[i][c].SetColor(TintId, new Color(OptionRows.Boost(tints[i].r), OptionRows.Boost(tints[i].g), OptionRows.Boost(tints[i].b), a));
                    }
                }

                rt = new RenderTexture(w, Size, 24, RenderTextureFormat.ARGB32);
                rt.hideFlags = HideFlags.HideAndDontSave;
                rt.antiAliasing = 1;
                rt.useMipMap = false;
                if (!rt.Create()) { why = "the render texture could not be made"; return null; }
                cam.targetTexture = rt;

                result = new Texture2D[tints.Length];
                Texture2D read = new Texture2D(w, Size, TextureFormat.ARGB32, false, true);
                read.hideFlags = HideFlags.HideAndDontSave;
                byte[] keyed = new byte[w * Size * 4];
                Color32[] outPx = new Color32[w * Size];
                try
                {
                    for (int i = 0; i < tints.Length; i++)
                    {
                        for (int c = 0; c < n; c++) rend[c].sharedMaterial = mats[i][c];
                        byte[] onBlack = Shoot(cam, rt, read, Color.black);
                        byte[] onWhite = Shoot(cam, rt, read, Color.white);
                        if (TintArtMath.Key(onBlack, onWhite, keyed) <= 0) { why = "tint " + (i + 1) + " rendered empty"; Free(result); return null; }
                        Texture2D t = new Texture2D(w, Size, TextureFormat.ARGB32, false, true);   // linear: the bytes are the colour as is
                        t.hideFlags = HideFlags.HideAndDontSave;
                        t.wrapMode = TextureWrapMode.Clamp;
                        t.filterMode = FilterMode.Bilinear;
                        for (int p = 0; p < outPx.Length; p++) outPx[p] = new Color32(keyed[p * 4], keyed[p * 4 + 1], keyed[p * 4 + 2], keyed[p * 4 + 3]);
                        t.SetPixels32(outPx);
                        t.Apply(false, true);
                        result[i] = t;
                    }
                }
                finally { UnityEngine.Object.Destroy(read); }
                Texture2D[] done = result;
                result = null;
                return done;
            }
            catch (Exception ex) { why = ex.GetType().Name + " " + ex.Message; Free(result); return null; }
            finally
            {
                if (rt != null) { if (RenderTexture.active == rt) RenderTexture.active = null; rt.Release(); UnityEngine.Object.Destroy(rt); }
                if (mats != null)
                    for (int i = 0; i < mats.Length; i++)
                        for (int c = 0; mats[i] != null && c < mats[i].Length; c++) if (mats[i][c] != null) UnityEngine.Object.Destroy(mats[i][c]);
                if (root != null) UnityEngine.Object.Destroy(root);
            }
        }

        /// One render over `clear` (alpha 1), read back as the stored bytes.
        private static byte[] Shoot(Camera cam, RenderTexture rt, Texture2D read, Color clear)
        {
            cam.backgroundColor = clear;
            cam.Render();
            RenderTexture prev = RenderTexture.active;
            try
            {
                RenderTexture.active = rt;
                read.ReadPixels(new Rect(0, 0, read.width, read.height), 0, 0, false);
            }
            finally { RenderTexture.active = prev; }
            Color32[] px = read.GetPixels32();
            byte[] b = new byte[px.Length * 4];
            for (int i = 0; i < px.Length; i++) { b[i * 4] = px[i].r; b[i * 4 + 1] = px[i].g; b[i * 4 + 2] = px[i].b; b[i * 4 + 3] = px[i].a; }
            return b;
        }

        /// The pictures destroyed.
        public static void Free(Texture2D[] t)
        {
            if (t == null) return;
            for (int i = 0; i < t.Length; i++)
            {
                try { if (t[i] != null) UnityEngine.Object.Destroy(t[i]); } catch (Exception) { }
                t[i] = null;
            }
        }

        // The page's CameraGhostTint: the one under the same root as the row (title TitleScreen, game HudGui/PauseMenu),
        // else any active one.
        private static Camera FindCamera(Transform holder)
        {
            for (Transform up = holder; up != null; up = up.parent)
            {
                Camera[] under = up.GetComponentsInChildren<Camera>(true);
                for (int i = 0; i < under.Length; i++)
                    if (under[i] != null && under[i].name == CameraName) return under[i];
            }
            Camera[] all = Resources.FindObjectsOfTypeAll<Camera>();
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].name == CameraName && all[i].gameObject.activeInHierarchy) return all[i];
            return null;
        }
    }
}
