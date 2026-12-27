using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The loose stones and sticks of the run (Data/LooseSet, T-2612): drawn
    // where the run had them, by copies that are nothing but a mesh.
    //
    // The watcher's own near the runner are not drawn meanwhile: only their
    // mesh is taken from them, as from a building (Game/SceneStage), so
    // whatever the game does with their objects goes on. A set of meshes
    // taken is kept and put back as the runner goes on, or as it ends.
    // ------------------------------------------------------------------
    public sealed class LooseStage
    {
        // Further off nothing was recorded: there the game's own stay.
        private const float HideWithin = LooseWatch.Reach + 5f;
        private const int WalkAFrame = 100, ItemsAFrame = 150;

        private readonly Dictionary<MeshFilter, Mesh> _was = new Dictionary<MeshFilter, Mesh>();
        private readonly List<int> _came = new List<int>(), _went = new List<int>();
        private readonly Dictionary<int, MeshRenderer> _shown = new Dictionary<int, MeshRenderer>();
        private readonly Stack<MeshRenderer> _spare = new Stack<MeshRenderer>();
        private LooseSet _set;
        private LoosePlay _play;
        private SceneSet _scene;
        private Mesh[] _meshes;
        private Material[][] _worn;
        private GameObject _holder;
        private int _at;
        private bool _begun;

        /// `meshes`, `worn`: of the run's lists as they are in this game; null for one it has not.
        public void Set(SceneSet scene, Mesh[] meshes, Material[][] worn)
        {
            Clear();
            if (scene.Loose.Empty) return;
            _scene = scene;
            _set = scene.Loose;
            _meshes = meshes;
            _worn = worn;
            _play = new LoosePlay(_set);
            _holder = new GameObject("ForestOverlay_Loose");
            LooseWatch.LookAll();
        }

        /// `runner`: where the runner is at t.
        public void Show(float t, Vector3 runner)
        {
            if (_set == null) return;
            _play.At(t, _came, _went);
            for (int i = 0; i < _went.Count; i++)
            {
                MeshRenderer r;
                if (!_shown.TryGetValue(_went[i], out r)) continue;
                _shown.Remove(_went[i]);
                r.enabled = false;
                _spare.Push(r);
            }
            for (int i = 0; i < _came.Count; i++) Put(_came[i]);
            HideOwn(runner);
        }

        private void Put(int id)
        {
            LooseThing n = _set.Things[id];
            if (_meshes[n.Mesh] == null || _worn[n.Look] == null) return;
            MeshRenderer r = _spare.Count > 0 ? _spare.Pop() : null;
            if (r == null)
            {
                GameObject g = new GameObject("stone");
                g.transform.SetParent(_holder.transform, false);
                g.AddComponent<MeshFilter>();
                r = g.AddComponent<MeshRenderer>();
            }
            SceneLook l = _scene.Looks[n.Look];
            r.GetComponent<MeshFilter>().sharedMesh = _meshes[n.Mesh];
            r.sharedMaterials = _worn[n.Look];
            r.gameObject.layer = l.Layer;
            r.shadowCastingMode = (UnityEngine.Rendering.ShadowCastingMode)l.Shadow;
            r.receiveShadows = l.Receives;
            r.transform.position = n.P;
            r.transform.rotation = new Quaternion(n.R.X, n.R.Y, n.R.Z, n.R.W);
            r.transform.localScale = n.S;
            r.enabled = true;
            _shown[id] = r;
        }

        private void HideOwn(Vector3 runner)
        {
            LooseWatch.Look(WalkAFrame, int.MaxValue);
            List<LooseWatch.Item> all = LooseWatch.Items;
            for (int n = _begun ? System.Math.Min(ItemsAFrame, all.Count) : all.Count; n > 0 && all.Count > 0; n--)
            {
                if (_at >= all.Count) _at = 0;
                LooseWatch.Item one = all[_at];
                if (one.Go == null) { LooseWatch.Drop(_at); continue; }
                _at++;
                _begun = true;
                bool hide = one.Go.activeInHierarchy && (one.At.position - runner).sqrMagnitude <= HideWithin * HideWithin;
                for (int i = 0; i < one.F.Length; i++)
                {
                    MeshFilter f = one.F[i];
                    if (f == null) continue;
                    Mesh was;
                    if (hide)
                    {
                        if ((was = f.sharedMesh) == null) continue;
                        _was[f] = was;
                        f.sharedMesh = null;
                    }
                    else if (_was.TryGetValue(f, out was))
                    {
                        if (f.sharedMesh == null) f.sharedMesh = was;
                        _was.Remove(f);
                    }
                }
            }
        }

        /// For the game's way-finding (Game/NavGather), within one call of it.
        public void MeshesOn(bool on)
        {
            foreach (KeyValuePair<MeshFilter, Mesh> one in _was) MeshOn(one.Key, one.Value, on);
        }

        internal static void MeshOn(MeshFilter of, Mesh own, bool on)
        {
            if (of == null) return;
            if (on) { if (of.sharedMesh == null) of.sharedMesh = own; }
            else if (ReferenceEquals(of.sharedMesh, own)) of.sharedMesh = null;
        }

        /// The watcher's own are drawn again, every copy is gone.
        public void Clear()
        {
            foreach (KeyValuePair<MeshFilter, Mesh> one in _was) if (one.Key != null && one.Key.sharedMesh == null) one.Key.sharedMesh = one.Value;
            _was.Clear();
            _shown.Clear();
            _spare.Clear();
            if (_holder != null) Object.Destroy(_holder);
            _holder = null;
            _set = null;
            _scene = null;
            _play = null;
            _meshes = null;
            _worn = null;
            _at = 0;
            _begun = false;
        }
    }
}
