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
    // WHAT: those in the world (the HUD's, the book's and the bag's own are
    // left out), while they are drawn: ten times a second where they are,
    // and every frame of a hold how full the bar is.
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
        }

        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const float ReadEvery = 0.1f;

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
        }

        // --- reading ---------------------------------------------------------------

        /// RunRecorder.PropSource, at the end of the frame.
        public static void Read(RunRecorder run, float t, bool full)
        {
            _lastT = t;
            if (Icons.Count == 0) return;
            PromptSet set = run.Prompts();
            if (set == null) return;
            if (!ReferenceEquals(set, _set))
            {
                _set = set;
                _failed = false;
                for (int i = 0; i < Icons.Count; i++) { Icons[i].Track = null; Icons[i].Holding = false; Icons[i].HoldV = 0f; Icons[i].NextRead = 0f; }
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
        }

        private static void ReadOne(PromptSet set, Icon n, float t)
        {
            object follow = _follow(n.Shown);
            bool seen = n.Shown.gameObject.activeInHierarchy && follow as UnityEngine.Object != null && !Is(_inHud, follow) && !Is(_inBook, follow) && !Is(_inBag, follow);
            if (!seen)
            {
                if (n.Track != null) End(n, t);
                return;   // looked at again in the next frame: it can come on at any time
            }
            n.NextRead = t + ReadEvery;
            float drop = _drop != null ? _drop(follow) : 0f;
            Vector3 p = Where(n, follow, drop);
            Component fill = _fill(n.Shown) as Component;
            int flags = (fill != null && fill.gameObject.activeInHierarchy ? PromptSet.FillShown : 0) |
                        (On(_sideArrow, n.Shown) ? PromptSet.SideArrow : 0) | (On(_middleArrow, n.Shown) ? PromptSet.MiddleArrow : 0);
            string name = ActionName(n.Shown);
            if (n.Track != null && (n.Track.Flags != flags || n.Track.Action != name)) End(n, t);
            if (n.Track == null)
                n.Track = set.Add(t, name, PropSet.KindOf(n.Shown.name), flags, p, drop, _near != null ? _near(follow) : 1.45f, _far != null ? _far(follow) : 1000f,
                                  _screen != null ? _screen(follow) : Vector3.zero, 0f);
            if (n.Track == null) return;
            n.Track.Size = n.Shown.transform.lossyScale.x;   // the last one: it may grow in
            set.Move(n.Track, t, p);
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
