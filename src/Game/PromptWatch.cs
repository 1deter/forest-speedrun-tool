using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The key prompts on the runner's screen in a timed run, for the
    // replay (T-1192; Data/PromptTrack). Read-only.
    //
    // WHERE FROM (IL, game-notes *Key prompts as a replay sees them*):
    // every key icon of the game comes from ActionIconSystem.RegisterIcon
    // and goes with UnregisterIcon. Known from its first moment, run or
    // not, so one that is up when the run starts is in it.
    //
    // WHAT: those in the world and on the book's pages (the HUD's and the bag's
    // own are left out: Game/UiWatch), while they are drawn: ten times a second where they are,
    // and every frame of a hold how full the bar is.
    //
    // THE PICTURE at one (live 2026-12-23: the disk over a shelter's V) is not
    // the interface's but a small mesh in the world, on the very object the
    // key stands on, with the game's SheenBillboard; it comes and goes with
    // the key. Its mesh is made by the game and nameless, so the run holds its
    // corners, once for all that look alike.
    //
    // A PICTURE WITHOUT A KEY (the skull at a set trap, BillBoardDangerZone)
    // at something built is a prompt with no key
    // (PromptSet.NoKey): known from SheenBillboard.OnEnable. Only at
    // buildings: a pickup's glint is in the watcher's own world.
    // ------------------------------------------------------------------
    public static class PromptWatch
    {
        private sealed class Icon
        {
            public Component Shown;        // the game's ActionIcon; pooled, dropped when it is unregistered
            public Transform Target;
            // This run's:
            public PromptTrack Track;
            public float NextRead;
            public bool Holding;
            public float HoldFrom, HoldV;
            public MeshRenderer Picture;       // what the game draws at its place itself; null = nothing
            public bool PictureLooked;
            public bool Settled;               // of the book: it was on in the frame before
        }

        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const float ReadEvery = 0.1f;
        private const float BoardsWithin = 30f;   // the game shows them up to about 10 m

        private sealed class Board
        {
            public MeshRenderer On;
            public Transform At;
            public PromptTrack Track;
            public int Number;
        }

        private static readonly List<Board> Boards = new List<Board>();
        private static float _boardsNext;

        public static string Status = "not installed";

        private static readonly List<Icon> Icons = new List<Icon>();
        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static PromptSet _set;     // the run the tracks are in
        private static float _lastT;
        private static bool _failed;

        private static FieldInfo _action;
        private static Type _followType;
        private static Func<object, int> _actionNumber;
        private static Func<object, object> _fill, _sideArrow, _middleArrow, _follow, _target, _target2;
        private static Func<object, Vector3> _offset, _screen;
        private static Func<object, float> _drop, _near, _far, _fillAmount;
        private static Func<object, bool> _inHud, _inBook, _inBag;
        private static readonly Dictionary<int, string> ActionNames = new Dictionary<int, string>();
        private static Func<float> _alpha;

        public static void Install(ManualLogSource log, string harmonyId)
        {
            _log = log;
            try
            {
                string missing = Bind();
                if (missing.Length > 0) Status = "off, not found: " + missing;
                else
                {
                    Type system = GameBridge.FindGameType("TheForest.UI.ActionIconSystem");
                    _harmony = new Harmony(harmonyId + ".promptwatch");
                    int came = Patch(system, "RegisterIcon", null, "CamePostfix");
                    int went = Patch(system, "UnregisterIcon", "WentPrefix", null);
                    Status = came > 0 && went > 0 ? "watching the game's key prompts" : "off, RegisterIcon " + came + ", UnregisterIcon " + went;
                    if (came == 0 || went == 0) { _harmony.UnpatchSelf(); _harmony = null; }
                    else
                    {
                        Type board = GameBridge.FindGameType("SheenBillboard");
                        MethodInfo on = board != null ? board.GetMethod("OnEnable", Inst, null, Type.EmptyTypes, null) : null;
                        if (on != null)
                        {
                            _harmony.Patch(on, null, new HarmonyMethod(typeof(PromptWatch).GetMethod("BoardPostfix", Stat)));
                            _boardsPatched = true;
                        }
                        else Status += ", but not pictures without a key (SheenBillboard.OnEnable not found)";
                    }
                }
            }
            catch (Exception e) { Status = "error: " + e.Message; }
            if (log != null) log.LogInfo("Replay prompts: " + Status + ".");
        }

        private static string Bind()
        {
            string missing = "";
            Type icon = GameBridge.FindGameType("TheForest.UI.ActionIcon") ?? GameBridge.FindGameType("ActionIcon");
            if (icon == null) return "ActionIcon";
            _action = Need(icon, "_action", ref missing);
            FieldInfo fill = Need(icon, "_fillSprite", ref missing), follow = Need(icon, "_follow", ref missing);
            if (missing.Length > 0) return missing.Trim();
            _actionNumber = FastField.Instance<int>(_action);
            _fill = FastField.Instance<object>(fill);
            _follow = FastField.Instance<object>(follow);
            _sideArrow = Read<object>(icon, "_sideUpArrowIcon");
            _middleArrow = Read<object>(icon, "_middleUpArrowIcon");
            Type f = follow.FieldType;
            _followType = f;
            _target = FastField.Instance<object>(Need(f, "_target", ref missing));
            _target2 = Read<object>(f, "_target2");
            _offset = Read<Vector3>(f, "_worldOffset");
            _screen = Read<Vector3>(f, "_viewportOffsetWorld");
            _drop = Read<float>(f, "_verticalOffsetRatio");
            _near = Read<float>(f, "_minDepth");
            _far = Read<float>(f, "_maxDepth");
            _inHud = Read<bool>(f, "_inHud");
            _inBook = Read<bool>(f, "_inBook");
            _inBag = Read<bool>(f, "_inInventory");
            _fillAmount = FastField.InstanceProperty<float>(fill.FieldType.GetProperty("fillAmount", Inst));
            if (_fillAmount == null) missing += " fillAmount";
            _alpha = HoldAlpha();
            if (_alpha == null) missing += " DelayedActionAlpha";
            return missing.Trim();
        }

        private static FieldInfo Need(Type t, string name, ref string missing)
        {
            FieldInfo f = t.GetField(name, Inst);
            if (f == null) missing += " " + name;
            return f;
        }

        /// Null when the game has no such field of that type: then the prompt does without it.
        private static Func<object, T> Read<T>(Type t, string name)
        {
            FieldInfo f = t.GetField(name, Inst);
            if (f == null || !typeof(T).IsAssignableFrom(f.FieldType))
            {
                if (_log != null) _log.LogInfo("Replay prompts: " + t.Name + "." + name + " is " + (f == null ? "not there" : "a " + f.FieldType.Name) + ", left out.");
                return null;
            }
            return FastField.Instance<T>(f);
        }

        // A field or a property: the listing does not say which.
        private static Func<float> HoldAlpha()
        {
            Type input = GameBridge.FindGameType("TheForest.Utils.Input");
            if (input == null) return null;
            PropertyInfo p = input.GetProperty("DelayedActionAlpha", Stat);
            MethodInfo get = p != null && p.PropertyType == typeof(float) ? p.GetGetMethod(true) : null;
            if (get != null) return (Func<float>)Delegate.CreateDelegate(typeof(Func<float>), get);
            FieldInfo f = input.GetField("DelayedActionAlpha", Stat);
            if (f == null || f.FieldType != typeof(float)) return null;
            return FastField.Static<float>(f);
        }

        private static int Patch(Type type, string name, string prefix, string postfix)
        {
            int n = 0;
            if (type == null) return 0;
            foreach (MethodInfo m in type.GetMethods(Stat))
            {
                if (m.Name != name || m.GetParameters().Length == 0) continue;
                if (postfix != null && !typeof(Component).IsAssignableFrom(m.ReturnType)) continue;
                if (prefix != null && m.GetParameters()[0].ParameterType != typeof(Transform)) continue;
                _harmony.Patch(m, prefix != null ? new HarmonyMethod(typeof(PromptWatch).GetMethod(prefix, Stat)) : null,
                                  postfix != null ? new HarmonyMethod(typeof(PromptWatch).GetMethod(postfix, Stat)) : null);
                n++;
            }
            return n;
        }

        public static void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            Icons.Clear();
            Boards.Clear();
            Live.Clear();
            _boardsPatched = false;
            _set = null;
        }

        // --- the patches: read-only, never throw into the game ---------------------

        private static void CamePostfix(Component __result)
        {
            try
            {
                if (__result == null) return;
                Transform target = TargetOf(__result);
                for (int i = Icons.Count - 1; i >= 0; i--)
                {
                    if (!ReferenceEquals(Icons[i].Shown, __result)) continue;
                    if (ReferenceEquals(Icons[i].Target, target)) return;
                    if (Icons[i].Track != null) End(Icons[i], _lastT);   // given to another without a word
                    Icons.RemoveAt(i);
                }
                Icon n = new Icon();
                n.Shown = __result;
                n.Target = target;
                Icons.Add(n);
            }
            catch (Exception) { }
        }

        private static void BoardPostfix(Component __instance)
        {
            try
            {
                MeshRenderer on = __instance.GetComponent<MeshRenderer>();
                if (on == null) return;
                Known(on);
                if (!AtBuilding(__instance.transform)) return;
                for (int i = Boards.Count - 1; i >= 0; i--)
                {
                    if (ReferenceEquals(Boards[i].On, on)) return;
                    if (Boards[i].On == null && Boards[i].Track == null) Boards.RemoveAt(i);
                }
                Boards.Add(new Board { On = on, At = on.transform });
            }
            catch (Exception) { }
        }

        // Every such picture the game has switched on, by its number: a replay draws none where the game shows its own.
        private static readonly Dictionary<int, MeshRenderer> Live = new Dictionary<int, MeshRenderer>();
        private static readonly List<int> Gone = new List<int>();
        private static int _liveMost = 512;
        private static bool _boardsPatched;

        private static void Known(MeshRenderer on)
        {
            Live[on.GetInstanceID()] = on;
            if (Live.Count < _liveMost) return;
            Gone.Clear();
            foreach (KeyValuePair<int, MeshRenderer> k in Live) if (k.Value == null) Gone.Add(k.Key);
            for (int i = 0; i < Gone.Count; i++) Live.Remove(Gone[i]);
            _liveMost = Math.Max(512, Live.Count * 2);
        }

        /// Before a replay: with [Runs] RecordActors off nothing has told of them, so they are looked for once here.
        public static void FindBoards()
        {
            Type board = _boardsPatched ? null : GameBridge.FindGameType("SheenBillboard");
            if (board == null) return;
            Live.Clear();
            UnityEngine.Object[] all = UnityEngine.Object.FindObjectsOfType(board);
            for (int i = 0; i < all.Length; i++)
            {
                MeshRenderer on = ((Component)all[i]).GetComponent<MeshRenderer>();
                if (on != null) Known(on);
            }
        }

        // The game's finished buildings are named for it (LeafHutBuilt(Clone), some with a small b), but for these.
        private static readonly string[] BuiltNames = { "built", "EffigyHead", "HouseBoat_Small" };

        /// At something built: a run records every such picture there, with a key or without.
        public static bool AtBuilding(Transform t)
        {
            for (int up = 0; t != null && up < 8; up++, t = t.parent)
            {
                string name = t.name;
                for (int i = 0; i < BuiltNames.Length; i++) if (name.IndexOf(BuiltNames[i], StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        /// The game shows a picture of its own at this place now (a pickup, or a building of the watcher's world that
        /// is drawn; at one that is not they have no mesh, Game/SceneStage).
        public static bool BoardAt(Vector3 p)
        {
            foreach (KeyValuePair<int, MeshRenderer> k in Live)
                if (Shows(k.Value) && (k.Value.transform.position - p).sqrMagnitude < 0.01f && HasMesh(k.Value)) return true;
            return false;
        }

        private static bool Shows(MeshRenderer on) { return on != null && on.enabled && on.gameObject.activeInHierarchy; }

        private static bool HasMesh(MeshRenderer on)
        {
            MeshFilter filter = on.GetComponent<MeshFilter>();
            return filter != null && filter.sharedMesh != null;
        }

        private static void ReadBoards(PromptSet set, float t)
        {
            _boardsNext = t + ReadEvery;
            Camera view = DrawTarget.PlayerCamera();   // under the open inventory too, or they come back late as it closes
            for (int i = Boards.Count - 1; i >= 0; i--)
            {
                Board b = Boards[i];
                bool shown = view != null && b.Number != Unreadable && Shows(b.On) && b.On.sharedMaterial != null &&
                             (b.At.position - view.transform.position).sqrMagnitude < BoardsWithin * BoardsWithin;
                for (int k = 0; k < Icons.Count && shown; k++)   // it is recorded with its key
                    if (ReferenceEquals(Icons[k].Target, b.At) && Icons[k].Track != null && Icons[k].Track.Picture >= 0) shown = false;
                int number = shown ? NumberOf(set, b.On) : -1;
                if (number == Unreadable) b.Number = Unreadable;
                if (b.Track != null && (number < 0 || number != b.Number)) { set.Gone(b.Track, t); b.Track = null; }
                if (b.On == null) { Boards.RemoveAt(i); continue; }
                if (number < 0) continue;
                Vector3 p = b.At.position;
                if (b.Track == null)
                {
                    b.Track = set.Add(t, "", "", PromptSet.NoKey, p, 0f, 0f, 0f, Vector3.zero, 0f);
                    if (b.Track == null) return;   // the run is full
                    b.Number = number;
                    Quaternion q = b.At.rotation;
                    set.Stand(b.Track, number, Vector3.zero, new Turn(q.x, q.y, q.z, q.w), b.At.lossyScale);
                    if (!_saidBoard && _log != null) _log.LogInfo("Replay prompts: recording the picture '" + b.On.name + "' (" + b.On.sharedMaterial.name + "), which has no key.");
                    _saidBoard = true;
                }
                else set.Move(b.Track, t, p);
            }
        }

        private static bool _saidBoard;

        private static void WentPrefix(Transform __0)
        {
            try
            {
                for (int i = Icons.Count - 1; i >= 0; i--)
                {
                    // Its place in the pool is given away: what it shows next is another prompt.
                    if (!ReferenceEquals(Icons[i].Target, __0)) continue;
                    if (Icons[i].Track != null) End(Icons[i], _lastT);
                    Icons.RemoveAt(i);
                }
            }
            catch (Exception) { }
        }

        private static Transform TargetOf(Component icon)
        {
            object follow = _follow(icon);
            return follow as UnityEngine.Object != null ? _target(follow) as Transform : null;
        }

        /// The game's key icons that stand on something at or below `root` now,
        /// for the cards over the inventory (Game/UiWatch): each with what it stands on.
        public static void On(Transform root, List<Component> icons, List<Transform> on)
        {
            for (int i = 0; i < Icons.Count; i++)
            {
                Icon n = Icons[i];
                if (n.Shown == null || n.Target == null || !n.Target.IsChildOf(root) || !n.Shown.gameObject.activeInHierarchy) continue;
                icons.Add(n.Shown);
                on.Add(n.Target);
            }
        }

        /// A key is held for one of the game's hold bars now.
        public static bool Holding { get { return _alpha != null && _alpha() > 0f; } }

        private static bool _bindTried;

        /// The script by which a part of the interface stands on something in the world; null = it has none.
        public static Component FollowOn(GameObject part)
        {
            // The recorder is not installed with [Runs] RecordActors off; a replay needs this all the same.
            if (_followType == null && !_bindTried)
            {
                _bindTried = true;
                try { Bind(); }
                catch (Exception) { }
            }
            return _followType != null && _target != null && part != null ? part.GetComponent(_followType) : null;
        }

        /// Every part below `root`, on or off, that stands on something in the world by itself: none of the key
        /// icons, and none that stands on the HUD, the book or the bag.
        public static List<Component> Followers(Transform root)
        {
            List<Component> found = new List<Component>();
            FollowOn(root.gameObject);   // binds
            if (_followType == null || _target == null) return found;
            Type icon = _action.DeclaringType;
            Component[] all = root.GetComponentsInChildren(_followType, true);
            for (int i = 0; i < all.Length; i++)
                if (all[i].GetComponent(icon) == null && !Is(_inHud, all[i]) && !Is(_inBook, all[i]) && !Is(_inBag, all[i])) found.Add(all[i]);
            return found;
        }

        /// The keys the game shows on its own HUD now, and what each stands on.
        public static void OnHud(List<Component> icons, List<Transform> on)
        {
            for (int i = 0; i < Icons.Count; i++)
            {
                Icon n = Icons[i];
                object follow = n.Shown != null && n.Target != null && n.Shown.gameObject.activeInHierarchy ? _follow(n.Shown) : null;
                if (follow as UnityEngine.Object == null || !Is(_inHud, follow)) continue;
                icons.Add(n.Shown);
                on.Add(n.Target);
            }
        }

        /// The place in the world it stands on now. False when it has none.
        public static bool FollowPlace(Component follow, out Vector3 p)
        {
            Transform target = follow != null ? _target(follow) as Transform : null;
            p = target != null ? target.position + (_offset != null ? _offset(follow) : Vector3.zero) : Vector3.zero;
            return target != null;
        }

        /// How it puts that place on the screen, as PromptTrack says it.
        public static void FollowScreen(Component follow, PromptTrack into)
        {
            into.Drop = _drop != null ? _drop(follow) : 0f;
            into.Near = _near != null ? _near(follow) : 1f;
            into.Far = _far != null ? _far(follow) : 1000f;
            into.Screen = _screen != null ? _screen(follow) : Vector3.zero;
            into.Lines = Lines(follow);
        }

        // Only cards have it on, none of the key icons (live, 2026-12-24: two of 47).
        private static float Lines(Component follow)
        {
            object on = Value(follow, "_scaleDepthByMonitorHeight"), lines = Value(follow, "_baseMonitorHeight");
            if (on is bool && lines != null) return (bool)on ? Convert.ToSingle(lines) : 0f;
            if (!_saidLines && _log != null) _log.LogWarning("Replay cards: UiFollowTarget._scaleDepthByMonitorHeight or _baseMonitorHeight not found - the house and the flag at a building may have the wrong size.");
            _saidLines = true;
            return 0f;
        }

        private static bool _saidLines;

        private static object Value(Component of, string name)
        {
            FieldInfo f = _followType.GetField(name, Inst);
            return f != null ? f.GetValue(of) : null;
        }

        // --- reading ---------------------------------------------------------------

        /// RunRecorder.PropSource, at the end of the frame.
        public static void Read(RunRecorder run, float t, bool full)
        {
            _lastT = t;
            if (Icons.Count == 0 && Boards.Count == 0) return;
            PromptSet set = run.Prompts();
            if (set == null) return;
            if (!ReferenceEquals(set, _set))
            {
                _set = set;
                _failed = false;
                _saidBoard = false;
                _saidPicture = false;
                Pictures.Clear();
                _boardsNext = 0f;
                for (int i = 0; i < Boards.Count; i++) { Boards[i].Track = null; Boards[i].Number = 0; }
                for (int i = 0; i < Icons.Count; i++) { Icons[i].Track = null; Icons[i].Holding = false; Icons[i].HoldV = 0f; Icons[i].NextRead = 0f; Icons[i].PictureLooked = Icons[i].Settled = false; }
            }
            bool hold = _alpha() > 0f;
            for (int i = Icons.Count - 1; i >= 0; i--)
            {
                Icon n = Icons[i];
                try
                {
                    if (n.Shown == null || n.Target == null)
                    {
                        if (n.Track != null) End(n, t);
                        Icons.RemoveAt(i);
                        continue;
                    }
                    if (t >= n.NextRead) ReadOne(set, n, t);
                    if (n.Track != null && (hold || n.Holding)) ReadHold(n, t);
                }
                catch (Exception e)
                {
                    if (n.Track != null) set.Gone(n.Track, t);
                    Icons.RemoveAt(i);   // not tried again each frame
                    if (!_failed && _log != null) _log.LogWarning("Replay prompts: one could not be read: " + e.GetType().Name + ": " + e.Message);
                    _failed = true;
                }
            }
            if (Boards.Count == 0 || t < _boardsNext) return;
            try { ReadBoards(set, t); }
            catch (Exception e)
            {
                for (int i = 0; i < Boards.Count; i++) if (Boards[i].Track != null) set.Gone(Boards[i].Track, t);
                Boards.Clear();
                if (_log != null) _log.LogWarning("Replay prompts: the pictures without a key could not be read: " + e.GetType().Name + ": " + e.Message);
            }
        }

        private static void ReadOne(PromptSet set, Icon n, float t)
        {
            object follow = _follow(n.Shown);
            bool seen = n.Shown.gameObject.activeInHierarchy && follow as UnityEngine.Object != null && !Is(_inHud, follow) && !Is(_inBag, follow);
            bool book = seen && Is(_inBook, follow);
            Vector3 page = Vector3.zero;
            if (book) seen = OnPage(n, out page);
            if (!seen)
            {
                if (!book) n.Settled = false;
                if (n.Track != null) End(n, t);
                return;   // looked at again in the next frame: it can come on at any time
            }
            n.NextRead = t + ReadEvery;
            float drop = _drop != null ? _drop(follow) : 0f;
            Vector3 p = book ? page : Where(n, follow, drop);
            Component fill = _fill(n.Shown) as Component;
            int flags = (fill != null && fill.gameObject.activeInHierarchy ? PromptSet.FillShown : 0) |
                        (On(_sideArrow, n.Shown) ? PromptSet.SideArrow : 0) | (On(_middleArrow, n.Shown) ? PromptSet.MiddleArrow : 0) | (book ? PromptSet.InBook : 0);
            string name = ActionName(n.Shown);
            if (n.Track != null && (n.Track.Flags != flags || n.Track.Action != name)) End(n, t);
            if (n.Track == null)
                n.Track = set.Add(t, name, PropSet.KindOf(n.Shown.name), flags, p, drop, _near != null ? _near(follow) : 1.45f, _far != null ? _far(follow) : 1000f,
                                  _screen != null ? _screen(follow) : Vector3.zero, 0f);
            if (n.Track == null) return;
            n.Track.Size = n.Shown.transform.lossyScale.x;   // the last one: it may grow in
            set.Move(n.Track, t, p);
            if (!book && n.Track.Picture < 0) ReadPicture(set, n, p);
        }

        // A key on a page of the open book, where the game's camera for it shows it. Not in its first frame: the
        // game may put it in its place only then.
        private static bool OnPage(Icon n, out Vector3 at)
        {
            at = Vector3.zero;
            Camera c = GameHud.BookCamera();
            if (c == null || !c.isActiveAndEnabled || Screen.height <= 0) { n.Settled = false; return false; }
            Vector3 v = c.WorldToViewportPoint(n.Shown.transform.position);
            at = PromptSet.Book((v.x - 0.5f) * Screen.width / Screen.height, v.y - 0.5f, v.z);
            bool was = n.Settled;
            n.Settled = true;
            return was && v.z > 0f;
        }

        private static readonly Dictionary<int, int> Pictures = new Dictionary<int, int>();   // a mesh -> its number in this run
        private static bool _saidPicture;
        private const int NotYet = -1, Unreadable = -2;

        // Its number in this run, NotYet while the game has not made its mesh, Unreadable for good.
        private static int NumberOf(PromptSet set, MeshRenderer on)
        {
            MeshFilter filter = on.GetComponent<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null) return NotYet;
            int number, key = unchecked(mesh.GetInstanceID() * 397 ^ on.sharedMaterial.GetInstanceID());
            if (!Pictures.TryGetValue(key, out number))
            {
                number = PictureOf(set, mesh, on);
                Pictures[key] = number = number < 0 ? Unreadable : number;
            }
            return number;
        }

        private static void ReadPicture(PromptSet set, Icon n, Vector3 at)
        {
            if (!n.PictureLooked)
            {
                n.PictureLooked = true;
                n.Picture = n.Target.GetComponent("SheenBillboard") != null ? n.Target.GetComponent<MeshRenderer>() : null;
            }
            if (n.Picture == null || !n.Picture.enabled || !n.Picture.gameObject.activeInHierarchy || n.Picture.sharedMaterial == null) return;
            for (int i = 0; i < Icons.Count; i++)   // two keys on one place: once
                if (Icons[i] != n && ReferenceEquals(Icons[i].Target, n.Target) && Icons[i].Track != null && Icons[i].Track.Picture >= 0) return;
            int number = NumberOf(set, n.Picture);
            if (number == Unreadable) n.Picture = null;
            if (number < 0) return;
            Transform t = n.Target;
            Quaternion q = t.rotation;
            set.Stand(n.Track, number, t.position - at, new Turn(q.x, q.y, q.z, q.w), t.lossyScale);
        }

        private static int PictureOf(PromptSet set, Mesh mesh, MeshRenderer on)
        {
            int count = mesh.vertexCount;
            if (count == 0 || count > PromptPicture.MaxCorners || !mesh.isReadable)
            {
                if (!_saidPicture && _log != null) _log.LogInfo("Replay prompts: the picture of '" + on.name + "' is not recorded, its mesh has " + count + " corner(s)" + (mesh.isReadable ? "" : " and can't be read") + ".");
                _saidPicture = true;
                return -1;
            }
            PromptPicture p = new PromptPicture();
            p.Material = ActorSet.CleanName(on.sharedMaterial.name);
            p.Layer = on.gameObject.layer;
            p.Triangles = mesh.triangles;
            if (p.Triangles.Length == 0 || p.Triangles.Length > PromptPicture.MaxCorners * 6) return -1;
            p.Corners = new float[count * PromptPicture.Per];
            p.Colors = new uint[count];
            Vector3[] at = mesh.vertices, normal = mesh.normals;
            Vector4[] tangent = mesh.tangents;
            Vector2[] uv = mesh.uv, second = mesh.uv2;
            Color32[] colors = mesh.colors32;
            for (int i = 0; i < count; i++)
            {
                int k = i * PromptPicture.Per;
                Three(p.Corners, k, at[i]);
                if (normal.Length == count) Three(p.Corners, k + 3, normal[i]);
                if (tangent.Length == count) { Three(p.Corners, k + 6, tangent[i]); p.Corners[k + 9] = tangent[i].w; }
                if (uv.Length == count) { p.Corners[k + 10] = uv[i].x; p.Corners[k + 11] = uv[i].y; }
                if (second.Length == count) { p.Corners[k + 12] = second[i].x; p.Corners[k + 13] = second[i].y; }
                Color32 c = colors.Length == count ? colors[i] : new Color32(255, 255, 255, 255);
                p.Colors[i] = ((uint)c.r << 24) | ((uint)c.g << 16) | ((uint)c.b << 8) | c.a;
            }
            return set.Picture(p);
        }

        private static void Three(float[] to, int at, Vector3 v)
        {
            to[at] = v.x;
            to[at + 1] = v.y;
            to[at + 2] = v.z;
        }

        // The place it follows. With a second one the game changes between the
        // two by a rule of its own: the one the icon is nearer to on the screen.
        private static Vector3 Where(Icon n, object follow, float drop)
        {
            Vector3 offset = _offset != null ? _offset(follow) : Vector3.zero;
            Vector3 p = n.Target.position + offset;
            Transform second = _target2 != null ? _target2(follow) as Transform : null;
            if (second == null) return p;
            Camera view = Camera.main, icons = GameHud.PromptCamera();
            if (view == null || icons == null) return p;
            Vector3 p2 = second.position + offset;
            Vector2 at = icons.WorldToViewportPoint(n.Shown.transform.position);
            Vector3 down = view.transform.up * drop;
            Vector2 a = view.WorldToViewportPoint(p - down), b = view.WorldToViewportPoint(p2 - down);
            return (b - at).sqrMagnitude < (a - at).sqrMagnitude ? p2 : p;
        }

        private static string ActionName(Component icon)
        {
            int number = _actionNumber(icon);
            string name;
            if (!ActionNames.TryGetValue(number, out name)) ActionNames[number] = name = _action.GetValue(icon).ToString();
            return name;
        }

        // Its end is moved on in every frame, so a run that finishes in the middle of a hold has it.
        private static void ReadHold(Icon n, float t)
        {
            Component fill = _fill(n.Shown) as Component;
            float v = fill != null && fill.gameObject.activeInHierarchy ? _fillAmount(fill) : 0f;
            if (v <= 0f || v < n.HoldV) { n.Holding = false; n.HoldV = 0f; }
            if (v <= 0f) return;
            if (!n.Holding)
            {
                n.Holding = true;
                n.HoldFrom = Math.Max(n.Track.From, t - Time.deltaTime);
            }
            n.HoldV = v;
            _set.Hold(n.Track, n.HoldFrom, t, v);
        }

        private static void End(Icon n, float t)
        {
            if (_set != null) _set.Gone(n.Track, t);
            n.Track = null;
            n.Holding = false;
            n.HoldV = 0f;
            n.NextRead = 0f;
        }

        private static bool Is(Func<object, bool> f, object of) { return f != null && f(of); }

        private static bool On(Func<object, object> f, object of)
        {
            object v = f != null ? f(of) : null;
            GameObject g = v as GameObject;
            Component c = v as Component;
            if (g == null && c != null) g = c.gameObject;
            return g != null && g.activeInHierarchy;
        }
    }
}
