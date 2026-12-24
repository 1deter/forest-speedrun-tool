using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's side of what is stuck on a weapon (T-1189; Data/HeldUpgradeTrack
    // is the recording). From IL (2026-12-22, docs/game-notes.md *How the
    // player looks*): every upgrade (UpgradeViewReceiver.SpawnMirrored) is a
    // plain copy of its prefab under a holder on the held model, and that
    // holder has no other children. So the holder's children are the whole
    // picture: they are read, not the lists behind them.
    // ------------------------------------------------------------------
    public static class HeldUpgrades
    {
        private static readonly Type Coop = GameBridge.FindGameType("CoopWeaponUpgrades");

        /// What is missing after a game update, for one log line ("" = all there).
        public static string Missing()
        {
            string m = "";
            if (Coop == null || Coop.GetField("_mirror", HeldFx.Any) == null) m += " CoopWeaponUpgrades._mirror";
            if (HeldFx.Field<IList>(HeldFx.Local("Inventory"), "_upgradeViewReceivers") == null) m += " PlayerInventory._upgradeViewReceivers";
            return m;
        }

        /// The holders on a live held model; empty for one that takes no upgrades.
        public static List<Transform> HoldersOf(GameObject model)
        {
            List<Transform> found = new List<Transform>();
            Component[] coop = Coop == null ? null : model.GetComponentsInChildren(Coop, true);
            for (int i = 0; coop != null && i < coop.Length; i++) Put(found, HeldFx.Field<Transform>(coop[i], "_mirror"), model.transform);
            IList receivers = HeldFx.Field<IList>(HeldFx.Local("Inventory"), "_upgradeViewReceivers");
            for (int i = 0; receivers != null && i < receivers.Count; i++)
                Put(found, HeldFx.Field<Transform>(receivers[i], "_mirrorHeld"), model.transform);
            return found;
        }

        private static void Put(List<Transform> into, Transform holder, Transform model)
        {
            if (holder != null && holder != model && holder.IsChildOf(model) && !into.Contains(holder)) into.Add(holder);
        }

        /// `t` is an upgrade, or a part of one.
        public static bool IsUpgrade(Transform t, List<Transform> holders)
        {
            for (int i = 0; i < holders.Count; i++) if (t != holders[i] && t.IsChildOf(holders[i])) return true;
            return false;
        }

        /// A prefab's or its copy's name, as it stands in a line.
        public static string NameOf(Transform t)
        {
            string name = t.name;
            const string clone = "(Clone)";
            while (name.EndsWith(clone, StringComparison.Ordinal)) name = name.Substring(0, name.Length - clone.Length);
            return name.Trim().Replace('|', ' ');
        }

        /// Name -> prefab, of everything the game can stick on a weapon
        /// (UpgradeCog.SupportedItemsCache, full from the inventory's Awake on).
        public static Dictionary<string, Transform> Prefabs()
        {
            Dictionary<string, Transform> found = new Dictionary<string, Transform>();
            object cog = HeldFx.Field<object>(HeldFx.Field<object>(HeldFx.Local("Inventory"), "_craftingCog"), "_upgradeCog");
            PropertyInfo p = cog == null ? null : cog.GetType().GetProperty("SupportedItemsCache", HeldFx.Any);
            IDictionary cache = p == null ? null : p.GetValue(cog, null) as IDictionary;
            if (cache == null) return found;
            foreach (object item in cache.Values)
            {
                Transform prefab = HeldFx.Field<Transform>(item, "_prefab");
                if (prefab != null && !found.ContainsKey(NameOf(prefab))) found[NameOf(prefab)] = prefab;
            }
            return found;
        }
    }

    /// Reads the held weapons' upgrades on the recorder's 30 Hz tick: a count
    /// and two references per holder, and the pieces themselves only when those
    /// differ. The game only adds pieces at the end or takes all of them off.
    public sealed class HeldUpgradesReader
    {
        private sealed class Holder
        {
            public string Key;
            public Transform At;
            public int Count = -1;
            public Transform First, Last;
            public UpgradePiece[] Pieces;
        }

        private readonly ManualLogSource _log;
        private readonly HeldUpgradeSample _sample = new HeldUpgradeSample();
        private readonly Dictionary<int, GameObject> _models = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, List<Holder>> _holders = new Dictionary<int, List<Holder>>();
        private Transform _body;
        private bool _failed, _told;

        public HeldUpgradesReader(ManualLogSource log) { _log = log; }

        /// Null when it cannot be read. `body` is player_BASE.
        public HeldUpgradeSample Read(Transform body, int[] held, int count)
        {
            if (_failed && body == _body) return null;   // tried again with the next player (a load)
            try
            {
                if (body != _body) Bind(body);
                _sample.Clear();
                for (int i = 0; i < count; i++)
                {
                    List<Holder> holders = held[i] >= 0 ? HoldersOf(held[i]) : null;
                    for (int k = 0; holders != null && k < holders.Count; k++)
                    {
                        if (holders[k].At == null) continue;
                        Look(holders[k]);
                        _sample.Add(holders[k].Key, holders[k].Pieces);
                    }
                }
                return _sample;
            }
            catch (Exception ex)
            {
                _failed = true;
                _body = body;
                _log.LogWarning("Weapon upgrades: not recorded until the next load (" + ex.GetType().Name + " " + ex.Message + ").");
                return null;
            }
        }

        private void Bind(Transform body)
        {
            _body = body;
            _failed = false;
            _holders.Clear();
            HeldFx.LiveModels(_models);
            if (_told) return;
            _told = true;
            string missing = HeldUpgrades.Missing();
            if (missing.Length > 0) _log.LogWarning("Weapon upgrades: not found, so they may not be recorded:" + missing + ".");
        }

        /// Lists an item's parts before it is held; Forget: again when it next is.
        public void List(Transform body, int id) { if (body == _body && !_failed) HoldersOf(id); }
        public void Forget(int id) { _holders.Remove(id); }

        private List<Holder> HoldersOf(int id)
        {
            List<Holder> holders;
            if (_holders.TryGetValue(id, out holders)) return holders;
            GameObject model;
            _models.TryGetValue(id, out model);
            if (model != null)
            {
                holders = new List<Holder>();
                List<Transform> found = HeldUpgrades.HoldersOf(model);
                for (int i = 0; i < found.Count; i++)
                {
                    Holder h = new Holder();
                    h.At = found[i];
                    h.Key = id.ToString(CultureInfo.InvariantCulture) + "/" + BodyLook.Path(model.transform, found[i]);
                    holders.Add(h);
                }
            }
            _holders[id] = holders;
            return holders;
        }

        private static void Look(Holder h)
        {
            int n = h.At.childCount;
            Transform first = n > 0 ? h.At.GetChild(0) : null, last = n > 0 ? h.At.GetChild(n - 1) : null;
            if (n == h.Count && ReferenceEquals(first, h.First) && ReferenceEquals(last, h.Last)) return;
            h.Count = n; h.First = first; h.Last = last;
            h.Pieces = new UpgradePiece[n];
            for (int i = 0; i < n; i++)
            {
                Transform t = h.At.GetChild(i);
                Vector3 p = t.localPosition, s = t.localScale;
                Quaternion r = t.localRotation;
                h.Pieces[i] = new UpgradePiece(HeldUpgrades.NameOf(t), new[] { p.x, p.y, p.z, r.x, r.y, r.z, r.w, s.x, s.y, s.z });
            }
        }
    }
}
