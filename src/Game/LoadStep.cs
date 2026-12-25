using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Ends the previous load's inventory step when an in-place restore
    // starts (T-1047).
    //
    // WHY (IL): PlayerInventory.OnDeserialized is a coroutine that waits
    // 1.5 s after a load, then sets the bag up, hides both hands and equips
    // the saved slots (HideAllEquiped, Equip). An in-place restore does not
    // destroy the player, so a second restart inside those 1.5 s left the
    // first one's coroutine running: it hid and equipped the hands in the
    // middle of the second. The second load starts its own coroutine, which
    // does the same work from the newer save.
    //
    // WHAT: a prefix on the coroutine's MoveNext remembers each one at its
    // start; RestoreStarting marks those as over, and a marked one ends at
    // its next step. Nothing is ended without an in-place restore.
    //
    // Its first step also builds the bag's lookup from the loaded list (IL):
    // until then a key press takes from the bag of before the load, from
    // then on out of the loaded one. BagLoaded is called right there, the
    // one moment the bag is what the save has.
    //
    // A replay's end can give the watcher's bag back while that step still waits (T-2510): it then
    // counts the bag's room anew over it (FixMaxAmountBonuses) and adds its default items. So the
    // step runs as the game wrote it, and the bag is put back as it was right before it
    // (BagReplaced). Seen on the PC 2026-12-25: room for 12 rocks given back, 10 again 1 s later.
    // ------------------------------------------------------------------
    public static class LoadStep
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static FieldInfo _pc, _this;
        private static readonly List<object> Running = new List<object>();
        private static readonly List<object> Over = new List<object>();

        /// Steps of an older load ended this launch (the bridge reads it).
        public static int Ended { get; private set; }

        /// Called with the PlayerInventory once a load's bag is in, before
        /// any key can take from it.
        public static Action<object> BagLoaded;

        public static void Install(ManualLogSource log, string harmonyId)
        {
            _log = log;
            try
            {
                Type inv = GameBridge.FindGameType("TheForest.Items.Inventory.PlayerInventory");
                Type[] nested = inv != null ? inv.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic) : Type.EmptyTypes;
                MethodInfo step = null;
                for (int i = 0; i < nested.Length && step == null; i++)
                {
                    if (!nested[i].Name.StartsWith("<OnDeserialized>", StringComparison.Ordinal)) continue;
                    _pc = nested[i].GetField("$PC", Inst);
                    _this = nested[i].GetField("$this", Inst);
                    step = _pc != null ? nested[i].GetMethod("MoveNext", Inst) : null;
                }
                if (step == null)
                {
                    _log.LogWarning("LoadStep: PlayerInventory.OnDeserialized's coroutine not found - a restart soon after another can hide and re-equip the hands.");
                    return;
                }
                _harmony = new Harmony(harmonyId + ".loadstep");
                WeaponNumbers.Install(log, _harmony);
                _harmony.Patch(step, prefix: new HarmonyMethod(typeof(LoadStep).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic)),
                               postfix: new HarmonyMethod(typeof(LoadStep).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic)));
            }
            catch (Exception ex) { _log.LogWarning("LoadStep: " + ex.Message); }
        }

        public static void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            Running.Clear();
            Over.Clear();
            _replaced = null;
            _bag = null;
            BagLoaded = null;
        }

        /// An in-place restore begins: the loads before it are over.
        public static void RestoreStarting()
        {
            // Kept from restart to restart: a third within 1.5 s must still
            // end the first one's.
            Over.AddRange(Running);
            Running.Clear();
            _replaced = null;
            while (Over.Count > 16) Over.RemoveAt(0);
        }

        // A step holds its PlayerInventory, and that one's fields the whole world it was in: kept past a
        // Full load, each load left about 120 MB behind and the next took longer (T-2540).
        // One Unity dropped with its player before it ended is met here, as the next load's step starts.
        private static void ForgetDead(List<object> steps)
        {
            if (_this == null) return;
            for (int i = steps.Count - 1; i >= 0; i--)
            {
                UnityEngine.Object inv = _this.GetValue(steps[i]) as UnityEngine.Object;
                if (inv == null) steps.RemoveAt(i);
            }
        }

        // false = the coroutine ends here. Never throws into the game.
        private static bool Prefix(object __instance, ref bool __result, out bool __state)
        {
            __state = false;
            try
            {
                if ((int)_pc.GetValue(__instance) == 0)
                {
                    __state = true;
                    ForgetDead(Running);
                    ForgetDead(Over);
                    Running.Add(__instance);
                    _pending = __instance;
                    _pendingSince = UnityEngine.Time.time;
                    return true;
                }
                if (!Over.Remove(__instance))
                {
                    NumbersFirst(__instance);
                    if (ReferenceEquals(__instance, _replaced)) KeepBag();
                    return true;
                }
                Ended++;
                _endedHere = __instance;
                __result = false;
                return false;
            }
            catch (Exception) { return true; }
        }

        // The step of a load whose bag is another's now, and that bag while the step runs.
        private static object _replaced;
        private static PlayerKeep _bag;

        /// The bag is not the newest load's any more (a replay gave the watcher's back): what is left of
        /// that load's step leaves it as it is.
        public static void BagReplaced() { _replaced = Running.Count > 0 ? Running[Running.Count - 1] : null; }

        private static void KeepBag()
        {
            PlayerKeep bag = new PlayerKeep();
            string lost = bag.TakeWithViews();
            _bag = bag.Has ? bag : null;
            if (_bag == null) _log.LogWarning("LoadStep: the bag not kept through the load's late step - " + lost + ".");
        }

        // The newest load's step, from its start until it ends: the game equips the
        // saved hands in it, 1.5 s of game time after the load. Bounded in game time
        // too (a restart's hold stops it, and the step with it), since a step Unity
        // drops with its player never ends.
        private static object _pending;
        private static float _pendingSince;
        private static FieldInfo _slotIds;
        private const float PendingMax = 4f;

        /// The newest load's step has not ended: the weapons' upgrades and their counters are not in yet, so
        /// neither a save nor a capture made now has them right (T-2511).
        public static bool StepRunning
        {
            get
            {
                if (_pending == null) return false;
                if (UnityEngine.Time.time - _pendingSince < PendingMax && UnityEngine.Time.time >= _pendingSince) return true;
                _pending = null;
                return false;
            }
        }

        /// A load's inventory step has started, not ended, and will equip: the
        /// saved hands are not back yet (the timer's item-change splits wait for
        /// it, T-1340). The step equips only while the inventory's
        /// _equipmentSlotsIds is set (IL, docs/game-notes.md *Keeping the hands*);
        /// a restore that kept or put back the hands itself nulls it, and then a
        /// count that moves is the runner's.
        public static bool HandsPending
        {
            get
            {
                if (!StepRunning) return false;
                try
                {
                    object inv = _this != null ? _this.GetValue(_pending) : null;
                    if (inv == null) return true;
                    if (_slotIds == null) _slotIds = inv.GetType().GetField("_equipmentSlotsIds", Inst);
                    return _slotIds == null || _slotIds.GetValue(inv) != null;
                }
                catch (Exception) { return true; }
            }
        }

        // The step adds the saved upgrades to what the weapons have, in its last part. Which that is shows when
        // it ends: a part that was not the last has it taken back (Postfix).
        private static void NumbersFirst(object step)
        {
            if (_this == null) return;
            _numbers = "";
            try { _numbers = WeaponNumbers.Clear(_this.GetValue(step)); }
            catch (Exception ex) { _log.LogWarning("LoadStep: the weapons' numbers: " + (ex.InnerException ?? ex).Message); }
        }

        // The step's last part laid the weapons' pieces over those of before the load.
        private static void PiecesOnce(object step)
        {
            if (ReferenceEquals(step, _endedHere) || _this == null) return;   // ended by a newer load: that one's step does it
            try
            {
                int off = WeaponPieces.OlderOff(_this.GetValue(step));
                if (off > 0) _log.LogInfo("LoadStep: " + off + " weapon piece(s) of before the load taken off.");
                else if (off < 0 && !_piecesSaid)
                {
                    _piecesSaid = true;
                    _log.LogWarning("LoadStep: the weapons' pieces not found - each Quick load lays them on once more.");
                }
            }
            catch (Exception ex) { _log.LogWarning("LoadStep: the weapons' pieces: " + ex.Message); }
        }

        private static string _numbers = "";

        private static void NumbersAfter(object step, bool ended)
        {
            if (_this == null) return;
            try
            {
                if (ended) WeaponNumbers.Forget();
                else WeaponNumbers.Undo(_this.GetValue(step));
                if (ended && _numbers.Length > 0) _log.LogInfo("LoadStep: " + _numbers + ".");
            }
            catch (Exception ex) { _log.LogWarning("LoadStep: the weapons' numbers: " + (ex.InnerException ?? ex).Message); }
            _numbers = "";
        }

        private static bool _piecesSaid;
        private static object _endedHere;   // the step the prefix just ended

        private static void Postfix(object __instance, bool __state, bool __result)
        {
            if (!__state && !ReferenceEquals(__instance, _endedHere)) NumbersAfter(__instance, !__result);
            if (_bag != null)
            {
                PlayerKeep bag = _bag;
                _bag = null;
                string note = bag.RestoreItems();   // never throws
                if (!__result) _log.LogInfo("LoadStep: the load's late step ran, the bag kept as it was - " + note + ".");
            }
            if (!__result)   // the step ended: it never asks again
            {
                if (ReferenceEquals(__instance, _pending)) _pending = null;
                PiecesOnce(__instance);
                _endedHere = null;
                if (ReferenceEquals(__instance, _replaced)) _replaced = null;
                Running.Remove(__instance);
                Over.Remove(__instance);
            }
            if (!__state || BagLoaded == null || _this == null) return;
            try { BagLoaded(_this.GetValue(__instance)); }
            catch (Exception ex) { _log.LogWarning("LoadStep: reading the loaded bag failed: " + ex.Message); }
        }
    }
}
