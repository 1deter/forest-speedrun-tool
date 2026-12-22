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
            public float HoldFrom, HoldTo, HoldV;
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

        private static FieldInfo _action, _fill, _sideArrow, _middleArrow, _follow;
        private static FieldInfo _target, _offset, _drop, _near, _far, _inHud, _inBook, _inBag;
        private static PropertyInfo _fillAmount;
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
            _fill = Need(icon, "_fillSprite", ref missing);
            _follow = Need(icon, "_follow", ref missing);
            _sideArrow = icon.GetField("_sideUpArrowIcon", Inst);
            _middleArrow = icon.GetField("_middleUpArrowIcon", Inst);
            if (_follow != null)
            {
                Type f = _follow.FieldType;
                _target = Need(f, "_target", ref missing);
                _offset = f.GetField("_worldOffset", Inst);
                _drop = f.GetField("_verticalOffsetRatio", Inst);
                _near = f.GetField("_minDepth", Inst);
                _far = f.GetField("_maxDepth", Inst);
                _inHud = f.GetField("_inHud", Inst);
                _inBook = f.GetField("_inBook", Inst);
                _inBag = f.GetField("_inInventory", Inst);
            }
            if (_fill != null)
            {
                _fillAmount = _fill.FieldType.GetProperty("fillAmount", Inst);
                if (_fillAmount == null) missing += " fillAmount";
            }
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
            return delegate { return (float)f.GetValue(null); };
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
            object follow = _follow.GetValue(icon);
            return follow as UnityEngine.Object != null ? _target.GetValue(follow) as Transform : null;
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
                for (int i = 0; i < Icons.Count; i++) { Icons[i].Track = null; Icons[i].Holding = false; Icons[i].NextRead = 0f; }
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
                    Icons.RemoveAt(i);   // not tried again each frame
                    if (!_failed && _log != null) _log.LogWarning("Replay prompts: one could not be read: " + e.GetType().Name + ": " + e.Message);
                    _failed = true;
                }
            }
        }

        private static void ReadOne(PromptSet set, Icon n, float t)
        {
            object follow = _follow.GetValue(n.Shown);
            bool seen = n.Shown.gameObject.activeInHierarchy && follow as UnityEngine.Object != null && !Is(_inHud, follow) && !Is(_inBook, follow) && !Is(_inBag, follow);
            if (!seen)
            {
                if (n.Track != null) End(n, t);
                return;   // looked at again in the next frame: it can come on at any time
            }
            n.NextRead = t + ReadEvery;
            Vector3 p = n.Target.position + (_offset != null ? (Vector3)_offset.GetValue(follow) : Vector3.zero);
            Component fill = _fill.GetValue(n.Shown) as Component;
            int flags = (fill != null && fill.gameObject.activeInHierarchy ? PromptSet.FillShown : 0) |
                        (On(_sideArrow, n.Shown) ? PromptSet.SideArrow : 0) | (On(_middleArrow, n.Shown) ? PromptSet.MiddleArrow : 0);
            object action = _action.GetValue(n.Shown);
            string name = action != null ? action.ToString() : "";
            if (n.Track != null && (n.Track.Flags != flags || n.Track.Action != name)) End(n, t);
            if (n.Track == null)
                n.Track = set.Add(t, name, PropSet.KindOf(n.Shown.name), flags, p, Number(_drop, follow, 0f), Number(_near, follow, 1.45f), Number(_far, follow, 1000f), 0f);
            if (n.Track == null) return;
            n.Track.Size = n.Shown.transform.lossyScale.x;   // the last one: it may grow in
            set.Move(n.Track, t, p);
        }

        private static void ReadHold(Icon n, float t)
        {
            Component fill = _fill.GetValue(n.Shown) as Component;
            float v = fill != null && fill.gameObject.activeInHierarchy ? (float)_fillAmount.GetValue(fill, null) : 0f;
            if (n.Holding && v < n.HoldV) Close(n);
            if (v <= 0f) return;
            if (!n.Holding)
            {
                n.Holding = true;
                n.HoldFrom = Math.Max(n.Track.From, t - Time.deltaTime);
            }
            n.HoldTo = t;
            n.HoldV = v;
        }

        private static void Close(Icon n)
        {
            if (n.Holding && n.Track != null && _set != null) _set.Hold(n.Track, n.HoldFrom, n.HoldTo, n.HoldV);
            n.Holding = false;
            n.HoldV = 0f;
        }

        private static void End(Icon n, float t)
        {
            Close(n);
            if (_set != null) _set.Gone(n.Track, t);
            n.Track = null;
            n.NextRead = 0f;
        }

        private static bool Is(FieldInfo f, object of) { return f != null && f.FieldType == typeof(bool) && (bool)f.GetValue(of); }

        private static float Number(FieldInfo f, object of, float otherwise)
        {
            return f != null && f.FieldType == typeof(float) ? (float)f.GetValue(of) : otherwise;
        }

        private static bool On(FieldInfo f, object of)
        {
            object v = f != null ? f.GetValue(of) : null;
            GameObject g = v as GameObject;
            Component c = v as Component;
            if (g == null && c != null) g = c.gameObject;
            return g != null && g.activeInHierarchy;
        }
    }
}
