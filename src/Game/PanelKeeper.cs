using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Puts the caves' wooden panels back as they were at capture (runner
    // maks: axe clips chip a panel a little each time, so over in-place
    // restores it wore down and broke - "it breaks when you try without
    // the restore").
    //
    // WHY (IL): a panel is BreakWoodSimple - `int Health`; Hit(damage)
    // subtracts and at <= 0 calls CutDown, which frees its three pieces
    // (Cut1..3: unparented, pushed) and Destroy()s the panel. Every panel
    // is listed in the scene-authored CoopWoodPlanks.Instance.Planks. An
    // in-place restore leaves Health alone, and a destroyed scene object
    // cannot be brought back by the serializer (like a taken pickup).
    //
    // (Not quite every panel: 36 are outside the list, T-1090 below.)
    //
    // WHAT: the capture lists every live panel's health by position
    // (`panels` header). While armed (savestates in use this session, as
    // PickupKeeper), a prefix on CutDown first copies the whole panel,
    // pieces in place, under an inactive holder - inactive so the copy
    // does not wake - and lets the game break the original as usual. An
    // in-place restore then sets each listed panel's health, and for one
    // that broke since, moves its copy back into place and deletes the
    // flying pieces. A load restore only sets health.
    //
    // THE LOOK (IL, v0.24.23; runner maks: "panel stays damaged"): Hit only
    // subtracts Health; LocalizedHit turns every board (renderer) within
    // 4 m of the hit by -1..0 degrees per axis, and nothing turns it back.
    // So a healed panel had full health and crooked boards. Prefixes on
    // Hit / LocalizedHit record a panel's health and board rotations the
    // first time it is hit (untouched); a restore straightens a panel -
    // or a rebuilt copy - that was untouched at capture (captured health
    // = that health). A panel chipped before the capture keeps its tilt.
    //
    // ONE COPY PER BREAK (v0.24.123; runner Tom: "the panel would not
    // break", 222 panels "kept" in one session): a swing hits a panel's
    // two box colliders in one physics step, so Hit - and CutDown - run
    // twice before the Destroy lands. The second copy was taken after the
    // game had unparented the pieces: no pieces of its own, Cut1..3 on the
    // flying ones. The restore put that one back (newest first) and
    // deleted the pieces, so its next CutDown threw on Cut1 before the
    // Destroy - a panel that never broke and logged "broke" on every hit.
    // Now a panel is copied once (by instance id), a copy without its
    // pieces is never put back, and the other copies of a rebuilt panel
    // are dropped.
    // ------------------------------------------------------------------
    public sealed class PanelKeeper
    {
        private sealed class Kept
        {
            public GameObject Spare;
            public Transform Parent;
            public bool HadParent;        // Parent was set: gone later = its scene unloaded
            public Vector3 LocalPosition;
            public Quaternion LocalRotation;
            public Vector3 LocalScale;
            public int Index;
            public string Key;
            public long Pos;              // Key as Data/PositionKey
            public GameObject[] Pieces;
            public Untouched Look;
            public int At;                // PickupKeeper.Now() when it broke
            public TakenSpans Gone;       // its earlier breaks a restore undid; null = none
        }

        // Panels a restore put back (instance id of the copy standing now) ->
        // when they were broken: a restore of a capture made in between
        // breaks them again.
        private static readonly Dictionary<int, TakenSpans> PutBacks = new Dictionary<int, TakenSpans>();

        /// A panel before its first hit: health and every board's rotation,
        /// by path under the panel (so a copy can be straightened too).
        private sealed class Untouched
        {
            public Component Panel;
            public int Health;
            public string[] Paths;
            public Quaternion[] Rotations;
        }

        private static readonly List<Kept> KeptList = new List<Kept>();
        private static readonly Dictionary<int, Untouched> Looks = new Dictionary<int, Untouched>();
        // Panels already copied (instance ids): CutDown's second call in
        // the same frame must not copy a half-broken panel.
        private static readonly HashSet<int> Copied = new HashSet<int>();
        private static ManualLogSource _log;
        private static GameObject _holder;

        private static Type _woodType;
        private static FieldInfo _health;
        private static FieldInfo[] _cuts;
        private static FieldInfo _instance;   // static CoopWoodPlanks.Instance
        private static FieldInfo _planks;     // CoopWoodPlanks.Planks

        private Harmony _harmony;

        public string Status { get; private set; }
        public int KeptCount { get { return KeptList.Count; } }

        public PanelKeeper(ManualLogSource log)
        {
            _log = log;
            Status = "not installed";
        }

        public void Install(string harmonyId)
        {
            Current = this;
            BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            _woodType = GameBridge.FindGameType("BreakWoodSimple");
            Type planks = GameBridge.FindGameType("CoopWoodPlanks");
            if (_woodType == null || planks == null) { Status = "BreakWoodSimple / CoopWoodPlanks not found"; _log.LogWarning("PanelKeeper: " + Status); return; }

            _health = _woodType.GetField("Health", inst);
            _cuts = new[] { _woodType.GetField("Cut1", inst), _woodType.GetField("Cut2", inst), _woodType.GetField("Cut3", inst) };
            _instance = planks.GetField("Instance", stat);
            _planks = planks.GetField("Planks", inst);

            MethodInfo cutDown = _woodType.GetMethod("CutDown", inst, null, Type.EmptyTypes, null);
            _cutDown = cutDown;
            MethodInfo hit = _woodType.GetMethod("Hit", inst, null, new[] { typeof(int) }, null);
            MethodInfo localizedHit = null;
            MethodInfo[] all = _woodType.GetMethods(inst);
            for (int i = 0; i < all.Length; i++)
                if (all[i].Name == "LocalizedHit" && all[i].GetParameters().Length == 1) localizedHit = all[i];
            if (cutDown == null || _health == null || _instance == null || _planks == null)
            {
                Status = "CutDown / fields not found";
                _log.LogWarning("PanelKeeper: " + Status);
                return;
            }

            try
            {
                _harmony = new Harmony(harmonyId + ".panels");
                if (!_sceneHooks)
                {
                    UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
                    UnityEngine.SceneManagement.SceneManager.sceneUnloaded += OnSceneUnloaded;
                    _sceneHooks = true;
                }
                _harmony.Patch(cutDown, new HarmonyMethod(typeof(PanelKeeper).GetMethod("CutDownPrefix",
                    BindingFlags.Static | BindingFlags.NonPublic)));
                HarmonyMethod record = new HarmonyMethod(typeof(PanelKeeper).GetMethod("RecordPrefix",
                    BindingFlags.Static | BindingFlags.NonPublic));
                int looks = 0;
                if (hit != null) { _harmony.Patch(hit, record); looks++; }
                if (localizedHit != null) { _harmony.Patch(localizedHit, record); looks++; }
                Status = "hooked (look " + looks + "/2)";
            }
            catch (Exception ex)
            {
                Status = "Harmony: " + ex.Message;
            }
            _log.LogInfo("PanelKeeper: " + Status + ".");
        }

        public void Uninstall()
        {
            if (ReferenceEquals(Current, this)) Current = null;
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            if (_sceneHooks)
            {
                UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
                UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= OnSceneUnloaded;
                _sceneHooks = false;
            }
            UnlistedPanels.Clear();
            _unlistedScanned = false;
            KeptList.Clear();
            Looks.Clear();
            Copied.Clear();
            PutBacks.Clear();
        }

        // Before the first hit changes anything. Never throws into the game.
        private static void RecordPrefix(object __instance)
        {
            if (!PickupKeeper.Armed) return;
            try
            {
                Component wood = __instance as Component;
                if (wood == null || Looks.ContainsKey(wood.GetInstanceID())) return;
                Transform root = wood.transform;
                Renderer[] rs = root.GetComponentsInChildren<Renderer>();
                Untouched u = new Untouched();
                u.Panel = wood;
                u.Health = (int)_health.GetValue(wood);
                u.Paths = new string[rs.Length];
                u.Rotations = new Quaternion[rs.Length];
                for (int i = 0; i < rs.Length; i++)
                {
                    u.Paths[i] = PathUnder(rs[i].transform, root);
                    u.Rotations[i] = rs[i].transform.localRotation;
                }
                Looks[wood.GetInstanceID()] = u;
            }
            catch (Exception) { }
        }

        private static string PathUnder(Transform t, Transform root)
        {
            string path = "";
            for (Transform c = t; c != null && c != root; c = c.parent)
                path = c.GetSiblingIndex().ToString(CultureInfo.InvariantCulture) + (path.Length > 0 ? "/" + path : "");
            return path;
        }

        /// Sets the recorded board rotations on `root` (the panel or its
        /// copy). Returns whether anything was turned back.
        private static bool Straighten(Transform root, Untouched u)
        {
            bool any = false;
            for (int i = 0; i < u.Paths.Length; i++)
            {
                Transform t = root;
                if (u.Paths[i].Length > 0)
                {
                    string[] steps = u.Paths[i].Split('/');
                    for (int s = 0; s < steps.Length && t != null; s++)
                    {
                        int idx = int.Parse(steps[s], CultureInfo.InvariantCulture);
                        t = idx < t.childCount ? t.GetChild(idx) : null;
                    }
                }
                if (t == null || t.localRotation == u.Rotations[i]) continue;
                t.localRotation = u.Rotations[i];
                any = true;
            }
            return any;
        }

        // Never throws into the game; never skips the original.
        private static void CutDownPrefix(object __instance)
        {
            if (!PickupKeeper.Armed) return;
            try
            {
                Component wood = __instance as Component;
                if (wood == null || !Copied.Add(wood.GetInstanceID())) return;
                GameObject go = wood.gameObject;
                Transform t = go.transform;

                // Under an inactive holder the copy does not wake (no Awake,
                // no OnEnable) until it is moved back into the scene.
                if (_holder == null)
                {
                    _holder = new GameObject("ForestOverlay_PanelSpares");
                    _holder.SetActive(false);
                }

                Kept k = new Kept();
                k.Spare = UnityEngine.Object.Instantiate(go, _holder.transform) as GameObject;
                k.Parent = t.parent;
                k.HadParent = t.parent != null;
                k.LocalPosition = t.localPosition;
                k.LocalRotation = t.localRotation;
                k.LocalScale = t.localScale;
                k.Index = IndexOf(wood);
                k.Key = Key(t.position);
                k.Pos = PositionKey.Of(t.position.x, t.position.y, t.position.z);
                Looks.TryGetValue(wood.GetInstanceID(), out k.Look);
                Looks.Remove(wood.GetInstanceID());
                k.At = PickupKeeper.Now();
                PutBacks.TryGetValue(wood.GetInstanceID(), out k.Gone);
                PutBacks.Remove(wood.GetInstanceID());
                k.Pieces = new GameObject[_cuts.Length];
                for (int i = 0; i < _cuts.Length; i++)
                    if (_cuts[i] != null) k.Pieces[i] = _cuts[i].GetValue(__instance) as GameObject;

                if (k.Spare == null) return;
                k.Spare.name = go.name;
                KeptList.Add(k);
                _log.LogInfo("PanelKeeper: panel " + k.Key + " broke; kept for a restore (" + KeptList.Count + " kept).");
            }
            catch (Exception ex)
            {
                _log.LogWarning("PanelKeeper: keeping a panel failed: " + ex.Message);
            }
        }

        // --- a replay's breaks (T-1075) ---------------------------------------------------

        private static MethodInfo _cutDown;

        /// The installed keeper, for a replay (Modules/PracticeRunModule.Actors).
        public static PanelKeeper Current;

        /// A break made now can be put back: the spare copy is taken only
        /// while the savestates are armed.
        public static bool CanPutBack { get { return Current != null && _cutDown != null && PickupKeeper.Armed; } }

        /// The live panel nearest `p` within `within` metres, the game's
        /// list and the ones it leaves out; null when none is loaded there.
        public Component Nearest(Vector3 p, float within)
        {
            Array planks = Planks();
            if (planks == null) return null;
            Component best = null;
            float bestD = within * within;
            for (int i = 0; i < planks.Length; i++)
            {
                Component c = planks.GetValue(i) as Component;
                if (c == null) continue;
                float d = (c.transform.position - p).sqrMagnitude;
                if (d <= bestD) { bestD = d; best = c; }
            }
            List<Component> unlisted = Unlisted(planks);
            for (int i = 0; i < unlisted.Count; i++)
            {
                Component c = unlisted[i];
                if (c == null) continue;
                float d = (c.transform.position - p).sqrMagnitude;
                if (d <= bestD) { bestD = d; best = c; }
            }
            return best;
        }

        /// Breaks a panel the game's own way (BreakWoodSimple.CutDown, as a
        /// hit at health 0 does: pieces, sound; PC 2026-12-22: a restore put
        /// 5 of 5 back). False when it could not.
        public bool Break(Component panel)
        {
            if (panel == null || !CanPutBack) return false;
            try { _cutDown.Invoke(panel, null); return true; }
            catch (Exception e)
            {
                _log.LogWarning("PanelKeeper: a replay's break failed: " + (e.InnerException ?? e).Message);
                return false;
            }
        }

        /// One live panel's entry as Snapshot writes it; null when it cannot be read.
        public string Entry(Component panel)
        {
            if (panel == null || _health == null) return null;
            try
            {
                Vector3 pos = panel.transform.position;
                return SavestateFile.PickupKey((int)_health.GetValue(panel), pos.x, pos.y, pos.z);
            }
            catch (Exception) { return null; }
        }

        /// Every live panel's health, as "health@x,y,z" (the pickup key's
        /// format, with the health where the item id goes).
        public void Snapshot(List<string> entries)
        {
            Array planks = Planks();
            if (planks == null) return;

            for (int i = 0; i < planks.Length; i++)
            {
                Component p = planks.GetValue(i) as Component;
                if (p == null) continue;
                Vector3 pos = p.transform.position;
                entries.Add(SavestateFile.PickupKey((int)_health.GetValue(p), pos.x, pos.y, pos.z));
            }
            // The panels the game's list leaves out (T-1090), looked for
            // afresh: a capture is the runner's own key press.
            _unlistedScanned = false;
            List<Component> unlisted = Unlisted(planks);
            for (int i = 0; i < unlisted.Count; i++)
            {
                Vector3 pos = unlisted[i].transform.position;
                entries.Add(SavestateFile.PickupKey((int)_health.GetValue(unlisted[i]), pos.x, pos.y, pos.z));
            }
        }

        // THE PANELS THE LIST LEAVES OUT (T-1090; probe, 2026-12-22,
        // game-notes *A cannibal as a replay sees it*): 36 BreakWoodSimple
        // panels (CIE_Props/CIE_LowerRoom/Plank2 ..., around (-1297, -181,
        // 1225)) are not in CoopWoodPlanks.Planks. The capture never listed
        // them, so the restore skipped their kept copies: one broken stayed
        // broken. They are found by one scan of the loaded scene
        // (FindObjectsOfType, live objects only - the spares sit under an
        // inactive holder and are not found), at each capture and at the
        // first restore after any scene loaded or unloaded (a cave's props
        // stream in and out with the cave: the panels found before are
        // gone, new ones stand there); a quick load with no such change
        // since walks the cached ones. The two surface scenes a quick load
        // itself reloads (greebles, story spots: StreamedScenes.KeepsLookups)
        // do not count - else every surface quick load would scan again
        // (a walk of the main scene is 20-25 ms, game-notes). That neither
        // holds a panel is taken from what they are (the 36 are a cave's
        // props, CIE_Props), not read in game.
        private static readonly List<Component> UnlistedPanels = new List<Component>();
        private static bool _unlistedScanned;
        private static bool _sceneHooks;

        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m)
        {
            if (!StreamedScenes.KeepsLookups(s.name)) _unlistedScanned = false;
        }

        private static void OnSceneUnloaded(UnityEngine.SceneManagement.Scene s)
        {
            if (!StreamedScenes.KeepsLookups(s.name)) _unlistedScanned = false;
        }

        private static List<Component> Unlisted(Array planks)
        {
            if (_unlistedScanned)
            {
                for (int i = UnlistedPanels.Count - 1; i >= 0; i--)
                    if (UnlistedPanels[i] == null) UnlistedPanels.RemoveAt(i);
                return UnlistedPanels;
            }
            _unlistedScanned = true;
            UnlistedPanels.Clear();
            try
            {
                HashSet<int> listed = new HashSet<int>();
                for (int i = 0; planks != null && i < planks.Length; i++)
                {
                    Component p = planks.GetValue(i) as Component;
                    if (p != null) listed.Add(p.GetInstanceID());
                }
                UnityEngine.Object[] all = UnityEngine.Object.FindObjectsOfType(_woodType);
                for (int i = 0; i < all.Length; i++)
                {
                    Component c = all[i] as Component;
                    if (c != null && !listed.Contains(c.GetInstanceID())) UnlistedPanels.Add(c);
                }
                if (UnlistedPanels.Count > 0)
                    _log.LogInfo("PanelKeeper: " + UnlistedPanels.Count + " panel(s) outside the game's own list are kept too.");
            }
            catch (Exception ex) { _log.LogWarning("PanelKeeper: looking for unlisted panels failed: " + ex.Message); }
            return UnlistedPanels;
        }

        /// One line describing the panel nearest `from` and everything under
        /// it: path, active, components, rigidbodies. Diagnostic for the
        /// author's "half-repaired" panels (v0.24.7): after a restore a hit
        /// panel still looked crooked, its crossed boards on the floor, and
        /// nothing in IL but BreakWoodSimple breaks a panel - so which
        /// children move, and are they physics bodies?
        public string DescribeNearest(Vector3 from)
        {
            Array planks = Planks();
            if (planks == null) return null;

            Component best = null;
            float bestSq = 30f * 30f;
            for (int i = 0; i < planks.Length; i++)
            {
                Component p = planks.GetValue(i) as Component;
                if (p == null) continue;
                float d = (p.transform.position - from).sqrMagnitude;
                if (d < bestSq) { bestSq = d; best = p; }
            }
            if (best == null) return null;

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append("health ").Append((int)_health.GetValue(best)).Append(", ")
              .Append(Mathf.Sqrt(bestSq).ToString("0.0", CultureInfo.InvariantCulture)).Append(" m away: ");
            Transform root = best.transform;
            if (root.parent != null) sb.Append("parent '").Append(root.parent.name).Append("' ");
            Describe(root, root, sb, 0);
            return sb.ToString();
        }

        private static void Describe(Transform t, Transform root, System.Text.StringBuilder sb, int depth)
        {
            if (depth > 4) return;
            sb.Append(depth == 0 ? "" : "; ").Append(new string('>', depth)).Append(t.name);
            if (!t.gameObject.activeSelf) sb.Append(" (off)");
            if (t != root)
            {
                Vector3 lp = t.localPosition;
                sb.Append(" @").Append(lp.x.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
                  .Append(lp.y.ToString("0.00", CultureInfo.InvariantCulture)).Append(',')
                  .Append(lp.z.ToString("0.00", CultureInfo.InvariantCulture));
            }
            Component[] cs = t.GetComponents<Component>();
            sb.Append(" [");
            for (int i = 0; i < cs.Length; i++)
            {
                if (cs[i] == null || cs[i] is Transform) continue;
                sb.Append(cs[i].GetType().Name);
                Rigidbody rb = cs[i] as Rigidbody;
                if (rb != null) sb.Append(rb.isKinematic ? "(kinematic)" : "(dynamic)");
                sb.Append(' ');
            }
            sb.Append(']');
            for (int c = 0; c < t.childCount; c++) Describe(t.GetChild(c), root, sb, depth + 1);
        }

        /// Sets each captured panel's health; with `rebuild`, also puts back
        /// the ones that broke since (in place only - a load has fresh
        /// panels). Returns a note for the log line, "" when there is
        /// nothing to say.
        public string Restore(List<string> captured, bool rebuild)
        {
            if (captured == null) return "";
            Array planks = Planks();
            if (planks == null) return "panels: none in this scene";

            // By number, not text (Data/PositionKey, T-0202: the text was
            // ~0.9 MB of garbage a restore over the 490 panels).
            Dictionary<long, int> want = new Dictionary<long, int>();
            for (int i = 0; i < captured.Count; i++)
            {
                int h;
                long pos;
                if (PositionKey.TryParseEntry(captured[i], out h, out pos)) want[pos] = h;
            }

            int healed = 0, rebuilt = 0, straightened = 0, dropped = 0, again = 0;
            HashSet<long> seen = new HashSet<long>();

            List<Component> unlisted = Unlisted(planks);
            for (int i = 0; i < planks.Length + unlisted.Count; i++)
            {
                Component p = i < planks.Length ? planks.GetValue(i) as Component : unlisted[i - planks.Length];
                if (p == null) continue;
                Vector3 at = p.transform.position;
                long key = PositionKey.Of(at.x, at.y, at.z);
                seen.Add(key);

                int h;
                if (!want.TryGetValue(key, out h))
                {
                    TakenSpans gone;
                    if (rebuild && PutBacks.TryGetValue(p.GetInstanceID(), out gone) &&
                        gone.Covers(PickupKeeper.RestoredMark) && BreakAgain(p)) again++;
                    continue;
                }
                Untouched u;
                if (Looks.TryGetValue(p.GetInstanceID(), out u) && u.Health == h && Straighten(p.transform, u))
                    straightened++;
                if ((int)_health.GetValue(p) == h) continue;
                _health.SetValue(p, h);
                healed++;
            }

            if (rebuild)
            {
                for (int i = KeptList.Count - 1; i >= 0; i--)
                {
                    Kept k = KeptList[i];
                    int h;
                    if (k.Spare == null) { KeptList.RemoveAt(i); continue; }
                    if (!want.TryGetValue(k.Pos, out h)) continue;
                    if (seen.Contains(k.Pos) || !HasOwnPieces(k.Spare) || (k.HadParent && k.Parent == null))
                    {
                        // A second copy of a panel already standing, one
                        // taken after its pieces were gone, or one whose
                        // place went with its scene (the cave unloaded; if
                        // it is back, its own fresh panel stands there):
                        // never put back.
                        UnityEngine.Object.Destroy(k.Spare);
                        KeptList.RemoveAt(i);
                        dropped++;
                        continue;
                    }

                    Transform t = k.Spare.transform;
                    t.SetParent(k.Parent, false);
                    t.localPosition = k.LocalPosition;
                    t.localRotation = k.LocalRotation;
                    t.localScale = k.LocalScale;

                    Component wood = k.Spare.GetComponent(_woodType);
                    if (wood != null)
                    {
                        _health.SetValue(wood, h);
                        if (k.Index >= 0 && k.Index < planks.Length) planks.SetValue(wood, k.Index);
                        else if (k.Index < 0) UnlistedPanels.Add(wood);   // an unlisted one: the copy is it now
                    }
                    for (int c = 0; c < k.Pieces.Length; c++)
                        if (k.Pieces[c] != null) UnityEngine.Object.Destroy(k.Pieces[c]);
                    if (k.Look != null && k.Look.Health == h && Straighten(t, k.Look)) straightened++;
                    if (k.Look != null && wood != null)
                    {
                        // The copy is the panel now; a later hit and restore
                        // straightens it the same way.
                        k.Look.Panel = wood;
                        Looks[wood.GetInstanceID()] = k.Look;
                    }
                    if (wood != null && k.At >= 0)
                    {
                        if (k.Gone == null) k.Gone = new TakenSpans();
                        k.Gone.Add(k.At, PickupKeeper.Now());
                        PutBacks[wood.GetInstanceID()] = k.Gone;
                    }

                    seen.Add(k.Pos);
                    KeptList.RemoveAt(i);
                    rebuilt++;
                }
            }

            int missing = 0;
            foreach (long key in want.Keys)
                if (!seen.Contains(key)) missing++;

            if (healed == 0 && rebuilt == 0 && missing == 0 && straightened == 0 && dropped == 0 && again == 0) return "";
            return "panels: " + healed + " healed, " + rebuilt + " rebuilt, " + straightened + " straightened" +
                   (again > 0 ? ", " + again + " broken again (broken at capture)" : "") +
                   (dropped > 0 ? ", " + dropped + " spare cop" + (dropped == 1 ? "y" : "ies") + " dropped" : "") +
                   (missing > 0 ? ", " + missing + " broken and not kept" : "");
        }

        // A panel an earlier restore put back that was broken at this capture:
        // gone, as the game's CutDown leaves it, with a copy kept - without
        // its sound and flying pieces.
        private static bool BreakAgain(Component panel)
        {
            int kept = KeptList.Count;
            CutDownPrefix(panel);
            if (KeptList.Count == kept) return false;   // no copy: it stays
            UnityEngine.Object.Destroy(panel.gameObject);
            return true;
        }

        /// Whether a copy still has its three pieces under it (a copy made
        /// after CutDown unparented them points at the flying ones).
        private static bool HasOwnPieces(GameObject spare)
        {
            Component wood = spare.GetComponent(_woodType);
            if (wood == null) return false;
            Transform root = spare.transform;
            for (int i = 0; i < _cuts.Length; i++)
            {
                if (_cuts[i] == null) continue;
                GameObject piece = _cuts[i].GetValue(wood) as GameObject;
                if (piece == null || !piece.transform.IsChildOf(root)) return false;
            }
            return true;
        }

        /// Drops copies a load destroyed: the holder lives in the scene, so
        /// a load takes it and every copy with it.
        public int PruneDestroyed()
        {
            int n = 0;
            List<int> dead = new List<int>();
            foreach (KeyValuePair<int, Untouched> kv in Looks)
                if (kv.Value.Panel == null) dead.Add(kv.Key);
            for (int i = 0; i < dead.Count; i++) Looks.Remove(dead[i]);
            Copied.Clear();
            PutBacks.Clear();
            // A load: the scene's panels are new ones, look again.
            UnlistedPanels.Clear();
            _unlistedScanned = false;
            for (int i = KeptList.Count - 1; i >= 0; i--)
            {
                if (KeptList[i].Spare != null) continue;
                KeptList.RemoveAt(i);
                n++;
            }
            return n;
        }

        private static Array Planks()
        {
            if (_instance == null || _planks == null) return null;
            object owner = _instance.GetValue(null);
            UnityEngine.Object alive = owner as UnityEngine.Object;
            if (alive == null) return null;
            return _planks.GetValue(owner) as Array;
        }

        private static int IndexOf(Component wood)
        {
            Array planks = Planks();
            if (planks == null) return -1;
            for (int i = 0; i < planks.Length; i++)
                if (ReferenceEquals(planks.GetValue(i), wood)) return i;
            return -1;
        }

        private static string Key(Vector3 p)
        {
            string k = SavestateFile.PickupKey(0, p.x, p.y, p.z);
            return k.Substring(k.IndexOf('@') + 1);
        }
    }
}
