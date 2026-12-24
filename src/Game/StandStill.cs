using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The watcher's own food and effigies during a replay (T-2151), beside
    // Game/HeldSteps: these go by a moment kept from before, or by an Invoke
    // (IL, tasks/notes/T-2151-answers.md).
    //
    // THE MOMENTS kept (when a steak was put on, when an effigy was built,
    // when each piece of meat in the bag turns) go along with the time each
    // frame, so what the game works out from them stands still, also for a save
    // made during the replay, and nothing is left to do at the end.
    //
    // THE CALLS (cooked, burnt, the effigy's end) can't be asked how long they
    // still have: Data/LateCalls puts them off. A stew sets its calls anew with
    // every ingredient, a load does it too: what they owed is forgotten then.
    // ------------------------------------------------------------------
    public sealed class StandStill
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly string[] FoodCalls = { "CookMe", "OverCooked" }, EffigyCalls = { "ShutdownFire", "die" };

        private static readonly LateCalls Calls = new LateCalls();
        private static ManualLogSource _log;
        private static bool _said;

        private readonly HeldSteps _steps = new HeldSteps();
        private Harmony _harmony;
        private Type _food, _effigy, _animals;
        private Func<object> _machine;
        private FieldInfo _foodFrom, _timer, _timerFrom, _commands, _due, _meat, _meatFrom, _spawnNext;
        private readonly List<MonoBehaviour> _foods = new List<MonoBehaviour>(), _effigies = new List<MonoBehaviour>(), _spawners = new List<MonoBehaviour>();
        private bool _on;
        private float _began, _last;

        public void Install(string harmonyId, ManualLogSource log)
        {
            _log = log;
            string missing = _steps.Install(harmonyId, PartTable.FindType);
            try
            {
                _harmony = new Harmony(harmonyId + ".standstill");
                _food = PartTable.FindType("Cook");
                _effigy = PartTable.FindType("enableEffigy");
                _animals = PartTable.FindType("animalController");
                _foodFrom = Need(_food, "_startTime", ref missing);
                _timer = Need(_effigy, "timer", ref missing);
                _timerFrom = _timer != null ? Need(_timer.FieldType, "_startTime", ref missing) : null;
                _spawnNext = Need(_animals, "setSpawnDelay", ref missing);
                Type machine = PartTable.FindType("ItemDecayMachine");
                _commands = Need(machine, "_commands", ref missing);
                Type player = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                const BindingFlags fixedOnes = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                FieldInfo field = player != null ? player.GetField("ItemDecayMachine", fixedOnes) : null;
                PropertyInfo property = player != null && field == null ? player.GetProperty("ItemDecayMachine", fixedOnes) : null;
                if (field != null) _machine = delegate { return field.GetValue(null); };
                else if (property != null) _machine = delegate { return property.GetValue(null, null); };
                else missing += " LocalPlayer.ItemDecayMachine";
                HarmonyMethod comes = new HarmonyMethod(typeof(StandStill).GetMethod("Comes", BindingFlags.Static | BindingFlags.NonPublic));
                HarmonyMethod anew = new HarmonyMethod(typeof(StandStill).GetMethod("Anew", BindingFlags.Static | BindingFlags.NonPublic));
                for (int i = 0; i < 2; i++)
                {
                    Patch(_food, FoodCalls[i], comes, ref missing);
                    Patch(_effigy, EffigyCalls[i], comes, ref missing);
                }
                Patch(_food, "OnDeserialized", anew, ref missing);
                Patch(_effigy, "OnDeserialized", anew, ref missing);
                Patch(_effigy, "receiveLightFire", anew, ref missing);
                Patch(PartTable.FindType("CookStew"), "UpdateCookController", anew, ref missing);
            }
            catch (Exception e) { missing += " " + e.GetType().Name + ": " + e.Message; }
            if (missing.Length > 0) log.LogWarning("Replay world: some of the watcher's own things run on under a replay, not found:" + missing + ".");
        }

        public void Uninstall()
        {
            End();
            Calls.Clear();
            _steps.Uninstall();
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
        }

        private static FieldInfo Need(Type t, string name, ref string missing)
        {
            FieldInfo f = Field(t, name);
            if (f == null) missing += " " + (t != null ? t.Name : "?") + "." + name;
            return f;
        }

        private static FieldInfo Field(Type t, string name)
        {
            for (; t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, Inst | BindingFlags.DeclaredOnly);
                if (f != null) return f;
            }
            return null;
        }

        private void Patch(Type t, string name, HarmonyMethod prefix, ref string missing)
        {
            MethodInfo m = t != null ? t.GetMethod(name, Inst | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null) : null;
            if (m == null) { missing += " " + (t != null ? t.Name : "?") + "." + name; return; }
            try { _harmony.Patch(m, prefix); }
            catch (Exception e) { missing += " " + t.Name + "." + name + " (" + e.GetType().Name + ")"; }
        }

        // --- a replay ----------------------------------------------------------------

        public void Begin()
        {
            End();
            HeldSteps.Held = true;
            _on = true;
            _began = _last = Time.time;
            Calls.Begin(_began);
            Find(_food, _foods);
            Find(_effigy, _effigies);
            Find(_animals, _spawners);
        }

        private static void Find(Type t, List<MonoBehaviour> into)
        {
            into.Clear();
            if (t == null) return;
            UnityEngine.Object[] all = UnityEngine.Object.FindObjectsOfType(t);
            for (int i = 0; i < all.Length; i++)
            {
                MonoBehaviour m = all[i] as MonoBehaviour;
                if (m != null) into.Add(m);
            }
        }

        /// Every frame of it: the kept moments go along with the time.
        public void Tick()
        {
            if (!_on) return;
            float now = Time.time, by = now - _last;
            _last = now;
            if (by <= 0f) return;
            // Each by itself: one that fails is left out from then on, not the others.
            try { for (int i = 0; _foodFrom != null && i < _foods.Count; i++) if (_foods[i] != null) Later(_foodFrom, _foods[i], by); }
            catch (Exception e) { _foodFrom = null; Say(e); }
            try { for (int i = 0; _timerFrom != null && i < _effigies.Count; i++) if (_effigies[i] != null) TimerLater(_effigies[i], by); }
            catch (Exception e) { _timerFrom = null; Say(e); }
            try
            {
                // Zero, or long over: there is nothing to wait for.
                for (int i = 0; _spawnNext != null && i < _spawners.Count; i++)
                    if (_spawners[i] != null && (float)_spawnNext.GetValue(_spawners[i]) > now - by) Later(_spawnNext, _spawners[i], by);
            }
            catch (Exception e) { _spawnNext = null; Say(e); }
            try { MeatLater(by); }
            catch (Exception e) { _commands = null; Say(e); }
        }

        private static void Later(FieldInfo f, object on, float by) { f.SetValue(on, (float)f.GetValue(on) + by); }

        private void TimerLater(MonoBehaviour effigy, float by)
        {
            object timer = _timer.GetValue(effigy);
            if (timer == null) return;
            Later(_timerFrom, timer, by);
            if (_timer.FieldType.IsValueType) _timer.SetValue(effigy, timer);
        }

        // Each piece of meat in the bag has a command: when it turns next. All of them by as much, so their order stays.
        private void MeatLater(float by)
        {
            object machine = _commands != null && _machine != null ? _machine() : null;
            IList all = machine != null ? _commands.GetValue(machine) as IList : null;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                object one = all[i];
                if (one == null) continue;
                if (_due == null) { _due = Field(one.GetType(), "_decayTime"); _meat = Field(one.GetType(), "_diiv"); }
                if (_due == null || _meat == null) throw new MissingFieldException(one.GetType().Name, "_decayTime / _diiv");
                Later(_due, one, by);
                if (one.GetType().IsValueType) all[i] = one;
                object meat = _meat.GetValue(one);
                if (meat == null) continue;
                if (_meatFrom == null) _meatFrom = Field(meat.GetType(), "_decayStartTime");
                if (_meatFrom == null) throw new MissingFieldException(meat.GetType().Name, "_decayStartTime");
                Later(_meatFrom, meat, by);
            }
        }

        /// The replay is over, whichever way: all of it goes on.
        public void End()
        {
            if (!_on) return;
            Tick();
            _on = false;
            HeldSteps.Held = false;
            float now = Time.time;
            int late = 0;
            if (GameLoading.Now || PlayerRef.AtTitleScreen) Calls.Clear();
            else
            {
                late += Owe(_foods, FoodCalls, now) + Owe(_effigies, EffigyCalls, now);
                LateCalls.Call[] waited = Calls.End();
                for (int i = 0; i < waited.Length; i++)
                {
                    MonoBehaviour on = waited[i].On as MonoBehaviour;
                    if (on == null) continue;
                    on.Invoke(waited[i].Name, waited[i].After);
                    late++;
                }
            }
            if (_log != null && (_foods.Count > 0 || _effigies.Count > 0))
                _log.LogInfo("Replay world: the watcher's own stood still for " + (now - _began).ToString("0.0") + " s of the game's time, " + _foods.Count + " on a fire or rack, " + _effigies.Count + " effigies, " + late + " call(s) put off.");
            _foods.Clear();
            _effigies.Clear();
            _spawners.Clear();
        }

        private static int Owe(List<MonoBehaviour> all, string[] calls, float now)
        {
            int n = 0;
            for (int i = 0; i < all.Count; i++)
                for (int k = 0; all[i] != null && k < calls.Length; k++)
                    if (all[i].IsInvoking(calls[k])) { Calls.Owes(all[i], calls[k], now); n++; }
            return n;
        }

        // --- the game's own moments --------------------------------------------------------

        // The prefix of what comes by Invoke: false = not yet.
        private static bool Comes(MonoBehaviour __instance, MethodBase __originalMethod)
        {
            float again;
            if (Calls.Comes(__instance, __originalMethod.Name, Time.time, out again)) return true;
            if (again > 0f) __instance.Invoke(__originalMethod.Name, again);
            return false;
        }

        // It is about to set its calls anew: a load, an effigy lit, another ingredient in a pot (its food is a Cook of the same object, or one it holds).
        private static void Anew(MonoBehaviour __instance)
        {
            try
            {
                Calls.Forget(__instance);
                for (Type t = __instance.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                {
                    FieldInfo[] own = t.GetFields(Inst | BindingFlags.DeclaredOnly);
                    for (int i = 0; i < own.Length; i++)
                    {
                        if (!typeof(MonoBehaviour).IsAssignableFrom(own[i].FieldType)) continue;
                        MonoBehaviour held = own[i].GetValue(__instance) as MonoBehaviour;
                        if (held != null && held.GetType().Name == "Cook") Calls.Forget(held);
                    }
                }
                MonoBehaviour beside = __instance.GetComponent("Cook") as MonoBehaviour;
                if (beside != null) Calls.Forget(beside);
            }
            catch (Exception e) { Say(e); }
        }

        private static void Say(Exception e)
        {
            if (_said || _log == null) return;
            _said = true;
            _log.LogWarning("Replay world: some of the watcher's own things run on under a replay, " + e.GetType().Name + ": " + e.Message);
        }
    }
}
