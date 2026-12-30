using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What lies on a rack, once, after a load in place (T-2802).
    //
    // WHY (live and IL, tester-2, 2026-12-30): a weapon rack's place hangs a
    // new copy of its weapon after every load and forgets the one it had: 1,
    // 2, 3, 4 flare guns after three Quick loads. One hung after the state was
    // made stays though the place is empty, and can't be taken. The holder at
    // a rock thrower does the same (IL). A food or armour rack looks whether
    // something is there, but keeps the old look where the state holds another
    // thing (IL). The game's own load builds them anew, so it is never seen there.
    //
    // WHAT: before the load what is there is noted. After it a weapon rack's
    // old copies go once the new one hangs, so nothing blinks, and at once
    // where the state has none. The thrower's old copies go at once, the game
    // has made the new ones by then. A multi rack's place with another thing
    // is emptied and filled by the game's own `UpdateRenderers`, one frame apart.
    // ------------------------------------------------------------------
    internal static class RackCopies
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private sealed class Slot
        {
            public Component On;
            public GameObject Old;
            public int SeenAt = -1;
        }

        private sealed class Multi
        {
            public Component On;
            public int[] Before;
        }

        private sealed class Thrower
        {
            public Component On;
            public readonly List<GameObject> Old = new List<GameObject>();
        }

        private static ManualLogSource _log;
        private static Type _slot, _multi, _thrower;
        private static FieldInfo _slotId, _slotGo, _slotBase, _multiIds, _throwItems, _throwAmmo, _throwNext, _throwSlots, _throwAnim, _baskets;
        private static MethodInfo _update;

        private static readonly List<Slot> Slots = new List<Slot>();
        private static readonly List<Multi> Multis = new List<Multi>();
        private static readonly List<Thrower> Throwers = new List<Thrower>();
        private static readonly List<Component> Refill = new List<Component>();
        private static bool _through;
        private static float _from;
        private static int _refillAt, _gone;

        public static void Install(ManualLogSource log)
        {
            _log = log;
            string missing = "";
            _slot = PartTable.FindType("WeaponRackSlot");
            _slotId = Need(_slot, "_storedItemId", ref missing);
            _slotGo = Need(_slot, "_storedItemGO", ref missing);
            _slotBase = Need(_slot, "_upsideDownBaseOffset", ref missing);
            if (_slotId == null || _slotGo == null || _slotBase == null) _slot = null;
            _multi = PartTable.FindType("MultiItemRack");
            _multiIds = Need(_multi, "_storedItemIds", ref missing);
            _update = _multi != null ? _multi.GetMethod("UpdateRenderers", Any, null, Type.EmptyTypes, null) : null;
            if (_multi != null && _update == null) missing += " MultiItemRack.UpdateRenderers";
            if (_multiIds == null || _update == null) _multi = null;
            _thrower = PartTable.FindType("MultiThrowerItemHolder");
            _throwItems = Need(_thrower, "_items", ref missing);
            _throwAmmo = Need(_thrower, "_ammoLoaded", ref missing);
            _throwNext = Need(_thrower, "_nextItemIndex", ref missing);
            _throwSlots = Need(_thrower, "_renderSlots", ref missing);
            _throwAnim = Need(_thrower, "_anim", ref missing);
            _baskets = _throwAnim != null ? Need(_throwAnim.FieldType, "rockAmmo", ref missing) : null;
            if (_throwItems == null || _throwAmmo == null || _throwNext == null || _throwSlots == null || _baskets == null) _thrower = null;
            if (missing.Length > 0) log.LogWarning("Rack copies: not found:" + missing + "; things on those racks may be there twice after a Quick load.");
        }

        private static FieldInfo Need(Type t, string name, ref string missing)
        {
            FieldInfo f = t != null ? t.GetField(name, Any) : null;
            if (f == null) missing += " " + (t != null ? t.Name + "." : "") + name;
            return f;
        }

        public static void Forget()
        {
            Slots.Clear();
            Multis.Clear();
            Throwers.Clear();
            Refill.Clear();
            _through = false;
            _gone = 0;
        }

        /// Right before a load in place.
        public static void Before()
        {
            Forget();
            try
            {
                UnityEngine.Object[] all = _slot != null ? WakeNotes.All(_slot) : new UnityEngine.Object[0];
                for (int i = 0; i < all.Length; i++)
                {
                    Component c = all[i] as Component;
                    // Empty now: the load puts on the one it has, and none is left over.
                    if (c == null || c.transform.childCount == 0) continue;
                    Slot s = new Slot();
                    s.On = c;
                    s.Old = _slotGo.GetValue(c) as GameObject;
                    Slots.Add(s);
                }
                all = _multi != null ? WakeNotes.All(_multi) : new UnityEngine.Object[0];
                for (int i = 0; i < all.Length; i++)
                {
                    Component c = all[i] as Component;
                    int[] ids = c != null ? _multiIds.GetValue(c) as int[] : null;
                    if (ids == null || ids.Length == 0) continue;
                    Multi m = new Multi();
                    m.On = c;
                    m.Before = (int[])ids.Clone();
                    Multis.Add(m);
                }
                all = _thrower != null ? WakeNotes.All(_thrower) : new UnityEngine.Object[0];
                for (int i = 0; i < all.Length; i++)
                {
                    Component c = all[i] as Component;
                    if (c == null) continue;
                    Thrower t = new Thrower();
                    t.On = c;
                    Under(_throwSlots.GetValue(c) as Array, t.Old);
                    Under(Baskets(c), t.Old);
                    Throwers.Add(t);
                }
            }
            catch (Exception e) { Fail("noting what lies on the racks", e); }
        }

        /// The load is through: the game's own calls at it have run, but a weapon rack's hangs its copy some frames later.
        public static void After()
        {
            _through = true;
            _from = Time.realtimeSinceStartup;
            try
            {
                for (int i = 0; i < Throwers.Count; i++) if (Throwers[i].On != null) Clear(Throwers[i]);
                for (int i = 0; i < Multis.Count; i++) if (Multis[i].On != null) Empty(Multis[i]);
            }
            catch (Exception e) { Fail("clearing the racks", e); }
            Throwers.Clear();
            Multis.Clear();
            _refillAt = Time.frameCount;
        }

        /// Each frame; nothing to do but for some frames after a load in place.
        public static void Tick()
        {
            if (!_through) return;
            try
            {
                if (Refill.Count > 0 && Time.frameCount > _refillAt)
                {
                    for (int i = 0; i < Refill.Count; i++) if (Refill[i] != null) _update.Invoke(Refill[i], null);
                    Refill.Clear();
                }
                float seconds = Time.realtimeSinceStartup - _from;
                for (int i = Slots.Count - 1; i >= 0; i--)
                    if (Slots[i].On == null || Done(Slots[i], seconds)) Slots.RemoveAt(i);
            }
            catch (Exception e) { Fail("clearing the racks", e); return; }
            if (Slots.Count > 0 || Refill.Count > 0) return;
            if (_gone > 0) _log.LogInfo("Rack copies: " + _gone + " thing(s) the state doesn't hold, or holds once, taken off racks after the load.");
            Forget();
        }

        private static bool Done(Slot s, float seconds)
        {
            GameObject now = _slotGo.GetValue(s.On) as GameObject;
            bool fresh = now != null && !ReferenceEquals(now, s.Old);
            if (fresh && s.SeenAt < 0) s.SeenAt = Time.frameCount;
            RackStep.Do what = RackStep.Slot((int)_slotId.GetValue(s.On), fresh, fresh ? Time.frameCount - s.SeenAt : 0, seconds);
            if (what == RackStep.Do.Wait) return false;
            if (what == RackStep.Do.LeaveIt)
            {
                _log.LogWarning("Rack copies: a weapon rack was not hung anew within " + RackStep.MostSeconds.ToString("0") + " s of the load; left as it is.");
                return true;
            }
            Transform t = s.On.transform, keep = what == RackStep.Do.KeepNew ? now.transform : null, own = _slotBase.GetValue(s.On) as Transform;
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                Transform c = t.GetChild(i);
                if (keep != null && keep.IsChildOf(c) || own != null && own.IsChildOf(c)) continue;
                Drop(c.gameObject);
            }
            if (keep == null) _slotGo.SetValue(s.On, null);
            return true;
        }

        private static void Under(Array places, List<GameObject> into)
        {
            for (int i = 0; places != null && i < places.Length; i++)
            {
                Transform t = At(places, i);
                // A copy only, never a part the place was made with.
                for (int k = 0; t != null && k < t.childCount; k++)
                    if (t.GetChild(k).name.EndsWith("(Clone)", StringComparison.Ordinal)) into.Add(t.GetChild(k).gameObject);
            }
        }

        private static Transform At(Array places, int i)
        {
            object o = places.GetValue(i);
            GameObject g = o as GameObject;
            Component c = o as Component;
            return g != null ? g.transform : c != null ? c.transform : null;
        }

        private static Array Baskets(Component thrower)
        {
            Component anim = _throwAnim.GetValue(thrower) as Component;
            return anim != null ? _baskets.GetValue(anim) as Array : null;
        }

        private static void Clear(Thrower t)
        {
            for (int i = 0; i < t.Old.Count; i++)
            {
                GameObject g = t.Old[i];
                if (g == null) continue;
                g.transform.SetParent(null, false);   // taking a rock destroys the first child: that must be the new one from this frame on
                g.SetActive(false);
                Drop(g);
            }
            int[] items = _throwItems.GetValue(t.On) as int[], ammo = _throwAmmo.GetValue(t.On) as int[];
            int filled = RackStep.Leading(items);
            Off(_throwSlots.GetValue(t.On) as Array, items, filled);
            Off(Baskets(t.On), ammo, 0);
            // Only ever counted up at a load.
            if (items != null) _throwNext.SetValue(t.On, filled);
        }

        // An empty place is switched off, as the game leaves it when a rock is taken.
        private static void Off(Array places, int[] held, int from)
        {
            for (int i = from; places != null && held != null && i < places.Length && i < held.Length; i++)
            {
                Transform t = held[i] > 0 ? null : At(places, i);
                if (t != null && t.gameObject.activeSelf) t.gameObject.SetActive(false);
            }
        }

        private static void Empty(Multi m)
        {
            int[] ids = _multiIds.GetValue(m.On) as int[];
            List<int> other = RackStep.Swapped(m.Before, ids);
            if (other.Count == 0) return;
            int[] held = (int[])ids.Clone();
            for (int i = 0; i < other.Count; i++) ids[other[i]] = 0;
            try { _update.Invoke(m.On, null); }
            finally { held.CopyTo(ids, 0); }
            _gone += other.Count;
            Refill.Add(m.On);   // the old model goes at the frame's end, and with one there the game makes none
        }

        private static void Drop(GameObject g)
        {
            UnityEngine.Object.Destroy(g);
            _gone++;
        }

        private static void Fail(string doing, Exception e)
        {
            if (e is TargetInvocationException && e.InnerException != null) e = e.InnerException;
            _log.LogWarning("Rack copies: " + doing + " failed, " + e.GetType().Name + ": " + e.Message);
            Forget();
        }
    }
}
