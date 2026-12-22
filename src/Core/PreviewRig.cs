using System;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The camera and the texture of Views' live PREVIEW (T-0763 stage 3): our own disabled
    // Camera, rendered on demand with Camera.Render into a RenderTexture the size of the
    // PREVIEW frame, looking at a sample scene built far from the world (Game/PreviewScene
    // fills the root). Nothing here names the game; what is decided (texture size, when to
    // render) is Data/PreviewRigMath.
    //
    // Where it sits: a root object BaseY metres up, so nothing of the world is near it. Its
    // objects use Layer, and the camera sees only that layer - the game's cameras draw it only
    // if their mask has it, and it is far from them either way. game-notes names no free layer
    // (it lists none at all): 31 is the last of Unity's 32 and the one a game uses least; the
    // first render logs it, so a report shows which was used.
    //
    // Lifecycle: the root is made on the first request, the texture once per size; Release
    // (the page closed) frees the texture and hides the root, Destroy (shutdown) removes it all.
    // Any failure - no shader, an exception - switches the rig off for the session after one
    // log line, and the 2D sample (Modules/ViewsPreview) is drawn instead.
    // ------------------------------------------------------------------
    public sealed class PreviewRig
    {
        public const int Layer = 31;
        public const float BaseY = 4000f;

        /// The menu's dark colour behind the sample (ViewsPreview.Backdrop's).
        public static readonly Color Background = new Color(0.051f, 0.059f, 0.051f, 1f);

        /// The plugin's log line sink (set once by the module that owns the rig).
        public static Action<string> Log;

        private GameObject _root;
        private Camera _cam;
        private PreviewCameraHook _hook;
        private RenderTexture _rt;
        private bool _failed;
        private bool _loggedFirst;

        /// Off for the session after a failure.
        public bool Failed { get { return _failed; } }
        public GameObject Root { get { return _root; } }
        public Camera Camera { get { return _cam; } }
        public RenderTexture Texture { get { return _rt; } }
        public bool HasTexture { get { return _rt != null && _rt.IsCreated(); } }
        public int Width { get { return _rt != null ? _rt.width : 0; } }
        public int Height { get { return _rt != null ? _rt.height : 0; } }

        /// The sample's base point.
        public static Vector3 Base { get { return new Vector3(0f, BaseY, 0f); } }

        /// GL.wireframe for the render (WORLD's wireframe setting).
        public bool Wire { set { if (_hook != null) _hook.Wire = value; } }

        public void Fail(string why)
        {
            if (_failed) return;
            _failed = true;
            if (Log != null) Log("Preview: the live preview is off for this session (" + why + "); the flat sample is drawn instead.");
        }

        /// Makes the root and the camera once (shown again when it was hidden). False: failed.
        public bool Ensure()
        {
            if (_failed) return false;
            try
            {
                if (_root == null)
                {
                    _root = new GameObject("ForestOverlay_Preview");
                    _root.hideFlags = HideFlags.HideAndDontSave;
                    _root.layer = Layer;
                    _root.transform.position = Base;
                    UnityEngine.Object.DontDestroyOnLoad(_root);

                    GameObject c = new GameObject("PreviewCamera");
                    c.hideFlags = HideFlags.HideAndDontSave;
                    c.layer = Layer;
                    c.transform.parent = _root.transform;
                    _cam = c.AddComponent<Camera>();
                    _cam.enabled = false;                       // rendered by hand, never by the engine's loop
                    _cam.clearFlags = CameraClearFlags.SolidColor;
                    _cam.backgroundColor = Background;
                    _cam.cullingMask = 1 << Layer;
                    _cam.renderingPath = RenderingPath.Forward;
                    _cam.allowHDR = false;
                    _cam.allowMSAA = false;
                    _cam.useOcclusionCulling = false;
                    _cam.nearClipPlane = PreviewRigMath.Near;
                    _cam.farClipPlane = 200f;
                    _cam.fieldOfView = PreviewRigMath.Fov;
                    _cam.depth = -100f;
                    _hook = c.AddComponent<PreviewCameraHook>();
                    if (Log != null && !_loggedFirst)
                    {
                        _loggedFirst = true;
                        Log("Preview: live preview camera made on layer " + Layer + ", " + BaseY + " m up.");
                    }
                }
                if (!_root.activeSelf) _root.SetActive(true);
                return true;
            }
            catch (Exception ex) { Fail("camera: " + ex.GetType().Name + " " + ex.Message); return false; }
        }

        /// The texture at `w` x `h`, made once per size (the old one released first).
        public bool EnsureTexture(int w, int h)
        {
            if (_failed || _cam == null) return false;
            try
            {
                if (_rt != null && _rt.width == w && _rt.height == h && _rt.IsCreated()) return true;
                ReleaseTexture();
                _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                _rt.hideFlags = HideFlags.HideAndDontSave;
                _rt.antiAliasing = 1;
                _rt.filterMode = FilterMode.Bilinear;
                _rt.useMipMap = false;
                if (!_rt.Create()) { Fail("the texture " + w + "x" + h + " could not be created"); return false; }
                _cam.targetTexture = _rt;
                return true;
            }
            catch (Exception ex) { Fail("texture: " + ex.GetType().Name + " " + ex.Message); return false; }
        }

        /// One render of the camera into the texture.
        public bool Render()
        {
            if (_failed || _cam == null || _rt == null) return false;
            try
            {
                _cam.Render();
                return true;
            }
            catch (Exception ex) { Fail("render: " + ex.GetType().Name + " " + ex.Message); return false; }
        }

        private void ReleaseTexture()
        {
            if (_rt == null) return;
            if (_cam != null) _cam.targetTexture = null;
            _rt.Release();
            UnityEngine.Object.Destroy(_rt);
            _rt = null;
        }

        /// The page closed: the texture is freed and the sample hidden (made again on the next request).
        public void Release()
        {
            try
            {
                ReleaseTexture();
                if (_root != null && _root.activeSelf) _root.SetActive(false);
            }
            catch (Exception ex) { Lifecycle.Fail("PreviewRig.Release", ex); }
        }

        /// Shutdown: everything removed.
        public void Destroy()
        {
            try
            {
                ReleaseTexture();
                if (_root != null) UnityEngine.Object.Destroy(_root);
                _root = null; _cam = null; _hook = null;
            }
            catch (Exception ex) { Lifecycle.Fail("PreviewRig.Destroy", ex); }
        }
    }

    /// On the preview camera's object: GL.wireframe around its render (set in OnPreRender, put back in OnPostRender).
    public sealed class PreviewCameraHook : MonoBehaviour
    {
        public bool Wire;
        private void OnPreRender() { try { if (Wire) GL.wireframe = true; } catch (Exception ex) { Lifecycle.Fail("PreviewCameraHook.OnPreRender", ex); } }
        private void OnPostRender() { try { if (Wire) GL.wireframe = false; } catch (Exception ex) { Lifecycle.Fail("PreviewCameraHook.OnPostRender", ex); } }
    }
}
