using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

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
    //
    // WHICH there are is noted as the game wakes them (Data/KnownOnes, T-2154):
    // food in its Start, an effigy in its Awake, where both begin to count,
    // and the animals' spawners at their call every 4 s. One that calls for the
    // first time under a replay is made up for then; one that does so only after a
    // replay, over within 4 s of a load, is not (a few seconds of its delay). No search as WATCH is
    // pressed: three of them made its frame 27 ms longer (PC, 2026-12-24).
    // ------------------------------------------------------------------
    public sealed class StandStill
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly string[] FoodCalls = { "CookMe", "OverCooked" }, EffigyCalls = { "ShutdownFire", "die" };

        private static readonly LateCalls Calls = new LateCalls();
        private static readonly KnownOnes<MonoBehaviour> Food = new KnownOnes<MonoBehaviour>(), Effigies = new KnownOnes<MonoBehaviour>(), Spawners = new KnownOnes<MonoBehaviour>();
        private static StandStill _playing;     // the one whose replay plays, for the spawners' calls
        private static ManualLogSource _log;
        private static bool _said, _noted;

        // A pot's calls are set anew with each thing put in, and nothing keeps when that was (IL): noted here, T-2860.
        private sealed class Stew
        {
            public MonoBehaviour Cook;
            public float From, BurnFor;
        }

        private static readonly List<Stew> Stews = new List<Stew>();
        private static readonly Predicate<Stew> StewGone = delegate(Stew s) { return s.Cook == null; };
        private static FieldInfo _dry;
        private const float StewBurns = 600f, DryStewBurns = 60f;      // the game's own (IL, tasks/notes/T-2151-callers.md)

        // A moment kept in a field, moved without garbage: this runs every frame.
        private sealed class Stamp
        {
            private readonly Func<object, float> _get;
            private readonly Action<object, float> _set;

            public Stamp(FieldInfo f)
            {
                _get = FastField.Instance<float>(f);
                _set = FastField.InstanceSetter<float>(f);
                if (_get == null || _set == null) throw new MissingFieldException(f.DeclaringType.Name, f.Name);
            }

            public float Of(object on) { return _get(on); }
            public void Later(object on, float by) { _set(on, _get(on) + by); }
        }

        private readonly HeldSteps _steps = new HeldSteps();
        private Harmony _harmony;
        private Type _food, _effigy, _animals;
        private Func<object> _machine;
        private FieldInfo _timer, _commands;
        private Stamp _foodFrom, _timerFrom, _spawnNext, _due, _meatFrom;
        private Func<object, object> _timerOf, _meat;
        private readonly List<MonoBehaviour> _foods = new List<MonoBehaviour>(), _effigies = new List<MonoBehaviour>(), _spawners = new List<MonoBehaviour>();
        private readonly List<object> _timers = new List<object>();
        private bool _on, _foodNoted, _effigiesNoted, _spawnersNoted;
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
                _foodFrom = Kept(_food, "_startTime", ref missing);
                _timer = Need(_effigy, "timer", ref missing);
                _timerFrom = _timer != null ? Kept(_timer.FieldType, "_startTime", ref missing) : null;
                _timerOf = _timer != null ? FastField.Instance<object>(_timer) : null;
                _spawnNext = Kept(_animals, "setSpawnDelay", ref missing);
                Type machine = PartTable.FindType("ItemDecayMachine");
                _commands = Need(machine, "_commands", ref missing);
                Type player = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                const BindingFlags fixedOnes = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                FieldInfo field = player != null ? player.GetField("ItemDecayMachine", fixedOnes) : null;
                PropertyInfo property = player != null && field == null ? player.GetProperty("ItemDecayMachine", fixedOnes) : null;
                if (field != null) _machine = delegate { return field.GetValue(null); };
                else if (property != null) _machine = delegate { return property.GetValue(null, null); };
                else missing += " LocalPlayer.ItemDecayMachine";
                HarmonyMethod comes = Prefix("Comes");
                HarmonyMethod anew = Prefix("Anew");
                for (int i = 0; i < 2; i++)
                {
                    Patch(_food, FoodCalls[i], comes, ref missing);
                    Patch(_effigy, EffigyCalls[i], comes, ref missing);
                }
                Patch(_food, "OnDeserialized", anew, ref missing);
                Patch(_effigy, "OnDeserialized", anew, ref missing);
                Patch(_effigy, "receiveLightFire", anew, ref missing);
                Patch(PartTable.FindType("CookStew"), "UpdateCookController", anew, ref missing);
                string searched = "";
                _foodNoted = Patch(_food, "Start", Prefix("NoteFood"), ref searched);
                _noted = _foodNoted;
                _effigiesNoted = Patch(_effigy, "Awake", Prefix("NoteEffigy"), ref searched);
                _spawnersNoted = Patch(_animals, "callSpawnCreatures", Prefix("NoteSpawner"), ref searched);
                SceneManager.sceneLoaded += OnLoaded;
                SceneManager.sceneUnloaded += OnUnloaded;
                if (searched.Length > 0) log.LogInfo("Replay world: WATCH searches the scene, 9 ms each, for want of" + searched + ".");
            }
            catch (Exception e) { missing += " " + e.GetType().Name + ": " + e.Message; }
            if (missing.Length > 0) log.LogWarning("Replay world: some of the watcher's own things run on under a replay, not found:" + missing + ".");
        }

        public void Uninstall()
        {
            End();
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneUnloaded -= OnUnloaded;
            Calls.Clear();
            Food.Clear();
            Stews.Clear();
            _noted = false;
            Effigies.Clear();
            Spawners.Clear();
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

        private static Stamp Kept(Type t, string name, ref string missing)
        {
            FieldInfo f = Need(t, name, ref missing);
            if (f == null) return null;
            try { if (f.FieldType == typeof(float) && !t.IsValueType) return new Stamp(f); }
            catch (MissingFieldException) { }
            missing += " " + t.Name + "." + name + " (" + f.FieldType.Name + ")";
            return null;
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

        private static HarmonyMethod Prefix(string name) { return new HarmonyMethod(typeof(StandStill).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)); }

        private bool Patch(Type t, string name, HarmonyMethod prefix, ref string missing)
        {
            MethodInfo m = t != null ? t.GetMethod(name, Inst | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null) : null;
            if (m == null) { missing += " " + (t != null ? t.Name : "?") + "." + name; return false; }
            try { _harmony.Patch(m, prefix); return true; }
            catch (Exception e) { missing += " " + t.Name + "." + name + " (" + e.GetType().Name + ")"; return false; }
        }

        // --- a replay ----------------------------------------------------------------

        public void Begin()
        {
            End();
            HeldSteps.Held = true;
            _on = true;
            _playing = this;
            _began = _last = Time.time;
            Calls.Prune(Gone);
            Calls.Begin(_began);
            _timers.Clear();
            Find(_foodNoted, Food, _food, _foods);
            Find(_effigiesNoted, Effigies, _effigy, _effigies);
            Find(_spawnersNoted, Spawners, _animals, _spawners);
            // Nearly all of them wait for nothing: nobody hit their animals.
            for (int i = _spawners.Count - 1; i >= 0; i--) if (_spawnNext == null || _spawnNext.Of(_spawners[i]) <= _began) _spawners.RemoveAt(i);
            for (int i = 0; _timerOf != null && i < _effigies.Count; i++)
            {
                object timer = _timerOf(_effigies[i]);
                if (timer != null) _timers.Add(timer);
            }
        }

        private static readonly Predicate<MonoBehaviour> NotThere = delegate(MonoBehaviour one) { return one == null; };

        private static bool Gone(object on) { return on as MonoBehaviour == null; }

        private static void Find(bool noted, KnownOnes<MonoBehaviour> known, Type t, List<MonoBehaviour> into)
        {
            if (noted) { known.Living(into, NotThere); return; }
            into.Clear();
            if (t == null) return;
            // One that is switched off just now is not in it: asking for those too walks all that is loaded (gotcha 11).
            UnityEngine.Object[] all = UnityEngine.Object.FindObjectsOfType(t);
            for (int i = 0; i < all.Length; i++)
            {
                MonoBehaviour m = all[i] as MonoBehaviour;
                if (m != null) into.Add(m);
            }
        }

        // A spawner that calls for the first time since it is there, and the replay plays already.
        private void MakeUpFor(MonoBehaviour spawner)
        {
            if (!_on || _spawnNext == null || _spawnNext.Of(spawner) <= _began) return;
            _spawnNext.Later(spawner, _last - _began);
            _spawners.Add(spawner);
        }

        /// Every frame of it: the kept moments go along with the time.
        public void Tick()
        {
            if (!_on) return;
            float now = Time.time, by = now - _last;
            _last = now;
            if (by <= 0f) return;
            for (int i = 0; i < Stews.Count; i++) Stews[i].From += by;
            // Each by itself: one that fails is left out from then on, not the others.
            try { for (int i = 0; _foodFrom != null && i < _foods.Count; i++) if (_foods[i] != null) _foodFrom.Later(_foods[i], by); }
            catch (Exception e) { _foodFrom = null; Say(e); }
            try { for (int i = 0; _timerFrom != null && i < _timers.Count; i++) _timerFrom.Later(_timers[i], by); }
            catch (Exception e) { _timerFrom = null; Say(e); }
            try { for (int i = 0; _spawnNext != null && i < _spawners.Count; i++) if (_spawners[i] != null) _spawnNext.Later(_spawners[i], by); }
            catch (Exception e) { _spawnNext = null; Say(e); }
            try { MeatLater(by); }
            catch (Exception e) { _commands = null; Say(e); }
        }

        // Each piece of meat in the bag has a command: when it turns next. All of them by as much, so their order stays.
        private void MeatLater(float by)
        {
            object machine = _commands != null && _machine != null ? _machine() : null;
            if (machine == null) return;
            object list = _commands.GetValue(machine);
            IList all = list as IList;
            if (all == null && list != null) throw new InvalidCastException(list.GetType().Name + " is no list");
            for (int i = 0; all != null && i < all.Count; i++)
            {
                object one = all[i];
                if (one == null) continue;
                if (_due == null)
                {
                    FieldInfo due = Field(one.GetType(), "_decayTime"), of = Field(one.GetType(), "_diiv"), from = of != null ? Field(of.FieldType, "_decayStartTime") : null;
                    if (due == null || of == null || from == null) throw new MissingFieldException(one.GetType().Name, "_decayTime / _diiv / _decayStartTime");
                    _meat = FastField.Instance<object>(of);
                    _meatFrom = new Stamp(from);
                    _due = new Stamp(due);
                }
                _due.Later(one, by);
                if (one.GetType().IsValueType) all[i] = one;   // a copy until then
                object meat = _meat(one);
                if (meat != null) _meatFrom.Later(meat, by);
            }
        }

        /// The replay is over, whichever way: all of it goes on.
        public void End()
        {
            if (!_on) return;
            Tick();
            _on = false;
            _playing = null;
            HeldSteps.Held = false;
            float now = Time.time;
            int late = 0;
            if (GameLoading.Now || PlayerRef.AtTitleScreen) Calls.Clear();
            else
            {
                late += Owe(_foods, FoodCalls, now) + Owe(_effigies, EffigyCalls, now);
                PickupKeeper.LooseTimers(Loose, _began);
                Owe(Loose, LooseCalls, now);
                Loose.Clear();
                LateCalls.Call[] waited = Calls.End();
                for (int i = 0; i < waited.Length; i++)
                {
                    MonoBehaviour on = waited[i].On as MonoBehaviour;
                    if (on == null) continue;
                    if (waited[i].Every > 0f) on.InvokeRepeating(waited[i].Name, waited[i].After, waited[i].Every);
                    else on.Invoke(waited[i].Name, waited[i].After);
                    late++;
                }
            }
            if (_log != null && (_foods.Count > 0 || _effigies.Count > 0))
                _log.LogInfo("Replay world: the watcher's own stood still for " + (now - _began).ToString("0.0") + " s of the game's time, " + _foods.Count + " on a fire or rack, " + _effigies.Count + " effigies, " + late + " call(s) put off.");
            _foods.Clear();
            _effigies.Clear();
            _spawners.Clear();
            _timers.Clear();
        }

        private static readonly List<MonoBehaviour> Loose = new List<MonoBehaviour>();
        private static readonly string[] LooseCalls = { PickupKeeper.DestroyMe };

        private static int Owe(List<MonoBehaviour> all, string[] calls, float now)
        {
            int n = 0;
            for (int i = 0; i < all.Count; i++)
                for (int k = 0; all[i] != null && k < calls.Length; k++)
                    if (all[i].IsInvoking(calls[k])) { Calls.Owes(all[i], calls[k], now); n++; }
            return n;
        }

        // --- for Game/FoodKeeper --------------------------------------------------------

        /// All food there is, into `into`: as noted, or searched for where the note could not be hooked.
        public static void FoodNow(List<MonoBehaviour> into, Type cook) { Find(_noted, Food, cook, into); }

        /// The game has still to make this call: set in Unity, or it came under the replay and waits for the end.
        public static bool ToCome(MonoBehaviour food, string name) { return food.IsInvoking(name) || Calls.Waits(food, name); }

        /// For what has a hook of its own (Game/PickupKeeper): this repeated call of the game's came under a replay and waits
        /// for its end, or it owes the time of one. Its repeats are off until then.
        public static bool PutOff(MonoBehaviour one, string name, float every)
        {
            float again;
            if (Calls.Comes(one, name, Time.time, out again, every)) return false;
            one.CancelInvoke(name);
            if (again > 0f) one.InvokeRepeating(name, again, every);
            return true;
        }

        /// Our own call of what comes by Invoke, not to be put off.
        public static bool LetThrough;

        /// Its calls are about to be set anew: what a replay put off counts no more.
        public static void ForgetCalls(MonoBehaviour one) { Calls.Forget(one); }

        /// Seconds since the last thing went into this pot, and when it burns from then on. False = none since it stands or was put back.
        public static bool StewAge(MonoBehaviour cook, out float age, out float burnFor)
        {
            age = burnFor = 0f;
            for (int i = 0; i < Stews.Count; i++)
            {
                if (!ReferenceEquals(Stews[i].Cook, cook)) continue;
                age = Time.time - Stews[i].From;
                burnFor = Stews[i].BurnFor;
                return true;
            }
            return false;
        }

        /// Its time is in its own fields again.
        public static void ForgetStew(MonoBehaviour cook)
        {
            for (int i = Stews.Count - 1; i >= 0; i--) if (ReferenceEquals(Stews[i].Cook, cook)) Stews.RemoveAt(i);
        }

        // --- the game's own moments --------------------------------------------------------

        private static void OnLoaded(Scene scene, LoadSceneMode mode) { PruneAll(); }
        private static void OnUnloaded(Scene scene) { PruneAll(); }

        private static void PruneAll()
        {
            Food.Prune(NotThere);
            Effigies.Prune(NotThere);
            Spawners.Prune(NotThere);
            Calls.Prune(Gone);
            Stews.RemoveAll(StewGone);
        }

        // Food whose Start comes only now, a frame after WATCH put it back, stands still too.
        private static void NoteFood(MonoBehaviour __instance)
        {
            if (Food.Add(__instance.GetInstanceID(), __instance) && _playing != null && _playing._foodNoted) _playing._foods.Add(__instance);
        }

        private static void NoteStew(MonoBehaviour pot, MonoBehaviour cook)
        {
            ForgetStew(cook);
            if (_dry == null) _dry = Field(pot.GetType(), "_dryCooking");
            bool dry = _dry != null && _dry.FieldType == typeof(bool) && (bool)_dry.GetValue(pot);
            Stews.Add(new Stew { Cook = cook, From = Time.time, BurnFor = dry ? DryStewBurns : StewBurns });
        }

        private static void NoteEffigy(MonoBehaviour __instance) { Effigies.Add(__instance.GetInstanceID(), __instance); }

        private static void NoteSpawner(MonoBehaviour __instance)
        {
            if (!Spawners.Add(__instance.GetInstanceID(), __instance) || _playing == null) return;
            try { _playing.MakeUpFor(__instance); }
            catch (Exception e) { Say(e); }
        }

        // The prefix of what comes by Invoke: false = not yet.
        private static bool Comes(MonoBehaviour __instance, MethodBase __originalMethod)
        {
            float again;
            if (LetThrough) return true;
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
                ForgetStew(__instance);      // a load of a pot itself: from its own fields again
                for (Type t = __instance.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                {
                    FieldInfo[] own = t.GetFields(Inst | BindingFlags.DeclaredOnly);
                    for (int i = 0; i < own.Length; i++)
                    {
                        if (!typeof(MonoBehaviour).IsAssignableFrom(own[i].FieldType)) continue;
                        MonoBehaviour held = own[i].GetValue(__instance) as MonoBehaviour;
                        if (held == null || held.GetType().Name != "Cook") continue;
                        Calls.Forget(held);
                        NoteFood(held);   // a pot's own Start need not have run
                        if (own[i].Name == "_cookController") NoteStew(__instance, held);
                    }
                }
                MonoBehaviour beside = __instance.GetComponent("Cook") as MonoBehaviour;
                if (beside != null) { Calls.Forget(beside); NoteFood(beside); }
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
