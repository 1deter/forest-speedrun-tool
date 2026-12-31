using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Immediate-mode debug rendering (the practice file's, T-0474; the
    // camera it draws into is the run file's Game/DebugDraw DrawTarget).
    //
    // The Forest's own DebugConsole has no wireframe, trigger or collider
    // view (only _capsulemode), so these are drawn by the plugin.
    //
    // GL lines in OnRenderObject are the right tool on Unity 5.6 / net35:
    // no shaders to ship, no Gizmos (editor-only), and nothing added to
    // the scene graph. Hidden/Internal-Colored is a stock shader that has
    // shipped with Unity since well before 5.6.
    //
    // Colliders are gathered on a throttle inside a radius, not every
    // frame: the scene has tens of thousands of them and Physics.Overlap
    // per frame would be far more expensive than the drawing.
    // ------------------------------------------------------------------
    public sealed class DebugDrawBehaviour : MonoBehaviour, ILateDrawer
    {
        public bool ShowColliders;
        public bool ShowTriggers;
        public float Radius = 30f;
        public float RefreshInterval = 0.5f;
        public Transform Origin;

        /// The PREVIEW's copy (T-0763 stage 3, Game/PreviewScene): drawn for Target alone, from
        /// the Sample colliders instead of the world's. SampleDistance / SampleLargest stand in for
        /// "how far" and "how big" (the sample is laid out small), so the real filters run on them.
        public Camera Target;
        public Collider[] Sample;
        public float[] SampleDistance, SampleLargest;

        // Filters - see Data/VolumeFilter. MaxSize caps a volume's largest
        // side (0 = no limit); Exclude drops names containing a fragment.
        public float MaxSize;

        /// Hide the parts of a volume behind solid scenery (a depth test
        /// against the scene). Off: every volume shows through walls.
        public bool Occlude;
        public string[] Exclude = new string[0];

        /// What the last refresh hid, so the tab can say why a volume is
        /// not drawn instead of it silently vanishing.
        public int HiddenBySize { get; private set; }
        public int HiddenByName { get; private set; }

        /// The biggest volumes still drawn. Rebuilt on the refresh throttle.
        public readonly LargestList Largest = new LargestList(5);

        private Material _material;
        private readonly List<Collider> _found = new List<Collider>();
        // T-1066: the shape under the crosshair (the module picks it), drawn in AimColour.
        public Collider Aimed;
        public static readonly Color AimColour = new Color(1f, 1f, 1f, 1f);
        private readonly Dictionary<int, bool> _foundIds = new Dictionary<int, bool>();
        private static readonly RaycastHit[] NoHits = new RaycastHit[0];

        /// The row under the pointer in the filter panel: drawn in AimColour, a hidden one too.
        public Collider Lit;
        /// 0..1: colliders and triggers filled in their colour, cut off by scenery in front (T-1066); 0 = lines alone.
        public float Shade;
        /// The largest drawn shapes, a row each (the panel's LARGEST DRAWN); ShapeAt gives a row's collider.
        public readonly LargestShapes Shapes = new LargestShapes(12);
        public Collider ShapeAt(int row) { int i = row >= 0 && row < Shapes.Count ? Shapes.Slots[row] : -1; return i >= 0 && i < _found.Count ? _found[i] : null; }
        /// The colliders a one-shape fragment hid in the last gather (the panel lights a HIDDEN row's).
        public readonly List<Collider> HiddenShapes = new List<Collider>();

        /// The player (T-1066, PC check 2026-12-22): his own shapes are drawn as lines as before,
        /// but the crosshair passes through them, LARGEST DRAWN leaves them out and they are not
        /// filled (in noclip the camera sits inside them: the fill tinted the whole view).
        public Transform Self;
        /// Shapes hidden as objects this session, by instance id (Data/ObjectHides: one that moves).
        public readonly Dictionary<int, bool> HiddenObjects = new Dictionary<int, bool>();
        private readonly Dictionary<int, bool> _ownIds = new Dictionary<int, bool>();

        private const int MaxPick = 32;
        private readonly float[] _pickAt = new float[MaxPick];
        private readonly int[] _pickId = new int[MaxPick];

        /// The drawn shape a ray meets within `max` metres, or null: the nearest, or the one
        /// NEXT has stepped to behind it (`next`: pressed since the last pick, so one deeper,
        /// round to the first; the step falls to 0 when the lit shape, `steppedId`, has left
        /// the ray). Triggers count (they are
        /// drawn); a shape the filter hides is passed through; a shape the ray starts inside
        /// is not met. Allocates the hit list: call it on a throttle, not per frame.
        public Collider Pick(Vector3 origin, Vector3 direction, float max, int steppedId, bool next, ref int step)
        {
            if (_found.Count == 0) return null;
            RaycastHit[] hits;
            try { hits = Physics.RaycastAll(origin, direction, max, ~0, QueryTriggerInteraction.Collide); }
            catch (Exception) { hits = NoHits; }
            int n = 0;
            for (int i = 0; i < hits.Length && n < MaxPick; i++)
            {
                Collider c = hits[i].collider;
                if (c == null) continue;
                int id = c.GetInstanceID();
                if (!_foundIds.ContainsKey(id)) continue;
                _pickAt[n] = hits[i].distance;
                _pickId[n++] = id;
            }
            if (n == 0) { step = 0; return null; }
            ShapePick.Sort(_pickAt, _pickId, n);
            step = ShapePick.Step(_pickId, n, steppedId, step, next);
            int want = _pickId[ShapePick.At(n, step)];
            for (int i = 0; i < hits.Length; i++)
                if (hits[i].collider != null && hits[i].collider.GetInstanceID() == want) return hits[i].collider;
            return null;
        }

        private string[] _keysFor;
        private ShapeKeys _keys;
        private float _nextRefresh;

        public static readonly Color SolidColour = new Color(0.25f, 0.9f, 0.35f, 0.9f);
        public static readonly Color TriggerColour = new Color(0.9f, 0.55f, 0.2f, 0.9f);

        private void EnsureMaterial()
        {
            if (_material != null) return;

            Shader shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null) return;

            _material = new Material(shader);
            _material.hideFlags = HideFlags.HideAndDontSave;
            _material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _material.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            _material.SetInt("_ZWrite", 0);

            // The same shader for the mesh wireframes; its own material, as
            // their colour goes through _Color (the GL lines' is GL.Color).
            _meshMaterial = new Material(_material);
            _meshMaterial.hideFlags = HideFlags.HideAndDontSave;
        }

        // Mesh colliders (T-0367): shipped meshes are not readable on the CPU
        // (Mesh.isReadable false, every one sampled), but their GPU copy is
        // there (GetNativeVertexBufferPtr non-zero, cave collision meshes
        // included), so each is drawn as a wireframe of that copy:
        // GL.wireframe + Graphics.DrawMeshNow, after the GL lines. A convex
        // collider collides as the hull of this mesh. MeshVertexBudget caps
        // the vertices drawn in one frame; past it a mesh shows its bounds.
        // A mesh with no vertices, no GPU buffer or no triangle submesh shows its bounds too:
        // checked once per mesh on the refresh throttle (CheckMesh), as
        // GetNativeVertexBufferPtr waits for the render thread; a mesh not
        // checked yet is a box until it is (counted in neither reason).
        private const int MeshVertexBudget = 600000;
        private const int ChecksPerRefresh = 16;
        private const int MaxChecked = 20000;
        private static readonly Dictionary<int, bool> _drawable = new Dictionary<int, bool>();
        private int _checksLeft;
        private Material _meshMaterial;
        private readonly List<MeshCollider> _meshDraws = new List<MeshCollider>();
        private int _meshVerts;
        private static int _lines;

        /// Mesh colliders drawn as their bounds box in the last draw: over
        /// the frame's vertex budget, and with no mesh / vertices / GPU buffer / triangles.
        public int MeshBoxesLarge { get; private set; }
        public int MeshBoxesUndrawable { get; private set; }

        // Refresh throttle: is this mesh drawable from its GPU copy?
        private void CheckMesh(MeshCollider mc)
        {
            Mesh mesh = mc.sharedMesh;
            if (mesh == null) return;
            int id = mesh.GetInstanceID();
            if (_drawable.ContainsKey(id) || _checksLeft <= 0) return;
            _checksLeft--;
            if (_drawable.Count >= MaxChecked) _drawable.Clear();
            bool ok;
            try { ok = mesh.vertexCount > 0 && mesh.GetNativeVertexBufferPtr(0) != IntPtr.Zero && HasTriangles(mesh); }
            catch (Exception) { ok = false; }
            _drawable[id] = ok;
        }

        // T-0390: a GPU index buffer and a submesh with indices in a triangle
        // topology, else the wireframe pass would draw nothing for it.
        private static bool HasTriangles(Mesh mesh)
        {
            if (mesh.GetNativeIndexBufferPtr() == IntPtr.Zero) return false;
            int subs = mesh.subMeshCount;
            for (int i = 0; i < subs; i++)
            {
                MeshTopology t = mesh.GetTopology(i);
                if ((t == MeshTopology.Triangles || t == MeshTopology.Quads) && mesh.GetIndexCount(i) > 0) return true;
            }
            return false;
        }

        // Draw, GL pass: queue the mesh for the wireframe pass. False = draw
        // the bounds instead.
        private bool QueueMesh(MeshCollider mc)
        {
            Mesh mesh = mc.sharedMesh;
            if (mesh == null) { MeshBoxesUndrawable++; return false; }
            bool ok;
            if (!_drawable.TryGetValue(mesh.GetInstanceID(), out ok)) return false;   // not checked yet
            if (!ok) { MeshBoxesUndrawable++; return false; }
            int n = mesh.vertexCount;
            if (_meshVerts + n > MeshVertexBudget) { MeshBoxesLarge++; return false; }
            _meshVerts += n;
            _meshDraws.Add(mc);
            return true;
        }

        // Draw, after GL.End: the queued meshes as wireframes in the collider
        // colours. pull: the occlusion's toward-the-eye scale (identity off).
        private void DrawMeshWires(Matrix4x4 pull)
        {
            if (_meshDraws.Count == 0 || _meshMaterial == null) return;
            _meshMaterial.SetInt("_ZTest", (int)(Occlude ? UnityEngine.Rendering.CompareFunction.LessEqual
                                                         : UnityEngine.Rendering.CompareFunction.Always));
            int colour = -1;
            // Put back as found: on the OnRenderObject fallback the Views
            // tab's global Wireframe may hold it on for the rest of the camera.
            bool was = GL.wireframe;
            GL.wireframe = true;
            try
            {
                for (int i = 0; i < _meshDraws.Count; i++)
                {
                    MeshCollider mc = _meshDraws[i];
                    if (mc == null) continue;
                    Mesh mesh = mc.sharedMesh;
                    if (mesh == null) continue;
                    int want = ReferenceEquals(mc, Aimed) || (Lit != null && ReferenceEquals(mc, Lit)) ? 2 : mc.isTrigger ? 1 : 0;
                    if (want != colour)
                    {
                        colour = want;
                        _meshMaterial.SetColor("_Color", want == 2 ? AimColour : want == 1 ? TriggerColour : SolidColour);
                        _meshMaterial.SetPass(0);
                    }
                    // Every submesh: the collider uses them all, the
                    // two-argument DrawMeshNow only the first.
                    Matrix4x4 m = pull * mc.transform.localToWorldMatrix;
                    int subs = mesh.subMeshCount;
                    for (int s = 0; s < subs; s++) Graphics.DrawMeshNow(mesh, m, s);
                }
            }
            finally { GL.wireframe = was; }
        }

        /// Forces the next Update to re-gather, so a filter change shows
        /// at once rather than on the next throttle tick.
        public void RefreshSoon()
        {
            _nextRefresh = 0f;
        }

        /// The preview's copy: gather now (the filters changed).
        public void RefreshNow() { Refresh(); }

        private void Refresh()
        {
            _found.Clear();
            _foundIds.Clear();
            Largest.Clear();
            Shapes.Clear();
            HiddenShapes.Clear();
            HiddenBySize = 0;
            HiddenByName = 0;
            if (Origin == null && Sample == null) return;

            Collider[] hits;
            if (Sample != null) hits = Sample;
            else
            {
                try { hits = Physics.OverlapSphere(Origin.position, Radius); }
                catch (Exception) { return; }
            }

            _ownIds.Clear();
            Transform self = Sample != null ? null : Self;
            bool byName = Exclude != null && Exclude.Length > 0;
            bool byPath = byName && VolumeFilter.NeedsPath(Exclude);
            bool byLayer = byName && VolumeFilter.NeedsLayer(Exclude);
            // One-shape fragments (T-1072), read again only when the field is another array.
            if (!ReferenceEquals(Exclude, _keysFor)) { _keysFor = Exclude; _keys = ShapeKeys.Parse(Exclude); }
            ShapeKeys keys = Sample != null ? null : _keys;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i];
                if (c == null) continue;
                bool trig = c.isTrigger;
                if (trig && !ShowTriggers) continue;
                if (!trig && !ShowColliders) continue;

                float largest;
                if (Sample != null)
                {
                    if (SampleDistance[i] > Radius) continue;
                    largest = SampleLargest[i];
                }
                else
                {
                    Vector3 size = c.bounds.size;
                    largest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                }
                if (MaxSize > 0f && largest > MaxSize) { HiddenBySize++; continue; }
                if (HiddenObjects.Count > 0 && HiddenObjects.ContainsKey(c.GetInstanceID())) { HiddenByName++; continue; }
                bool own = self != null && c.transform.IsChildOf(self);
                if (own) _ownIds[c.GetInstanceID()] = true;

                // Hidden as one shape: the place first (numbers), the path only on a match.
                if (keys != null)
                {
                    Vector3 at = c.bounds.center;
                    if (keys.At(at.x, at.y, at.z, 0) >= 0 && keys.Hides(FullPathOf(c.transform), at.x, at.y, at.z)) { HiddenByName++; HiddenShapes.Add(c); continue; }
                }

                // Reading a Unity name allocates, so only when it is needed.
                bool ranks = Largest.WouldRank(largest);
                if (!byName && !ranks) { _found.Add(c); if (!own) Shapes.Add(_found.Count - 1, largest); continue; }

                string name = c.name;
                if (byName)
                {
                    string path = byPath ? PathOf(c.transform) : null;
                    string layer = byLayer ? LayerMask.LayerToName(c.gameObject.layer) : null;
                    if (VolumeFilter.IsHidden(name, path, layer, Exclude)) { HiddenByName++; continue; }
                }

                _found.Add(c);
                if (!own) Shapes.Add(_found.Count - 1, largest);
                if (ranks) Largest.Add(name, largest);
            }

            _checksLeft = ChecksPerRefresh;
            _foundIds.Clear();
            for (int i = 0; i < _found.Count; i++)
            {
                int id = _found[i].GetInstanceID();
                if (!_ownIds.ContainsKey(id)) _foundIds[id] = true;   // the crosshair picks among these
                MeshCollider mc = _found[i] as MeshCollider;
                if (mc != null) CheckMesh(mc);
            }
            if (!ReferenceEquals(Aimed, null) && (Aimed == null || !_foundIds.ContainsKey(Aimed.GetInstanceID()))) Aimed = null;
        }

        /// Root first, every level: a shape's path in its one-shape fragment
        /// (VolumeFilter.ShapeKey).
        public static string FullPathOf(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
            return path;
        }

        /// The fragment that hides this collider alone (null: its path cannot be one).
        public static string ShapeKeyOf(Collider c)
        {
            if (c == null) return null;
            Vector3 at = c.bounds.center;
            return VolumeFilter.ShapeKey(FullPathOf(c.transform), at.x, at.y, at.z);
        }

        // parents/name, up to 6 levels (the filter's path fragments).
        private static string PathOf(Transform t)
        {
            string path = t.name;
            Transform p = t.parent;
            for (int i = 0; i < 5 && p != null; i++, p = p.parent) path = p.name + "/" + path;
            return path;
        }

        private void Update()
        {
            try
            {
                if (Target != null) return;   // the preview's copy is refreshed by RefreshNow
                if (!ShowColliders && !ShowTriggers) { _found.Clear(); _foundIds.Clear(); Shapes.Clear(); HiddenShapes.Clear(); Aimed = null; return; }
                if (Time.unscaledTime < _nextRefresh) return;
                _nextRefresh = Time.unscaledTime + RefreshInterval;
                Refresh();
            }
            catch (Exception ex) { Lifecycle.Fail("DebugDrawBehaviour.Update", ex); }
        }

        // Drawn after the camera's image effects when Game/LatePass can
        // (true colours); OnRenderObject is the fallback.
        private void OnEnable() { try { if (Target == null) LatePass.Register(this); } catch (Exception ex) { Lifecycle.Fail("DebugDrawBehaviour.OnEnable", ex); } }
        private void OnDisable() { try { LatePass.Unregister(this); } catch (Exception ex) { Lifecycle.Fail("DebugDrawBehaviour.OnDisable", ex); } }
        private void LateUpdate() { try { if (Target == null) LatePass.Sync(DrawTarget.View()); } catch (Exception ex) { Lifecycle.Fail("DebugDrawBehaviour.LateUpdate", ex); } }
        public bool WantsLateDraw { get { return _found.Count > 0 || Lit != null; } }
        public void DrawLate(Camera camera) { DrawLines(); }

        private void OnRenderObject()
        {
            try
            {
                if (Target != null)
                {
                    if (Camera.current == Target) DrawLines();
                    return;
                }
                if (!WantsLateDraw) return;
                if (!DrawTarget.ShouldDraw()) return;
                if (LatePass.Covers(Camera.current)) return;
                DrawLines();
            }
            catch (Exception ex) { Lifecycle.Fail("DebugDrawBehaviour.OnRenderObject", ex); }
        }

        private void DrawLines()
        {
            EnsureMaterial();
            if (_material == null) return;

            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            // Occluded: test against the scene's depth, the lines pulled 1 %
            // toward the eye so a volume lying on a surface is not eaten by it.
            _material.SetInt("_ZTest", (int)(Occlude ? UnityEngine.Rendering.CompareFunction.LessEqual
                                                    : UnityEngine.Rendering.CompareFunction.Always));
            _material.SetPass(0);
            _lines = 0;
            _meshVerts = 0;
            _meshDraws.Clear();
            MeshBoxesLarge = 0;
            MeshBoxesUndrawable = 0;

            Matrix4x4 pull = Matrix4x4.identity;
            if (Occlude)
            {
                Camera view = Target != null ? Target : DrawTarget.View();
                if (view != null)
                {
                    Vector3 eye = view.transform.position;
                    float k = 0.99f;
                    pull = Matrix4x4.TRS(eye * (1f - k), Quaternion.identity, new Vector3(k, k, k));
                }
            }
            GL.PushMatrix();
            GL.MultMatrix(pull);
            GL.Begin(GL.LINES);

            _meshQueued.Clear();
            bool lit = Lit != null;
            for (int i = 0; i < _found.Count; i++)
            {
                Collider c = _found[i];
                if (c == null) continue;
                bool white = ReferenceEquals(c, Aimed) || (lit && ReferenceEquals(c, Lit));
                if (white && lit && ReferenceEquals(c, Lit)) lit = false;   // drawn here: not again below
                GL.Color(white ? AimColour : c.isTrigger ? TriggerColour : SolidColour);
                DrawShape(c);
            }
            // a row's shape that the filter hides (the panel's HIDDEN list): shown while its row is under the pointer
            if (lit) { GL.Color(AimColour); DrawShape(Lit); }

            GL.End();
            GL.PopMatrix();
            DrawMeshWires(pull);
            if (Shade > 0f && Target == null) DrawFills();
            _meshDraws.Clear();
            if (Target == null) DrawTarget.Record(start, _lines * 2 + _meshVerts);
        }

        // The real shape for boxes, spheres and capsules (runners: "more detailed hitboxes",
        // v0.24.199); a mesh collider is drawn as its mesh's wireframe after the lines (within a
        // budget), else its world bounds. Inside GL.Begin(GL.LINES), the colour set.
        private void DrawShape(Collider c)
        {
            BoxCollider box = c as BoxCollider;
            SphereCollider sphere = box == null ? c as SphereCollider : null;
            CapsuleCollider capsule = box == null && sphere == null ? c as CapsuleCollider : null;
            if (box != null) DrawBox(box);
            else if (sphere != null) DrawSphere(sphere);
            else if (capsule != null) DrawCapsule(capsule);
            else if (c is MeshCollider && QueueMesh((MeshCollider)c)) _meshQueued[c.GetInstanceID()] = true;
            else
            {
                Bounds b = c.bounds;
                DrawWireBox(b.center, b.extents);
            }
        }

        // --- shading (T-1066): the drawn shapes filled, see-through, in their colour ---------
        // Always tested against the scene's depth, whatever Behind scenery says: the fill ends
        // where the ground or a wall is in front, which is the line the runner wants to see.
        // Pulled 0.2 % toward the eye so a collision mesh lying in its own rock is not eaten.
        private readonly Dictionary<int, bool> _meshQueued = new Dictionary<int, bool>();
        private const float FillAlpha = 0.45f;   // at Shade 1
        private const int FillSegments = 12, FillRings = 3;

        private void DrawFills()
        {
            Camera view = DrawTarget.View();
            if (view == null) return;
            const float k = 0.998f;
            Matrix4x4 pull = Matrix4x4.TRS(view.transform.position * (1f - k), Quaternion.identity, new Vector3(k, k, k));
            float a = Mathf.Clamp01(Shade) * FillAlpha;
            Color solid = new Color(SolidColour.r, SolidColour.g, SolidColour.b, a);
            Color trigger = new Color(TriggerColour.r, TriggerColour.g, TriggerColour.b, a);
            bool was = GL.wireframe;
            GL.wireframe = false;
            try
            {
                _material.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.LessEqual);
                _material.SetPass(0);
                GL.PushMatrix();
                GL.MultMatrix(pull);
                GL.Begin(GL.QUADS);
                for (int i = 0; i < _found.Count; i++)
                {
                    Collider c = _found[i];
                    if (c == null || (_ownIds.Count > 0 && _ownIds.ContainsKey(c.GetInstanceID()))) continue;
                    GL.Color(c.isTrigger ? trigger : solid);
                    BoxCollider box = c as BoxCollider;
                    SphereCollider sphere = box == null ? c as SphereCollider : null;
                    CapsuleCollider capsule = box == null && sphere == null ? c as CapsuleCollider : null;
                    if (box != null) FillBox(box.transform.localToWorldMatrix, box.center, box.size * 0.5f);
                    else if (sphere != null)
                    {
                        Transform t = sphere.transform;
                        Vector3 at = t.TransformPoint(sphere.center);
                        FillCapsule(at, at, t.up, t.right, t.forward, sphere.radius * MaxAbs(t.lossyScale));
                    }
                    else if (capsule != null)
                    {
                        Vector3 p, q, axis, u, v;
                        float r;
                        CapsuleEnds(capsule, out p, out q, out axis, out u, out v, out r);
                        FillCapsule(p, q, axis, u, v, r);
                    }
                    else if (_meshQueued.ContainsKey(c.GetInstanceID())) { }   // its mesh, below
                    else
                    {
                        Bounds b = c.bounds;
                        FillBox(Matrix4x4.identity, b.center, b.extents);
                    }
                }
                GL.End();
                GL.PopMatrix();

                if (_meshDraws.Count == 0 || _meshMaterial == null) return;
                _meshMaterial.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.LessEqual);
                int colour = -1;
                for (int i = 0; i < _meshDraws.Count; i++)
                {
                    MeshCollider mc = _meshDraws[i];
                    if (mc == null || (_ownIds.Count > 0 && _ownIds.ContainsKey(mc.GetInstanceID()))) continue;
                    Mesh mesh = mc.sharedMesh;
                    if (mesh == null) continue;
                    int want = mc.isTrigger ? 1 : 0;
                    if (want != colour)
                    {
                        colour = want;
                        _meshMaterial.SetColor("_Color", want == 1 ? trigger : solid);
                        _meshMaterial.SetPass(0);
                    }
                    Matrix4x4 m = pull * mc.transform.localToWorldMatrix;
                    int subs = mesh.subMeshCount;
                    for (int sm = 0; sm < subs; sm++) Graphics.DrawMeshNow(mesh, m, sm);
                }
            }
            finally { GL.wireframe = was; }
        }

        private static void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            GL.Vertex(a); GL.Vertex(b); GL.Vertex(c); GL.Vertex(d);
        }

        private static void FillBox(Matrix4x4 m, Vector3 c, Vector3 e)
        {
            Vector3 p000 = m.MultiplyPoint3x4(c + new Vector3(-e.x, -e.y, -e.z));
            Vector3 p001 = m.MultiplyPoint3x4(c + new Vector3(-e.x, -e.y, e.z));
            Vector3 p010 = m.MultiplyPoint3x4(c + new Vector3(-e.x, e.y, -e.z));
            Vector3 p011 = m.MultiplyPoint3x4(c + new Vector3(-e.x, e.y, e.z));
            Vector3 p100 = m.MultiplyPoint3x4(c + new Vector3(e.x, -e.y, -e.z));
            Vector3 p101 = m.MultiplyPoint3x4(c + new Vector3(e.x, -e.y, e.z));
            Vector3 p110 = m.MultiplyPoint3x4(c + new Vector3(e.x, e.y, -e.z));
            Vector3 p111 = m.MultiplyPoint3x4(c + new Vector3(e.x, e.y, e.z));
            Quad(p000, p001, p011, p010); Quad(p100, p101, p111, p110);
            Quad(p000, p001, p101, p100); Quad(p010, p011, p111, p110);
            Quad(p000, p010, p110, p100); Quad(p001, p011, p111, p101);
        }

        // A capsule's surface between the dome centres a and b (a sphere: a == b): the side, then each dome in rings.
        private static void FillCapsule(Vector3 a, Vector3 b, Vector3 axis, Vector3 u, Vector3 v, float r)
        {
            const float turn = Mathf.PI * 2f / FillSegments, rise = Mathf.PI * 0.5f / FillRings;
            for (int i = 0; i < FillSegments; i++)
            {
                Vector3 d0 = u * Mathf.Cos(i * turn) + v * Mathf.Sin(i * turn);
                Vector3 d1 = u * Mathf.Cos((i + 1) * turn) + v * Mathf.Sin((i + 1) * turn);
                if (a != b) Quad(a + d0 * r, a + d1 * r, b + d1 * r, b + d0 * r);
                for (int j = 0; j < FillRings; j++)
                {
                    float c0 = Mathf.Cos(j * rise) * r, s0 = Mathf.Sin(j * rise) * r;
                    float c1 = Mathf.Cos((j + 1) * rise) * r, s1 = Mathf.Sin((j + 1) * rise) * r;
                    Quad(a + d0 * c0 + axis * s0, a + d1 * c0 + axis * s0, a + d1 * c1 + axis * s1, a + d0 * c1 + axis * s1);
                    Quad(b + d0 * c0 - axis * s0, b + d1 * c0 - axis * s0, b + d1 * c1 - axis * s1, b + d0 * c1 - axis * s1);
                }
            }
        }

        private const int Segments = 16;

        private static void DrawBox(BoxCollider b)
        {
            Matrix4x4 m = b.transform.localToWorldMatrix;
            Vector3 c = b.center, e = b.size * 0.5f;
            Vector3 p000 = m.MultiplyPoint3x4(c + new Vector3(-e.x, -e.y, -e.z));
            Vector3 p001 = m.MultiplyPoint3x4(c + new Vector3(-e.x, -e.y, e.z));
            Vector3 p010 = m.MultiplyPoint3x4(c + new Vector3(-e.x, e.y, -e.z));
            Vector3 p011 = m.MultiplyPoint3x4(c + new Vector3(-e.x, e.y, e.z));
            Vector3 p100 = m.MultiplyPoint3x4(c + new Vector3(e.x, -e.y, -e.z));
            Vector3 p101 = m.MultiplyPoint3x4(c + new Vector3(e.x, -e.y, e.z));
            Vector3 p110 = m.MultiplyPoint3x4(c + new Vector3(e.x, e.y, -e.z));
            Vector3 p111 = m.MultiplyPoint3x4(c + new Vector3(e.x, e.y, e.z));
            Line(p000, p001); Line(p001, p011); Line(p011, p010); Line(p010, p000);
            Line(p100, p101); Line(p101, p111); Line(p111, p110); Line(p110, p100);
            Line(p000, p100); Line(p001, p101); Line(p011, p111); Line(p010, p110);
        }

        private static float MaxAbs(Vector3 v) { return Mathf.Max(Mathf.Abs(v.x), Mathf.Max(Mathf.Abs(v.y), Mathf.Abs(v.z))); }

        private static void DrawSphere(SphereCollider s)
        {
            Transform t = s.transform;
            Vector3 c = t.TransformPoint(s.center);
            float r = s.radius * MaxAbs(t.lossyScale);
            Ring(c, t.right, t.up, r);
            Ring(c, t.up, t.forward, r);
            Ring(c, t.forward, t.right, r);
        }

        // A capsule's dome centres a and b, its axis, the two directions across it, and its world radius.
        private static void CapsuleEnds(CapsuleCollider k, out Vector3 a, out Vector3 b, out Vector3 axis, out Vector3 u, out Vector3 v, out float r)
        {
            Transform t = k.transform;
            Vector3 s = t.lossyScale;
            float along, across;
            if (k.direction == 0) { axis = t.right; u = t.up; v = t.forward; along = Mathf.Abs(s.x); across = Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)); }
            else if (k.direction == 2) { axis = t.forward; u = t.right; v = t.up; along = Mathf.Abs(s.z); across = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y)); }
            else { axis = t.up; u = t.right; v = t.forward; along = Mathf.Abs(s.y); across = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z)); }
            Vector3 c = t.TransformPoint(k.center);
            r = k.radius * across;
            float half = Mathf.Max(0f, k.height * along * 0.5f - r);
            a = c + axis * half;
            b = c - axis * half;
        }

        private static void DrawCapsule(CapsuleCollider k)
        {
            Vector3 a, b, axis, u, v;
            float r;
            CapsuleEnds(k, out a, out b, out axis, out u, out v, out r);
            Ring(a, u, v, r); Ring(b, u, v, r);
            Line(a + u * r, b + u * r); Line(a - u * r, b - u * r);
            Line(a + v * r, b + v * r); Line(a - v * r, b - v * r);
            Ring(a, u, axis, r); Ring(a, v, axis, r);   // the ends' domes, as rings
            Ring(b, u, axis, r); Ring(b, v, axis, r);
        }

        // A circle of radius r around c in the plane of x and y (unit vectors).
        private static void Ring(Vector3 c, Vector3 x, Vector3 y, float r)
        {
            Vector3 prev = c + x * r;
            for (int i = 1; i <= Segments; i++)
            {
                float a = i * (Mathf.PI * 2f / Segments);
                Vector3 p = c + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * r;
                Line(prev, p);
                prev = p;
            }
        }

        private static void DrawWireBox(Vector3 c, Vector3 e)
        {
            Vector3 p000 = new Vector3(c.x - e.x, c.y - e.y, c.z - e.z);
            Vector3 p001 = new Vector3(c.x - e.x, c.y - e.y, c.z + e.z);
            Vector3 p010 = new Vector3(c.x - e.x, c.y + e.y, c.z - e.z);
            Vector3 p011 = new Vector3(c.x - e.x, c.y + e.y, c.z + e.z);
            Vector3 p100 = new Vector3(c.x + e.x, c.y - e.y, c.z - e.z);
            Vector3 p101 = new Vector3(c.x + e.x, c.y - e.y, c.z + e.z);
            Vector3 p110 = new Vector3(c.x + e.x, c.y + e.y, c.z - e.z);
            Vector3 p111 = new Vector3(c.x + e.x, c.y + e.y, c.z + e.z);

            Line(p000, p001); Line(p001, p011); Line(p011, p010); Line(p010, p000);
            Line(p100, p101); Line(p101, p111); Line(p111, p110); Line(p110, p100);
            Line(p000, p100); Line(p001, p101); Line(p011, p111); Line(p010, p110);
        }

        private static void Line(Vector3 a, Vector3 b)
        {
            _lines++;
            GL.Vertex(a);
            GL.Vertex(b);
        }

        private void OnDestroy()
        {
            try
            {
                if (_material != null) UnityEngine.Object.Destroy(_material);
                if (_meshMaterial != null) UnityEngine.Object.Destroy(_meshMaterial);
            }
            catch (Exception ex) { Lifecycle.Fail("DebugDrawBehaviour.OnDestroy", ex); }
        }
    }

    // ------------------------------------------------------------------
    // Global wireframe.
    //
    // GL.wireframe is a render-state flag, so it has to be set before the
    // camera draws and cleared afterwards - hence OnPreRender/OnPostRender
    // on a component attached to the camera itself. Leaving it set would
    // turn the whole UI to wireframe too.
    // ------------------------------------------------------------------
    public sealed class WireframeBehaviour : MonoBehaviour
    {
        public bool Enabled;

        private void OnPreRender()
        {
            try
            {
                if (Enabled) GL.wireframe = true;
            }
            catch (Exception ex) { Lifecycle.Fail("WireframeBehaviour.OnPreRender", ex); }
        }

        private void OnPostRender()
        {
            try
            {
                GL.wireframe = false;
            }
            catch (Exception ex) { Lifecycle.Fail("WireframeBehaviour.OnPostRender", ex); }
        }

        private void OnDisable()
        {
            try
            {
                GL.wireframe = false;
            }
            catch (Exception ex) { Lifecycle.Fail("WireframeBehaviour.OnDisable", ex); }
        }
    }

    // ------------------------------------------------------------------
    // Free camera: flies the game's own camera.
    //
    // Until v0.24.136 this spawned a second camera with CopyFrom and
    // disabled the game's. CopyFrom copies the Camera settings only - the
    // ~20 effect scripts on MainCamNew (Sunshine shadows, the atmosphere
    // and fog, post-processing, SSAO, clouds, water) stayed behind, so the
    // freecam view was much darker and had no arms (author: "freecam goes
    // darker"). Now the game's camera itself is moved; every effect keeps
    // running on it.
    //
    // What must NOT fly with it: the camera's gameplay children (the
    // pickup Grabber, the weapon hitTrigger, WaterLevelSensor, SBookPos,
    // followMe) move onto a stand-in left at the camera's place, and the
    // two scripts that steer or report it (SimpleMouseRotator,
    // PlayerCamLocation - its static PlayerLoc is where the game thinks
    // the player's eyes are) are paused. Children the camera renders with
    // (ParticleCam, the cloud plane) stay on it. End puts every piece back
    // where it was and re-enables only what was enabled before.
    //
    // The camera stays in the game's hierarchy, so a level load destroys
    // it as usual and freecam ends itself.
    //
    // Mouse look reads Input.GetAxis("Mouse X"/"Mouse Y"), which keeps
    // working while the hardware cursor is locked.
    // ------------------------------------------------------------------
    /// The FLY keys (T-0776, Settings > KEYS): read by whichever view flies
    /// (freecam, the zone editor, the replay's free view); each of those
    /// modules registers them (shared, Core/ModeKeys) and hands its
    /// FreeCamBehaviour the reader.
    public static class FlyKeys
    {
        // fly.look (hold the right mouse button to look in the replay's free view) went in
        // T-0783: the replay's mouse looks while its cursor is locked, RIGHT CLICK frees it.
        public const int Forward = 0, Back = 1, Left = 2, Right = 3, Down = 4, Up = 5, Fast = 6, Slow = 7, Count = 8;

        private static readonly string[] Ids =
            { "fly.forward", "fly.back", "fly.left", "fly.right", "fly.down", "fly.up", "fly.fast", "fly.slow" };
        private static readonly KeyCode[] Keys =
            { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.Q, KeyCode.E, KeyCode.LeftShift, KeyCode.LeftControl };
        private static readonly KeyCode[] NoHeld = new KeyCode[Count];
        private static readonly string[] Descriptions =
        {
            "Fly: forward", "Fly: back", "Fly: left", "Fly: right", "Fly: down", "Fly: up",
            "Fly: fast (hold)", "Fly: slow (hold)",
        };

        /// A module's own reader of the fly keys; Register it in RegisterHotkeys.
        public static ModeKeys Make() { return new ModeKeys(Ids, NoHeld, Keys, Descriptions); }

        /// SHIFT's and CTRL's share of the speed.
        public const float FastTimes = 4f, SlowTimes = 0.25f;

        /// This frame's flight in metres from the keys held (freecam and noclip fly alike).
        public static Vector3 Move(Func<int, bool> held, float pitch, float yaw, float speed)
        {
            if (held(Fast)) speed *= FastTimes;
            if (held(Slow)) speed *= SlowTimes;
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 forward = rot * Vector3.forward;
            Vector3 right = rot * Vector3.right;
            Vector3 move = Vector3.zero;
            if (held(Forward)) move += forward;
            if (held(Back)) move -= forward;
            if (held(Right)) move += right;
            if (held(Left)) move -= right;
            if (held(Up)) move += Vector3.up;
            if (held(Down)) move -= Vector3.up;
            return move.normalized * speed * Time.unscaledDeltaTime;
        }
    }

    public sealed class FreeCamBehaviour : MonoBehaviour
    {
        public float Speed = FlySpeed.Default;
        public const float LookSensitivity = 2.5f;

        /// Scripts on the camera that steer it or report its position.
        private static readonly string[] PausedScripts = { "SimpleMouseRotator", "PlayerCamLocation" };

        private Camera _camera;
        private Vector3 _homeLocalPos;
        private Quaternion _homeLocalRot;
        private Transform _standIn;
        private readonly List<Transform> _moved = new List<Transform>();
        private readonly List<Behaviour> _paused = new List<Behaviour>();
        private Vector3 _pos;
        private float _yaw;
        private float _pitch;
        private float _roll;

        /// Set when Begin / End has something to say (logged by the module).
        public string LastReport = "";

        /// The one flying the view (Debug views' freecam, or the replay
        /// camera's own copy of this behaviour): a second Begin while one
        /// is on is refused - both would park the same camera.
        public static FreeCamBehaviour InUse;

        /// False while the overlay window is open: the mouse is then
        /// pointing at buttons and the keys are typing into fields.
        public bool InputEnabled = true;

        /// The mouse does not turn the view (the replay's free view while its cursor is
        /// free for the bar, T-0783).
        public bool LookOff;

        public bool Active { get { return _camera != null; } }

        /// The flown camera, or null when freecam is off. Debug drawing
        /// centres on this while it is active.
        public Camera Camera { get { return _camera; } }

        /// False when it could not take the view (no camera, or another
        /// one is flying it - LastReport says which).
        public bool Begin(Camera source)
        {
            if (_camera != null) return true;
            if (source == null) { LastReport = "no camera"; return false; }
            if (InUse != null && InUse != this && InUse.Active)
            {
                LastReport = "the view is already flown by " + InUse.Owner;
                return false;
            }

            InUse = this;
            _camera = source;
            Farthest = 0f;
            Camera.onPreCull -= BeforeDraw;   // a load can take the camera with no End
            Camera.onPreCull += BeforeDraw;
            Transform t = source.transform;
            _homeLocalPos = t.localPosition;
            _homeLocalRot = t.localRotation;

            // The stand-in holds the gameplay children at the camera's
            // place under the camera's own parent, so they follow the
            // player exactly as before.
            GameObject standIn = new GameObject("ForestOverlay_CamStandIn");
            _standIn = standIn.transform;
            _standIn.SetParent(t.parent, false);
            _standIn.localPosition = _homeLocalPos;
            _standIn.localRotation = _homeLocalRot;
            _standIn.localScale = t.localScale;

            _moved.Clear();
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                Transform child = t.GetChild(i);
                if (RendersWithCamera(child)) continue;
                _moved.Add(child);
            }
            for (int i = 0; i < _moved.Count; i++) _moved[i].SetParent(_standIn, true);

            _paused.Clear();
            for (int i = 0; i < PausedScripts.Length; i++)
            {
                Behaviour b = source.GetComponent(PausedScripts[i]) as Behaviour;
                if (b == null || !b.enabled) continue;
                b.enabled = false;
                _paused.Add(b);
            }

            _pos = t.position;
            Vector3 e = t.eulerAngles;
            _yaw = e.y;
            _pitch = e.x > 180f ? e.x - 360f : e.x;
            _roll = 0f;

            DrawTarget.FreeCam = _camera;
            DrawTarget.StandIn = _standIn;
            LastReport = Owner + ": flying '" + source.name + "', " + _moved.Count
                + " child(ren) left at the player, " + _paused.Count + " script(s) paused";
            return true;
        }

        /// Who flies the view, for messages ("Freecam", "the replay camera").
        public string Owner = "Freecam";

        /// Puts the flown camera at a pose (the aerial capture, the bridge);
        /// held there by LateUpdate like a flown one.
        public void Place(Vector3 position, float pitch, float yaw) { Place(position, pitch, yaw, 0f); }

        /// `roll`: a lean to the side, kept until the next Place or Upright.
        public void Place(Vector3 position, float pitch, float yaw, float roll)
        {
            _roll = roll;
            _pos = position;
            _pitch = pitch;
            _yaw = yaw;
            if (_camera != null)
            {
                _camera.transform.position = position;
                _camera.transform.rotation = Quaternion.Euler(pitch, yaw, roll);
            }
        }

        public void Upright() { _roll = 0f; }

        public void End()
        {
            if (InUse == this) InUse = null;
            Camera.onPreCull -= BeforeDraw;
            if (_camera != null) { DrawTarget.FreeCam = null; DrawTarget.StandIn = null; }
            Camera cam = _camera;
            _camera = null;

            if (cam != null)
            {
                Transform t = cam.transform;
                t.localPosition = _homeLocalPos;
                t.localRotation = _homeLocalRot;
                for (int i = 0; i < _moved.Count; i++)
                    if (_moved[i] != null) _moved[i].SetParent(t, true);
                for (int i = 0; i < _paused.Count; i++)
                    if (_paused[i] != null) _paused[i].enabled = true;
            }
            _moved.Clear();
            _paused.Clear();

            if (_standIn != null) UnityEngine.Object.Destroy(_standIn.gameObject);
            _standIn = null;
        }

        /// A child the camera renders with (ParticleCam, the cloud plane):
        /// a camera, or a renderer with no collider. Everything else is
        /// gameplay and stays with the player.
        private static bool RendersWithCamera(Transform child)
        {
            if (child.GetComponent<Camera>() != null) return true;
            return child.GetComponent<Renderer>() != null && child.GetComponent<Collider>() == null;
        }

        /// The FLY keys' reader (FlyKeys index -> held; Core/ModeKeys.HeldFn), set by the
        /// module that flies this view; null reads the default keys.
        public Func<int, bool> KeyHeld;

        private readonly Func<int, bool> _key;
        public FreeCamBehaviour() { _key = Key; }

        private bool Key(int i)
        {
            if (KeyHeld != null) return KeyHeld(i);
            switch (i)
            {
                case FlyKeys.Forward: return Input.GetKey(KeyCode.W);
                case FlyKeys.Back: return Input.GetKey(KeyCode.S);
                case FlyKeys.Left: return Input.GetKey(KeyCode.A);
                case FlyKeys.Right: return Input.GetKey(KeyCode.D);
                case FlyKeys.Down: return Input.GetKey(KeyCode.Q);
                case FlyKeys.Up: return Input.GetKey(KeyCode.E);
                case FlyKeys.Fast: return Input.GetKey(KeyCode.LeftShift);
                case FlyKeys.Slow: return Input.GetKey(KeyCode.LeftControl);
            }
            return false;
        }

        private void Update()
        {
            try
            {
                if (_camera == null) return;
                if (!InputEnabled) return;

                if (!LookOff)
                {
                    _yaw += Input.GetAxis("Mouse X") * LookSensitivity;
                    _pitch -= Input.GetAxis("Mouse Y") * LookSensitivity;
                    _pitch = Mathf.Clamp(_pitch, -89f, 89f);
                }

                _pos += FlyKeys.Move(_key, _pitch, _yaw, Speed);
            }
            catch (Exception ex) { Lifecycle.Fail("FreeCamBehaviour.Update", ex); }
        }

        // The camera is still a child of the player's head, which the game
        // moves; the pose is written late in the frame, from our own state.
        private void LateUpdate()
        {
            try
            {
                if (_camera == null) return;
                Transform t = _camera.transform;
                t.position = _pos;
                t.rotation = Quaternion.Euler(_pitch, _yaw, _roll);
            }
            catch (Exception ex) { Lifecycle.Fail("FreeCamBehaviour.LateUpdate", ex); }
        }

        /// The most the body carried the view off its place after this LateUpdate, in metres (put right before drawing).
        public float Farthest { get; private set; }

        // The game moves the body, and the camera on it, in LateUpdates of its own (ForceLocalPosZero,
        // camFollowHead), which can come after the one above: a WATCH whose start had just moved the
        // runner drew its first picture up to that far off, from behind the replay's figure (T-2325).
        // So the place is written once more as a camera begins to cull, when it is not there.
        private void BeforeDraw(Camera any)
        {
            try
            {
                if (_camera == null) return;
                Transform t = _camera.transform;
                Quaternion look = Quaternion.Euler(_pitch, _yaw, _roll);
                Vector3 at = t.position;
                if ((at - _pos).sqrMagnitude < 1e-6f && t.rotation == look) return;   // 1 mm: more than rounding
                Farthest = Mathf.Max(Farthest, Vector3.Distance(at, _pos));
                t.position = _pos;
                t.rotation = look;
            }
            catch (Exception ex) { Lifecycle.Fail("FreeCamBehaviour.BeforeDraw", ex); }
        }

        private void OnDestroy()
        {
            try
            {
                End();
            }
            catch (Exception ex) { Lifecycle.Fail("FreeCamBehaviour.OnDestroy", ex); }
        }
    }

    // ------------------------------------------------------------------
    // Run lines and the ghost marker.
    //
    // Draws the recorded path of a reference attempt and of the run in
    // progress, plus a marker showing where the reference WAS at the
    // current elapsed time - that marker is the ghost you are racing.
    //
    // Positions are handed in as plain point lists rather than Attempts so
    // this stays a dumb renderer with no knowledge of the run model.
    // ------------------------------------------------------------------
    // Beacons the test bridge puts on things for the author to find
    // (`mark`): a tall post with a cross at its foot, drawn through
    // terrain and walls. Author, 2026-09-24: "I don't have a compass" -
    // told to pick up cash "7 m east", he could not tell where to look.
    public sealed class MarkerBehaviour : MonoBehaviour, ILateDrawer
    {
        public const int Max = 16;
        public readonly Vector3[] Points = new Vector3[Max];
        public int Count;

        private Material _material;
        private static readonly Color Colour = new Color(1f, 0.2f, 1f, 1f);

        public bool Add(Vector3 p)
        {
            if (Count >= Max) return false;
            Points[Count++] = p;
            return true;
        }

        // Drawn after the camera's image effects when Game/LatePass can
        // (true colours); OnRenderObject is the fallback.
        private void OnEnable() { try { LatePass.Register(this); } catch (Exception ex) { Lifecycle.Fail("MarkerBehaviour.OnEnable", ex); } }
        private void OnDisable() { try { LatePass.Unregister(this); } catch (Exception ex) { Lifecycle.Fail("MarkerBehaviour.OnDisable", ex); } }
        private void LateUpdate() { try { LatePass.Sync(DrawTarget.View()); } catch (Exception ex) { Lifecycle.Fail("MarkerBehaviour.LateUpdate", ex); } }
        public bool WantsLateDraw { get { return Count > 0; } }
        public void DrawLate(Camera camera) { DrawLines(); }

        private void OnRenderObject()
        {
            try
            {
                if (!WantsLateDraw) return;
                if (!DrawTarget.ShouldDraw()) return;
                if (LatePass.Covers(Camera.current)) return;
                DrawLines();
            }
            catch (Exception ex) { Lifecycle.Fail("MarkerBehaviour.OnRenderObject", ex); }
        }

        private void DrawLines()
        {
            if (_material == null)
            {
                Shader shader = Shader.Find("Hidden/Internal-Colored");
                if (shader == null) return;
                _material = new Material(shader);
                _material.hideFlags = HideFlags.HideAndDontSave;
                _material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _material.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
                _material.SetInt("_ZWrite", 0);
                _material.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            }

            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            _material.SetPass(0);
            GL.PushMatrix();
            GL.Begin(GL.LINES);
            GL.Color(Colour);
            for (int i = 0; i < Count; i++)
            {
                Vector3 p = Points[i];
                const float h = 0.6f;
                GL.Vertex(p); GL.Vertex(new Vector3(p.x, p.y + 30f, p.z));
                GL.Vertex(new Vector3(p.x - h, p.y, p.z)); GL.Vertex(new Vector3(p.x + h, p.y, p.z));
                GL.Vertex(new Vector3(p.x, p.y, p.z - h)); GL.Vertex(new Vector3(p.x, p.y, p.z + h));
                GL.Vertex(new Vector3(p.x - h, p.y + 1f, p.z)); GL.Vertex(new Vector3(p.x + h, p.y + 1f, p.z));
            }
            GL.End();
            GL.PopMatrix();
            DrawTarget.Record(start, 8 * Count);
        }
    }

    public sealed class RunLineBehaviour : MonoBehaviour, ILateDrawer
    {
        public bool Show = true;

        /// The PREVIEW's copy (T-0763 stage 3, Game/PreviewScene): drawn for this camera alone,
        /// not in the late pass, not counted in the perf record.
        public Camera Target;

        public Vector3[] ReferenceLine;
        public int ReferenceCount;
        /// The first reference point drawn (a window of the line, v0.24.191).
        public int ReferenceStart;
        /// The comparison line coloured along its length by each point's
        /// speed (T-0372): ReferenceSpeeds index-aligned with ReferenceLine,
        /// over [SpeedMin, SpeedMax]. Off = the one colour.
        public bool BySpeed;
        public float[] ReferenceSpeeds;
        public float SpeedMin, SpeedMax;
        /// Your run's lines (current, failed), 0..1 (Runs -> Run lines).
        public float Opacity = 1f;
        /// The comparison line: the run lines' opacity during a run, the
        /// replay's while the replay camera plays it (T-0253).
        public float ReferenceOpacity = 1f;
        /// The ghost, 0..1 (Runs -> Ghost and replay).
        public float GhostOpacity = 1f;

        public Vector3[] CurrentLine;
        public int CurrentCount;

        /// Extra comparison lines (T-0374): up to ExtraPicks.Max more runs
        /// drawn beside the comparison, each in its own colour (ExtraColours).
        /// ExtraLine[i] / ExtraCount[i] are filled by the module.
        public readonly Vector3[][] ExtraLine = new Vector3[ForestOverlay.Data.ExtraPicks.Max][];
        public readonly int[] ExtraCount = new int[ForestOverlay.Data.ExtraPicks.Max];
        public int ExtraN;
        public float ExtraOpacity = 1f;
        /// Distinct from the comparison blue, your yellow, the failed red and the ghost pink.
        public static readonly Color[] ExtraColours =
        {
            new Color(0.45f, 0.95f, 0.45f, 0.9f), new Color(1f, 0.6f, 0.2f, 0.9f), new Color(0.75f, 0.55f, 1f, 0.9f),
            new Color(0.25f, 0.9f, 0.85f, 0.9f), new Color(0.85f, 0.85f, 0.85f, 0.9f), new Color(0.8f, 0.9f, 0.2f, 0.9f),
        };

        /// The last run that did not finish (v0.24.200), red.
        public Vector3[] FailedLine;
        public int FailedCount;

        /// How far under their points the run lines are drawn (metres): the
        /// live lines GhostBody.LineDrop, from the recorded capsule centre
        /// to just over the feet; the preview's are on its ground already (0).
        /// The ghost's marker stands on the line; the figure has its own feet.
        public float LineDrop;

        public bool HasGhost;
        public Vector3 GhostPosition;

        /// The ghost as a body (Data/GhostFigure: capsule, head, facing
        /// arrow, gaze) instead of the marker; FigureVerts is filled by the
        /// module (FigureCount vertices, line pairs).
        public bool DrawFigure;
        public readonly Vector3[] FigureVerts = new Vector3[ForestOverlay.Data.GhostFigure.Vertices];
        public int FigureCount;

        /// Checkpoint markers on the comparison line (T-0371): where its run
        /// reached each split and its end. A dot with a dark ring each
        /// (drawn by the module as GUI discs, T-0384);
        /// MarkerOn false = not shown (outside the ahead-only stretch).
        public readonly Vector3[] MarkerPos = new Vector3[ForestOverlay.Data.CheckpointMarks.Max];
        public readonly bool[] MarkerOn = new bool[ForestOverlay.Data.CheckpointMarks.Max];
        public int MarkerCount;
        /// The dot's radius and its ring, pixels at 1080p.
        public static float DotRadius = 5f;
        public static float DotRing = 2f;

        /// The ribbons' core width in pixels at 1080p (Runs -> Run lines ->
        /// Width), scaled with the screen's height (T-0368).
        public float Width = 3f;
        /// The preview's copy: texture pixels per setting pixel (Data/PreviewRigMath.LineScale);
        /// 0 = the screen's height / 1080 (the live lines).
        public float ScaleOverride;

        /// How the lines meet plants, rocks and ground (T-0370): 0 hidden
        /// (depth-tested), 1 faint (the hidden parts at a third of the
        /// opacity), 2 drawn through (no depth test).
        public const int BehindHidden = 0, BehindFaint = 1, BehindThrough = 2;
        public int Behind = BehindHidden;
        /// The hidden parts' share of the opacity with BehindFaint.
        public const float FaintShare = 1f / 3f;

        // Tuned over the bridge (static, like Game/PaintDraw's bands).
        /// The dark edge each side, pixels at 1080p. 1 px at 60 % barely
        /// showed against the forest floor; 1.5 px at 85 % reads as a rim
        /// (bridge 2026-10-15, Cave 5 Practice Run).
        public static float Outline = 1.5f;
        /// The soft outer edge (alpha to 0), pixels at 1080p.
        public static float Soft = 1f;
        /// The dark edge's opacity, a share of the line's.
        public static float OutlineAlpha = 0.85f;
        /// Lines fade over the last FadeShare of DrawDistance (metres) and
        /// are not drawn beyond it.
        public static float DrawDistance = 300f;
        public static float FadeShare = 0.25f;
        /// A point closer than this to the last drawn, on screen, is skipped.
        public static float MinPixels = 2f;

        private Material _material;

        public static readonly Color ReferenceColour = new Color(0.35f, 0.75f, 1f, 0.9f);
        public static readonly Color CurrentColour = new Color(1f, 0.95f, 0.35f, 0.9f);
        public static readonly Color GhostColour = new Color(1f, 0.35f, 0.75f, 1f);
        public static readonly Color FailedColour = new Color(1f, 0.3f, 0.25f, 0.75f);

        // ------------------------------------------------------------------
        // Ribbons, not GL lines (T-0368): a GL line is always 1 px on D3D11,
        // aliased - a thread lost against foliage. Each line is a strip of
        // quads facing the camera (Data/RibbonPath: near-plane clip, frustum
        // and distance cull, fade, screen decimation, the side vectors),
        // laid across as six vertices per point: soft edge, dark edge, the
        // colour, the colour, dark edge, soft edge - so it reads as a solid
        // band with a dark rim and anti-aliased sides. Rebuilt every frame
        // (the camera moves) into meshes drawn with DrawMeshNow
        // (Game/RibbonMesh): GL immediate mode would be a call per vertex
        // and colour (~20 per point). Still depth-tested, still in the late
        // pass (true colours); vertex colours are raw, as GL.Color's were
        // (game-notes *Overlay colours*), so the look of a colour is
        // unchanged.
        //
        // Cost (bridge 2026-10-15, fresh launch, 1920x1200): the 683 s
        // Elevator Boost run, 1,491 points, ~1,230 in view - 0.30 ms a frame
        // of CPU (GL 0.04 ms as 1 px lines), 186.9 vs 187.6 fps lines on /
        // off; the Cave 5 line (99 points) costs next to nothing.
        // ------------------------------------------------------------------
        private readonly RibbonPath _path = new RibbonPath();
        private readonly RibbonMesh _ribbon = new RibbonMesh();
        private readonly Vector3[] _marker = new Vector3[10];
        /// What the last frame drew (bridge: perf and "why nothing").
        public int LastPoints, LastVertices, LastMeshes;

        private void EnsureMaterial()
        {
            if (_material != null) return;

            Shader shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null) return;

            _material = new Material(shader);
            _material.hideFlags = HideFlags.HideAndDontSave;
            _material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _material.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            _material.SetInt("_ZWrite", 0);
        }

        // Drawn after the camera's image effects when Game/LatePass can
        // (true colours); OnRenderObject is the fallback.
        private void OnEnable() { try { if (Target == null) LatePass.Register(this); } catch (Exception ex) { Lifecycle.Fail("RunLineBehaviour.OnEnable", ex); } }
        private void OnDisable() { try { LatePass.Unregister(this); } catch (Exception ex) { Lifecycle.Fail("RunLineBehaviour.OnDisable", ex); } }
        private void LateUpdate() { try { if (Target == null) LatePass.Sync(DrawTarget.View()); } catch (Exception ex) { Lifecycle.Fail("RunLineBehaviour.LateUpdate", ex); } }
        public bool WantsLateDraw { get { return Show && (ReferenceCount >= 2 || CurrentCount >= 2 || FailedCount >= 2 || HasGhost || ExtraN > 0); } }
        public void DrawLate(Camera camera) { DrawLines(camera); }

        private void OnRenderObject()
        {
            try
            {
                if (Target != null)
                {
                    if (Show && Camera.current == Target) DrawLines(Target);
                    return;
                }
                if (!WantsLateDraw) return;
                if (!DrawTarget.ShouldDraw()) return;
                if (LatePass.Covers(Camera.current)) return;
                DrawLines(Camera.current);
            }
            catch (Exception ex) { Lifecycle.Fail("RunLineBehaviour.OnRenderObject", ex); }
        }

        private void DrawLines(Camera camera)
        {
            EnsureMaterial();
            if (_material == null || camera == null) return;

            long start = System.Diagnostics.Stopwatch.GetTimestamp();

            // The view: pixels per unit at depth 1 and the screen's half size
            // (plus a margin for the ribbon's own width).
            float h = camera.pixelHeight, w = camera.pixelWidth;
            float k = h / (2f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad));
            float scale = ScaleOverride > 0f ? ScaleOverride : h / 1080f;
            float core = Mathf.Max(0.5f, Width * scale) * 0.5f;
            float edge = core + Outline * scale, soft = edge + Soft * scale;
            Transform t = camera.transform;
            _path.SetView(t.position, t.forward, t.right, t.up, camera.nearClipPlane * 1.05f,
                          k, w * 0.5f + soft + 8f, h * 0.5f + soft + 8f, DrawDistance, FadeShare, MinPixels * scale);
            float[] o = _ribbon.Offsets;
            o[0] = -soft; o[1] = -edge; o[2] = -core;
            o[3] = core; o[4] = edge; o[5] = soft;

            LastPoints = 0;
            _ribbon.Begin();

            float drop = LineDrop;
            AddLine(ReferenceLine, ReferenceStart, ReferenceCount, Faded(ReferenceColour, ReferenceOpacity),
                    BySpeed ? ReferenceSpeeds : null, drop);
            for (int x = 0; x < ExtraN && x < ExtraLine.Length; x++)
                AddLine(ExtraLine[x], 0, ExtraCount[x], Faded(ExtraColours[x % ExtraColours.Length], ExtraOpacity), null, drop);
            AddLine(CurrentLine, 0, CurrentCount, Faded(CurrentColour, Opacity), null, drop);
            AddLine(FailedLine, 0, FailedCount, Faded(FailedColour, Opacity), null, drop);

            if (HasGhost)
            {
                Color ghost = Faded(GhostColour, GhostOpacity);
                if (DrawFigure && FigureCount > 0)
                {
                    int n = Mathf.Min(FigureCount, FigureVerts.Length) & ~1;
                    for (int i = 0; i < n; i += 2) AddLine(FigureVerts, i, i + 2, ghost);
                }
                else
                {
                    // A small upright marker reads better than a dot at
                    // distance, and shows height difference at a glance.
                    MarkerLines(new Vector3(GhostPosition.x, GhostPosition.y - drop, GhostPosition.z), 0.45f, 1.8f);
                    for (int i = 0; i < _marker.Length; i += 2) AddLine(_marker, i, i + 2, ghost);
                }
            }
            _ribbon.End();

            // The same meshes, once or twice (T-0370); _Color scales the
            // vertex alpha (Internal-Colored multiplies it, as the wireframes use).
            int behind = Behind;
            if (behind == BehindFaint)
            {
                _material.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Greater);
                _material.SetColor("_Color", new Color(1f, 1f, 1f, FaintShare));
                _material.SetPass(0);
                _ribbon.Draw();
            }
            _material.SetInt("_ZTest", (int)(behind == BehindThrough ? UnityEngine.Rendering.CompareFunction.Always
                                                                       : UnityEngine.Rendering.CompareFunction.LessEqual));
            _material.SetColor("_Color", Color.white);
            _material.SetPass(0);
            _ribbon.Draw();

            LastVertices = _ribbon.Vertices;
            LastMeshes = _ribbon.Meshes;
            if (Target == null) DrawTarget.Record(start, _ribbon.Vertices);
        }

        private static Color Faded(Color c, float opacity)
        {
            c.a *= Mathf.Clamp01(opacity);
            return c;
        }

        /// One polyline into the meshes: its strips (Data/RibbonPath), a row
        /// of six vertices per point (Game/RibbonMesh).
        private void AddLine(Vector3[] points, int start, int count, Color colour) { AddLine(points, start, count, colour, null, 0f); }

        /// `speeds` (index-aligned with points, or null): the colour's red,
        /// green and blue follow SpeedRamp per point, the alpha stays.
        /// `drop`: drawn that many metres under the points (LineDrop).
        private void AddLine(Vector3[] points, int start, int count, Color colour, float[] speeds, float drop)
        {
            if (points == null || count - start < 2) return;

            _path.Clear();
            _path.Add(points, speeds, start, count, drop);
            LastPoints += _path.Count;

            Color32 full = colour;
            Color32 dark = new Color32(0, 0, 0, (byte)(Mathf.Clamp01(OutlineAlpha * colour.a) * 255f));
            float lineA = colour.a, darkA = OutlineAlpha * colour.a;
            Vector3[] p = _path.Points, s = _path.Sides;
            float[] fade = _path.Fade;
            int strips = _path.StripCount;
            for (int k = 0; k < strips; k++)
            {
                int first = _path.Starts[k];
                int end = k + 1 < strips ? _path.Starts[k + 1] : _path.Count;
                for (int j = first; j < end; j++)
                {
                    float f = fade[j];
                    Color32 c = full, d = dark;
                    if (speeds != null)
                    {
                        float cr, cg, cb;
                        ForestOverlay.Data.SpeedRamp.Colour(ForestOverlay.Data.SpeedRamp.Bucket(_path.Values[j], SpeedMin, SpeedMax), out cr, out cg, out cb);
                        c = new Color32((byte)(cr * 255f), (byte)(cg * 255f), (byte)(cb * 255f), full.a);
                    }
                    if (f < 1f)
                    {
                        c.a = (byte)(Mathf.Clamp01(lineA * f) * 255f);
                        d.a = (byte)(Mathf.Clamp01(darkA * f) * 255f);
                    }
                    _ribbon.Row(p[j].x, p[j].y, p[j].z, s[j].x, s[j].y, s[j].z, c, d, j == first);
                }
            }
        }

        /// The ghost's marker as line pairs: a post, a cross at its foot and
        /// one at its top.
        private void MarkerLines(Vector3 p, float halfWidth, float height)
        {
            Vector3 top = new Vector3(p.x, p.y + height, p.z);
            _marker[0] = p; _marker[1] = top;
            _marker[2] = new Vector3(p.x - halfWidth, p.y, p.z); _marker[3] = new Vector3(p.x + halfWidth, p.y, p.z);
            _marker[4] = new Vector3(p.x, p.y, p.z - halfWidth); _marker[5] = new Vector3(p.x, p.y, p.z + halfWidth);
            _marker[6] = new Vector3(top.x - halfWidth, top.y, top.z); _marker[7] = new Vector3(top.x + halfWidth, top.y, top.z);
            _marker[8] = new Vector3(top.x, top.y, top.z - halfWidth); _marker[9] = new Vector3(top.x, top.y, top.z + halfWidth);
        }

        private void OnDestroy()
        {
            try
            {
                if (_material != null) UnityEngine.Object.Destroy(_material);
                _ribbon.Destroy();
            }
            catch (Exception ex) { Lifecycle.Fail("RunLineBehaviour.OnDestroy", ex); }
        }
    }

    /// Is the straight line from the camera to a point blocked by
    /// scenery (T-0370: the run lines' checkpoint labels follow "Behind
    /// things"). One non-allocating line check; solid colliders only
    /// (triggers ignored). The end stops a little short of the point and
    /// the point is lifted, so the ground a dot sits on does not count.
    public static class SightCheck
    {
        private const float Lift = 0.3f, Short = 0.3f;

        public static bool Blocked(Vector3 eye, Vector3 point)
        {
            Vector3 to = point + Vector3.up * Lift;
            Vector3 d = to - eye;
            float len = d.magnitude;
            if (len <= Short + 0.01f) return false;
            Vector3 end = eye + d * ((len - Short) / len);
            return Physics.Linecast(eye, end, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }
    }
}
