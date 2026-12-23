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
    // The game's icons over places in the world, into a running run (T-1551; Data/SignTrack):
    // the white house over a building, the hammer over a blueprint, a flag.
    //
    // HOW THE GAME DOES IT (IL and live, PC tester 2026-12-23, game-notes *The icons over
    // buildings*): each is an OverlayIcon on an object with a GUITexture and, for the house, a second
    // one below it. OverlayIconManager.LateUpdate has each worked out (OverlayIcon.DoUpdate): its place
    // in the world through LocalPlayer.MainCam goes into its transform.position, 0 to 1 across and up
    // the screen and the metres ahead; what is not to be seen is switched off (inside the building's
    // own trigger, another view than the world, a cave, the player's setting, one of a group).
    //
    // READ HERE: DoUpdate says which icons there are. Right after the manager's LateUpdate, with the
    // camera it used, the place on the screen is taken back into the world: so one that stands for a
    // group, or slides there, is where the runner saw it, and no field of the grouping is needed.
    // At the end of the frame: is it on, and four times a second what it looks like.
    // ------------------------------------------------------------------
    public static class SignWatch
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const float LookStep = 0.25f;
        private const float Close = 0.101f;   // the game holds what is behind the eyes 0.1 m ahead

        private struct Drawn
        {
            public GUITexture Of;
            public bool On;
            public Texture Texture;
            public Color Color;
            public Rect Box;
        }

        private sealed class Icon
        {
            public int Id;
            public Component C;
            public GameObject Go;
            public Transform At;
            public Drawn[] Pieces;
            public Vector3 P;
            public float Far;
            public bool Placed;        // P was read since it last came
            public SignTrack Track;
            public float NextLook;
        }

        /// Set each frame while a run goes on (RunTimerModule).
        public static bool Recording;
        public static string Status = "not installed";

        private static readonly List<Icon> Icons = new List<Icon>();
        private static readonly Dictionary<int, Icon> ById = new Dictionary<int, Icon>();
        private static readonly List<SignPiece> Scratch = new List<SignPiece>();
        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static Func<object> _mainCam;
        private static SignSet _set;       // the run the tracks are in
        private static Behaviour _layer;   // what draws them
        private static bool _failed;

        public static void Install(ManualLogSource log, string harmonyId)
        {
            _log = log;
            try
            {
                Type icon = GameBridge.FindGameType("TheForest.Buildings.World.OverlayIcon");
                Type manager = GameBridge.FindGameType("TheForest.Buildings.World.OverlayIconManager");
                Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                FieldInfo cam = local != null ? local.GetField("MainCam", Any) : null;
                MethodInfo late = manager != null ? manager.GetMethod("LateUpdate", Any, null, Type.EmptyTypes, null) : null;
                if (icon == null || late == null || cam == null)
                    Status = "off, not found:" + (icon == null ? " OverlayIcon" : "") + (late == null ? " OverlayIconManager.LateUpdate" : "") + (cam == null ? " LocalPlayer.MainCam" : "");
                else
                {
                    _mainCam = FastField.Static<object>(cam);
                    _harmony = new Harmony(harmonyId + ".signwatch");
                    int n = 0;
                    foreach (MethodInfo m in icon.GetMethods(Any | BindingFlags.DeclaredOnly))
                    {
                        if (m.Name != "DoUpdate" || m.IsStatic || m.IsAbstract) continue;
                        _harmony.Patch(m, null, new HarmonyMethod(typeof(SignWatch).GetMethod("IconPostfix", Any)));
                        n++;
                    }
                    if (n > 0) _harmony.Patch(late, null, new HarmonyMethod(typeof(SignWatch).GetMethod("PlacedPostfix", Any)));
                    else _harmony = null;
                    Status = n > 0 ? "watching the game's icons over buildings" : "off, not found: OverlayIcon.DoUpdate";
                }
            }
            catch (Exception e)
            {
                Status = "error: " + e.Message;
                Uninstall();
            }
            if (log != null) log.LogInfo("Replay icons: " + Status + ".");
        }

        public static void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            Forget();
        }

        private static void Forget()
        {
            Recording = false;
            Icons.Clear();
            ById.Clear();
            _set = null;
            _layer = null;
        }

        // --- the game's own calls ----------------------------------------------------

        private static void IconPostfix(Component __instance)
        {
            if (!Recording) return;
            int id = __instance.GetInstanceID();
            if (ById.ContainsKey(id)) return;
            Icon n = new Icon();
            n.Id = id;
            n.C = __instance;
            n.Go = __instance.gameObject;
            n.At = __instance.transform;
            Icons.Add(n);
            ById[id] = n;
        }

        private static void PlacedPostfix()
        {
            if (!Recording || Icons.Count == 0) return;
            try
            {
                Camera cam = _mainCam() as Camera;
                if (cam == null) return;
                Matrix4x4 lens = cam.projectionMatrix;
                Transform eye = cam.transform;
                Vector3 from = eye.position;
                Quaternion turn = eye.rotation;
                for (int i = 0; i < Icons.Count; i++)
                {
                    Icon n = Icons[i];
                    if (n.C == null || !n.Go.activeInHierarchy) continue;
                    Vector3 view = n.At.position;
                    if (view.z < Close) continue;   // behind the runner: it is where it was
                    n.P = from + turn * SignSet.Before(view, lens.m00, lens.m02, lens.m11, lens.m12);
                    n.Far = view.z;
                    n.Placed = true;
                }
            }
            catch (Exception e) { Fail(e); }
        }

        // --- reading ---------------------------------------------------------------

        /// RunRecorder.PropSource, at the end of the frame.
        public static void Read(RunRecorder run, float t, bool full)
        {
            if (_harmony == null) return;
            SignSet set = run.Signs();
            if (set == null) return;
            if (!ReferenceEquals(set, _set))
            {
                _set = set;
                _failed = false;
                for (int i = 0; i < Icons.Count; i++) { Icons[i].Track = null; Icons[i].Placed = false; Icons[i].NextLook = 0f; }
            }
            if (_layer == null) _layer = UiWatch.MarkLayer();
            bool drawn = _layer == null || _layer.isActiveAndEnabled;
            for (int i = Icons.Count - 1; i >= 0; i--)
            {
                Icon n = Icons[i];
                try
                {
                    if (n.C == null)
                    {
                        if (n.Track != null) set.Gone(n.Track, t);
                        ById.Remove(n.Id);
                        Icons.RemoveAt(i);
                        continue;
                    }
                    ReadOne(set, n, t, drawn);
                }
                catch (Exception e)
                {
                    if (n.Track != null) set.Gone(n.Track, t);
                    Icons.RemoveAt(i);   // it stays in ById: not tried again each frame
                    Fail(e);
                }
            }
        }

        private static void ReadOne(SignSet set, Icon n, float t, bool drawn)
        {
            if (!drawn || !n.Go.activeInHierarchy || !On(n))
            {
                if (n.Track != null) set.Gone(n.Track, t);
                n.Track = null;
                n.Placed = false;
                n.NextLook = 0f;
                return;
            }
            if (!n.Placed) return;   // not ahead of the runner since it came
            if (t >= n.NextLook)
            {
                bool other = Looked(n);
                n.NextLook = t + LookStep;
                if (n.Track == null || other)
                {
                    int look = set.Look(Pieces(n));
                    if (n.Track != null) set.Gone(n.Track, t);
                    n.Track = set.Add(t, look, n.P);
                    return;
                }
            }
            if (n.Track != null) set.Move(n.Track, t, n.P, n.Far);   // null: the run holds no more, or no picture
        }

        private static bool On(Icon n)
        {
            if (n.Pieces == null)
            {
                GUITexture[] all = n.Go.GetComponentsInChildren<GUITexture>(true);
                n.Pieces = new Drawn[all.Length];
                for (int i = 0; i < all.Length; i++) n.Pieces[i].Of = all[i];
            }
            for (int i = 0; i < n.Pieces.Length; i++) if (n.Pieces[i].Of != null && n.Pieces[i].Of.enabled) return true;
            return false;
        }

        // True when it looks another way than at the last look.
        private static bool Looked(Icon n)
        {
            bool other = false;
            for (int i = 0; i < n.Pieces.Length; i++)
            {
                Drawn was = n.Pieces[i], now = was;
                now.On = was.Of != null && was.Of.enabled && was.Of.gameObject.activeInHierarchy;
                if (now.On)
                {
                    now.Texture = was.Of.texture;
                    now.Color = was.Of.color;
                    now.Box = Box(was.Of);
                }
                if (now.On == was.On && (!now.On || (ReferenceEquals(now.Texture, was.Texture) && now.Color == was.Color && now.Box == was.Box))) continue;
                n.Pieces[i] = now;
                other = true;
            }
            return other;
        }

        // From the icon's place, in pixels, as the game's layer draws it: a share of the screen (its scale)
        // about its place, and its own box on top.
        private static Rect Box(GUITexture of)
        {
            Rect own = of.pixelInset;
            Vector3 share = of.transform.lossyScale;
            float w = share.x * Screen.width, h = share.y * Screen.height;
            return new Rect(own.x - w * 0.5f, own.y - h * 0.5f, own.width + w, own.height + h);
        }

        private static SignPiece[] Pieces(Icon n)
        {
            Scratch.Clear();
            float high = Mathf.Max(1, Screen.height);
            for (int i = 0; i < n.Pieces.Length; i++)
            {
                Drawn d = n.Pieces[i];
                if (!d.On || d.Texture == null) continue;
                SignPiece p = new SignPiece();
                p.Texture = d.Texture.name;
                p.X = d.Box.x / high;
                p.Y = d.Box.y / high;
                p.W = d.Box.width / high;
                p.H = d.Box.height / high;
                Color32 c = d.Color;
                p.Color = (uint)(c.r << 24 | c.g << 16 | c.b << 8 | c.a);
                Scratch.Add(p);
            }
            return Scratch.ToArray();
        }

        private static void Fail(Exception e)
        {
            if (!_failed && _log != null) _log.LogWarning("Replay icons: one could not be read: " + e.GetType().Name + ": " + e.Message);
            _failed = true;
        }
    }
}
