using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's dial with a run's values while its replay is watched
    // (T-1219; Data/StatDial, Game/DialReader).
    //
    // WHY COPIES: PlayerStats.Update writes every piece each frame from the
    // watcher's own values, and reads two back: an air gauge left on out of
    // water makes the watcher gasp and refills their air, the starving ring
    // found on or off resets their hunger's timers (IL). So its pieces stay
    // as the game has them, only drawn at no size, and a copy of each hangs
    // beside it. Nothing of the watcher's is written, and the end is: the
    // copies go, the sizes come back.
    //
    // WHAT BLINKS: the low marks carry a tween of the game's menus (NGUI), and
    // those go by real time, so a low stomach went on flashing under a replay
    // that stood (author, 2027-01-02). The copies' tweens go by the game's
    // time, which is the replay's, and are off while the replay stands.
    //
    // The crouch eye hangs under the camera of the key prompts, which a
    // replay holds off (Game/PromptStage; seen in game: the eye's copy was
    // there and undrawn, T-1224). What hangs there gets a camera of its own,
    // as that stage's prompts do: the same place before it, far from the
    // game's icons.
    // ------------------------------------------------------------------
    public sealed class DialShow
    {
        private sealed class Part
        {
            public Transform Own;                  // the game's
            public Vector3 Size;
            public GameObject Copy;
            public Behaviour Draws;                // the copy's sprite, null for a plain object
            public Action<float> SetFill;
            public Action<Color> SetColour;
            public int Piece = -1, Mark = -1;
            public bool Apart;                     // under the prompts' camera: drawn by _lens
            public Part Inside;                    // the part this one hangs in, copied with it
        }

        private readonly ManualLogSource _log;
        private readonly List<Part> _parts = new List<Part>();
        private readonly Dictionary<int, Color> _colours = new Dictionary<int, Color>();
        private UnityEngine.Object _hud;
        private StatDialPlay _play;
        private readonly List<Behaviour> _blinks = new List<Behaviour>();   // the copies' tweens
        private readonly List<Behaviour> _stopped = new List<Behaviour>();  // those that were at work when the replay stopped
        private bool _stands;
        private Camera _camera;
        private int _mask;
        private bool _hidden;
        private int _marks;
        private static readonly Vector3 Place = new Vector3(0f, -1800f, 0f);   // PromptStage -2000, CursorStage -2200, UiStage from -2400 down: those draw this layer too
        private Camera _prompts, _lens;            // the game's for its prompts, and what stands in for it

        public DialShow(ManualLogSource log) { _log = log; }

        /// A replay of `run` begins.
        public void Set(Attempt run)
        {
            Clear();
            _play = new StatDialPlay(run);
            if (!_play.Any) _play = null;
        }

        /// The dial at `t`. Each frame. `stands`: the replay is paused, over or dragged, and nothing on it moves by itself.
        public void Show(float t, bool stands)
        {
            if (_play == null || !_play.At(t)) return;
            if (_hud == null)
            {
                Drop();
                _hud = DialParts.Hud();
                if (_hud == null) return;
                Build();
            }
            if (stands != _stands) Stop(stands);
            bool shown = _play.Has(StatDial.Shown), apart = false;
            for (int i = 0; i < _parts.Count; i++)
            {
                Part p = _parts[i];
                if (p.Copy == null) continue;
                if (p.Apart && !shown) { Switch(p, false); continue; }
                if (p.Apart && _play.Has(p.Piece))
                {
                    apart = true;
                    SetBefore(p);                  // the game moves its icons with the screen's shape
                }
                if (p.Mark >= 0) { ShowMark(p); continue; }
                bool was = p.Copy.activeSelf;
                Switch(p, _play.Has(p.Piece));
                if (_stands && !was && p.Copy.activeSelf) Half(p.Copy.transform);
                float fill = _play.Fill[p.Piece];
                if (p.SetFill != null && !float.IsNaN(fill)) p.SetFill(fill);
            }
            Hide(!shown);
            if (_lens != null && _lens.enabled != apart) _lens.enabled = apart;
        }

        private void Stop(bool stands)
        {
            _stands = stands;
            if (stands)
            {
                // One that plays once and is over is off already, and stays so.
                for (int i = 0; i < _blinks.Count; i++)
                {
                    if (_blinks[i] == null || !_blinks[i].enabled) continue;
                    _stopped.Add(_blinks[i]);
                    _blinks[i].enabled = false;
                }
                return;
            }
            for (int i = 0; i < _stopped.Count; i++) if (_stopped[i] != null) _stopped[i].enabled = true;
            _stopped.Clear();
        }

        // One that comes on under a standing replay never had a step: shown halfway, as its first look may be none at all.
        private void Half(Transform copy)
        {
            for (int i = 0; i < _stopped.Count; i++)
            {
                Behaviour b = _stopped[i];
                if (b == null || !b.transform.IsChildOf(copy)) continue;
                object style = DialParts.Field(b, "style");
                MethodInfo sample = b.GetType().GetMethod("Sample", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(float), typeof(bool) }, null);
                if (style != null && Convert.ToInt32(style) != 0 && sample != null) sample.Invoke(b, new object[] { 0.5f, false });   // 0 = plays once
            }
        }

        // The tweens of one copy: by the game's time from now on.
        private void TakeBlinks(GameObject g)
        {
            MonoBehaviour[] all = g.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null || !Is(all[i].GetType(), "UITweener")) continue;
                FieldInfo real = all[i].GetType().GetField("ignoreTimeScale", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (real != null && real.FieldType == typeof(bool)) real.SetValue(all[i], false);
                _blinks.Add(all[i]);
            }
            Animator[] moved = g.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < moved.Length; i++) moved[i].updateMode = AnimatorUpdateMode.Normal;
        }

        private string Blinking()
        {
            string s = "";
            for (int i = 0; i < _blinks.Count; i++)
                s += (i > 0 ? ", " : "") + _blinks[i].name + " " + _blinks[i].GetType().Name + (_blinks[i].enabled ? "" : " (off)");
            return s;
        }

        // --- where the dial stands on the screen (T-1609: the replay bar ends before it) ------

        private static readonly int[] Body = { StatDial.Health, StatDial.Stamina, StatDial.Energy, StatDial.ColdArmour, StatDial.Armour, StatDial.Stomach, StatDial.Water };
        private PropertyInfo _corners;
        private Type _cornersOf;
        private Rect _box;
        private bool _boxOk, _boxLogged;
        private int _boxWhy, _boxWhyLogged;        // why not measured: 1 no HUD, 2 the HUD is off, 3 no ring, 4 not at the lower right
        private float _boxAt = -10f, _boxSizeAt = -10f, _boxW, _boxH;

        /// The dial's box in screen pixels, y down: its rings' corners (UIWidget.worldCorners)
        /// through its camera. The run's copies when it shows them (the game's own are drawn at
        /// no size then), else the game's own. False with SHOW HUD off, before a save is loaded,
        /// or when what is measured is no dial at the lower right. Measured once a second.
        public bool Box(out Rect box)
        {
            float now = Time.unscaledTime;
            // once a second; sooner while there is none (the pause menu just closed: it is back at once)
            if (now - _boxAt >= (_boxOk ? 1f : 0.1f) || _boxW != Screen.width || _boxH != Screen.height)
            {
                _boxAt = now;
                if (_boxW != Screen.width || _boxH != Screen.height) _boxSizeAt = now;
                _boxW = Screen.width;
                _boxH = Screen.height;
                _boxWhy = 0;
                // what is measured stands this much above its own place - only if it still is where it was put
                _boxLift = _stand != null && _lifted.Holds(_stand.localPosition.y) ? _liftPx : 0f;
                try { _boxOk = Measure(out _box); }
                catch (Exception) { _boxOk = false; _boxWhy = 3; }
                if (!_boxOk && ReplayBarLayout.DialLineDue(_boxWhy, _boxWhyLogged, _boxWhy == 4, now - _boxSizeAt))
                {
                    _boxWhyLogged = _boxWhy;
                    string why = _boxWhy == 2 ? "the game's HUD is off" : _boxWhy == 3 ? "its rings could not be read" : "what was read is not at the lower right";
                    _log.LogInfo("Replay dial: not measured on the screen (" + why + ") - the replay bar keeps its full width.");
                }
                if (_boxOk && !_boxLogged)
                {
                    _boxLogged = true;
                    _log.LogInfo("Replay dial: on the screen at " + _box.xMin.ToString("0") + ", " + _box.yMin.ToString("0") + " to " + _box.xMax.ToString("0") + ", " + _box.yMax.ToString("0") +
                                 " of " + Screen.width + " x " + Screen.height + ".");
                }
            }
            box = _box;
            return _boxOk;
        }

        private bool Measure(out Rect box)
        {
            box = new Rect();
            UnityEngine.Object hud = _hud != null ? _hud : DialParts.Hud();
            if (hud == null) { _boxWhy = 1; return false; }
            Camera cam = _camera != null ? _camera : DialParts.Piece(hud, StatDial.Shown) as Camera;
            GameObject toggle = DialParts.Field(hud, DialParts.Switch) as GameObject;
            if (cam == null || !cam.isActiveAndEnabled || (toggle != null && !toggle.activeInHierarchy)) { _boxWhy = 2; return false; }
            float l = float.MaxValue, t = float.MaxValue, r = float.MinValue, b = float.MinValue;
            int n = 0;
            for (int i = 0; i < Body.Length; i++)
            {
                Component c = Ring(hud, Body[i]);
                if (c == null || c.transform.lossyScale == Vector3.zero) continue;
                if (_corners == null || _cornersOf != c.GetType())
                {
                    _cornersOf = c.GetType();
                    _corners = _cornersOf.GetProperty("worldCorners", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                }
                Vector3[] at = _corners != null ? _corners.GetValue(c, null) as Vector3[] : null;
                if (at == null) continue;
                for (int k = 0; k < at.Length; k++)
                {
                    Vector3 s = cam.WorldToScreenPoint(at[k]);
                    float y = Screen.height - s.y;
                    if (s.x < l) l = s.x;
                    if (s.x > r) r = s.x;
                    if (y < t) t = y;
                    if (y > b) b = y;
                    n++;
                }
            }
            if (n == 0 || !ReplayBarLayout.DialPlausible(l, t, r, b, Screen.width, Screen.height)) { _boxWhy = n == 0 ? 3 : 4; return false; }
            box = Rect.MinMaxRect(l, t, r, b);
            return true;
        }

        // --- the dial up out of the replay bar's way (T-2652) ----------------------------------
        //
        // The author (2026-12-30): the timeline fills the width again and the dial moves up
        // while the bar shows. What is moved is the one object all the rings hang in (found
        // by walking up from them, no name needed): the run's copies hang beside the game's
        // own, so they go with it. Only its place along its own up is touched, set again
        // every frame (Data/Lifted: the game's own placing wins and becomes the place to go
        // back to), and put back when the bar goes, the replay ends or this is cleared. Not
        // moved when that object also holds the dial's camera or the bottom-left lines: then
        // the replay bar ends before the dial as before (T-1609).

        private readonly Lifted _lifted = new Lifted();
        private Transform _stand;
        private UnityEngine.Object _standOf;
        private bool _standOk, _standLogged;
        private float _liftPx, _boxLift;

        /// Each frame of a replay: the dial stands clear of the lowest `clearPx` pixels of the
        /// screen (0: in its own place). False when it cannot be moved or measured - nothing
        /// is touched then.
        public bool Lift(float clearPx)
        {
            Rect box;
            if (!Box(out box)) { Unlift(); return false; }
            UnityEngine.Object hud = _hud != null ? _hud : DialParts.Hud();
            Camera cam = hud == null ? null : _camera != null ? _camera : DialParts.Piece(hud, StatDial.Shown) as Camera;
            if (cam == null || !Stand(hud, cam)) { Unlift(); return false; }
            // The game placing it again once is a new screen size. Every frame: it holds the dial
            // itself, and whether our place or its own is drawn is not known - it is left alone
            // for good, and the replay bar ends before it (T-1609).
            _lifted.Seen(_stand.localPosition.y);
            if (_lifted.Replaced >= ReplayBarLayout.DialReplacedMax)
            {
                Unlift();
                _standOk = false;
                _stand = null;
                _log.LogInfo("Replay dial: stays in its place (the game places it every frame) - the replay bar ends before it.");
                return false;
            }
            float ownBottom = box.yMax + _boxLift;   // where its lower edge is when not moved
            float px = ReplayBarLayout.DialLift(ownBottom, Screen.height, clearPx);
            if (px <= 0f && !_lifted.On) return true;
            Vector3 up = cam.ScreenToWorldPoint(new Vector3(0f, px, 1f)) - cam.ScreenToWorldPoint(new Vector3(0f, 0f, 1f));
            Transform parent = _stand.parent;
            float by = parent != null ? parent.InverseTransformVector(up).y : up.y;
            Vector3 p = _stand.localPosition;
            p.y = px > 0f ? _lifted.At(p.y, by) : _lifted.Back(p.y);
            _stand.localPosition = p;
            _liftPx = px > 0f ? px : 0f;
            return true;
        }

        /// The dial back in its own place, exactly. Safe at any time.
        public void Unlift()
        {
            if (_lifted.On && _stand != null)
            {
                Vector3 p = _stand.localPosition;
                p.y = _lifted.Back(p.y);
                _stand.localPosition = p;
            }
            _lifted.Forget();
            _liftPx = 0f;
        }

        // The object the dial's rings all hang in, looked for once per HUD.
        private bool Stand(UnityEngine.Object hud, Camera cam)
        {
            if (ReferenceEquals(hud, _standOf) && (!_standOk || _stand != null)) return _standOk;
            _lifted.Forget();
            _liftPx = 0f;
            _standOf = hud;
            _stand = null;
            _standOk = false;
            string why = null;
            Transform common = null;
            for (int i = 0; i < Body.Length; i++)
            {
                Component c = DialParts.Piece(hud, Body[i]) as Component;
                if (c == null) continue;
                Transform t = c.transform.parent;
                if (common == null) { common = t; continue; }
                while (common != null && !t.IsChildOf(common)) common = common.parent;
                if (common == null) break;
            }
            Component lines = DialParts.Field(hud, DialParts.Lines) as Component;
            Component root = hud as Component;
            if (common == null) why = "its rings hang in no one object";
            else if (cam.transform.IsChildOf(common)) why = "its camera hangs in the same object";
            else if (lines != null && lines.transform.IsChildOf(common)) why = "the bottom-left lines hang in the same object";
            else if (root != null && root.transform.IsChildOf(common)) why = "the whole HUD hangs in the same object";
            if (why == null) { _stand = common; _standOk = true; }
            if (!_standLogged)
            {
                _standLogged = true;
                if (_standOk) _log.LogInfo("Replay dial: moves up while the replay bar shows, in '" + common.name + "'.");
                else _log.LogInfo("Replay dial: stays in its place (" + why + ") - the replay bar ends before it.");
            }
            return _standOk;
        }

        // A ring of the dial: the run's copy while one stands in for it, else the game's own.
        private Component Ring(UnityEngine.Object hud, int piece)
        {
            for (int i = 0; i < _parts.Count; i++)
                if (_parts[i].Piece == piece && _parts[i].Copy != null) return _parts[i].Draws;
            return DialParts.Piece(hud, piece) as Component;
        }

        /// The replay is over: the game's own again.
        public void Clear()
        {
            _play = null;
            Drop();
        }

        private void Drop()
        {
            Unlift();
            Hide(false);
            for (int i = 0; i < _parts.Count; i++)
            {
                Part p = _parts[i];
                if (p.Inside != null) continue;
                if (p.Own != null && p.Own.localScale == Vector3.zero) p.Own.localScale = p.Size;
                if (p.Copy != null) UnityEngine.Object.Destroy(p.Copy);
            }
            _parts.Clear();
            _blinks.Clear();
            _stopped.Clear();
            _stands = false;
            if (_lens != null) UnityEngine.Object.Destroy(_lens.gameObject);
            _lens = _prompts = null;
            _camera = null;
            _hud = null;
            _boxAt = -10f;   // measured again from what stands there now
        }

        private void ShowMark(Part p)
        {
            // A run from before does not say which armour: no mark, rather than the watcher's.
            int kind = !_play.HasMarks ? 0 : StatDial.Mark(_play.Kinds, _play.Vis, _marks, p.Mark);
            Switch(p, kind != 0);
            Color c;
            if (kind != 0 && p.SetColour != null && _colours.TryGetValue(kind, out c)) p.SetColour(c);
        }

        private static void Switch(Part p, bool on)
        {
            // As the game does it: these two kinds go by their sprite alone, and what hangs in them stays.
            bool sprite = p.Draws != null && (p.Mark >= 0 || p.Piece == StatDial.HealthTo);
            if (p.Copy.activeSelf != (on || sprite)) p.Copy.SetActive(on || sprite);
            if (p.Draws != null && p.Draws.enabled != on) p.Draws.enabled = on;
        }

        // In the book, a cutscene or the pause menu the runner had none: its camera
        // draws nothing (it stays on, the game switches that itself).
        private void Hide(bool hide)
        {
            if (hide == _hidden) return;
            if (_camera == null) { _hidden = false; return; }
            if (hide) _mask = _camera.cullingMask;
            _camera.cullingMask = hide ? 0 : _mask;
            _hidden = hide;
        }

        // --- the copies -----------------------------------------------------------------

        private void Build()
        {
            string missing = "";
            _camera = DialParts.Piece(_hud, StatDial.Shown) as Camera;
            if (_camera == null) missing += " " + DialParts.Name(StatDial.Shown);
            List<UnityEngine.Object> own = new List<UnityEngine.Object>();
            for (int i = 1; i < StatDial.Pieces; i++)
            {
                UnityEngine.Object piece = DialParts.Piece(_hud, i);
                Transform at = DialParts.At(piece);
                if (at == null) { missing += " " + DialParts.Name(i); continue; }
                Part p = new Part();
                p.Own = at;
                p.Piece = i;
                _parts.Add(p);
                own.Add(piece);
            }
            _prompts = GameHud.PromptCamera();
            Array marks = DialParts.Field(_hud, DialParts.Marks) as Array;
            _marks = marks != null ? marks.Length : 0;
            if (_marks == 0) missing += " " + DialParts.Marks;
            for (int i = 0; i < _marks; i++)
            {
                Component c = marks.GetValue(i) as Component;
                if (c == null) continue;
                Part p = new Part();
                p.Own = c.transform;
                p.Mark = i;
                _parts.Add(p);
                own.Add(c);
            }
            // The outer ones first: what hangs in another is copied with it.
            for (int i = 0; i < _parts.Count; i++)
                for (int k = 0; k < _parts.Count; k++)
                    if (i != k && _parts[i].Own.IsChildOf(_parts[k].Own) && (_parts[i].Own != _parts[k].Own || k < i) &&
                        (_parts[i].Inside == null || _parts[k].Own.IsChildOf(_parts[i].Inside.Own))) _parts[i].Inside = _parts[k];
            for (int i = 0; i < _parts.Count; i++) CopyOf(_parts[i]);
            for (int i = 0; i < _parts.Count; i++) Bind(_parts[i], own[i]);
            // Only once all are copied: a copy takes the size its own has.
            for (int i = 0; i < _parts.Count; i++)
            {
                if (_parts[i].Inside != null) continue;
                _parts[i].Size = _parts[i].Own.localScale;
                _parts[i].Own.localScale = Vector3.zero;
            }
            Colours();
            if (missing.Length > 0) _log.LogWarning("Replay dial: not found, left as they are:" + missing + ".");
            _log.LogInfo("Replay dial: " + _parts.Count + " pieces show the run's values" + (_lens != null ? ", the crouch eye on a camera of its own" : "") +
                         (_blinks.Count > 0 ? "; these blink with the replay: " + Blinking() : "; none blinks") + ".");
        }

        // The copy's sprite, where the piece is one.
        private static void Bind(Part p, UnityEngine.Object own)
        {
            if (!(own is Behaviour)) return;
            p.Draws = p.Copy.GetComponent(own.GetType()) as Behaviour;
            if (p.Draws == null) return;
            p.SetFill = DialParts.SetFillOf(p.Draws);
            if (p.Mark >= 0) p.SetColour = DialParts.SetColourOf(p.Draws);
        }

        private void CopyOf(Part p)
        {
            if (p.Copy != null) return;
            if (p.Inside != null)
            {
                if (p.Inside.Copy == null) CopyOf(p.Inside);
                p.Copy = Same(p.Own, p.Inside.Own, p.Inside.Copy.transform).gameObject;
            }
            else
            {
                GameObject holder = new GameObject("ForestOverlay_Dial");
                try
                {
                    holder.SetActive(false);       // nothing in it wakes before it is stripped
                    GameObject g = (GameObject)UnityEngine.Object.Instantiate(p.Own.gameObject, holder.transform);
                    Strip(g);
                    TakeBlinks(g);
                    g.SetActive(false);
                    p.Apart = _prompts != null && p.Own.IsChildOf(_prompts.transform) && Lens(g.layer);
                    g.transform.SetParent(p.Apart ? _lens.transform : p.Own.parent, false);
                    if (p.Apart)
                    {
                        g.transform.localScale = p.Own.lossyScale;
                        p.Copy = g;
                        SetBefore(p);
                    }
                    p.Copy = g;
                }
                finally { UnityEngine.Object.Destroy(holder); }
            }
        }

        private bool Lens(int layer)
        {
            if (_lens != null) return true;
            Type panel = GameBridge.FindGameType("UIPanel");   // draws the sprites below it
            if (panel == null) return false;
            GameObject g = new GameObject("ForestOverlay_DialCamera");
            UnityEngine.Object.DontDestroyOnLoad(g);
            g.layer = layer;
            g.AddComponent(panel);
            _lens = g.AddComponent<Camera>();
            _lens.CopyFrom(_prompts);
            _lens.enabled = false;
            g.transform.position = Place;              // CopyFrom takes the place too
            g.transform.rotation = Quaternion.identity;
            g.transform.localScale = Vector3.one;
            return true;
        }

        // As the game's piece stands before the prompts' camera, so its copy before the other.
        private void SetBefore(Part p)
        {
            if (_prompts == null || p.Own == null) return;
            Quaternion back = Quaternion.Inverse(_prompts.transform.rotation);
            p.Copy.transform.localPosition = back * (p.Own.position - _prompts.transform.position);
            p.Copy.transform.localRotation = back * p.Own.rotation;
        }

        private static Transform Same(Transform own, Transform top, Transform copy)
        {
            if (own == top) return copy;
            return Same(own.parent, top, copy).GetChild(own.GetSiblingIndex());
        }

        // The sprites and their blinking stay; anything else of the game's goes.
        private static void Strip(GameObject g)
        {
            MonoBehaviour[] all = g.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = all.Length - 1; i >= 0; i--)
                if (all[i] != null && !Is(all[i].GetType(), "UIWidget") && !Is(all[i].GetType(), "UITweener")) UnityEngine.Object.DestroyImmediate(all[i]);
        }

        private static bool Is(Type t, string name)
        {
            for (; t != null; t = t.BaseType) if (t.Name == name) return true;
            return false;
        }

        // What a mark of each armour looks like: the game's own answer, which only reads (IL).
        private void Colours()
        {
            _colours.Clear();
            if (_marks == 0) return;
            object stats = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Stats");
            if ((stats as UnityEngine.Object) == null) return;
            MethodInfo m = stats.GetType().GetMethod("GetArmorSetColor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (m == null || m.GetParameters().Length != 1) return;
            Type kind = m.GetParameters()[0].ParameterType;
            foreach (object k in Enum.GetValues(kind))
            {
                int n = Convert.ToInt32(k);
                if (n <= 0 || n > 31) continue;
                object c = m.Invoke(stats, new object[] { k });
                if (c is Color) _colours[n] = (Color)c;
            }
        }
    }
}
