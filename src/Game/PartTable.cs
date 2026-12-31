using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    /// One of the game's types whose parts a replay shows moving.
    public sealed class PartKind
    {
        /// The game's class; also its name in a run.
        public string Owner;
        /// Called when it starts to move or breaks: read from there on. Empty
        /// for one that tells nothing.
        public string[] Methods;
        /// `<sort>:<member>`; see PartTable.
        public string[] Parts;
        /// Read until nothing on it changed for this long; below 0 = to the run's end.
        public float Settle = 3f;
        /// Read while the runner is beside it: it is used by hand, or pushed.
        public bool Near;
        /// Just built it moves by itself, with no call to hear (a gate opens): read from then on.
        public bool New;
        /// A building: it stands where the run put it up, so the watcher's world may not have it.
        public bool Built;
        /// Once the game takes it away it stays away (a fire burnt down). Else
        /// it went with its scene, and the watcher's own is right again.
        public bool EndsGone;
        /// The owner is a script on the player: a part is known by its own scene path and place.
        public bool OnPlayer;
        /// The runner takes the whole thing along: a replay shows a copy of it, since the
        /// live one's scripts would carry the watcher. All of its owners (a big raft
        /// has one for each oar) are met at once.
        public bool Ridden;
        /// Each part is known by its own place, not the owner's: the logs of a wall
        /// are made in the run and have no other name.
        public bool Each;
        /// How far a part swings, metres: the watcher's own may stand open.
        public float Arc;
        /// Taken by the runner in its own Update, with no call to hear: gone when it
        /// goes, or stops being drawn, beside a runner who just pressed Take. More
        /// than one at once is the game unloading its zone.
        public bool Taken;
        /// It lies loose, its script on a child of the body: the runner can push it off its place before using it.
        public bool Shoved;
        /// A call of it puts a prefab in pieces into the world.
        public bool Breaks;
        /// The member that is on while it burns: one that burnt before the run is in it from its start.
        public string Burns;
        public Type Type;
    }

    // ------------------------------------------------------------------
    // Which things of the world move in a replay, and how to find them
    // (T-1211 on): one table for the recording (Game/PartWatch, run file)
    // and the playback (Game/PartStage, practice file), so both mean the
    // same object by the same key. All names from IL (game-notes *What
    // moves, burns and breaks*); what was seen in game: docs/replay-coverage.md.
    //
    // A part is `<sort>:<member of the owner>`. A member may be an object,
    // one of its components, or a list of either; `a/b` is member b of each
    // of a. `.` is the owner itself, `%parent` what it hangs on, `%root` the top of its tree, `%r` each
    // thing drawn below it, `a/%r` each thing drawn below member a,
    // `%Name` each game script of that name below what the owner hangs on,
    // `@name/%r` below the child of that name of the owner or of the nearest thing above it.
    //   share   the owner's own number 0 to 1 (a sliding door)
    //   move    the object goes: its place and turn
    //   swing   the same for each body in it
    //   tilt    the same, for a great many of which few move
    //   clip    the Animator or legacy Animation on it
    //   on      it is switched on or off; `on:x>m>n` also which of the
    //           owner's materials m, n it wears; `/m` is member m of what
    //           holds the thing instead of the owner's, `m[]` a list of them
    //   size    its scale
    //   gone    it is not there from the call on
    //   broken  a prefab the call puts at the owner's place, in pieces
    //   cut     an object inside the owner that the call lets go
    //   held    an object the runner carries, while it is on
    //   scene   a cutscene's prop or person: `scene:<member>><resource>`, made from
    //           that resource while it plays, held by the member (or none is known)
    //   hung    whatever is drawn below it is put there and taken away by the game: the picture itself
    //           (two members with `&` between: below either)
    //   inside  the prefabs one of which appears under `InsidePos`
    // In a run a key names one object: `<member>`, `<member>#<n>` for the
    // n-th of a list, `<member>*<prefab>:<n>` for the n-th body of a prefab;
    // what comes off a building has its look there instead (Data/PieceLook).
    // ------------------------------------------------------------------
    public static class PartTable
    {
        public const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        public const string Doors = "AutomatedDoorSystem";
        /// A bush, sapling or tree that can burn; its pieces are as dark as it was.
        public const string Plant = "FireDamage";
        /// Its three cameras draw the game's black screen: asleep, dead, waking in a cave.
        public const string Cams = "CamController";
        /// Its pieces are switched to the finished look one by one.
        public const string Blueprint = "Craft_Structure";
        /// `BuildIngredients.SetBuilt` puts a finished piece on this layer; a blueprint's own gets no sun (IL, and a picture of 2026-12-23; the sun's mask was not read).
        public const int BuiltLayer = 21;
        public const string CamsField = "Cams";
        /// How a thing made from a resource is named in a key.
        public const string Scene = "scene";

        private static readonly PartKind[] Kinds =
        {
            // --- doors, lifts, what opens and breaks (T-1211)
            // The leaves' share; a card reader shuts its door without the door's own call, so it is read to the end.
            Of(Doors, "StartOpening,StartClosing", "share:_alpha", -1f),
            Of("ElevatorSystem", "GotoRemotePoint", "move:_rb,on:_movingGos,on:_idleGos", 45f),
            Of("activateKeypadDoor", "DoEnvironmentAnimation,DoLateCompletion,CloseDoor", "clip:doorAnimator", 15f),
            Of("DoorWeightOpener", "OnWeightAdded,OnWeightRemoved,OpenFull", "move:_doorTr,move:_doorFlippedTr,move:_weightTr", 5f),
            // The script sits on the trigger beside the leaves; a gate has one leaf or two. Log by log, as a gate or door built in the run is only known by its logs.
            New(Swings(Each(Built(Of("WallDefensiveGate", "ToggleDoorStatusAction", "tilt:_target1/%r,tilt:_target2/%r", 3f))), 6f)),
            // Its body (`_targetRb`) has no picture: the planks and the bar hang under an object beside it that follows it.
            New(Swings(Each(Built(Beside(Of("WallDoor", "ToggleDoorStatusAction", "tilt:@rendersConstraint/%r", 3f)))), 6f)),
            Shoved(Of("SuitCase", "Open_Perform", "gone:.,on:Interior,clip:Lid,inside:WorldItem", 6f)),
            Of("BreakCrate", "ExplosionReal", "gone:.,broken:Broken", 6f),
            Of("BreakStoneSimple", "DoExplode", "gone:.,cut:Cut1,cut:Cut2,cut:Cut3,cut:Cut4,cut:Cut5,on:MyRopeMaker,inside:WorldItem,inside:SpawnWhenExplode", 6f),
            // BreakWoodSimple, the cave panel, has no row: WATCH breaks it for real (PanelKeeper).
            Of("BreakWood", "CutDown", "gone:.,cut:MyCut,cut:MyCut2", 6f),
            Of("CutStalactite", "CutDown", "gone:.,broken:MyCut", 6f),
            Of("CutPlant", "CutDown", "gone:.,broken:MyCut", 6f),
            Of("glassShatterEvents", "enableGlass", "on:originalGlassGo,on:shatteredGlassGo", 3f),
            ByPath(Of("PlayerPickupTimmyAction", "pickupTimmyRoutine", "clip:timmyGo,clip:cablesAnimator,clip:machineAnimator", 60f)),
            Of("activateTimmyPickup", "DoLateCompletion", "gone:.,on:placedToyGo", 5f),
            Of("activateEndCrash", "BeginEndCrashSequence", "on:activateScreen,on:activateGo,on:shutdownActivatedGo,on:RedLight,on:bluePulseGo", 60f),
            ByPath(Of("PlayerEndCrashAction", "doEndPlaneCrashRoutine,doShutDownRoutine", "clip:planeAnimator", 60f)),
            Beside(Of("KeycardDoorSystem", "EndScanCheck", "on:_lockedGos,on:_unlockedGos,on:_scanAnimGos", 5f)),
            Beside(Of("ButtonDoorSystem", "ActivateButton", "on:_lockedGos,on:_unlockedGos,on:_scanAnimGos", 5f)),
            Of("MaterialSlideShow", "CheckNextImage", "on:_targetRenderer>_slidesMaterials[]", 2f),
            Beside(Of("ActivateWithItem", "", "on:_target", 2f)),
            Of("secondArtifactController", "setArtifactOn,setArtifactOff", "on:explodeEffectGo", 20f),
            Of("hangingRopeTrigger", "Hit", "on:rope,on:rope_frayed", 5f),
            Of("artifactBallPlacedController", "setArtifactState", "cut:.", 5f),

            // --- cut and picked (T-1220): a bush itself is Game/WorldWatch's
            Of("BushDamage", "CutDownReal", "broken:MyCut", 6f),
            Of("CutBush2", "CutDown", "broken:MyCut", 6f),   // ferns and saplings; it has no CutDownReal
            Of(Plant, "FinishedBurning", "broken:MyBurnt", 6f),   // burnt down: three pieces that fall (T-2292)
            Taken(Of("Mushroom", "", "on:%parent", 2f)),
            Taken(Of("Berry", "", "on:.", 2f)),
            Taken(Of("Mud", "", "on:%parent", 2f)),

            // --- fires, traps, buildings (T-1213)
            Burns("FlamesAll", Gone(Built(Of("Fire2", "On,Off", "on:ModelUnlit,on:ModelLit>MaterialAlight>MaterialBurnt,on:FlamesAll", 3f)))),
            Burns("fires", Gone(Built(Of("enableEffigy", "receiveLightFire", "on:fires", -1f)))),
            New(Built(Of("trapTrigger", "TriggerRabbitTrap,TriggerLargeTrap,SprungTrap,releaseNooseTrap",
                     "clip:anim,on:spikeTrapBlockerGo,on:cutRope,on:looseRope,on:straightRope,on:nooseRope1,on:nooseRope2,move:nooseParent,swing:swingingRock", 8f))),
            Each(Built(Of("BuildingHealth", "LocalizedHitReal", "tilt:%r", 1f))),
            Each(Built(Of("BuildingHealthChunk", "LocalizedHitReal", "tilt:%r", 1f))),
            Each(Built(Of("FoundationHealth", "LocalizedTierHit", "tilt:%r", 2f))),
            Built(Of("BuildingHealth", "Collapse", "gone:.,cut:%r", 6f)),
            // A blueprint's pieces as they are put in; the finished one's replaces it.
            Gone(Each(Built(Of(Blueprint, "AddIngrendient_Actual", "on:_requiredIngredients/_subIngredients/_renderers>/_material", 2f)))),
            Built(Beside(Of("RabbitCage", "AddRabbit,TakeRabbit", "on:RabbitRender", 2f))),
            Built(Of("BuildingHealthChunk", "CollapseReal", "gone:.,cut:%r", 4f)),
            Built(Of("TripWireTrigger", "OnTripped", "gone:.", 1f)),
            Built(Beside(Of("RainCollector", "", "on:_waterGO,size:_waterGO", 2f))),
            Built(Beside(Of("TreesapSource", "", "on:_fillRenderer,move:_fillRenderer,size:_fillRenderer", 2f))),
            Built(Beside(Of("ItemSource", "", "on:_fillRenderers", 2f))),
            // A seed is a new thing in the garden, an item on a weapon rack a copy made as it is hung.
            Beside(Of("Garden", "SpawnDirtPile", "hung:GrowSpots", 2f)),
            Beside(Of("WeaponRackSlot", "", "hung:_storedItemGO", 2f)),
            // Armour and food: a slot's own renderers switched on, or a copy put under it. Drying food is a thing of its own on the rack.
            Beside(Of("MultiItemRack", "", "hung:_slots/_slotTr&_slots/_items/_renderers/_renderer", 2f)),
            Beside(Of("DryingRack", "", "hung:%Cook", 2f)),
            Built(Beside(Of("rockThrowerItemHolder", "", "on:ItemsRender", 2f))),
            Built(Beside(Of("rockThrowerAnimEvents", "throwRocks", "clip:.,on:rockAmmo", 4f))),
            Built(Beside(Of("ItemHolder", "", "on:ItemsRender", 2f))),
            Built(Beside(Of("ItemCupboard", "", "on:ItemsRender", 2f))),
            Built(Beside(Of("LogHolder", "", "on:LogRender", 2f))),
            Built(Beside(Of("MultiHolder", "", "on:LogRender,on:RockRender,on:StickRender", 2f))),
            Built(Beside(Of("MultiItemHolder", "", "on:_acceptedItems/_renderers", 2f))),

            // --- what is ridden (T-1214)
            Ridden(Of("RaftPush", "onRaft", "move:_rb,on:_oar", -1f)),
            Ridden(Of("activateSledPush", "enableSled", "move:%root", -1f)),
            Gone(Built(Of("activateHangGlider", "SendPickupGlider", "gone:destroyTarget", 2f))),
            ByPath(Of("PlayerHangGliderAction", "pickupGlider", "held:gliderHeld", -1f)),
            ByPath(Of("PlayerHangGliderAction", "DropGlider", "broken:gliderSpawnPickup", 5f)),
            Built(Beside(Of("CraneTrigger", "", "move:_platformTr,size:_ropes", 2f))),
            ByPath(Of("playerZipLineAction", "EnterZipLine", "held:_planeAxeHeld", 3f)),

            // --- cutscenes and the black screen (T-1215)
            ByPath(Of("PlayerGirlPickupAction", "pickupGirlRoutine", "scene:girlGo>CutScene/girl_Pickup,held:girlHeld", -1f)),
            ByPath(Of("PlayerGirlPickupAction", "girlToMachineRoutine", "scene:>CutScene/girl_NoPickup", 30f)),
            ByPath(Of("PlayerStats", "dragAwayCutScene", "scene:mutant1>CutScene/player_ANIM_dragAway_MUTANT1,scene:mutant2>CutScene/player_ANIM_dragAway_MUTANT2", 20f)),
            ByPath(Of("PlayerStats", "hangingInCaveCutScene", "scene:>CutScene/hangingPlayerRopeGo,scene:>CutScene/axeCutScenePickup", 20f)),
            ByPath(Of("PlayerGoodbyeTimmyAction", "goodbyeTimmyRoutine", "held:heldTimmyPhotoGo,held:heldLighterGo,held:lighterFlameGo", 30f)),
            Of(Cams, "", "on:SleepCam,on:DeadCam,on:CaveDeadCam", -1f),
        };

        private static bool _bound;

        private static PartKind Of(string owner, string methods, string parts, float settle)
        {
            PartKind k = new PartKind();
            k.Owner = owner;
            k.Methods = methods.Length > 0 ? methods.Split(',') : new string[0];
            k.Parts = parts.Split(',');
            k.Settle = settle;
            k.Breaks = parts.IndexOf("broken:", StringComparison.Ordinal) >= 0;
            return k;
        }

        private static PartKind Built(PartKind k) { k.Built = true; return k; }
        private static PartKind New(PartKind k) { k.New = true; return k; }
        private static PartKind Ridden(PartKind k) { k.Built = k.Ridden = true; return k; }
        private static PartKind Each(PartKind k) { k.Each = true; return k; }
        private static PartKind Swings(PartKind k, float arc) { k.Arc = arc; return k; }
        private static PartKind ByPath(PartKind k) { k.OnPlayer = true; return k; }
        private static PartKind Shoved(PartKind k) { k.Shoved = true; return k; }
        private static PartKind Beside(PartKind k) { k.Near = true; return k; }
        private static PartKind Taken(PartKind k) { k.Near = k.EndsGone = k.Taken = true; return k; }
        private static PartKind Burns(string member, PartKind k) { k.Burns = member; return k; }
        private static PartKind Gone(PartKind k) { k.EndsGone = true; return k; }

        /// The kinds this game has.
        public static List<PartKind> All()
        {
            List<PartKind> found = new List<PartKind>();
            for (int i = 0; i < Kinds.Length; i++)
            {
                PartKind k = Kinds[i];
                if (!_bound) k.Type = FindType(k.Owner);
                if (k.Type != null) found.Add(k);
            }
            _bound = true;
            _byName = null;
            return found;
        }

        public static int Count { get { return Kinds.Length; } }

        /// The kind of a live thing by the call that told of it: its own class first, then the one it comes from.
        public static PartKind KindOf(Type t, string method)
        {
            for (Type c = t; c != null; c = c.BaseType)
                for (int i = 0; i < Kinds.Length; i++)
                    if (Kinds[i].Type == c && Array.IndexOf(Kinds[i].Methods, method) >= 0) return Kinds[i];
            return null;
        }

        /// The materials a part may wear (`on:x>m>n`), null for none.
        public static string[] Materials(string owner, string member)
        {
            int list = member.IndexOf('#');
            string bare = list >= 0 ? member.Substring(0, list) : member;
            for (int i = 0; i < Kinds.Length; i++)
                for (int p = 0; p < Kinds[i].Parts.Length && Kinds[i].Owner == owner; p++)
                {
                    string part = Kinds[i].Parts[p];
                    if (!part.StartsWith("on:" + bare + ">", StringComparison.Ordinal)) continue;
                    return part.Substring(bare.Length + 4).Split('>');
                }
            return null;
        }

        public static PartKind Named(string owner)
        {
            for (int i = 0; i < Kinds.Length; i++) if (Kinds[i].Type != null && Kinds[i].Owner == owner) return Kinds[i];
            return null;
        }

        /// The kind a recorded part is of: some owners have a line for each of their calls.
        public static PartKind Of(PartTrack t)
        {
            string member, prefab;
            int n;
            Split(t.Key, out member, out prefab, out n);
            int list = member.IndexOf('#');
            if (list >= 0) member = member.Substring(0, list);
            for (int i = 0; i < Kinds.Length; i++)
            {
                if (Kinds[i].Type == null || Kinds[i].Owner != t.Owner) continue;
                for (int p = 0; p < Kinds[i].Parts.Length; p++)
                {
                    string part = Kinds[i].Parts[p];
                    int at = part.IndexOf(':'), wears = part.IndexOf('>');
                    if (SortOf(part.Substring(0, at)) != t.Sort) continue;
                    if (part.Substring(at + 1, (wears > 0 ? wears : part.Length) - at - 1) == member) return Kinds[i];
                }
            }
            return Named(t.Owner);
        }

        // What a line of the table is in a recording.
        private static string SortOf(string sort)
        {
            switch (sort)
            {
                case "tilt": case "swing": return PartTrack.Move;
                case "gone": return PartTrack.Switch;
                case "cut": case "broken": case "held": case "inside": return PartTrack.Piece;
                default: return sort;
            }
        }

        // Some of these are UnityScript, which GameBridge.FindGameType does not
        // search, and the namespace of some is not in the notes: by the bare
        // name then, from one walk over the game's types.
        private static Dictionary<string, Type> _byName;

        public static Type FindType(string name)
        {
            Type t = GameBridge.FindGameType(name);
            if (t != null) return t;
            if (_byName == null)
            {
                _byName = new Dictionary<string, Type>();
                List<Type> types = GameTypes();
                for (int k = 0; k < types.Count; k++)
                    if (!types[k].IsNested && !_byName.ContainsKey(types[k].Name)) _byName[types[k].Name] = types[k];
            }
            return _byName.TryGetValue(name, out t) ? t : null;
        }

        /// Every type of the game's own code, read anew at each call.
        public static List<Type> GameTypes()
        {
            List<Type> found = new List<Type>();
            Assembly[] all = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < all.Length; i++)
            {
                Type[] types;
                try
                {
                    string of = all[i].GetName().Name;
                    if (!of.StartsWith("Assembly-CSharp", StringComparison.Ordinal) && !of.StartsWith("Assembly-UnityScript", StringComparison.Ordinal)) continue;
                    types = all[i].GetTypes();
                }
                catch (ReflectionTypeLoadException e) { types = e.Types; }
                catch (Exception) { continue; }
                for (int k = 0; k < types.Length; k++) if (types[k] != null) found.Add(types[k]);
            }
            return found;
        }

        // --- a member's objects ---------------------------------------------------

        /// The objects a member holds, in its order (null for an empty place).
        /// `<member>#<n>` gives the n-th alone.
        public static void Objects(Component owner, string member, List<GameObject> into)
        {
            into.Clear();
            if ((object)owner == null) return;
            int at = member.LastIndexOf('#'), n = -1;
            if (at >= 0)
            {
                if (!int.TryParse(member.Substring(at + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return;
                member = member.Substring(0, at);
            }
            if (member == ".") into.Add(owner.gameObject);
            else if (member == "%parent") into.Add((owner.transform.parent != null ? owner.transform.parent : owner.transform).gameObject);
            else if (member == "%root") into.Add(owner.transform.root.gameObject);
            else if (member == "%r") Drawn(owner.gameObject, into);
            else if (member[0] == '%')
            {
                Type of;
                if (!Scripts.TryGetValue(member, out of)) Scripts[member] = of = FindType(member.Substring(1));
                Component[] all = of != null ? (owner.transform.parent != null ? owner.transform.parent : owner.transform).GetComponentsInChildren(of) : new Component[0];
                for (int i = 0; i < all.Length; i++) into.Add(all[i].gameObject);
            }
            else if (member[0] == '@' && member.EndsWith("/%r", StringComparison.Ordinal))
            {
                string name = member.Substring(1, member.Length - 4);
                Transform child = null;
                for (Transform up = owner.transform; up != null && child == null; up = up.parent) child = up.Find(name);
                if (child != null) Drawn(child.gameObject, into);
            }
            else if (member.EndsWith("/%r", StringComparison.Ordinal))
            {
                Above.Clear();
                Gather(owner, member.Substring(0, member.Length - 3).Split('/'), 0, Above, null);
                for (int i = 0; i < Above.Count; i++) if (Above[i] != null) Drawn(Above[i], into);
                Above.Clear();
            }
            else
            {
                string[] steps = member.Split('/');
                Gather(owner, steps, 0, into, null);
            }
            if (n < 0) return;
            GameObject one = n < into.Count ? into[n] : null;
            into.Clear();
            into.Add(one);
        }

        private static readonly Dictionary<string, Type> Scripts = new Dictionary<string, Type>();
        private static readonly List<GameObject> Above = new List<GameObject>();

        private static void Drawn(GameObject below, List<GameObject> into)
        {
            Renderer[] all = below.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < all.Length; i++) into.Add(all[i].gameObject);
        }

        private static void Gather(object from, string[] steps, int step, List<GameObject> into, List<object> holders)
        {
            object v = Read(from, steps[step]);
            bool last = step == steps.Length - 1;
            IEnumerable list = v is UnityEngine.Object ? null : v as IEnumerable;
            if (list == null)
            {
                if (last) Found(v, from, into, holders);
                else if (v != null) Gather(v, steps, step + 1, into, holders);
                return;
            }
            foreach (object o in list)
            {
                if (last) Found(o, from, into, holders);
                else if (o != null) Gather(o, steps, step + 1, into, holders);
            }
        }

        private static void Found(object o, object from, List<GameObject> into, List<object> holders)
        {
            into.Add(AsObject(o));
            if (holders != null) holders.Add(from);
        }

        private static readonly List<GameObject> Same = new List<GameObject>();
        private static readonly List<object> Holders = new List<object>();

        /// What holds each of a member's objects, in the same order.
        public static List<object> HoldersOf(Component owner, string member)
        {
            Same.Clear();
            Holders.Clear();
            int at = member.LastIndexOf('#');
            if (at >= 0) member = member.Substring(0, at);
            if ((object)owner != null) Gather(owner, member.Split('/'), 0, Same, Holders);
            Same.Clear();
            return Holders;
        }

        /// A material a part may wear: the owner's member, or with a `/` the member
        /// of what holds the part.
        /// A list of them, `m[]`, by its place in it: `m[]2`.
        public static Material MaterialOf(Component owner, string member, string material)
        {
            int nth = material.IndexOf("[]", StringComparison.Ordinal);
            if (nth >= 0)
            {
                Material[] all = Read(owner, material.Substring(0, nth)) as Material[];
                int of;
                return all != null && int.TryParse(material.Substring(nth + 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out of) && of < all.Length ? all[of] : null;
            }
            if (material[0] != '/') return Read(owner, material) as Material;
            int at = member.LastIndexOf('#'), n = 0;
            if (at >= 0) int.TryParse(member.Substring(at + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
            List<object> holders = HoldersOf(owner, member);
            return n < holders.Count && holders[n] != null ? Read(holders[n], material.Substring(1)) as Material : null;
        }

        public static object Read(object owner, string member)
        {
            for (Type c = owner.GetType(); c != null; c = c.BaseType)
            {
                FieldInfo f = c.GetField(member, Any);
                if (f != null) return f.GetValue(f.IsStatic ? null : owner);
            }
            return null;
        }

        private static GameObject AsObject(object o)
        {
            GameObject g = o as GameObject;
            Component c = o as Component;
            return g != null ? g : c != null ? c.gameObject : null;
        }

        /// The Animator that plays on a thing: its own, or the one above it (the noose).
        public static Animator AnimatorOf(GameObject g)
        {
            Animator a = g.GetComponent<Animator>();
            if (a != null || g.GetComponent<Animation>() != null) return a;
            return g.GetComponentInParent<Animator>();
        }

        /// The bodies the physics moves on a thing let go, or the thing itself when it has none.
        public static void Bodies(GameObject of, List<Transform> into)
        {
            into.Clear();
            if (of == null) return;
            Rigidbody[] all = of.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < all.Length; i++) into.Add(all[i].transform);
            if (into.Count == 0) into.Add(of.transform);
        }

        // --- keys -------------------------------------------------------------------

        /// Of the bodies in a thing let go.
        public static string Key(string member, string prefab, int n)
        {
            return member + (prefab != null ? "*" + prefab : "") + ":" + n.ToString(CultureInfo.InvariantCulture);
        }

        public static void Split(string key, out string member, out string prefab, out int n)
        {
            n = 0;
            int at = key.LastIndexOf(':');
            if (at >= 0) int.TryParse(key.Substring(at + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
            member = at >= 0 ? key.Substring(0, at) : key;
            int star = member.IndexOf('*');
            prefab = star >= 0 ? member.Substring(star + 1) : null;
            if (star >= 0) member = member.Substring(0, star);
        }
    }
}
