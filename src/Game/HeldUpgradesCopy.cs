using System;
using System.Collections.Generic;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Sticks on the copy's weapons (Game/ArmsReplica) what the runner had on
    // theirs (Data/HeldUpgradeTrack, T-1189). The copy is made of the WATCHER's
    // weapon with the watcher's upgrades: those are switched off while a run
    // that names the weapon shows, and come back after. A run without the
    // recording leaves them.
    // ------------------------------------------------------------------
    public sealed class HeldUpgradesCopy
    {
        private readonly ManualLogSource _log;
        private readonly FigureLook _look;
        private HeldUpgradeTrack _track;
        private readonly List<GameObject> _pieces = new List<GameObject>();   // one per entry; null = none
        private readonly List<GameObject> _watchers = new List<GameObject>(); // switched off here
        private int _came = -1;

        public HeldUpgradesCopy(FigureLook look, ManualLogSource log) { _look = look; _log = log; }

        /// The run whose upgrades show from here on; null = the watcher's own.
        /// Makes every piece: a hitch, so not mid-replay.
        public void Use(HeldUpgradeTrack track, Dictionary<int, GameObject> held)
        {
            if (ReferenceEquals(_track, track)) return;
            Clear();
            _track = track;
            if (track == null || track.Entries.Count == 0) return;
            try { SetUp(track, held); }
            catch (Exception ex)
            {
                Clear();
                _track = track;
                if (_log != null) _log.LogWarning("Weapon upgrades: the copy keeps the watcher's (" + ex.GetType().Name + " " + ex.Message + ").");
            }
        }

        private void SetUp(HeldUpgradeTrack track, Dictionary<int, GameObject> held)
        {
            Dictionary<string, Transform> places = new Dictionary<string, Transform>();
            string lost = null;
            for (int i = 0; i < track.Holders.Count; i++)
            {
                int id;
                string path;
                GameObject model;
                if (!HeldFxTrack.Split(track.Holders[i], out id, out path)) continue;
                Transform at = held.TryGetValue(id, out model) && model != null ? BodyLook.Find(model.transform, path) : null;
                if (at == null) { if (lost == null) lost = track.Holders[i]; continue; }
                places[track.Holders[i]] = at;
                for (int c = 0; c < at.childCount; c++)
                {
                    GameObject own = at.GetChild(c).gameObject;
                    if (!own.activeSelf) continue;
                    own.SetActive(false);
                    _watchers.Add(own);
                }
            }

            int made = 0;
            string unknown = null;
            GameObject shelf = new GameObject("ForestOverlay_Upgrades");
            shelf.SetActive(false);   // nothing on it wakes
            try
            {
                Dictionary<string, Transform> prefabs = HeldUpgrades.Prefabs();
                Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
                for (int i = 0; i < track.Entries.Count; i++)
                {
                    HeldUpgradeTrack.Entry e = track.Entries[i];
                    Transform at;
                    GameObject piece = null;
                    if (e.Piece != null && places.TryGetValue(e.Holder, out at))
                    {
                        GameObject model;
                        if (!models.TryGetValue(e.Piece.Name, out model)) models[e.Piece.Name] = model = Model(e.Piece.Name, prefabs, shelf.transform);
                        if (model == null) unknown = unknown ?? e.Piece.Name;
                        else { piece = Put(model, at, e.Piece.Pose); made++; }
                    }
                    _pieces.Add(piece);
                }
            }
            finally { UnityEngine.Object.Destroy(shelf); }
            _came = -1;
            if (_log != null)
                _log.LogInfo("Weapon upgrades: " + made + " pieces on " + places.Count + " weapon parts" +
                             (lost != null ? ", a weapon part not on the copy (" + lost + ")" : "") +
                             (unknown != null ? ", a kind not found (" + unknown + ")" : "") + ".");
        }

        /// The prefab without its scripts and colliders; null = there is none.
        private static GameObject Model(string name, Dictionary<string, Transform> prefabs, Transform shelf)
        {
            Transform prefab;
            if (!prefabs.TryGetValue(name, out prefab)) return null;
            GameObject model = UnityEngine.Object.Instantiate(prefab.gameObject, shelf) as GameObject;
            // The full-detail level only: its LODGroup goes with the strip.
            foreach (Renderer far in BuildingPieceReader.FarLevels(model)) far.enabled = false;
            ArmsReplica.Strip(model);
            return ArmsReplica.Remaining(model) > 0 ? null : model;
        }

        private GameObject Put(GameObject model, Transform at, float[] pose)
        {
            GameObject piece = UnityEngine.Object.Instantiate(model, at) as GameObject;
            piece.SetActive(false);
            Transform t = piece.transform;
            t.localPosition = new Vector3(pose[0], pose[1], pose[2]);
            t.localRotation = new Quaternion(pose[3], pose[4], pose[5], pose[6]);
            t.localScale = new Vector3(pose[7], pose[8], pose[9]);
            _look.Add(piece);
            return piece;
        }

        /// Every frame; does nothing until a piece comes or goes.
        public void Show(float t)
        {
            if (_pieces.Count == 0) return;
            int came = _track.CountAt(t);
            if (came == _came) return;
            _came = came;
            for (int i = 0; i < _pieces.Count; i++)
            {
                if (_pieces[i] == null) continue;
                bool on = _track.Entries[i].OnAt(t);
                if (_pieces[i].activeSelf != on) _pieces[i].SetActive(on);
            }
        }

        private void Clear()
        {
            for (int i = 0; i < _pieces.Count; i++) if (_pieces[i] != null) UnityEngine.Object.DestroyImmediate(_pieces[i]);
            if (_pieces.Count > 0) _look.Prune();
            for (int i = 0; i < _watchers.Count; i++) if (_watchers[i] != null) _watchers[i].SetActive(true);
            _pieces.Clear();
            _watchers.Clear();
            _track = null;
            _came = -1;
        }

        /// The copy goes, and its pieces with it.
        public void Destroy()
        {
            _pieces.Clear();
            _watchers.Clear();
            _track = null;
        }
    }
}
