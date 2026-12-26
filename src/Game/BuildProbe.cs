using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Dev only, over the bridge, for scripts/all-blueprints.py (T-1586):
    // builds any blueprint of the game's list where it is told, uses what
    // was built, and writes down everything drawn round a place. The same
    // list read in a run and in its replay shows what the replay misses,
    // whatever recorded it.
    //
    //   call static:ForestOverlay.Game.BuildProbe Kinds <file>
    //   ... Heights <x> <z> <reach> <step> <file>
    //   ... Stand <x> <z> <yaw>          the player, on the ground
    //   ... Make <kind>                  the blueprint in the hands
    //   ... Aim <x> <z> <half>           a wall's or floor's corners there
    //   ... Place                        put down
    //   ... Build <x> <z> <radius>       every blueprint there is finished
    //   ... Use <x> <z> <radius> <file>
    //   ... Drawn <x> <z> <radius> <file>
    //   ... Cost <x> <z> <radius> <rounds> <file>
    //   ... Sizes <run> <file>           what a kept run's bytes are
    //
    // Each writes into the world as it stands: a test save only.
    // ------------------------------------------------------------------
    public static class BuildProbe
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const string Creation = "TheForest.Buildings.Creation.";

        // --- what there is ------------------------------------------------------

        /// Each kind: name, has a finished prefab, how many meshes that has, its size.
        public static string Kinds(string file)
        {
            object prefabs = Static("TheForest.Utils.Prefabs", "Instance");
            object constructions = prefabs != null ? Member(prefabs.GetType(), prefabs, "Constructions") : null;
            IEnumerable all = constructions != null ? Member(constructions.GetType(), constructions, "_blueprints") as IEnumerable : null;
            if (all == null) return "no blueprints (load a save first)";
            StringBuilder sb = new StringBuilder();
            int n = 0;
            foreach (object one in all)
            {
                if (one == null) continue;
                object type = PartTable.Read(one, "_type");
                GameObject built = PartTable.Read(one, "_builtPrefab") as GameObject;
                int meshes = 0;
                Bounds box = new Bounds();
                MeshFilter[] filters = built != null ? built.GetComponentsInChildren<MeshFilter>(true) : new MeshFilter[0];
                for (int i = 0; i < filters.Length; i++)
                {
                    if (filters[i].sharedMesh == null) continue;
                    Bounds b = new Bounds(built.transform.InverseTransformPoint(filters[i].transform.TransformPoint(filters[i].sharedMesh.bounds.center)),
                                          Vector3.Scale(filters[i].sharedMesh.bounds.size, filters[i].transform.lossyScale));
                    if (meshes++ == 0) box = b; else box.Encapsulate(b);
                }
                sb.Append(type).Append('|').Append(built != null ? built.name : "").Append('|').Append(meshes).Append('|')
                  .Append(F(Mathf.Max(Mathf.Abs(box.size.x), Mathf.Abs(box.size.z)))).Append('\n');
                n++;
            }
            File.WriteAllText(file, sb.ToString());
            return n + " kinds";
        }

        private static float Ground(float x, float z)
        {
            Terrain t = Terrain.activeTerrain;
            return t != null ? t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y : 0f;
        }

        public static string Heights(float x, float z, float reach, float step, string file)
        {
            StringBuilder sb = new StringBuilder();
            int n = 0;
            for (float a = x - reach; a <= x + reach; a += step)
                for (float b = z - reach; b <= z + reach; b += step, n++)
                    sb.Append(F(a)).Append('|').Append(F(b)).Append('|').Append(F(Ground(a, b))).Append('\n');
            File.WriteAllText(file, sb.ToString());
            return n + " places";
        }

        // --- building -------------------------------------------------------------

        private static object Member(Type t, object of, string member)
        {
            FieldInfo f = t.GetField(member, Any);
            if (f != null) return f.GetValue(of);
            PropertyInfo p = t.GetProperty(member, Any);
            return p != null ? p.GetValue(of, null) : null;
        }

        private static object Static(string type, string member)
        {
            Type t = GameBridge.FindGameType(type);
            return t != null ? Member(t, null, member) : null;
        }

        private static object Local(string member) { return Static("TheForest.Utils.LocalPlayer", member); }

        private static Transform At(object o)
        {
            GameObject g = o as GameObject;
            Component c = o as Component;
            return g != null ? g.transform : c != null ? c.transform : null;
        }

        public static string Stand(float x, float z, float yaw)
        {
            Transform me = Local("Transform") as Transform;
            if (me == null) return "no player";
            me.position = new Vector3(x, Ground(x, z) + 2.6f, z);
            Rigidbody body = me.GetComponent<Rigidbody>();
            if (body != null) body.velocity = Vector3.zero;
            Component turn = Local("MainRotator") as Component;
            if (turn == null) return "stands, not turned";
            // The view is made anew from these each frame.
            string[] rest = { "followAngles", "targetAngles", "followVelocity" };
            for (int i = 0; i < rest.Length; i++)
            {
                FieldInfo f = turn.GetType().GetField(rest[i], Any);
                if (f != null && f.FieldType == typeof(Vector3)) f.SetValue(turn, Vector3.zero);
            }
            turn.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            FieldInfo original = turn.GetType().GetField("originalRotation", Any);
            if (original != null) original.SetValue(turn, Quaternion.Euler(0f, yaw, 0f));
            return "stands";
        }

        private static GameObject Ghost()
        {
            object create = Local("Create");
            return create != null ? PartTable.Read(create, "_currentGhost") as GameObject : null;
        }

        /// Half a second later: Aim, then Place.
        public static string Make(string kind)
        {
            object create = Local("Create");
            MethodInfo m = create != null ? create.GetType().GetMethod("CreateBuilding", Any) : null;
            if (m == null) return "no Create.CreateBuilding";
            m.Invoke(create, new object[] { Enum.Parse(m.GetParameters()[0].ParameterType, kind) });
            GameObject g = Ghost();
            return g != null ? "holds " + g.name : "FAIL no blueprint in the hands";
        }

        /// The corners of one laid out by points (a wall, a floor), round (x, z). One that has its points already keeps them.
        public static string Aim(float x, float z, float half)
        {
            GameObject g = Ghost();
            if (g == null) return "FAIL no blueprint in the hands";
            string did = "";
            MonoBehaviour[] all = g.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null) continue;
                string name = all[i].GetType().Name;
                Transform one = At(PartTable.Read(all[i], "_gate1")), two = At(PartTable.Read(all[i], "_gate2"));
                if (one != null && two != null)
                {
                    one.parent = null;
                    one.position = On(x - half * 2f, z);
                    two.parent = null;
                    two.position = On(x + half * 2f, z);
                    did += " " + name + " gates";
                    continue;
                }
                IList points = PartTable.Read(all[i], "_multiPointsPositions") as IList;
                if (points == null || points.Count > 0) continue;
                bool area = name.StartsWith("Floor", StringComparison.Ordinal) || name.StartsWith("Roof", StringComparison.Ordinal) || name.StartsWith("Foundation", StringComparison.Ordinal);
                bool climbs = name.StartsWith("Stairs", StringComparison.Ordinal);
                if (area)
                {
                    // Level, over its highest corner, and closed.
                    float y = Mathf.Max(Mathf.Max(Ground(x - half, z - half), Ground(x + half, z - half)), Mathf.Max(Ground(x + half, z + half), Ground(x - half, z + half))) + 0.5f;
                    points.Add(new Vector3(x - half, y, z - half));
                    points.Add(new Vector3(x + half, y, z - half));
                    points.Add(new Vector3(x + half, y, z + half));
                    points.Add(new Vector3(x - half, y, z + half));
                    points.Add(new Vector3(x - half, y, z - half));
                }
                else
                {
                    points.Add(On(x - half, z) + (climbs ? Vector3.up * 4f : Vector3.zero));
                    points.Add(On(x + half, z));
                    did += Edge(all[i], points);
                }
                did += " " + name + " " + points.Count + " points";
            }
            return did.Length > 0 ? "aimed:" + did : "nothing to aim";
        }

        // A wall or fence is made of its edges, not its points (WallArchitect.OnPlaced): the one between
        // these two, as LockCurrentPoint makes it. Then it stands still, or the next frame clears it.
        private static string Edge(MonoBehaviour wall, IList points)
        {
            Type t = wall.GetType();
            IList edges = PartTable.Read(wall, "_edges") as IList;
            GameObject under = PartTable.Read(wall, "_wallRoot") as GameObject;
            MethodInfo make = Up(t, "CreateEdge");
            if (edges == null || make == null) return "";
            if (under == null) return " no edge, no _wallRoot";
            FieldInfo pool = Field(t, "_newPool"), still = Field(t, "_autofillmode");
            if (pool != null) pool.SetValue(wall, Activator.CreateInstance(pool.FieldType));
            object edge = make.Invoke(wall, new object[] { points[0], points[1] });
            Transform root = PartTable.Read(edge, "_root") as Transform;
            if (root != null) root.parent = under.transform;
            edges.Add(edge);
            // Filling by itself: no more of the wall is added from its last point to the hands.
            if (still != null) still.SetValue(wall, true);
            wall.enabled = false;
            return " edge";
        }

        private static MethodInfo Up(Type t, string name)
        {
            for (; t != null; t = t.BaseType)
            {
                MethodInfo m = t.GetMethod(name, Any | BindingFlags.DeclaredOnly);
                if (m != null) return m;
            }
            return null;
        }

        private static FieldInfo Field(Type t, string name)
        {
            for (; t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, Any | BindingFlags.DeclaredOnly);
                if (f != null) return f;
            }
            return null;
        }

        private static Vector3 On(float x, float z) { return new Vector3(x, Ground(x, z), z); }

        public static string Place()
        {
            object create = Local("Create");
            GameObject g = Ghost();
            if (g == null) return "FAIL no blueprint in the hands";
            MethodInfo m = create.GetType().GetMethod("PlaceGhost", Any, null, new[] { typeof(bool) }, null);
            if (m == null) return "FAIL no Create.PlaceGhost";
            // Put down so, the game hangs (tasks/notes/pc-2026-12-23h-tester2).
            Vector3 p = g.transform.position;
            if (float.IsNaN(p.x + p.y + p.z) || float.IsInfinity(p.x + p.y + p.z)) return "FAIL " + g.name + " is nowhere; " + Away();
            m.Invoke(create, new object[] { false });
            return "placed " + g.name + " at " + F(g.transform.position.x) + "," + F(g.transform.position.z);
        }

        /// A blueprint the game would not put down goes from the hands.
        public static string Away()
        {
            object create = Local("Create");
            if (Ghost() == null) return "empty hands";
            create.GetType().GetMethod("CancelPlace", Any, null, Type.EmptyTypes, null).Invoke(create, null);
            return "put away";
        }

        public static string Build(float x, float z, float radius)
        {
            Type t = GameBridge.FindGameType(Creation + "Craft_Structure");
            UnityEngine.Object[] all = t != null ? UnityEngine.Object.FindObjectsOfType(t) : new UnityEngine.Object[0];
            string did = "", failed = "";
            for (int i = 0; i < all.Length; i++)
            {
                Component c = (Component)all[i];
                if (c == null || Flat(c.transform.position, x, z) > radius) continue;
                string name = c.transform.root.name;
                try { t.GetMethod("Build", Any, null, Type.EmptyTypes, null).Invoke(c, null); did += " " + name; }
                catch (Exception e) { failed += " " + name + " " + Why(e); }
            }
            if (did.Length == 0 && failed.Length == 0) return "nothing left to finish";
            return (failed.Length > 0 ? "FAIL" + failed + ";" : "") + " built" + did;
        }

        /// Each kind of line of a run's file: how many, how long, and how many bytes they are packed by themselves.
        public static string Sizes(string run, string file)
        {
            byte[] kept = File.ReadAllBytes(run), text = ForestOverlay.Data.RunPack.Is(kept) ? ForestOverlay.Data.RunPack.Unpack(kept, ForestOverlay.Data.RunPack.MaxRun) : kept;
            Dictionary<string, MemoryStream> kinds = new Dictionary<string, MemoryStream>();
            Dictionary<string, int> lines = new Dictionary<string, int>();
            for (int from = 0; from < text.Length; )
            {
                int end = Array.IndexOf(text, (byte)'\n', from), cut = from;
                if (end < 0) end = text.Length - 1;
                while (cut < end && text[cut] != '|' && text[cut] != '=' && text[cut] != ' ') cut++;
                string kind = Encoding.ASCII.GetString(text, from, cut - from);
                MemoryStream into;
                if (!kinds.TryGetValue(kind, out into)) { kinds[kind] = into = new MemoryStream(); lines[kind] = 0; }
                into.Write(text, from, end + 1 - from);
                lines[kind]++;
                from = end + 1;
            }
            StringBuilder sb = new StringBuilder();
            foreach (KeyValuePair<string, MemoryStream> one in kinds)
                sb.Append(one.Key).Append('|').Append(lines[one.Key]).Append('|').Append(one.Value.Length).Append('|').Append(ForestOverlay.Data.RunPack.Packed(one.Value.ToArray()).Length).Append('\n');
            File.WriteAllText(file, sb.ToString());
            return kinds.Count + " kinds of line, " + kept.Length + " bytes kept, " + text.Length + " as text";
        }

        private static string Why(Exception e)
        {
            if (e.InnerException != null) e = e.InnerException;
            return e.GetType().Name + " " + e.Message.Replace('\n', ' ');
        }

        private static float Flat(Vector3 p, float x, float z) { return Mathf.Sqrt((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z)); }

        // --- using ----------------------------------------------------------------

        // The game's own calls that need nothing in the hands.
        private static readonly string[] Calls =
        {
            "trapTrigger.SprungTrap", "Fire2.Action_LightFire", "enableEffigy.receiveLightFire",
        };
        private static readonly string[] Hit = { "BuildingHealth", "BuildingHealthChunk", "FoundationHealth" };

        /// Each thing there once: a trap sprung, a fire lit, one more item in a holder
        /// (only its picture is switched on), a light hit on what can be damaged.
        public static string Use(float x, float z, float radius, string file)
        {
            MonoBehaviour[] all = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>();
            List<PartKind> kinds = PartTable.All();
            StringBuilder did = new StringBuilder();
            List<GameObject> objects = new List<GameObject>();
            bool hit = false;
            for (int i = 0; i < all.Length; i++)
            {
                MonoBehaviour c = all[i];
                if (c == null || Flat(c.transform.position, x, z) > radius) continue;
                string name = c.GetType().Name;
                try
                {
                    for (int k = 0; k < Calls.Length; k++)
                    {
                        if (!Calls[k].StartsWith(name + ".", StringComparison.Ordinal)) continue;
                        MethodInfo m = c.GetType().GetMethod(Calls[k].Substring(name.Length + 1), Any, null, Type.EmptyTypes, null);
                        if (m == null) { did.Append(" (no ").Append(Calls[k]).Append(')'); continue; }
                        IEnumerator routine = m.Invoke(c, null) as IEnumerator;
                        if (routine != null) c.StartCoroutine(routine);
                        did.Append(' ').Append(Calls[k]);
                    }
                    for (int k = 0; k < kinds.Count; k++)
                        if (kinds[k].Near && kinds[k].Built && kinds[k].Type.IsInstanceOfType(c)) Fill(c, kinds[k], objects, did);
                    if (!hit && Array.IndexOf(Hit, name) >= 0) hit = HitOnce(c, did);
                }
                catch (Exception e) { did.Append(" FAIL ").Append(name).Append(' ').Append(Why(e)); }
            }
            string said = did.Length > 0 ? "used:" + did : "nothing to use";
            File.WriteAllText(file, said);     // the bridge cuts a long answer
            return said;
        }

        // The first thing of each list that is not seen yet.
        private static void Fill(Component c, PartKind kind, List<GameObject> objects, StringBuilder did)
        {
            for (int p = 0; p < kind.Parts.Length; p++)
            {
                string part = kind.Parts[p];
                if (!part.StartsWith("on:", StringComparison.Ordinal)) continue;
                int wears = part.IndexOf('>');
                string member = wears > 0 ? part.Substring(3, wears - 3) : part.Substring(3);
                PartTable.Objects(c, member, objects);
                for (int i = 0; i < objects.Count; i++)
                {
                    GameObject g = objects[i];
                    Renderer r = g != null ? g.GetComponent<Renderer>() : null;
                    if (g == null || g.activeSelf && (r == null || r.enabled)) continue;
                    g.SetActive(true);
                    if (r != null) r.enabled = true;
                    did.Append(' ').Append(kind.Owner).Append('.').Append(member).Append('#').Append(i);
                    break;
                }
            }
        }

        // The hit's own type is made by what its fields are: a place, and how hard.
        private static bool HitOnce(Component c, StringBuilder did)
        {
            MethodInfo[] all = c.GetType().GetMethods(Any);
            for (int i = 0; i < all.Length; i++)
            {
                ParameterInfo[] takes = all[i].GetParameters();
                if (all[i].Name != "LocalizedHit" || takes.Length != 1) continue;
                Type t = takes[0].ParameterType;
                object data = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t);
                FieldInfo[] fields = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                for (int f = 0; f < fields.Length; f++)
                {
                    if (fields[f].FieldType == typeof(Vector3)) fields[f].SetValue(data, c.transform.position);
                    else if (fields[f].FieldType == typeof(float)) fields[f].SetValue(data, 1f);
                    else if (fields[f].FieldType == typeof(int)) fields[f].SetValue(data, 1);
                }
                all[i].Invoke(c, new[] { data });
                did.Append(' ').Append(c.GetType().Name).Append(".LocalizedHit");
                return true;
            }
            return false;
        }

        // --- what is drawn ----------------------------------------------------------

        // Not the world's: the player, and in a replay the figure, the prompts and what is drawn over them.
        private static readonly string[] NotWorld =
        {
            "player", "ForestOverlay_Arms", "ForestOverlay_HeldFire", "ForestOverlay_Lamp", "ForestOverlay_Prompt", "ForestOverlay_Dial", "ForestOverlay_Key",
            "ForestOverlay_Inventory", "ForestOverlay_Cursor", "ForestOverlay_Book", "ForestOverlay_Upgrades", "ForestOverlay_Card", "ForestOverlay_Preview",
            "ForestOverlay_Debug", "ForestOverlay_Actor", "ForestOverlay_Zone", "ForestOverlay_Bridge",
        };

        /// A line for each thing drawn whose middle is there:
        /// sort|mesh|vertices|materials|x|y|z|qx|qy|qz|qw|sx|sy|sz|layer|shadow|root
        public static string Drawn(float x, float z, float radius, string file)
        {
            Renderer[] all = UnityEngine.Object.FindObjectsOfType<Renderer>();
            // While they row, the runner hangs under the raft: their body, and the oar in their hands, are not the raft's.
            Transform runner = Local("Transform") as Transform;
            StringBuilder sb = new StringBuilder();
            int n = 0;
            for (int i = 0; i < all.Length; i++)
            {
                Renderer r = all[i];
                if (!r.enabled || !r.gameObject.activeInHierarchy || Flat(r.bounds.center, x, z) > radius) continue;
                string root = r.transform.root.name;
                if (Mine(root) || runner != null && r.transform.IsChildOf(runner)) continue;
                SkinnedMeshRenderer skinned = r as SkinnedMeshRenderer;
                MeshFilter f = r is MeshRenderer ? r.GetComponent<MeshFilter>() : null;
                Mesh mesh = skinned != null ? skinned.sharedMesh : f != null ? f.sharedMesh : null;
                ParticleSystem dust = r.GetComponent<ParticleSystem>();
                ParticleSystemRenderer puffs = r as ParticleSystemRenderer;
                if (puffs != null && puffs.renderMode == ParticleSystemRenderMode.None) continue;   // the watcher's own foam in a replay
                if (dust != null ? !dust.isPlaying : mesh == null) continue;
                string worn = "";
                Material[] mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++) worn += (m > 0 ? "+" : "") + (mats[m] != null ? Data.HungState.Name(mats[m].name) : "none");
                // Particles are thrown by dice: that they are there, no more.
                if (dust != null) Line(sb, "particles", dust.name, 0, worn, r.transform.position, Quaternion.identity, Vector3.one, r, root);
                else if (skinned != null) Line(sb, "skinned", Data.HungState.Name(mesh.name), mesh.vertexCount, worn, r.bounds.center, Quaternion.identity, r.bounds.size, r, root);
                else Line(sb, "mesh", Data.HungState.Name(mesh.name), mesh.vertexCount, worn, r.transform.position, r.transform.rotation, r.transform.lossyScale, r, root);
                n++;
            }
            Light[] lights = UnityEngine.Object.FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (!l.enabled || l.type == LightType.Directional || Flat(l.transform.position, x, z) > radius || Mine(l.transform.root.name) || runner != null && l.transform.IsChildOf(runner)) continue;
                Line(sb, "light", l.name, 0, "", l.transform.position, Quaternion.identity, Vector3.one, null, l.transform.root.name);
                n++;
            }
            File.WriteAllText(file, sb.ToString());
            return n + " drawn";
        }

        private static bool Mine(string root)
        {
            for (int i = 0; i < NotWorld.Length; i++) if (root.StartsWith(NotWorld[i], StringComparison.Ordinal)) return true;
            return false;
        }

        private static void Line(StringBuilder sb, string sort, string name, int vertices, string worn, Vector3 p, Quaternion q, Vector3 s, Renderer r, string root)
        {
            sb.Append(sort).Append('|').Append(name.Replace('|', ' ')).Append('|').Append(vertices).Append('|').Append(worn.Replace('|', ' '));
            float[] all = { p.x, p.y, p.z, q.x, q.y, q.z, q.w, s.x, s.y, s.z };
            for (int i = 0; i < all.Length; i++) sb.Append('|').Append(all[i].ToString("0.####", CultureInfo.InvariantCulture));
            sb.Append('|').Append(r != null ? r.gameObject.layer : 0).Append('|').Append(r != null && r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly ? 1 : 0)
              .Append('|').Append(root.Replace('|', ' ')).Append('\n');
        }

        private static string F(float v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }

        // --- what reading it all would cost ---------------------------------------

        /// What one recorder for every building would pay (T-1586): `find` = every mesh below the
        /// buildings there looked up, `read` = each of them asked whether it is drawn, where, with
        /// which mesh and material. Both for all of them at once, and the read for one mesh.
        public static string Cost(float x, float z, float radius, int rounds, string file)
        {
            Renderer[] all = UnityEngine.Object.FindObjectsOfType<Renderer>();
            HashSet<Transform> roots = new HashSet<Transform>();
            for (int i = 0; i < all.Length; i++)
                if (all[i].gameObject.layer == PartTable.BuiltLayer && Flat(all[i].transform.position, x, z) <= radius && !Mine(all[i].transform.root.name) && all[i].transform.root.hierarchyCount < 5000)
                    roots.Add(all[i].transform.root);
            if (roots.Count == 0) return "FAIL no building there";
            rounds = Mathf.Clamp(rounds, 1, 1000);
            List<Renderer> below = new List<Renderer>(), found = new List<Renderer>();
            double find = 0, read = 0, worstFind = 0, worstRead = 0;
            long garbage = 0;
            int check = 17;
            List<MeshFilter> filters = new List<MeshFilter>();
            for (int n = -1; n < rounds; n++)     // the first is not counted: the code is made then
            {
                long before = GC.GetTotalMemory(false);
                Stopwatch w = Stopwatch.StartNew();
                found.Clear();
                foreach (Transform root in roots)
                {
                    root.GetComponentsInChildren<Renderer>(true, below);
                    found.AddRange(below);
                }
                double took = w.Elapsed.TotalMilliseconds;
                if (n < 0) for (int i = 0; i < found.Count; i++) filters.Add(found[i].GetComponent<MeshFilter>());
                w = Stopwatch.StartNew();
                for (int i = 0; i < found.Count; i++)
                {
                    Renderer r = found[i];
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    Matrix4x4 m = r.transform.localToWorldMatrix;
                    Material worn = r.sharedMaterial;
                    Mesh mesh = i < filters.Count && filters[i] != null ? filters[i].sharedMesh : null;
                    unchecked
                    {
                        check = check * 31 + (int)(m.m03 * 100f) + (int)(m.m13 * 100f) + (int)(m.m23 * 100f) + (int)(m.m00 * 1000f) + (int)(m.m12 * 1000f);
                        check = check * 31 + (worn != null ? worn.GetInstanceID() : 0) + (mesh != null ? mesh.GetInstanceID() : 0);
                    }
                }
                double reading = w.Elapsed.TotalMilliseconds;
                if (n < 0) continue;
                garbage += Math.Max(0, GC.GetTotalMemory(false) - before);
                find += took;
                read += reading;
                worstFind = Math.Max(worstFind, took);
                worstRead = Math.Max(worstRead, reading);
            }
            int meshes = Mathf.Max(1, found.Count);
            string said = roots.Count + " buildings, " + found.Count + " meshes; find " + M(find / rounds) + " ms (worst " + M(worstFind) + "), read " + M(read / rounds) + " ms (worst " + M(worstRead) +
                   ") = " + M(read / rounds / meshes * 1000.0) + " us a mesh, 100 meshes " + M(read / rounds / meshes * 100.0) + " ms; garbage " + garbage / rounds + " bytes a round (" + check % 10 + ")";
            File.WriteAllText(file, said);
            return said;
        }

        private static string M(double v) { return v.ToString("0.000", CultureInfo.InvariantCulture); }
    }
}
