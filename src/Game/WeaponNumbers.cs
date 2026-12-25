using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;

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
    // before the game adds its first upgrade (a prefix that only reads: crafting
    // and the load go through the same method). The game's own base values can't
    // serve: its Awake takes them when a weapon is first held, upgraded or not,
    // one number has none, and taking a weapon apart goes by them. They are the
    // last resort when that method was not found; a weapon known neither way is
    // left alone.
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

        public static void Install(ManualLogSource log, Harmony harmony)
        {
            _log = log;
            try
            {
                Type inv = GameBridge.FindGameType("TheForest.Items.Inventory.PlayerInventory");
                FieldInfo cog = inv != null ? inv.GetField("_craftingCog", Any) : null;
                MethodInfo[] all = cog != null ? cog.FieldType.GetMethods(Any | BindingFlags.Static) : new MethodInfo[0];
                MethodInfo add = null;
                for (int i = 0; i < all.Length; i++)
                {
                    ParameterInfo[] p = all[i].GetParameters();
                    if (all[i].Name == "ApplyWeaponStatsUpgrades" && p.Length > 0 && p[0].ParameterType == typeof(int)) add = all[i];
                }
                if (add == null) { _log.LogWarning("LoadStep: CraftingCog.ApplyWeaponStatsUpgrades not found - a weapon upgraded in a new game goes by the game's base values."); return; }
                harmony.Patch(add, prefix: new HarmonyMethod(typeof(WeaponNumbers).GetMethod("BeforeUpgrade", BindingFlags.Static | BindingFlags.NonPublic)));
            }
            catch (Exception ex) { _log.LogWarning("LoadStep: the weapons' plain numbers: " + ex.Message); }
        }

        private static ManualLogSource _log;

        // The game is about to add an upgrade to this weapon (its counter is written after). Never throws into the game.
        private static void BeforeUpgrade(int __0)
        {
            try
            {
                object inventory = HeldFx.Local("Inventory");
                if (!Ours(inventory) || Bind(inventory.GetType()) != null) return;
                IDictionary cache = _views.GetValue(inventory) as IDictionary, counters = Counters(inventory);
                if (cache == null || counters == null || !cache.Contains(__0) || Upgraded(counters, __0)) return;
                IList views = cache[__0] as IList;
                for (int i = 0; views != null && i < views.Count; i++)
                {
                    UnityEngine.Object weapon = WeaponOf(views[i]);
                    if (weapon != null && !Plain.ContainsKey(weapon.GetInstanceID())) Plain[weapon.GetInstanceID()] = Read(weapon);
                }
            }
            catch (Exception ex)
            {
                if (_said) return;
                _said = true;
                _log.LogWarning("LoadStep: a weapon's plain numbers not read before its upgrade: " + (ex.InnerException ?? ex).Message);
            }
        }

        private static bool _said;

        private static bool Ours(object inventory)
        {
            UnityEngine.Object inv = inventory as UnityEngine.Object;
            if (inv == null) return false;
            if (_of != inv.GetInstanceID()) { Plain.Clear(); _of = inv.GetInstanceID(); }
            return true;
        }

        private static UnityEngine.Object WeaponOf(object view)
        {
            UnityEngine.Object v = view as UnityEngine.Object;
            return v != null ? _held.GetValue(v) as UnityEngine.Object : null;
        }

        // What Clear changed, until the step has added the saved ones (Undo) or ended (Forget).
        private static readonly List<UnityEngine.Object> WasOf = new List<UnityEngine.Object>();
        private static readonly List<float[]> Was = new List<float[]>();
        private static readonly List<DictionaryEntry> WasCounted = new List<DictionaryEntry>();

        public static void Forget() { WasOf.Clear(); Was.Clear(); WasCounted.Clear(); }

        /// Clear taken back: the part of the step that ran was not the one that adds them, and nothing may
        /// read a weapon or a counter without its upgrades in between.
        public static void Undo(object inventory)
        {
            for (int i = 0; i < WasOf.Count; i++)
                for (int k = 0; WasOf[i] != null && k < _now.Length; k++) _now[k].SetValue(WasOf[i], Was[i][k]);
            IDictionary counters = WasCounted.Count > 0 ? Counters(inventory) : null;
            for (int i = 0; counters != null && i < WasCounted.Count; i++) counters[WasCounted[i].Key] = WasCounted[i].Value;
            Forget();
        }

        /// The weapons without their upgrades, ready for the load to add the saved ones. The log's note, "" = nothing to undo.
        public static string Clear(object inventory)
        {
            Forget();
            if (!Ours(inventory)) return "";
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
                    UnityEngine.Object weapon = WeaponOf(views[i]);
                    if (weapon == null) continue;
                    float[] now = Read(weapon);
                    float[] kept;
                    Plain.TryGetValue(weapon.GetInstanceID(), out kept);
                    float[] to = WeaponBase.Of(kept, upgraded, now, Bases(weapon));
                    if (to == null) { known = false; continue; }
                    if (kept == null) Plain[weapon.GetInstanceID()] = to;
                    // Also one with no upgrade now: taking it apart goes by the base values, which can have some in.
                    float[] was = (float[])now.Clone();
                    if (WeaponBase.Set(now, to) == 0) continue;
                    WasOf.Add(weapon);
                    Was.Add(was);
                    for (int k = 0; k < _now.Length; k++) _now[k].SetValue(weapon, now[k]);
                    changed++;
                }
                if (!upgraded) continue;
                if (known) { WasCounted.Add(new DictionaryEntry(e.Key, counters[e.Key])); counters.Remove(e.Key); }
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
