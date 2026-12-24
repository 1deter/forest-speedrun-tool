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

        /// The dial at `t`. Each frame.
        public void Show(float t)
        {
            if (_play == null || !_play.At(t)) return;
            if (_hud == null)
            {
                Drop();
                _hud = DialParts.Hud();
                if (_hud == null) return;
                Build();
            }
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
                Switch(p, _play.Has(p.Piece));
                float fill = _play.Fill[p.Piece];
                if (p.SetFill != null && !float.IsNaN(fill)) p.SetFill(fill);
            }
            Hide(!shown);
            if (_lens != null && _lens.enabled != apart) _lens.enabled = apart;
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
            if (now - _boxAt >= 1f || _boxW != Screen.width || _boxH != Screen.height)
            {
                _boxAt = now;
                if (_boxW != Screen.width || _boxH != Screen.height) _boxSizeAt = now;
                _boxW = Screen.width;
                _boxH = Screen.height;
                _boxWhy = 0;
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
                                 " of " + Screen.width + " x " + Screen.height + " - the replay bar ends before it.");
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
            Hide(false);
            for (int i = 0; i < _parts.Count; i++)
            {
                Part p = _parts[i];
                if (p.Inside != null) continue;
                if (p.Own != null && p.Own.localScale == Vector3.zero) p.Own.localScale = p.Size;
                if (p.Copy != null) UnityEngine.Object.Destroy(p.Copy);
            }
            _parts.Clear();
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
            _log.LogInfo("Replay dial: " + _parts.Count + " pieces show the run's values" + (_lens != null ? ", the crouch eye on a camera of its own" : "") + ".");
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
