using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace ParitySampler
{
    // ------------------------------------------------------------------
    // Every read that is not a field read lives here, and only here
    // (lint.py `parity`: GetProperty / GetMethod / Invoke anywhere else in
    // tools/ParitySampler fails). Three kinds of read, and the named actions (4):
    //
    // 1. Game getters proved pure in IL (tools/ILScan `body`, T-0533):
    //    TheForest.Items.Inventory.InventoryItem::get_MaxAmount =
    //      ldfld _maxAmount; ldfld _maxAmountBonus; add; ret
    //    (ForestOverlay patches it - Game/ItemCapPatch - so the tool side's
    //    answer is exactly what we want to compare.)
    // 2. Count on a BCL collection (mscorlib / System / System.Core):
    //    List / Dictionary / HashSet / Queue / Stack keep a size field.
    // 3. Harmony's own registry, read by reflection (no Harmony reference):
    //    Harmony.GetAllPatchedMethods() and GetPatchInfo(m).Owners - the
    //    patch set in the header; BepInEx's state, not the game's.
    //
    // Unity engine getters (Transform.position, Time.*, ...) are called as
    // plain typed code in Snapshots.cs; their list is in the notes.
    // ------------------------------------------------------------------
    internal static class Allowed
    {
        private static readonly Dictionary<string, PropertyInfo> GameGetters = new Dictionary<string, PropertyInfo>();

        /// The allow-list: "Type.Property" names. Nothing else is ever invoked on a game object.
        public static readonly string[] GameGetterNames =
        {
            "TheForest.Items.Inventory.InventoryItem.MaxAmount",
        };

        /// A pure game getter from the list above; null when absent / not listed.
        public static object GameGetter(object target, string typeName, string property)
        {
            if (target == null) return null;
            string key = typeName + "." + property;
            if (Array.IndexOf(GameGetterNames, key) < 0) return null;
            PropertyInfo p;
            if (!GameGetters.TryGetValue(key, out p))
            {
                Type t = target.GetType();
                p = t.FullName == typeName
                    ? t.GetProperty(property, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    : null;
                GameGetters[key] = p;
            }
            if (p == null || p.DeclaringType != target.GetType()) return null;
            return p.GetValue(target, null);
        }

        // 4. Named identical actions (author 2026-12-02, answer 2: the sampler
        //    may carry out the same action on both sides when a path needs
        //    one). Asked for by config/ParitySampler/action.txt (the driver);
        //    lint.py PARITY_ACTIONS holds the same names and refuses any other.
        //    "die" = PlayerStats.Fell() on LocalPlayer.Stats: Health -= 200,
        //    HealthTarget, Dead, the inventory off, KillPlayer (ILScan body,
        //    build 20229486; no IL caller - the game's fall triggers send it by
        //    name). On the tool side ForestOverlay's death hook sees it as any
        //    fall death; on the vanilla side it is the game's own death.
        public static readonly string[] ActionNames = { "die" };

        /// Runs a named action on the game; returns what it did (for the event), or why not.
        public static string Action(string name, object stats)
        {
            if (Array.IndexOf(ActionNames, name) < 0) return "refused: not a listed action";
            if (name == "die")
            {
                if (stats == null) return "refused: no LocalPlayer.Stats";
                MethodInfo fell = stats.GetType().GetMethod("Fell", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, Type.EmptyTypes, null);
                if (fell == null) return "refused: PlayerStats.Fell not found";
                fell.Invoke(stats, null);
                return "PlayerStats.Fell()";
            }
            return "refused: no body";
        }

        public static bool IsBcl(Type t)
        {
            string a = t.Assembly.GetName().Name;
            return a == "mscorlib" || a == "System" || a == "System.Core";
        }

        private static readonly Dictionary<Type, PropertyInfo> CountProps = new Dictionary<Type, PropertyInfo>();

        /// Count of a BCL collection, -1 when the value is none.
        public static int BclCount(object value)
        {
            if (value == null) return -1;
            Type t = value.GetType();
            if (!IsBcl(t)) return -1;
            ICollection c = value as ICollection;
            if (c != null) return c.Count;
            PropertyInfo p;
            if (!CountProps.TryGetValue(t, out p))
            {
                p = t.GetProperty("Count", BindingFlags.Instance | BindingFlags.Public);
                if (p != null && p.PropertyType != typeof(int)) p = null;
                CountProps[t] = p;
            }
            return p != null ? (int)p.GetValue(value, null) : -1;
        }

        /// Harmony's patched methods with their owners: "Type::Method [owner, ...]".
        public static List<string> HarmonyPatches(out string error)
        {
            error = null;
            List<string> outList = new List<string>();
            try
            {
                Type harmony = null;
                Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < asms.Length && harmony == null; i++)
                    if (asms[i].GetName().Name == "0Harmony") harmony = asms[i].GetType("HarmonyLib.Harmony", false);
                if (harmony == null) { error = "0Harmony not loaded"; return outList; }
                MethodInfo all = harmony.GetMethod("GetAllPatchedMethods", BindingFlags.Static | BindingFlags.Public);
                MethodInfo info = harmony.GetMethod("GetPatchInfo", BindingFlags.Static | BindingFlags.Public);
                IEnumerable methods = all != null ? all.Invoke(null, null) as IEnumerable : null;
                if (methods == null) { error = "GetAllPatchedMethods not found"; return outList; }
                foreach (object o in methods)
                {
                    MethodBase m = o as MethodBase;
                    if (m == null) continue;
                    string owners = "";
                    if (info != null)
                    {
                        object patches = info.Invoke(null, new object[] { m });
                        PropertyInfo op = patches != null ? patches.GetType().GetProperty("Owners") : null;
                        IEnumerable ow = op != null ? op.GetValue(patches, null) as IEnumerable : null;
                        if (ow != null)
                            foreach (object s in ow) owners += (owners.Length > 0 ? ", " : "") + s;
                    }
                    string type = m.DeclaringType != null ? m.DeclaringType.FullName : "?";
                    outList.Add(type + "::" + m.Name + " [" + owners + "]");
                }
                outList.Sort(StringComparer.Ordinal);
            }
            catch (Exception ex)
            {
                error = ex.GetType().Name + ": " + ex.Message;
            }
            return outList;
        }
    }
}
