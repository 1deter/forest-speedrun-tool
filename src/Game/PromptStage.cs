using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A run's key prompts on screen in its replay, in FIRST PERSON (T-1192;
    // Data/PromptTrack).
    //
    // OURS, NOT THE GAME'S: a copy of the game's own icon with nothing on
    // it but its pictures and its text, in a panel of its own far below the
    // world, drawn by a camera of its own. So it looks as the game's does,
    // with the key the watcher has bound, and the game's own prompts, their
    // pool and their holds are never touched.
    //
    // THE GAME'S own prompts, for the body that stands held, are hidden in
    // every view while a replay is on (HideGame): their camera is held off,
    // and the game itself says at the end whether it is on (ShowGame).
    // ------------------------------------------------------------------
    public sealed class PromptStage
    {
        private sealed class Copy
        {
            public GameObject Go;
            public bool Text;
            public string Kind;
            public Component Sprite, Label, Fill;
            public GameObject SideArrow, MiddleArrow;
            public int Prompt = -1;
            public string Action;
        }

        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const int MaxShown = 8;
        private static readonly Vector3 Place = new Vector3(0f, -2000f, 0f);   // far from the game's icons, which one camera draws

        private static bool _bound;
        private static string _missing = "";
        private static Type _icon, _actions, _widget, _panel;
        private static MethodInfo _usesText, _mappingFor, _backingFor;
        private static PropertyInfo _spriteName, _text, _fillAmount;
        private static FieldInfo _cams;
        private static MethodInfo _check;
        private static Camera _hidden;

        // The game's icons to copy, a text one and a picture one of each name; found once.
        private static readonly List<Component> Models = new List<Component>();

        private readonly List<Copy> _copies = new List<Copy>();
        private readonly int[] _on = new int[MaxShown];
        private PromptSet _set;
        private ManualLogSource _log;
        private GameObject _root;
        private Camera _cam;
        private float _longest;     // the longest any prompt but the last ones stood
        private string _said = "";

        // --- the game's own ---------------------------------------------------------

        /// Every frame of a replay. True the first time.
        public static bool HideGame()
        {
            Camera c = GameCamera();
            if (c == null) return false;
            bool first = _hidden == null;
            _hidden = c;
            if (c.enabled) c.enabled = false;
            return first;
        }

        /// The replay ended, however it did: the game sets its camera as it wants it now.
        public static void ShowGame()
        {
            if (_hidden == null) return;
            Camera c = _hidden;
            _hidden = null;
            try
            {
                object hud = GameBridge.ReadStaticField("TheForest.Utils.Scene", "HudGui");
                if (hud as UnityEngine.Object != null && _check == null) _check = hud.GetType().GetMethod("CheckHudState", Inst, null, Type.EmptyTypes, null);
                if (hud as UnityEngine.Object != null && _check != null) { _check.Invoke(hud, null); return; }
            }
            catch (Exception) { }
            c.enabled = true;
        }

        private static Camera GameCamera()
        {
            object hud = GameBridge.ReadStaticField("TheForest.Utils.Scene", "HudGui");
            if (hud as UnityEngine.Object == null) return null;
            if (_cams == null) _cams = hud.GetType().GetField("ActionIconCams", Inst);
            return _cams != null ? _cams.GetValue(hud) as Camera : null;
        }

        // --- a replay's ---------------------------------------------------------------

        public void Set(PromptSet set, ManualLogSource log)
        {
            Clear();
            if (set == null || set.Empty) return;
            _log = log;
            Bind();
            Camera game = GameCamera();
            if (_missing.Length > 0 || game == null)
            {
                log.LogWarning("Replay prompts: not shown, not found in the game: " + (game == null ? "the prompts' camera " : "") + _missing + ".");
                return;
            }
            FindModels();
            if (Models.Count == 0) { log.LogWarning("Replay prompts: not shown, the game has no icon to copy here."); return; }
            _set = set;
            _longest = 0f;
            for (int i = 0; i < set.Prompts.Count; i++)
                if (set.Prompts[i].Until < float.MaxValue) _longest = Math.Max(_longest, set.Prompts[i].Until - set.Prompts[i].From);

            _root = new GameObject("ForestOverlay_Prompts");
            UnityEngine.Object.DontDestroyOnLoad(_root);
            _root.transform.position = Place;
            _root.layer = Models[0].gameObject.layer;
            _root.AddComponent(_panel);
            GameObject eye = new GameObject("ForestOverlay_PromptCamera");
            eye.transform.SetParent(_root.transform, false);
            _cam = eye.AddComponent<Camera>();
            _cam.CopyFrom(game);
            _cam.transform.localPosition = Vector3.zero;
            _cam.transform.localRotation = Quaternion.identity;
            _cam.enabled = false;
            log.LogInfo("Replay prompts: " + set.Prompts.Count + " recorded, " + Models.Count + " kind(s) of icon to copy" + Names() + ".");
        }

        private static string Names()
        {
            string s = "";
            for (int i = 0; i < Models.Count; i++) s += (i > 0 ? ", " : " (") + PropSet.KindOf(Models[i].name) + (Has(Models[i], "_label") ? " text" : "");
            return s + ")";
        }

        /// The prompts at t. `shown` false = another view than first person.
        public void Show(float t, bool shown, Camera view)
        {
            if (_set == null || _cam == null) return;
            int n = 0;
            if (shown && view != null)
            {
                // Those that came before t, back to where the longest could still stand; the ones
                // without an end are the run's last few.
                for (int i = _set.FirstAfter(t) - 1; i >= 0 && n < MaxShown; i--)
                {
                    PromptTrack q = _set.Prompts[i];
                    if (q.ShownAt(t)) _on[n++] = i;
                    else if (t - q.From > _longest && q.Until < float.MaxValue) break;
                }
            }
            for (int i = 0; i < _copies.Count; i++)
            {
                Copy c = _copies[i];
                if (c.Prompt < 0) continue;
                bool keep = false;
                for (int k = 0; k < n; k++) if (_on[k] == c.Prompt) keep = true;
                if (!keep) { c.Prompt = -1; c.Go.SetActive(false); }
            }
            for (int k = 0; k < n; k++) Draw(_on[k], t, view);
            if (_cam.enabled != n > 0) _cam.enabled = n > 0;
        }

        private void Draw(int at, float t, Camera view)
        {
            PromptTrack q = _set.Prompts[at];
            Copy c = null;
            for (int i = 0; i < _copies.Count && c == null; i++) if (_copies[i].Prompt == at) c = _copies[i];
            if (c == null)
            {
                c = Free(q);
                if (c == null) return;
                c.Prompt = at;
                Dress(c, q);
            }
            // As the game's UiFollowTarget does it: the place on the view's screen, no nearer and no farther than its limits.
            Vector3 p = view.WorldToViewportPoint(q.At(t) - view.transform.up * q.Drop);
            bool ahead = p.z > 0f;
            if (c.Go.activeSelf != ahead) c.Go.SetActive(ahead);
            if (!ahead) return;
            p.z = Mathf.Clamp(p.z, q.Near, Mathf.Max(q.Near, q.Far));
            c.Go.transform.position = _cam.ViewportToWorldPoint(p);
            if (c.Fill != null && c.Fill.gameObject.activeSelf) _fillAmount.SetValue(c.Fill, q.FillAt(t), null);
        }

        private Copy Free(PromptTrack q)
        {
            object action = Action(q.Action);
            if (action == null) { Say("the game has no action '" + q.Action + "'"); return null; }
            bool text = (bool)_usesText.Invoke(null, new[] { action });
            Component model = Model(q.Icon, text);
            string kind = PropSet.KindOf(model.name);
            for (int i = 0; i < _copies.Count; i++)
                if (_copies[i].Prompt < 0 && _copies[i].Text == text && _copies[i].Kind == kind) return _copies[i];
            Copy c = Make(model, text, kind);
            _copies.Add(c);
            return c;
        }

        /// The recorded icon's own model when it fits the watcher's binding
        /// (a key is text, a mouse or pad button a picture), else one that does.
        private static Component Model(string icon, bool text)
        {
            Component fits = null;
            for (int i = 0; i < Models.Count; i++)
            {
                if (Has(Models[i], "_label") != text) continue;
                if (PropSet.KindOf(Models[i].name) == icon) return Models[i];
                if (fits == null) fits = Models[i];
            }
            return fits ?? Models[0];
        }

        private Copy Make(Component model, bool text, string kind)
        {
            GameObject holder = new GameObject("ForestOverlay_Holder");
            holder.SetActive(false);
            Copy c = new Copy();
            try
            {
                // Under a switched-off parent nothing of it runs before it is bare.
                GameObject go = (GameObject)UnityEngine.Object.Instantiate(model.gameObject, holder.transform);
                go.SetActive(false);
                Component icon = go.GetComponent(_icon);
                c.Text = text;
                c.Kind = kind;
                c.Sprite = Part(icon, "_sprite") as Component;
                c.Label = Part(icon, "_label") as Component;
                c.Fill = Part(icon, "_fillSprite") as Component;
                c.SideArrow = Go(Part(icon, "_sideUpArrowIcon"));
                c.MiddleArrow = Go(Part(icon, "_middleUpArrowIcon"));
                MonoBehaviour[] scripts = go.GetComponentsInChildren<MonoBehaviour>(true);
                for (int pass = 0; pass < 3; pass++)
                    for (int i = 0; i < scripts.Length; i++)
                        if (scripts[i] != null && !_widget.IsInstanceOfType(scripts[i])) UnityEngine.Object.DestroyImmediate(scripts[i]);
                int left = 0;
                for (int i = 0; i < scripts.Length; i++) if (scripts[i] != null && !_widget.IsInstanceOfType(scripts[i])) left++;
                if (left > 0) Say(left + " script(s) stay on the copy of '" + kind + "'");
                go.name = "ForestOverlay_Prompt_" + kind;
                go.transform.SetParent(_root.transform, false);
                go.transform.localRotation = Quaternion.identity;
                c.Go = go;
            }
            finally { UnityEngine.Object.Destroy(holder); }
            return c;
        }

        /// The recorded prompt's key, bar and arrows.
        private static void Dress(Copy c, PromptTrack q)
        {
            object action = Action(q.Action);
            if (q.Size > 0f) c.Go.transform.localScale = Vector3.one * q.Size;
            if (c.Action != q.Action)
            {
                c.Action = q.Action;
                string key = _mappingFor.Invoke(null, new[] { action }) as string ?? "";
                if (c.Text)
                {
                    if (c.Label != null) _text.SetValue(c.Label, key, null);
                    string back = _backingFor.Invoke(null, new[] { action }) as string;
                    if (c.Sprite != null && !string.IsNullOrEmpty(back)) _spriteName.SetValue(c.Sprite, back, null);
                }
                else if (c.Sprite != null) _spriteName.SetValue(c.Sprite, key, null);
            }
            if (c.Fill != null)
            {
                c.Fill.gameObject.SetActive((q.Flags & PromptSet.FillShown) != 0);
                _fillAmount.SetValue(c.Fill, 0f, null);
            }
            if (c.SideArrow != null) c.SideArrow.SetActive((q.Flags & PromptSet.SideArrow) != 0);
            if (c.MiddleArrow != null) c.MiddleArrow.SetActive((q.Flags & PromptSet.MiddleArrow) != 0);
            c.Go.SetActive(true);
        }

        public void Clear()
        {
            for (int i = 0; i < _copies.Count; i++) if (_copies[i].Go != null) UnityEngine.Object.Destroy(_copies[i].Go);
            _copies.Clear();
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
            _cam = null;
            _set = null;
            _said = "";
        }

        private void Say(string what)
        {
            if (_said.Contains(what)) return;
            _said += what + ";";
            _log.LogWarning("Replay prompts: " + what + ".");
        }

        // --- the game's parts -------------------------------------------------------------

        private static void Bind()
        {
            if (_bound) return;
            _bound = true;
            _icon = Need(GameBridge.FindGameType("TheForest.UI.ActionIcon") ?? GameBridge.FindGameType("ActionIcon"), "ActionIcon");
            Type sprite = Need(GameBridge.FindGameType("UISprite"), "UISprite");
            Type label = Need(GameBridge.FindGameType("UILabel"), "UILabel");
            _widget = Need(GameBridge.FindGameType("UIWidget"), "UIWidget");
            _panel = Need(GameBridge.FindGameType("UIPanel"), "UIPanel");
            Type maps = Need(GameBridge.FindGameType("TheForest.UI.InputMappingIcons"), "InputMappingIcons");
            FieldInfo action = _icon != null ? _icon.GetField("_action", Inst) : null;
            _actions = action != null && action.FieldType.IsEnum ? action.FieldType : null;
            if (_actions == null) _missing += "ActionIcon._action ";
            if (sprite != null)
            {
                _spriteName = Need(sprite.GetProperty("spriteName", Inst), "spriteName");
                _fillAmount = Need(sprite.GetProperty("fillAmount", Inst), "fillAmount");
            }
            if (label != null) _text = Need(label.GetProperty("text", Inst), "text");
            if (maps == null || _actions == null) return;
            Type[] one = { _actions };
            _usesText = Need(maps.GetMethod("UsesText", Stat, null, one, null), "UsesText");
            _mappingFor = Need(maps.GetMethod("GetMappingFor", Stat, null, one, null), "GetMappingFor");
            _backingFor = Need(maps.GetMethod("GetBackingFor", Stat, null, one, null), "GetBackingFor");
        }

        private static T Need<T>(T found, string name) where T : class
        {
            if (found == null) _missing += name + " ";
            return found;
        }

        // The icons themselves before one the game uses now (that may stand half changed). Once: it walks every loaded object.
        private static void FindModels()
        {
            for (int i = Models.Count - 1; i >= 0; i--) if (Models[i] == null) Models.RemoveAt(i);
            if (Models.Count > 0) return;
            UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(_icon);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < all.Length; i++)
                {
                    Component c = all[i] as Component;
                    if (c == null || c.gameObject.scene.IsValid() != (pass == 1)) continue;
                    bool known = false;
                    for (int k = 0; k < Models.Count && !known; k++) known = PropSet.KindOf(Models[k].name) == PropSet.KindOf(c.name);
                    if (!known) Models.Add(c);
                }
        }

        private static object Action(string name)
        {
            return !string.IsNullOrEmpty(name) && Enum.IsDefined(_actions, name) ? Enum.Parse(_actions, name) : null;
        }

        private static object Part(Component icon, string field)
        {
            FieldInfo f = _icon.GetField(field, Inst);
            object v = f != null ? f.GetValue(icon) : null;
            return v as UnityEngine.Object != null ? v : null;
        }

        private static bool Has(Component icon, string field) { return Part(icon, field) != null; }

        private static GameObject Go(object part)
        {
            Component c = part as Component;
            return c != null ? c.gameObject : part as GameObject;
        }
    }
}
