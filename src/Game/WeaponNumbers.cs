using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ForestOverlay.Data;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A weapon's damage and speed over Quick loads (T-2511).
    //
    // WHY (IL, tasks/notes/replay-leave-il.md on claude/project-thread-qh9ehc,
    // part A): a load's late step (LoadStep) adds the saved upgrades to what
    // each weapon has (CraftingCog.ApplyWeaponStatsUpgrades) and resets
    // nothing. A Full load builds the weapons new; a Quick load keeps them, so
    // each RESTART with an upgraded axe added its upgrades once more. The
    // counters (ItemsUpgradeCounters) are not cleared either: an upgrade the
    // loaded state lacks stayed.
    //
    // WHAT: right before that step the weapons go back to their numbers
    // without upgrades and their counters are emptied, as after a Full load; the
    // step then adds the saved ones once. The plain numbers are noted per weapon
    // the first time it is seen with no upgrade on; else the game's own base
    // values, when its Awake has set them (0 before). A weapon known neither way
    // is left alone.
    // ------------------------------------------------------------------
    public static class WeaponNumbers
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly string[] Now =
            { "weaponDamage", "weaponSpeed", "smashDamage", "tiredSpeed", "staminaDrain", "soundDetectRange", "weaponRange", "blockStaminaDrain" };
        private static readonly string[] Base =
            { "baseWeaponDamage", "baseWeaponSpeed", "baseSmashDamage", "baseTiredSpeed", "baseStaminaDrain", "baseSoundDetectRange", "baseWeaponRange", null };

        // By instance id, never the object: one would keep a left world (T-2540).
        private static readonly Dictionary<int, float[]> Plain = new Dictionary<int, float[]>();
        private static int _of;   // the inventory they belong to

        private static FieldInfo _views, _held;
        private static FieldInfo[] _now;
        private static PropertyInfo[] _base;
        private static MemberInfo _counters;

        /// The weapons without their upgrades, ready for the load to add the saved ones. The log's note, "" = nothing to undo.
        public static string Clear(object inventory)
        {
            UnityEngine.Object inv = inventory as UnityEngine.Object;
            if (inv == null) return "";
            if (_of != inv.GetInstanceID()) { Plain.Clear(); _of = inv.GetInstanceID(); }

            string missing = Bind(inventory.GetType());
            IDictionary cache = missing == null ? _views.GetValue(inventory) as IDictionary : null;
            IDictionary counters = missing == null ? Counters(inventory) : null;
            if (missing != null || cache == null || counters == null)
                return "weapon upgrades not cleared, each Quick load adds them once more: " + (missing ?? "no counters") + " not found";

            int changed = 0, left = 0;
            foreach (DictionaryEntry e in cache)
            {
                IList views = e.Value as IList;
                if (views == null) continue;
                bool upgraded = Upgraded(counters, e.Key), known = true;
                for (int i = 0; i < views.Count; i++)
                {
                    UnityEngine.Object view = views[i] as UnityEngine.Object;
                    UnityEngine.Object weapon = view != null ? _held.GetValue(view) as UnityEngine.Object : null;
                    if (weapon == null) continue;
                    float[] now = Read(weapon);
                    float[] kept;
                    Plain.TryGetValue(weapon.GetInstanceID(), out kept);
                    float[] to = WeaponBase.Of(kept, upgraded, now, Bases(weapon));
                    if (to == null) { known = false; continue; }
                    if (kept == null) Plain[weapon.GetInstanceID()] = to;
                    if (!upgraded || WeaponBase.Set(now, to) == 0) continue;
                    for (int k = 0; k < _now.Length; k++) _now[k].SetValue(weapon, now[k]);
                    changed++;
                }
                if (!upgraded) continue;
                if (known) counters.Remove(e.Key);
                else left++;
            }
            string note = changed > 0 ? changed + " weapon(s) back to their numbers without upgrades" : "";
            if (left > 0) note += (note.Length > 0 ? ", " : "") + left + " left as they were (their plain numbers are not known)";
            return note;
        }

        private static string Bind(Type inv)
        {
            if (_views == null) _views = inv.GetField("_inventoryItemViewsCache", Any);
            if (_counters == null) _counters = (MemberInfo)inv.GetProperty("ItemsUpgradeCounters", Any) ?? inv.GetField("ItemsUpgradeCounters", Any);
            if (_now == null)
            {
                Type view = GameBridge.FindGameType("TheForest.Items.Inventory.InventoryItemView");
                _held = view != null ? view.GetField("_heldWeaponInfo", Any) : null;
                if (_held == null) return "InventoryItemView._heldWeaponInfo";
                FieldInfo[] now = new FieldInfo[Now.Length];
                PropertyInfo[] bases = new PropertyInfo[Now.Length];
                for (int i = 0; i < Now.Length; i++)
                {
                    now[i] = _held.FieldType.GetField(Now[i], Any);
                    if (now[i] == null || now[i].FieldType != typeof(float)) return "weaponInfo." + Now[i];
                    bases[i] = Base[i] != null ? _held.FieldType.GetProperty(Base[i], Any) : null;
                }
                _base = bases;
                _now = now;
            }
            return _views == null ? "_inventoryItemViewsCache" : _counters == null ? "ItemsUpgradeCounters" : null;
        }

        private static IDictionary Counters(object inventory)
        {
            PropertyInfo p = _counters as PropertyInfo;
            return (p != null ? p.GetValue(inventory, null) : ((FieldInfo)_counters).GetValue(inventory)) as IDictionary;
        }

        // An entry can be there with nothing in it (a weapon taken apart).
        private static bool Upgraded(IDictionary counters, object item)
        {
            if (!counters.Contains(item)) return false;
            IDictionary kinds = counters[item] as IDictionary;
            if (kinds == null) return true;
            foreach (object n in kinds.Values) if (!(n is int) || (int)n != 0) return true;
            return false;
        }

        private static float[] Read(object weapon)
        {
            float[] v = new float[_now.Length];
            for (int i = 0; i < v.Length; i++) v[i] = (float)_now[i].GetValue(weapon);
            return v;
        }

        private static float[] Bases(object weapon)
        {
            float[] v = new float[_base.Length];
            for (int i = 0; i < v.Length; i++)
            {
                object b = _base[i] != null ? _base[i].GetValue(weapon, null) : null;
                v[i] = b is float ? (float)b : WeaponBase.Unknown;
            }
            return v;
        }
    }
}
