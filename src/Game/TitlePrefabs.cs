using System;
using System.Diagnostics;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // 29. The title's prefab request made while the title idles (T-0795,
    //     Dev build, off).
    //
    // WHY (bridge, tester 2026-12-17, tasks/notes/perf-measure-2026-12-17.md
    // part 2): the 1.77 s freeze of a Continue from the title (Load timing
    // 'hitch 1771 ms', timer 'Resume' 1.91 s) is the menu's loader calling
    // Resources.LoadAsync("PreloadingPrefabs") (game-notes *Loading from the
    // title screen needs the menu's loader*): that call blocks 1758-1774 ms
    // every time, the asset resident or not; Resources.Load of the same
    // asset takes 53-85 ms, Instantiate 1 ms, InitPrefabList 0. Preloading
    // the asset first did not help.
    //
    // WHAT: once the title has sat IdleSeconds with no input, and before any
    // key, click or plugin press of a load button there (TitleLoad.Presses),
    // make that request here (the same freeze, at the title) and keep it; a
    // prefix on Resources.LoadAsync(string) hands
    // the kept request - a real one Unity made, already done - to the next
    // call for that path, once. A request not taken is dropped when the
    // title goes; the next title makes a new one. Nothing in game. A load
    // that asked first (a click inside IdleSeconds) stops this title's
    // request, so a quick Continue never pays twice.
    //
    // UNPROVED (the tester decides): which overload the loader calls - the
    // prefix covers LoadAsync(string) (and LoadAsync(string, Type) where it
    // is not an internal call; Apply logs which), not LoadAsync<T>(string),
    // and Mono may inline the small LoadAsync(string) into its caller - and
    // that the loader only yields the request and reads its asset. With no
    // 'handed over' line the switch only adds the freeze at the title.
    // ------------------------------------------------------------------
    public static class TitlePrefabs
    {
        public const string Path = "PreloadingPrefabs";

        /// Seconds the title must have sat with no input before the request is made (bridge-tunable).
        public static float IdleSeconds = 3f;

        private static ManualLogSource _log;
        private static MethodInfo _one, _two;   // LoadAsync(string), LoadAsync(string, Type)
        private static Vector3 _mouse;
        private static bool _on, _making, _madeThisTitle, _touched;
        private static int _presses;
        private static float _titleSince = -1f, _madeAt;
        private static ResourceRequest _ready;

        /// Requests handed to the game this launch (the bridge reads it).
        public static int Handed { get; private set; }

        public static string Apply(Harmony harmony, ManualLogSource log)
        {
            _log = log;
            // LoadAsync(string) has a body (it calls the two-argument one);
            // LoadAsync(string, Type) is an internal call in Unity 5.6 and is
            // patched only if this runtime gives it a body. Which one the
            // menu's loader calls is the tester's ILScan step.
            _one = typeof(Resources).GetMethod("LoadAsync", BindingFlags.Static | BindingFlags.Public, null,
                                               new Type[] { typeof(string) }, null);
            _two = typeof(Resources).GetMethod("LoadAsync", BindingFlags.Static | BindingFlags.Public, null,
                                               new Type[] { typeof(string), typeof(Type) }, null);
            if (_two != null && (_two.GetMethodImplementationFlags() & MethodImplAttributes.InternalCall) != 0) _two = null;
            if (_one == null && _two == null) return "Resources.LoadAsync(string) not found";
            HarmonyMethod pre = new HarmonyMethod(typeof(TitlePrefabs).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic));
            if (_one != null) harmony.Patch(_one, prefix: pre);
            if (_two != null) harmony.Patch(_two, prefix: pre);
            _log.LogInfo("Performance: the title's prefab request patches LoadAsync(string)" + (_one != null ? "" : " (missing)") +
                         (_two != null ? " and LoadAsync(string, Type)" : "; LoadAsync(string, Type) is an internal call, left alone") + ".");
            _on = true;
            _presses = TitleLoad.Presses;
            _madeThisTitle = false;
            _titleSince = -1f;
            return "";
        }

        public static void Remove(Harmony harmony)
        {
            _on = false;
            _ready = null;
            MethodInfo pre = typeof(TitlePrefabs).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic);
            if (_one != null) harmony.Unpatch(_one, pre);
            if (_two != null) harmony.Unpatch(_two, pre);
        }

        /// Once a frame (PerfPatches.Tick).
        public static void Tick()
        {
            if (!_on) return;
            if (!PlayerRef.AtTitleScreen)
            {
                _titleSince = -1f;
                _madeThisTitle = false;
                _touched = false;
                _ready = null;   // not taken: a fresh one at the next title
                return;
            }
            float now = Time.realtimeSinceStartup;
            // Idle = no key, no click and no mouse move for IdleSeconds: the
            // freeze never lands mid-click in the menus.
            // A key or a click on this title (Input.anyKey counts the mouse
            // buttons) may have started a load - New Game included, which
            // never takes the request - so none is made after one. Not
            // GameLoading.Now: it reads true at the idle title (round 8).
            Vector3 mouse = Input.mousePosition;
            if (TitleLoad.Presses != _presses) { _presses = TitleLoad.Presses; _touched = true; }   // the plugin pressed a load (a run start, the bridge, e2e)
            if (Input.anyKey && !_touched)
            {
                _touched = true;
                if (!_madeThisTitle && _ready == null)
                    _log.LogInfo("Performance: no title prefab request on this title - a key or click came first.");
            }
            if (_titleSince < 0f || Input.anyKey || mouse != _mouse) _titleSince = now;
            _mouse = mouse;
            if (_touched || _madeThisTitle || _ready != null || now - _titleSince < IdleSeconds) return;
            _madeThisTitle = true;

            long start = Stopwatch.GetTimestamp();
            _making = true;
            try { _ready = Resources.LoadAsync(Path, typeof(UnityEngine.Object)); }
            catch (Exception e) { _ready = null; _log.LogWarning("Performance: the title's prefab request failed: " + e.Message); }
            finally { _making = false; }
            _madeAt = now;
            if (_ready != null)
                _log.LogInfo("Performance: the title's prefab request made while the title idles (" +
                             ((Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency).ToString("0") + " ms).");
        }

        private static bool Prefix(object[] __args, ref ResourceRequest __result)
        {
            if (!_on || _making) return true;
            string path = __args != null && __args.Length > 0 ? __args[0] as string : null;
            if (!string.Equals(path, Path, StringComparison.Ordinal)) return true;
            if (_ready == null)
            {
                _madeThisTitle = true;   // the loader asked first: no second request on this title
                return true;
            }
            __result = _ready;
            _ready = null;
            Handed++;
            _log.LogInfo("Performance: the title's prefab request handed to the game's loader (made " +
                         (Time.realtimeSinceStartup - _madeAt).ToString("0.0") + " s before).");
            return false;
        }
    }
}
