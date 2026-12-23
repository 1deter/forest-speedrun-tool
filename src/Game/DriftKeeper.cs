using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Puts rafts and log sleds back where they stood after a Quick load
    // (T-1214).
    //
    // WHY: a Quick load keeps what is still there, and a raft rowed since the
    // capture is. IL (2026-12-22): RaftPush saves nothing; whether the save
    // holds its place is data, not seen live.
    //
    // WHAT: capture writes the place of each raft's body (RaftPush._rb) and of
    // each sled's root (activateSledPush) under the building's own id. A Quick
    // load moves the ones that stand elsewhere, at rest. One the save made
    // anew has the same id. A sled in the runner's hands is Game/RideTools'.
    // ------------------------------------------------------------------
    internal sealed class DriftKeeper
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly ManualLogSource _log;
        private bool _bound;
        private Type _raft, _sled, _uid;
        private FieldInfo _body;
        private PropertyInfo _id;

        public DriftKeeper(ManualLogSource log) { _log = log; }

        private bool Bind()
        {
            if (!_bound)
            {
                _bound = true;
                PartTable.All();
                PartKind raft = PartTable.Named("RaftPush"), sled = PartTable.Named("activateSledPush");
                _raft = raft != null ? raft.Type : null;
                _sled = sled != null ? sled.Type : null;
                _uid = GameBridge.FindGameType("UniqueIdentifier");
                _body = _raft != null ? _raft.GetField("_rb", Inst) : null;
                _id = _uid != null ? _uid.GetProperty("Id", Inst) : null;
                if (_id == null || _body == null) _log.LogWarning("DriftKeeper: RaftPush._rb or UniqueIdentifier.Id not found - rafts are not kept.");
            }
            return _id != null && _body != null;
        }

        // Building id -> what moves.
        private Dictionary<string, Transform> Live()
        {
            Dictionary<string, Transform> live = new Dictionary<string, Transform>();
            UnityEngine.Object[] all = UnityEngine.Object.FindObjectsOfType(_raft);
            for (int i = 0; i < all.Length; i++)
            {
                Component c = all[i] as Component;
                Rigidbody rb = c != null ? _body.GetValue(c) as Rigidbody : null;
                if (rb != null) Add(live, rb.transform);
            }
            all = _sled != null ? UnityEngine.Object.FindObjectsOfType(_sled) : new UnityEngine.Object[0];
            for (int i = 0; i < all.Length; i++)
            {
                Component c = all[i] as Component;
                // Pushed, it hangs under the player.
                if (c != null && c.transform.root.GetComponent(_uid) != null && c.transform.root.tag != "Player") Add(live, c.transform.root);
            }
            return live;
        }

        private void Add(Dictionary<string, Transform> live, Transform at)
        {
            Component uid = at.GetComponentInParent(_uid);
            string id = uid != null ? _id.GetValue(uid, null) as string : null;
            if (!string.IsNullOrEmpty(id)) live[id] = at;
        }

        /// The header value at capture; "" with no raft or sled.
        public string Capture()
        {
            try
            {
                if (!Bind()) return "";
                List<DriftState> all = new List<DriftState>();
                foreach (KeyValuePair<string, Transform> kv in Live())
                {
                    DriftState s = new DriftState();
                    s.Id = kv.Key;
                    s.P = kv.Value.position;
                    Quaternion q = kv.Value.rotation;
                    s.R = new Turn(q.x, q.y, q.z, q.w);
                    all.Add(s);
                }
                return DriftState.Write(all);
            }
            catch (Exception ex) { _log.LogWarning("DriftKeeper: capture failed: " + ex.Message); return ""; }
        }

        /// After a Quick load; the log note ("" when nothing had moved). Costs
        /// nothing for a savestate without a raft or sled.
        public string Restore(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            try
            {
                if (!Bind()) return "";
                List<DriftState> kept = DriftState.Parse(value);
                Dictionary<string, Transform> live = Live();
                int moved = 0, missing = 0;
                for (int i = 0; i < kept.Count; i++)
                {
                    Transform at;
                    if (!live.TryGetValue(kept[i].Id, out at)) { missing++; continue; }
                    Quaternion now = at.rotation, was = new Quaternion(kept[i].R.X, kept[i].R.Y, kept[i].R.Z, kept[i].R.W);
                    if (kept[i].Near(at.position, new Turn(now.x, now.y, now.z, now.w))) continue;
                    at.position = kept[i].P;
                    at.rotation = was;
                    Rigidbody rb = at.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.position = kept[i].P;
                        rb.rotation = was;
                        if (!rb.isKinematic)
                        {
                            rb.velocity = Vector3.zero;
                            rb.angularVelocity = Vector3.zero;
                        }
                    }
                    moved++;
                }
                if (moved == 0 && missing == 0) return "";
                return "rafts and sleds: " + moved + " put back" + (missing > 0 ? ", " + missing + " not here" : "");
            }
            catch (Exception ex) { return "rafts and sleds: restore failed (" + ex.Message + ")"; }
        }
    }
}
