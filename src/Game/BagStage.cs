using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's own inventory screen as the runner had it, in FIRST PERSON
    // of their replay (T-1291; Data/BagTrack): a copy of its models with
    // nothing on them but pictures and lights, dressed part by part as the
    // run says, before a camera of its own, with the runner's cursor over it
    // (Game/CursorStage).
    //
    // NEVER THE GAME'S OWN: that one holds the watcher's items, and its
    // scripts craft, eat and equip from real key presses and write to the HUD
    // (IL, tasks/notes/pc-2026-12-22-il/real-inventory.md). The copy is made
    // under a switched-off object and is bare before it is first switched
    // on; one that keeps a script is thrown away. The watcher's view, time
    // and controls stay as they are.
    //
    // WHERE: the very place of the real one, which is switched off while the
    // watcher has it closed, so the light falls on it the same way.
    //
    // THE CAMERA is a copy of the inventory's with its picture effects, the
    // scripts that take part in drawing (OnRenderImage), and no other.
    //
    // THE CARDS with an item's name and numbers: Game/UiStage.
    //
    // THE GAME'S MARKS IN THE WORLD (the watcher's shelter) are old-style
    // screen pictures the HUD's camera draws, over the copy too. With the real
    // inventory open they are gone, so the layer that draws them is off
    // while the copy shows. The marks themselves are the game's: it switches
    // them on again in every frame (seen on the PC).
    // ------------------------------------------------------------------
    public sealed class BagStage
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private sealed class Shown
        {
            public BagPart Part;
            public Renderer R;
            public Transform At;
            public string Mats;          // on it now
            public Vector3 P, S;         // where it belongs, from the copy's root
            public Quaternion Q;
            public bool Moved;           // it is not where it belongs
        }

        private readonly CursorStage _cursor = new CursorStage();
        private readonly UiStage _cards = new UiStage();
        private readonly List<Shown> _parts = new List<Shown>();
        private readonly Dictionary<string, Material[]> _dress = new Dictionary<string, Material[]>();
        private ManualLogSource _log;
        private GameObject _root, _bag;
        private Material[] _mats;
        private BagTrack _set;
        private MenuTrack _menus;
        private Behaviour _marks;    // of the HUD's camera; held off by us
        private bool _hidden;        // they were to be, whether there were any or not

        public void Set(BagTrack set, MenuTrack menus, UiTrack cards, ManualLogSource log)
        {
            Clear();
            if (set == null || set.Empty || menus == null) return;
            _log = log;
            object inventory = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Inventory");
            GameObject bag = BagTree.Bag(inventory);
            Camera eyes = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "InventoryCam") as Camera;
            if (bag == null || eyes == null)
            {
                log.LogWarning("Replay inventory: not shown, not found in the game: " + (bag == null ? "its models " : "") + (eyes == null ? "its camera" : "") + ".");
                return;
            }
            float began = Time.realtimeSinceStartup;
            _root = new GameObject("ForestOverlay_Inventory");
            _root.SetActive(false);
            string why = Copy(bag) ?? Eyes(bag, eyes);
            if (why != null)
            {
                log.LogWarning("Replay inventory: not shown, " + why + ".");
                Clear();
                return;
            }
            Materials(set);
            int missing = Parts(set);
            string none = null;
            if (menus.Of(MenuTrack.Cursor).Count > 0)
                try { none = _cursor.Set("GuiCamC", 1f, cards); }
                catch (Exception e) { _cursor.Clear(); none = e.GetType().Name + ": " + e.Message; }
            if (none != null) log.LogWarning("Replay inventory: the runner's cursor is not shown, " + none + ".");
            try { _cards.Set(cards, false, log); }
            catch (Exception e) { _cards.Clear(); log.LogWarning("Replay cards: not shown, " + e.GetType().Name + ": " + e.Message); }
            _set = set;
            _menus = menus;
            // On and off once: what wakes with it does so now, before the replay's clock runs, not as the bag opens.
            _root.SetActive(true);
            _root.SetActive(false);
            log.LogInfo("Replay inventory: copy made in " + ((Time.realtimeSinceStartup - began) * 1000f).ToString("F0") + " ms, " + _parts.Count + " of " + set.Parts.Count +
                        " recorded part(s)" + (missing > 0 ? ", " + missing + " the game has no model for here" : "") + ", " + set.Count + " change(s).");
        }

        /// The models, bare. Null, or why there are none.
        private string Copy(GameObject bag)
        {
            _bag = (GameObject)UnityEngine.Object.Instantiate(bag, _root.transform);
            _bag.name = "ForestOverlay_InventoryCopy";
            Vector3 p = bag.transform.position;
            p.y = 300f;   // PlayerInventory.Open puts it there (IL); until then it lies elsewhere
            _bag.transform.position = p;
            _bag.transform.rotation = bag.transform.rotation;
            _bag.transform.localScale = bag.transform.lossyScale;

            List<Renderer> parts = new List<Renderer>();
            List<uint> paths = new List<uint>();
            BagTree.Walk(_bag.transform, parts, paths);   // counted before anything goes
            Light[] lights = _bag.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < lights.Length; i++)
                for (Transform t = lights[i].transform; t != null && t != _bag.transform; t = t.parent)
                    if (!t.gameObject.activeSelf) lights[i].enabled = false;   // it hangs on something the watcher has not
            ArmsReplica.Strip(_bag);
            int left = ArmsReplica.Remaining(_bag);
            if (left > 0) return left + " component(s) of the copy could not be removed";
            Animator[] anims = _bag.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < anims.Length; i++) UnityEngine.Object.DestroyImmediate(anims[i]);
            ParticleSystem[] puffs = _bag.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < puffs.Length; i++) puffs[i].gameObject.SetActive(false);

            _own = new Dictionary<uint, Renderer>();
            _meshes = new Dictionary<string, Mesh>();
            for (int i = 0; i < parts.Count; i++)
            {
                Renderer r = parts[i];
                if (r == null) continue;
                r.enabled = false;
                if (paths[i] != 0u) _own[paths[i]] = r;
                Mesh m = BagTree.MeshOf(r);
                if (m != null) _meshes[BagTree.MeshName(m)] = m;
                _layer = r.gameObject.layer;
                // Every object on, so that the parts alone say what shows.
                for (Transform t = r.transform; t != null && t != _bag.transform; t = t.parent) if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            }
            _bag.SetActive(true);
            return null;
        }

        private Dictionary<uint, Renderer> _own;
        private Dictionary<string, Mesh> _meshes;
        private bool _allMeshes;
        private int _layer;

        /// The inventory's camera with its picture effects and nothing else.
        private string Eyes(GameObject bag, Camera eyes)
        {
            GameObject go = (GameObject)UnityEngine.Object.Instantiate(eyes.gameObject, _root.transform);
            go.name = "ForestOverlay_InventoryCamera";
            go.tag = "Untagged";
            for (int i = go.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(go.transform.GetChild(i).gameObject);
            string kept = "";
            for (int pass = 0; pass < 4; pass++)
            {
                Component[] all = go.GetComponents<Component>();
                kept = "";
                for (int i = all.Length - 1; i >= 0; i--)
                {
                    if (all[i] == null || all[i] is Transform || all[i] is Camera) continue;
                    if (all[i] is MonoBehaviour && Draws(all[i].GetType())) { kept += " " + all[i].GetType().Name; continue; }
                    UnityEngine.Object.DestroyImmediate(all[i]);
                }
            }
            Component[] rest = go.GetComponents<Component>();
            for (int i = 0; i < rest.Length; i++)
                if (rest[i] is MonoBehaviour && !Draws(rest[i].GetType())) return "its camera keeps the script " + rest[i].GetType().Name;
            Camera cam = go.GetComponent<Camera>();
            if (cam == null) return "its camera did not copy";
            // Under the inventory it moves with it (it is not at its height until it was opened).
            go.transform.position = eyes.transform.IsChildOf(bag.transform)
                ? _bag.transform.TransformPoint(bag.transform.InverseTransformPoint(eyes.transform.position))
                : eyes.transform.position;
            go.transform.rotation = eyes.transform.rotation;
            cam.targetTexture = null;
            cam.enabled = true;   // with its object
            go.SetActive(true);
            _log.LogInfo("Replay inventory: camera copied, field of view " + cam.fieldOfView.ToString("F0") + ", depth " + cam.depth.ToString("F0") + ", effects:" + (kept.Length > 0 ? kept : " none") + ".");
            return null;
        }

        private static bool Draws(Type script)
        {
            for (Type t = script; t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                if (t.GetMethod("OnRenderImage", Inst | BindingFlags.DeclaredOnly) != null) return true;
            return false;
        }

        // The run's names as this game's materials; one it has not got stays null.
        private void Materials(BagTrack set)
        {
            _mats = new Material[set.Names.Count];
            string missing = "";
            int n = 0;
            for (int i = 0; i < _mats.Length; i++)
            {
                _mats[i] = ActorReplica.MaterialNamed(set.Names[i]);
                if (_mats[i] != null || set.Names[i].Length == 0) continue;
                if (n++ < 5) missing += (missing.Length > 0 ? ", " : "") + set.Names[i];
            }
            if (n > 0) _log.LogWarning("Replay inventory: " + n + " material(s) of the run are not loaded here (" + missing + "); those parts show in their own.");
        }

        // One of the copy's own where the run's part hangs, else a new one with its mesh.
        private int Parts(BagTrack set)
        {
            int missing = 0;
            for (int i = 0; i < set.Parts.Count; i++)
            {
                BagPart p = set.Parts[i];
                Shown s = new Shown();
                s.Part = p;
                Renderer r;
                if (p.Path != 0u && _own.TryGetValue(p.Path, out r) && r != null && BagTree.MeshName(BagTree.MeshOf(r)) == p.Mesh)
                {
                    s.R = r;
                    s.At = BagTree.Carrier(r);
                    s.P = _bag.transform.InverseTransformPoint(s.At.position);
                    s.Q = Quaternion.Inverse(_bag.transform.rotation) * s.At.rotation;
                    s.S = s.At.localScale;
                }
                else
                {
                    Mesh m = p.Poses.Count > 0 ? MeshNamed(p.Mesh) : null;   // with no place it can't be put anywhere
                    if (m == null) { missing++; continue; }
                    GameObject g = new GameObject("ForestOverlay_InventoryPart");
                    g.transform.SetParent(_bag.transform, false);
                    g.layer = _layer;
                    g.AddComponent<MeshFilter>().sharedMesh = m;
                    s.R = g.AddComponent<MeshRenderer>();
                    s.R.enabled = false;
                    s.At = g.transform;
                }
                s.Mats = "";
                _parts.Add(s);
            }
            return missing;
        }

        private Mesh MeshNamed(string name)
        {
            Mesh m;
            if (name.Length == 0) return null;
            if (_meshes.TryGetValue(name, out m)) return m;
            if (_allMeshes) return null;
            // A feather, a tooth: on no model of the watcher's. Once a replay: it walks every loaded mesh.
            _allMeshes = true;
            UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(typeof(Mesh));
            for (int i = 0; i < all.Length; i++)
            {
                m = all[i] as Mesh;
                string own = BagTree.MeshName(m);
                if (own.Length > 0 && !_meshes.ContainsKey(own)) _meshes[own] = m;
            }
            return _meshes.TryGetValue(name, out m) ? m : null;
        }

        /// The inventory at t; `shown` false = another view than first person.
        public void Show(float t, bool shown)
        {
            if (_set == null || _root == null) return;
            bool open = shown && _menus.ValueAt(MenuTrack.View, t) == "Inventory";
            if (open)
                for (int i = 0; i < _parts.Count; i++) Draw(_parts[i], t);
            if (_root.activeSelf != open) _root.SetActive(open);
            HideMarks(open);
            _cursor.Show(_menus, t, open);
            try { _cards.Show(t, open, null); }
            catch (Exception e) { _cards.Clear(); e = e.InnerException ?? e; _log.LogWarning("Replay cards: off, a frame failed: " + e.GetType().Name + ": " + e.Message); }
        }

        private void HideMarks(bool hide)
        {
            if (hide == _hidden) return;
            _hidden = hide;
            if (!hide)
            {
                if (_marks != null) _marks.enabled = true;
                _marks = null;
                return;
            }
            Camera hud = UiWatch.HudCamera();
            Behaviour marks = hud != null ? hud.GetComponent("GUILayer") as Behaviour : null;
            if (marks == null) _log.LogWarning("Replay inventory: the watcher's shelter marks may show over it, the HUD's camera has no layer for them.");
            if (marks == null || !marks.enabled) return;
            marks.enabled = false;
            _marks = marks;
        }

        private void Draw(Shown s, float t)
        {
            if (s.R == null) return;
            string mats = s.Part.MatsAt(t);
            if (!ReferenceEquals(mats, s.Mats))
            {
                s.Mats = mats;
                bool on = mats.Length > 0;
                if (s.R.enabled != on) s.R.enabled = on;
                if (on) Dress(s.R, mats);
            }
            if (mats.Length == 0 || s.Part.Poses.Count == 0) return;
            BagPart.Pose at;
            if (s.Part.PoseAt(t, out at))
            {
                s.At.position = _bag.transform.TransformPoint(at.P);
                s.At.rotation = _bag.transform.rotation * new Quaternion(at.R.X, at.R.Y, at.R.Z, at.R.W);
                Vector3 up = s.At.parent != null ? s.At.parent.lossyScale : Vector3.one;
                s.At.localScale = new Vector3(Part(at.S.x, up.x), Part(at.S.y, up.y), Part(at.S.z, up.z));
                s.Moved = true;
            }
            else if (s.Moved)
            {
                // A jump back to before it moved.
                s.At.position = _bag.transform.TransformPoint(s.P);
                s.At.rotation = _bag.transform.rotation * s.Q;
                s.At.localScale = s.S;
                s.Moved = false;
            }
        }

        private static float Part(float whole, float parent) { return Mathf.Abs(parent) > 1e-5f ? whole / parent : whole; }

        private void Dress(Renderer r, string mats)
        {
            Material[] all;
            if (!_dress.TryGetValue(mats, out all))
            {
                int[] n = BagTrack.Mats(mats);
                all = new Material[n.Length];
                for (int i = 0; i < n.Length; i++) all[i] = n[i] >= 0 && n[i] < _mats.Length ? _mats[n[i]] : null;
                _dress[mats] = all;
            }
            bool whole = true;
            for (int i = 0; i < all.Length; i++) if (all[i] == null) whole = false;
            if (whole) r.sharedMaterials = all;   // else in its own
        }

        public void Clear()
        {
            HideMarks(false);
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = _bag = null;
            _cursor.Clear();
            _cards.Clear();
            _parts.Clear();
            _dress.Clear();
            _own = null;
            _meshes = null;
            _allMeshes = false;
            _mats = null;
            _set = null;
            _menus = null;
        }
    }
}
