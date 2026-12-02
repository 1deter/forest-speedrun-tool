using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ParitySampler
{
    // ------------------------------------------------------------------
    // What one snapshot holds (tasks/notes/T-0533.md, systems 1-15). Light
    // (every 1 s): player, PlayerStats, area, time, weather, enemy counts,
    // frames, memory, fresh exceptions. Heavy (load +5 s, +35 s, every 60 s,
    // and the settle points): all of light, deeper, plus inventory, scenes,
    // enemies in detail, census + position cells, engine settings, event
    // registries, PlayMaker globals, Random.state, then every static.
    //
    // Unity getters used (read-only, native): Object == null / name,
    // Component.transform / gameObject, Transform.position / eulerAngles /
    // localEulerAngles, Rigidbody.velocity, GameObject.activeSelf /
    // GetComponent(Type), Object.FindObjectsOfType(Type), SceneManager.*
    // scene list, Time.*, Physics.*, QualitySettings.*, RenderSettings.*,
    // Application.*, Screen.*, Camera.enabled / cullingMask / depth,
    // Behaviour.enabled (a cannibal's PlayMakerFSMs), Random.state. No game
    // method or property except Allowed.cs.
    // ------------------------------------------------------------------
    internal static class Snapshots
    {
        private const float Cell = 250f;

        public static void Light(Json j)
        {
            Player(j, 0);
            j.Key("stats");
            Values.Fields(j, GameRefs.Get(GameRefs.Stats), 0);
            Area(j);
            Time(j, false);
            Weather(j, false);
            EnemyCounts(j);
        }

        public static void Heavy(Json j)
        {
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            Player(j, 1);
            j.Key("stats");
            Values.Fields(j, GameRefs.Get(GameRefs.Stats), 1);
            Area(j);
            Scenes(j);
            Time(j, true);
            Weather(j, true);
            Inventory(j);
            long state = sw.ElapsedMilliseconds;
            Enemies(j);
            j.Key("plane");
            Values.Fields(j, GameRefs.Get(GameRefs.PlaneCrash), 0);
            j.Key("greeble_manager");
            Values.Fields(j, GameRefs.Get(GameRefs.GreebleZonesManager), 0);
            long enemies = sw.ElapsedMilliseconds;
            Census(j);
            long census = sw.ElapsedMilliseconds;
            Engine(j);
            Events(j);
            PlayMakerGlobals(j);
            j.Key("random");
            Values.Fields(j, UnityEngine.Random.state, 0);
            long rest = sw.ElapsedMilliseconds;
            j.Key("sections_ms").Obj().KV("player_stats_area_time_weather_inventory", state)
                .KV("enemies_plane_greebles", enemies - state).KV("census_cells", census - enemies)
                .KV("engine_events_globals_random", rest - census).EndObj();
        }

        // ---------------------------------------------------------- 1
        private static void Player(Json j, int depth)
        {
            j.Key("player").Obj();
            Transform tr = GameRefs.Get(GameRefs.PlayerTransform) as Transform;
            if (tr != null)
            {
                j.Key("pos"); Values.Write(j, tr.position, 0);
                j.Key("rot"); Values.Write(j, tr.eulerAngles, 0);
            }
            Transform cam = GameRefs.Get(GameRefs.MainCamTr) as Transform;
            if (cam != null) j.KV("pitch", cam.localEulerAngles.x);
            Rigidbody rb = GameRefs.Get(GameRefs.PlayerRigidbody) as Rigidbody;
            if (rb != null) { j.Key("vel"); Values.Write(j, rb.velocity, 0); }
            object setup = GameRefs.Get(GameRefs.ScriptSetup);
            object pm = Values.Field(setup, "pmControl");
            object fsm = pm != null && !IsDestroyed(pm) ? Values.Field(pm, "fsm") : null;
            j.KV("fsm_state", fsm != null ? Values.Field(fsm, "activeStateName") as string : null);
            if (depth > 0)
            {
                j.Key("fpc");
                Values.Fields(j, GameRefs.Get(GameRefs.FpCharacter), 0);
            }
            j.EndObj();
        }

        // ---------------------------------------------------------- 4
        private static void Area(Json j)
        {
            j.Key("area");
            Values.Fields(j, GameRefs.Get(GameRefs.ActiveAreaInfo), 0);
            object end = GameRefs.Get(GameRefs.IsInEndgame);
            j.Key("in_endgame");
            Values.Write(j, end, 0);
        }

        private static void Scenes(Json j)
        {
            j.Key("scenes").Arr();
            int n = SceneManager.sceneCount;
            for (int i = 0; i < n; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                j.Obj().KV("name", s.name).KV("loaded", s.isLoaded).KV("build", s.buildIndex)
                    .KV("roots", s.isLoaded ? s.rootCount : -1).EndObj();
            }
            j.EndArr();
            j.KV("active_scene", SceneManager.GetActiveScene().name);
        }

        // ---------------------------------------------------------- 6
        private static void Time(Json j, bool full)
        {
            j.Key("clock").Obj();
            j.Key("day"); Values.Write(j, GameRefs.Get(GameRefs.ClockDay), 0);
            j.Key("dark"); Values.Write(j, GameRefs.Get(GameRefs.ClockDark), 0);
            object atmos = GameRefs.Get(GameRefs.Atmosphere);
            j.Key("time_of_day"); Values.Write(j, IsDestroyed(atmos) ? null : Values.Field(atmos, "TimeOfDay"), 0);
            if (full)
            {
                j.Key("clock_fields"); Values.Fields(j, GameRefs.Get(GameRefs.Clock), 0);
                j.Key("atmosphere"); Values.Fields(j, atmos, 0);
            }
            j.EndObj();
        }

        // ---------------------------------------------------------- 7
        private static void Weather(Json j, bool full)
        {
            object w = GameRefs.Get(GameRefs.WeatherSystem);
            if (IsDestroyed(w)) w = null;
            j.Key("weather").Obj();
            j.Key("state"); Values.Write(j, Values.Field(w, "State"), 0);
            j.Key("type"); Values.Write(j, Values.Field(w, "CurrentType"), 0);
            if (full) { j.Key("fields"); Values.Fields(j, w, 0); }
            j.EndObj();
        }

        // ---------------------------------------------------------- 3
        private static void Inventory(Json j)
        {
            object inv = GameRefs.Get(GameRefs.Inventory);
            if (IsDestroyed(inv)) inv = null;
            j.Key("inventory").Obj();
            j.Key("equipped"); Values.Write(j, Values.Field(inv, "_equipmentSlotsIds"), 0);
            j.Key("items").Arr();
            IList items = Values.Field(inv, "_possessedItems") as IList;
            if (items != null)
                for (int i = 0; i < items.Count; i++)
                {
                    object it = items[i];
                    if (it == null) continue;
                    j.Arr();
                    Values.Write(j, Values.Field(it, "_itemId"), 0);
                    Values.Write(j, Values.Field(it, "_amount"), 0);
                    Values.Write(j, Values.Field(it, "_maxAmount"), 0);
                    Values.Write(j, Values.Field(it, "_maxAmountBonus"), 0);
                    Values.Write(j, Allowed.GameGetter(it, "TheForest.Items.Inventory.InventoryItem", "MaxAmount"), 0);
                    j.EndArr();
                }
            j.EndArr();
            j.Key("fields"); Values.Fields(j, inv, 0);
            j.EndObj();
        }

        // ---------------------------------------------------------- 8
        private static void EnemyCounts(Json j)
        {
            object mc = GameRefs.Get(GameRefs.MutantControler);
            if (IsDestroyed(mc)) mc = null;
            j.Key("enemies").Obj();
            j.KV("cannibals", Allowed.BclCount(Values.Field(mc, "activeCannibals")));
            j.KV("families", Allowed.BclCount(Values.Field(mc, "activeFamilies")));
            j.EndObj();
        }

        private static void Enemies(Json j)
        {
            object mc = GameRefs.Get(GameRefs.MutantControler);
            if (IsDestroyed(mc)) mc = null;
            Vector3 me = PlayerPos();
            j.Key("enemy_detail").Obj();
            j.Key("controller"); Values.Fields(j, mc, 0);
            object sm = GameRefs.Get(GameRefs.MutantSpawnManager);
            j.Key("spawn_manager"); Values.Fields(j, IsDestroyed(sm) ? null : sm, 0);
            IList families = Values.Field(mc, "activeFamilies") as IList;
            Tally tally = new Tally();
            j.Key("cannibals").Arr();
            IList list = Values.Field(mc, "activeCannibals") as IList;
            if (list != null)
                for (int i = 0; i < list.Count; i++) Cannibal(j, list[i] as GameObject, me, families, tally);
            j.EndArr();
            j.Key("families").Arr();
            if (families != null)
                for (int i = 0; i < families.Count; i++) Family(j, families[i] as GameObject, me, tally);
            j.EndArr();
            j.EndObj();
            // Order-free counts of the above (what parity-compare.py compares in distribution).
            j.Key("ai_summary").Obj();
            tally.Write(j);
            j.EndObj();
        }

        /// Counters keyed by "group|value", written sorted (an order-free summary).
        private sealed class Tally
        {
            private readonly Dictionary<string, Dictionary<string, int>> _g = new Dictionary<string, Dictionary<string, int>>();

            public void Add(string group, string value)
            {
                Dictionary<string, int> d;
                if (!_g.TryGetValue(group, out d)) { d = new Dictionary<string, int>(); _g[group] = d; }
                int n;
                d.TryGetValue(value ?? "null", out n);
                d[value ?? "null"] = n + 1;
            }

            public void Write(Json j)
            {
                List<string> groups = new List<string>(_g.Keys);
                groups.Sort(StringComparer.Ordinal);
                for (int i = 0; i < groups.Count; i++)
                {
                    Dictionary<string, int> d = _g[groups[i]];
                    List<string> keys = new List<string>(d.Keys);
                    keys.Sort(StringComparer.Ordinal);
                    j.Key(groups[i]).Obj();
                    for (int k = 0; k < keys.Count; k++) j.KV(keys[k], d[keys[k]]);
                    j.EndObj();
                }
            }
        }

        // A cannibal: its type (mutantAI flags), family (index in activeFamilies
        // + the family's kind), 25 m distance bucket, every PlayMaker FSM's
        // active state (mutantScriptSetup.allFSM; Behaviour.enabled read), and
        // mutantTypeSetup's scalar fields.
        private static void Cannibal(Json j, GameObject go, Vector3 me, IList families, Tally tally)
        {
            if (go == null) { j.Null(); tally.Add("type", "null"); return; }
            Vector3 p = go.transform.position;
            int dist = (int)(Vector3.Distance(p, me) / 25f);
            Component ts = GameRefs.MutantTypeSetup != null ? go.GetComponent(GameRefs.MutantTypeSetup) : null;
            if (IsDestroyed(ts)) ts = null;
            string type = Flags(GameRefs.Of(GameRefs.TsAi, ts), GameRefs.AiTypeFlags, GameRefs.AiTypeFlagNames);
            object spawner = GameRefs.Of(GameRefs.TsSpawner, ts);
            GameObject famGo = spawner is Component && !IsDestroyed(spawner) ? ((Component)spawner).gameObject : null;
            int fam = famGo != null && families != null ? families.IndexOf(famGo) : -1;
            string famKind = Flags(spawner, GameRefs.FamilyFlags, GameRefs.FamilyFlagNames);
            j.Obj().KV("name", go.name).KV("active", go.activeSelf).KV("dist25", dist)
                .KV("type", type).KV("family", fam).KV("family_kind", spawner == null ? null : famKind)
                .KV("family_name", famGo != null ? famGo.name : null);
            tally.Add("type", type);
            tally.Add("dist25", dist.ToString());
            tally.Add("family_kind", spawner == null ? "none" : famKind);
            tally.Add("family_name", famGo != null ? famGo.name : "none");
            tally.Add("active", go.activeSelf ? "true" : "false");

            j.Key("fsm").Arr();
            Array fsms = GameRefs.Of(GameRefs.SetupAllFsm, GameRefs.Of(GameRefs.TsSetup, ts)) as Array;
            List<string> rows = new List<string>();
            if (fsms != null)
                for (int i = 0; i < fsms.Length; i++)
                {
                    object pm = fsms.GetValue(i);
                    if (pm == null || IsDestroyed(pm)) continue;
                    object fsm = GameRefs.Of(GameRefs.PmFsm, pm);
                    string name = GameRefs.Of(GameRefs.FsmName, fsm) as string;
                    string state = GameRefs.Of(GameRefs.FsmState, fsm) as string;
                    bool on = ((Behaviour)pm).enabled;
                    rows.Add((name ?? "?") + "=" + (state ?? "null") + (on ? "" : " (off)"));
                }
            rows.Sort(StringComparer.Ordinal);
            for (int i = 0; i < rows.Count; i++)
            {
                j.Val(rows[i]);
                tally.Add("fsm_state", rows[i]);
            }
            j.EndArr();
            j.Key("fields"); Values.Fields(j, ts, 0);
            j.EndObj();
        }

        private static void Family(Json j, GameObject go, Vector3 me, Tally tally)
        {
            if (go == null) { j.Null(); return; }
            Vector3 p = go.transform.position;
            Component c = GameRefs.SpawnMutants != null ? go.GetComponent(GameRefs.SpawnMutants) : null;
            string kind = Flags(c, GameRefs.FamilyFlags, GameRefs.FamilyFlagNames);
            tally.Add("family", kind);
            j.Obj().KV("name", go.name).KV("active", go.activeSelf)
                .KV("dist25", (int)(Vector3.Distance(p, me) / 25f)).KV("kind", kind);
            j.Key("fields"); Values.Fields(j, c, 0);
            j.EndObj();
        }

        /// The names of the true bool fields, "+"-joined ("" = none set; "?" = no object).
        private static string Flags(object obj, FieldInfo[] fields, string[] names)
        {
            if (obj == null || IsDestroyed(obj)) return "?";
            string s = "";
            for (int i = 0; i < fields.Length; i++)
            {
                object v = GameRefs.Of(fields[i], obj);
                if (v is bool && (bool)v) s += (s.Length > 0 ? "+" : "") + names[i];
            }
            return s.Length > 0 ? s : "plain";
        }

        // ---------------------------------------------------------- 10 (greebles)
        // What each greeble zone drew: every live instance by kind (its
        // GameObject name up to "(Clone)"), per-slot spawned / destroyed, and
        // the manager's saved per-slot state bytes over every zone (loaded or not).
        private sealed class Greebles
        {
            public int Zones, Visible, Slots, Drawn, Spawned, Destroyed;
            public readonly Tally Kinds = new Tally();

            public void Add(object zone)
            {
                Zones++;
                object vis = GameRefs.Of(GameRefs.GzVisible, zone);
                if (vis is bool && (bool)vis) Visible++;
                Array inst = GameRefs.Of(GameRefs.GzInstances, zone) as Array;
                if (inst != null)
                {
                    Slots += inst.Length;
                    for (int i = 0; i < inst.Length; i++)
                    {
                        GameObject g = inst.GetValue(i) as GameObject;
                        if (g == null) continue;   // empty slot or destroyed
                        Drawn++;
                        Kinds.Add("kind", Kind(g.name));
                    }
                }
                Array data = GameRefs.Of(GameRefs.GzInstanceData, zone) as Array;
                if (data != null)
                    for (int i = 0; i < data.Length; i++)
                    {
                        object d = data.GetValue(i);
                        object s = GameRefs.Of(GameRefs.GidSpawned, d);
                        object x = GameRefs.Of(GameRefs.GidDestroyed, d);
                        if (s is bool && (bool)s) Spawned++;
                        if (x is bool && (bool)x) Destroyed++;
                    }
            }

            private static string Kind(string name)
            {
                if (name == null) return "null";
                int c = name.IndexOf("(Clone)", StringComparison.Ordinal);
                return (c >= 0 ? name.Substring(0, c) : name).Trim();
            }

            public void Write(Json j)
            {
                j.Key("greebles").Obj().KV("zones", Zones).KV("visible", Visible).KV("slots", Slots).KV("drawn", Drawn)
                    .KV("spawned", Spawned).KV("destroyed", Destroyed);
                Kinds.Write(j);
                // The manager's saved state: every zone's slot bytes, as a histogram.
                Tally saved = new Tally();
                int zones = 0;
                object mgr = GameRefs.Get(GameRefs.GreebleZonesManager);
                Array all = IsDestroyed(mgr) ? null : GameRefs.Of(GameRefs.GzmData, mgr) as Array;
                if (all != null)
                    for (int i = 0; i < all.Length; i++)
                    {
                        byte[] st = GameRefs.Of(GameRefs.GzdState, all.GetValue(i)) as byte[];
                        if (st == null) continue;
                        zones++;
                        for (int k = 0; k < st.Length; k++) saved.Add("saved_state", st[k].ToString());
                    }
                j.KV("saved_zones", zones);
                saved.Write(j);
                j.EndObj();
            }
        }

        // ---------------------------------------------------------- 9, 10, 13
        private static readonly string[] ExcludedAssemblies = { "ForestOverlay", "BepInEx", "ParitySampler", "0Harmony", "MonoMod" };

        private static void Census(Json j)
        {
            Dictionary<Type, int> counts = new Dictionary<Type, int>();
            Dictionary<Type, Dictionary<string, int>> cells = new Dictionary<Type, Dictionary<string, int>>();
            for (int i = 0; i < GameRefs.CellTypes.Length; i++)
                if (GameRefs.CellTypes[i] != null) cells[GameRefs.CellTypes[i]] = new Dictionary<string, int>();
            int excluded = 0;
            Greebles greebles = new Greebles();
            UnityEngine.Object[] all = UnityEngine.Object.FindObjectsOfType(typeof(MonoBehaviour));
            for (int i = 0; i < all.Length; i++)
            {
                Type t = all[i].GetType();
                if (Excluded(t)) { excluded++; continue; }
                if (t == GameRefs.GreebleZone) greebles.Add(all[i]);
                int n;
                counts.TryGetValue(t, out n);
                counts[t] = n + 1;
                Dictionary<string, int> c;
                if (cells.TryGetValue(t, out c))
                {
                    Vector3 p = ((Component)all[i]).transform.position;
                    string key = Mathf.FloorToInt(p.x / Cell) + "," + Mathf.FloorToInt(p.z / Cell);
                    c.TryGetValue(key, out n);
                    c[key] = n + 1;
                }
            }
            List<string> names = new List<string>();
            Dictionary<string, int> byName = new Dictionary<string, int>();
            foreach (KeyValuePair<Type, int> kv in counts)
            {
                string name = kv.Key.FullName;
                if (!byName.ContainsKey(name)) names.Add(name);
                int n;
                byName.TryGetValue(name, out n);
                byName[name] = n + kv.Value;
            }
            names.Sort(StringComparer.Ordinal);
            j.Key("census").Obj().KV("monobehaviours", all.Length).KV("excluded", excluded);
            j.KV("gameobjects", UnityEngine.Object.FindObjectsOfType(typeof(GameObject)).Length);
            UnityCount(j, "lights", typeof(Light));
            UnityCount(j, "rigidbodies", typeof(Rigidbody));
            UnityCount(j, "audio_sources", typeof(AudioSource));
            UnityCount(j, "animators", typeof(Animator));
            UnityCount(j, "particle_systems", typeof(ParticleSystem));
            j.Key("by_type").Obj();
            for (int i = 0; i < names.Count; i++) j.KV(names[i], byName[names[i]]);
            j.EndObj().EndObj();

            j.Key("cells").Obj().KV("size_m", Cell);
            foreach (KeyValuePair<Type, Dictionary<string, int>> kv in cells)
            {
                j.Key(kv.Key.FullName).Obj();
                List<string> keys = new List<string>(kv.Value.Keys);
                keys.Sort(StringComparer.Ordinal);
                for (int i = 0; i < keys.Count; i++) j.KV(keys[i], kv.Value[keys[i]]);
                j.EndObj();
            }
            j.EndObj();
            greebles.Write(j);
        }

        private static void UnityCount(Json j, string key, Type t)
        {
            j.KV(key, UnityEngine.Object.FindObjectsOfType(t).Length);
        }

        private static bool Excluded(Type t)
        {
            string a = t.Assembly.GetName().Name;
            for (int i = 0; i < ExcludedAssemblies.Length; i++)
                if (a.StartsWith(ExcludedAssemblies[i], StringComparison.Ordinal)) return true;
            return false;
        }

        // ---------------------------------------------------------- 12
        private static void Engine(Json j)
        {
            j.Key("engine").Obj();
            j.KV("fixedDeltaTime", UnityEngine.Time.fixedDeltaTime).KV("maximumDeltaTime", UnityEngine.Time.maximumDeltaTime)
                .KV("timeScale", UnityEngine.Time.timeScale).KV("captureFramerate", UnityEngine.Time.captureFramerate)
                .KV("maximumParticleDeltaTime", UnityEngine.Time.maximumParticleDeltaTime);
            j.Key("gravity"); Values.Write(j, Physics.gravity, 0);
            j.KV("defaultContactOffset", Physics.defaultContactOffset).KV("bounceThreshold", Physics.bounceThreshold)
                .KV("sleepThreshold", Physics.sleepThreshold).KV("defaultSolverIterations", Physics.defaultSolverIterations)
                .KV("defaultSolverVelocityIterations", Physics.defaultSolverVelocityIterations)
                .KV("queriesHitTriggers", Physics.queriesHitTriggers);
            j.KV("quality", QualitySettings.GetQualityLevel()).KV("vSyncCount", QualitySettings.vSyncCount)
                .KV("lodBias", QualitySettings.lodBias).KV("maximumLODLevel", QualitySettings.maximumLODLevel)
                .KV("shadowDistance", QualitySettings.shadowDistance).KV("pixelLightCount", QualitySettings.pixelLightCount)
                .KV("antiAliasing", QualitySettings.antiAliasing).KV("masterTextureLimit", QualitySettings.masterTextureLimit)
                .KV("anisotropicFiltering", QualitySettings.anisotropicFiltering.ToString())
                .KV("particleRaycastBudget", QualitySettings.particleRaycastBudget)
                .KV("maxQueuedFrames", QualitySettings.maxQueuedFrames).KV("shadowCascades", QualitySettings.shadowCascades)
                .KV("softParticles", QualitySettings.softParticles).KV("realtimeReflectionProbes", QualitySettings.realtimeReflectionProbes);
            j.KV("fog", RenderSettings.fog).KV("fogMode", RenderSettings.fogMode.ToString())
                .KV("fogDensity", RenderSettings.fogDensity).KV("ambientMode", RenderSettings.ambientMode.ToString())
                .KV("ambientIntensity", RenderSettings.ambientIntensity).KV("reflectionIntensity", RenderSettings.reflectionIntensity);
            j.Key("fogColor"); Values.Write(j, RenderSettings.fogColor, 0);
            j.Key("ambientLight"); Values.Write(j, RenderSettings.ambientLight, 0);
            j.KV("skybox", RenderSettings.skybox != null ? RenderSettings.skybox.name : null);
            j.KV("targetFrameRate", Application.targetFrameRate).KV("runInBackground", Application.runInBackground)
                .KV("screen", Screen.width + "x" + Screen.height).KV("fullScreen", Screen.fullScreen);
            j.Key("cameras").Arr();
            UnityEngine.Object[] cams = UnityEngine.Object.FindObjectsOfType(typeof(Camera));
            List<string> rows = new List<string>();
            for (int i = 0; i < cams.Length; i++)
            {
                Camera c = (Camera)cams[i];
                rows.Add(c.name + "|" + c.enabled + "|" + c.cullingMask + "|" + c.depth);
            }
            rows.Sort(StringComparer.Ordinal);
            for (int i = 0; i < rows.Count; i++) j.Val(rows[i]);
            j.EndArr();
            j.EndObj();
        }

        // ---------------------------------------------------------- 14
        private static void Events(Json j)
        {
            j.Key("events").Obj();
            Dictionary<object, string> names = EventNames();
            Type reg = GameRefs.EventRegistry;
            bool? safe = reg != null ? Statics.SafeToRead(reg) : null;
            if (reg == null || safe != true)
                j.KV("registries", reg == null ? "EventRegistry not found" : "cctor not run");
            else
            {
                FieldInfo[] fs = reg.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                FieldInfo subsF = Values.Find(reg, "_eventSubscriptions");
                for (int r = 0; r < fs.Length; r++)
                {
                    if (fs[r].FieldType != reg) continue;
                    object registry = fs[r].GetValue(null);
                    IDictionary subs = registry != null && subsF != null ? subsF.GetValue(registry) as IDictionary : null;
                    j.Key(fs[r].Name).Obj();
                    if (subs != null)
                    {
                        List<string> rows = new List<string>();
                        int live = 0, dead = 0;
                        foreach (DictionaryEntry e in subs)
                        {
                            IList calls = Values.Field(e.Value, "_callbacks") as IList;
                            int n = calls != null ? calls.Count : -1, d = 0;
                            if (calls != null)
                                for (int i = 0; i < calls.Count; i++)
                                {
                                    Delegate del = calls[i] as Delegate;
                                    if (del != null && IsDead(del.Target)) d++;
                                }
                            live += n - d;
                            dead += d;
                            string key;
                            if (e.Key == null || !names.TryGetValue(e.Key, out key)) key = KeyName(e.Key);
                            rows.Add(key + "=" + (n - d) + "/" + d);
                        }
                        rows.Sort(StringComparer.Ordinal);
                        j.KV("events", subs.Count).KV("live", live).KV("dead", dead).Key("each").Arr();
                        for (int i = 0; i < rows.Count; i++) j.Val(rows[i]);
                        j.EndArr();
                    }
                    j.EndObj();
                }
            }
            // TreeHealth.OnTreeCutDown (UnityEvent): runtime listeners, dead ones.
            object evt = GameRefs.Get(GameRefs.TreeCutDown);
            FieldInfo callsF = Values.Find(typeof(UnityEngine.Events.UnityEventBase), "m_Calls");
            object callList = evt != null && callsF != null ? callsF.GetValue(evt) : null;
            IList runtime = callList != null ? Values.Field(callList, "m_RuntimeCalls") as IList : null;
            if (runtime != null)
            {
                int dead = 0;
                for (int i = 0; i < runtime.Count; i++)
                {
                    Delegate d = CallDelegate(runtime[i]);
                    if (d != null && IsDead(d.Target)) dead++;
                }
                j.KV("tree_cut_down", (runtime.Count - dead) + "/" + dead);
            }
            j.EndObj();
        }

        // TfEvent's static keys by reference, for readable event names.
        private static Dictionary<object, string> EventNames()
        {
            Dictionary<object, string> d = new Dictionary<object, string>();
            Type t = GameRefs.TfEvent;
            if (t == null || Statics.SafeToRead(t) != true) return d;
            FieldInfo[] fs = t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < fs.Length; i++)
            {
                if (fs[i].IsLiteral) continue;
                object v = fs[i].GetValue(null);
                if (v != null && !v.GetType().IsValueType && !d.ContainsKey(v)) d[v] = fs[i].Name;
            }
            return d;
        }

        private static string KeyName(object k)
        {
            if (k == null) return "null";
            Type t = k.GetType();
            if (t.IsPrimitive || t.IsEnum || t == typeof(string)) return k.ToString();
            return "obj:" + t.Name;
        }

        private static Delegate CallDelegate(object call)
        {
            if (call == null) return null;
            return Values.Field(call, "Delegate") as Delegate;
        }

        // A destroyed Unity object, or a compiler closure holding one.
        private static bool IsDead(object target)
        {
            if (target == null) return false;
            UnityEngine.Object u = target as UnityEngine.Object;
            if (!ReferenceEquals(u, null)) return u == null;
            Type t = target.GetType();
            if (t.Name.IndexOf('<') < 0) return false;
            FieldInfo[] fs = Values.InstanceFields(t);
            for (int i = 0; i < fs.Length; i++)
            {
                if (!typeof(UnityEngine.Object).IsAssignableFrom(fs[i].FieldType)) continue;
                UnityEngine.Object held = fs[i].GetValue(target) as UnityEngine.Object;
                if (!ReferenceEquals(held, null) && held == null) return true;
            }
            return false;
        }

        // ---------------------------------------------------------- 11 (PlayMaker globals)
        private static void PlayMakerGlobals(Json j)
        {
            object g = GameRefs.Get(GameRefs.PlayMakerGlobalsInstance);
            j.Key("playmaker_globals");
            if (g == null || IsDestroyed(g)) { j.Null(); return; }
            Values.Fields(j, Values.Field(g, "variables"), 0);
        }

        // ---------------------------------------------------------- helpers
        public static Vector3 PlayerPos()
        {
            Transform tr = GameRefs.Get(GameRefs.PlayerTransform) as Transform;
            return tr != null ? tr.position : Vector3.zero;
        }

        public static bool IsDestroyed(object o)
        {
            UnityEngine.Object u = o as UnityEngine.Object;
            return !ReferenceEquals(u, null) && u == null;
        }
    }
}
