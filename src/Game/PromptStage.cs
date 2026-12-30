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
    // it but its pictures and its text, in a panel of its own out of the
    // world, drawn by a camera of its own. So it looks as the game's does,
    // with the key the watcher has bound, and the game's own prompts, their
    // pool and their holds are never touched.
    //
    // THE KEYS ON THE BOOK (T-2260: the crafting page's) the same, before a copy of
    // the book's camera, where the run had them on the screen.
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
            public bool Text, Book;
            public string Kind;
            public Component Sprite, Label, Fill;
            public GameObject SideArrow, MiddleArrow;
            public int Prompt = -1;
            public float Filled = -1f;
            public string Action;
            public GameObject Picture;   // what the game draws in the world at such a key; null = none yet
            public int Pictured = -1;    // which one it has
            public bool Doubled;         // the game shows its own there; looked at four times a second
            public float LookNext;
        }

        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const int MaxShown = 32;   // most are pictures at buildings

        private static bool _bound;
        private static string _missing = "";
        private static Type _icon, _actions, _widget, _panel;
        private static MethodInfo _usesText, _mappingFor, _backingFor;
        private static PropertyInfo _spriteName, _text;
        private static Action<object, float> _fillAmount;
        private static Camera _hidden;

        // The game's icons to copy, of each name one with text and one without; found once.
        private static readonly List<Component> Models = new List<Component>();

        private readonly List<Copy> _copies = new List<Copy>();
        private readonly int[] _on = new int[MaxShown];
        private PromptSet _set;
        private ManualLogSource _log;
        private GameObject _root;
        private Camera _cam;
        private GameObject _bookRoot;   // of the keys on the book; null = the run has none
        private Camera _bookCam;
        private string _said = "";

        // --- the game's own ---------------------------------------------------------

        /// Every frame of a replay. True the first time.
        public static bool HideGame()
        {
            Camera c = GameHud.PromptCamera();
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
            if (!GameHud.Check()) c.enabled = true;
        }

        // --- a replay's ---------------------------------------------------------------

        public void Set(PromptSet set, ManualLogSource log)
        {
            Clear();
            if (set == null || set.Empty) return;
            _log = log;
            Bind();
            Camera game = GameHud.PromptCamera();
            if (_missing.Length > 0 || game == null)
            {
                log.LogWarning("Replay prompts: not shown, not found in the game: " + (game == null ? "the prompts' camera " : "") + _missing + ".");
                return;
            }
            FindModels();
            if (Models.Count == 0) { log.LogWarning("Replay prompts: not shown, the game has no icon to copy here."); return; }
            _set = set;
            if (set.Pictures.Count > 0) PromptWatch.FindBoards();
            _root = new GameObject("ForestOverlay_Prompts");
            UnityEngine.Object.DontDestroyOnLoad(_root);
            GameHud.StandCopy(_root.transform, 0);
            _root.layer = Models[0].gameObject.layer;
            _root.AddComponent(_panel);
            GameObject eye = new GameObject("ForestOverlay_PromptCamera");
            eye.transform.SetParent(_root.transform, false);
            _cam = eye.AddComponent<Camera>();
            _cam.CopyFrom(game);
            _cam.transform.localPosition = Vector3.zero;
            _cam.transform.localRotation = Quaternion.identity;
            _cam.enabled = false;
            SetBook(set);
            log.LogInfo("Replay prompts: " + set.Prompts.Count + " recorded, " + Models.Count + " kind(s) of icon to copy" + Names() + ".");
        }

        private void SetBook(PromptSet set)
        {
            bool any = false;
            for (int i = 0; i < set.Prompts.Count && !any; i++) any = (set.Prompts[i].Flags & PromptSet.InBook) != 0;
            if (!any) return;
            Camera game = GameHud.BookCamera();
            if (game == null) { Say("the keys on the book are not shown, the book's camera was not found"); return; }
            _bookRoot = new GameObject("ForestOverlay_BookKeys");
            UnityEngine.Object.DontDestroyOnLoad(_bookRoot);
            GameHud.StandCopy(_bookRoot.transform, UiTrack.Holder + 2);   // past the cards that count up (Game/UiStage)
            _bookRoot.layer = Models[0].gameObject.layer;
            _bookRoot.AddComponent(_panel);
            GameObject eye = new GameObject("ForestOverlay_BookKeysCamera");
            eye.transform.SetParent(_bookRoot.transform, false);
            _bookCam = eye.AddComponent<Camera>();
            _bookCam.CopyFrom(game);
            _bookCam.depth = game.depth - 0.5f;   // the runner's cursor over them
            _bookCam.transform.localPosition = Vector3.zero;
            _bookCam.transform.localRotation = Quaternion.identity;
            _bookCam.enabled = false;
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
            int n = shown && view != null ? _set.ShownAt(t, _on) : 0;
            for (int i = 0; i < _copies.Count; i++)
            {
                Copy c = _copies[i];
                if (c.Prompt < 0) continue;
                bool keep = false;
                for (int k = 0; k < n; k++) if (_on[k] == c.Prompt) keep = true;
                if (!keep) { c.Prompt = -1; if (c.Go != null) c.Go.SetActive(false); if (c.Picture != null) c.Picture.SetActive(false); }
            }
            for (int k = 0; k < n; k++) Draw(_on[k], t, view);
            bool keys = false, book = false;
            for (int k = 0; k < n; k++)
            {
                int f = _set.Prompts[_on[k]].Flags;
                if ((f & PromptSet.InBook) != 0) book = true;
                else if ((f & PromptSet.NoKey) == 0) keys = true;
            }
            if (_cam.enabled != keys) _cam.enabled = keys;
            if (_bookCam != null && _bookCam.enabled != book) _bookCam.enabled = book;
        }

        private void Draw(int at, float t, Camera view)
        {
            PromptTrack q = _set.Prompts[at];
            bool book = (q.Flags & PromptSet.InBook) != 0;
            if (book && _bookCam == null) return;
            Copy c = null;
            for (int i = 0; i < _copies.Count && c == null; i++) if (_copies[i].Prompt == at) c = _copies[i];
            if (c == null)
            {
                c = Free(q);
                if (c == null) return;
                c.Prompt = at;
                c.LookNext = 0f;
                if (c.Go != null) Dress(c, q);
            }
            if (book)
            {
                Vector3 on = PromptSet.OnBook(q.At(t));
                if (!c.Go.activeSelf) c.Go.SetActive(true);
                c.Go.transform.localPosition = GameHud.Before(_bookCam, on.x, on.y, on.z);
                if (c.Fill != null && c.Fill.gameObject.activeSelf) SetFill(c, q.FillAt(t));
                return;
            }
            PictureAt(c, q, t);
            if (c.Go == null) return;
            // As the game's UiFollowTarget does it: the place on the view's screen, no nearer and no farther than its limits.
            Vector3 p;
            bool ahead = GameHud.OnScreen(view, q.At(t), q, out p);
            if (c.Go.activeSelf != ahead) c.Go.SetActive(ahead);
            if (!ahead) return;
            c.Go.transform.localPosition = GameHud.Before(_cam, p.x, p.y, p.z);
            if (c.Fill != null && c.Fill.gameObject.activeSelf) SetFill(c, q.FillAt(t));
        }

        // It stands in the world, so what is before it hides it, as in the game.
        private void PictureAt(Copy c, PromptTrack q, float t)
        {
            Vector3 p0 = q.At(t) + q.PictureOff;
            bool any = q.Picture >= 0 && q.Picture < _set.Pictures.Count;
            if (any && Time.unscaledTime >= c.LookNext)
            {
                c.LookNext = Time.unscaledTime + 0.25f;
                c.Doubled = PromptWatch.BoardAt(p0);
            }
            any &= !c.Doubled;
            if (any && c.Pictured != q.Picture)
            {
                c.Pictured = q.Picture;
                PromptPicture p = _set.Pictures[q.Picture];
                Material look = ActorReplica.MaterialNamed(p.Material);
                if (look == null) Say("the picture's material '" + p.Material + "' is not in the game here");
                // Which of them the run had is not known; one may be made larger (I-1197).
                else if (ActorReplica.SeveralNamed(p.Material) && _twins.Add(p.Material))
                    _log.LogInfo("Replay prompts: the game has more than one material '" + p.Material + "'; one of them is shown.");
                if (c.Picture == null)
                {
                    c.Picture = new GameObject("ForestOverlay_PromptPicture");
                    UnityEngine.Object.DontDestroyOnLoad(c.Picture);
                    c.Picture.AddComponent<MeshFilter>();
                    MeshRenderer r = c.Picture.AddComponent<MeshRenderer>();
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
                c.Picture.layer = p.Layer;
                c.Picture.GetComponent<MeshFilter>().sharedMesh = MeshOf(q.Picture, p);
                MeshRenderer on = c.Picture.GetComponent<MeshRenderer>();
                on.sharedMaterial = look;
                on.enabled = look != null;
            }
            if (c.Picture == null) return;
            if (c.Picture.activeSelf != any) c.Picture.SetActive(any);
            if (!any) return;
            Transform at = c.Picture.transform;
            at.position = p0;
            at.rotation = new Quaternion(q.PictureTurn.X, q.PictureTurn.Y, q.PictureTurn.Z, q.PictureTurn.W);
            at.localScale = q.PictureSize;
        }

        private readonly HashSet<string> _twins = new HashSet<string>();   // said

        private readonly Dictionary<int, Mesh> _meshes = new Dictionary<int, Mesh>();

        private Mesh MeshOf(int number, PromptPicture p)
        {
            Mesh m;
            if (_meshes.TryGetValue(number, out m)) return m;
            int n = p.Count;
            Vector3[] at = new Vector3[n], normal = new Vector3[n];
            Vector4[] tangent = new Vector4[n];
            Vector2[] uv = new Vector2[n], second = new Vector2[n];
            Color32[] colors = new Color32[n];
            for (int i = 0; i < n; i++)
            {
                int k = i * PromptPicture.Per;
                float[] v = p.Corners;
                at[i] = new Vector3(v[k], v[k + 1], v[k + 2]);
                normal[i] = new Vector3(v[k + 3], v[k + 4], v[k + 5]);
                tangent[i] = new Vector4(v[k + 6], v[k + 7], v[k + 8], v[k + 9]);
                uv[i] = new Vector2(v[k + 10], v[k + 11]);
                second[i] = new Vector2(v[k + 12], v[k + 13]);
                uint c = p.Colors[i];
                colors[i] = new Color32((byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c);
            }
            m = new Mesh();
            m.name = "ForestOverlay_PromptPicture";
            m.vertices = at;
            m.normals = normal;
            m.tangents = tangent;
            m.uv = uv;
            m.uv2 = second;
            m.colors32 = colors;
            m.triangles = p.Triangles;
            // The game's shader turns it to the eyes: the corners may all lie in one place.
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 4f);
            _meshes[number] = m;
            return m;
        }

        private Copy Free(PromptTrack q)
        {
            if ((q.Flags & PromptSet.NoKey) != 0)
            {
                for (int i = 0; i < _copies.Count; i++) if (_copies[i].Prompt < 0 && _copies[i].Go == null) return _copies[i];
                Copy bare = new Copy();
                _copies.Add(bare);
                return bare;
            }
            object action = Action(q.Action);
            if (action == null) { Say("the game has no action '" + q.Action + "'"); return null; }
            bool text = (bool)_usesText.Invoke(null, new[] { action });
            Component model = Model(q.Icon, text);
            string kind = PropSet.KindOf(model.name);
            bool book = (q.Flags & PromptSet.InBook) != 0;
            for (int i = 0; i < _copies.Count; i++)
                if (_copies[i].Prompt < 0 && _copies[i].Text == text && _copies[i].Book == book && _copies[i].Kind == kind) return _copies[i];
            Copy c = Make(model, text, kind, book);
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

        private Copy Make(Component model, bool text, string kind, bool book)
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
                c.Book = book;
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
                go.transform.SetParent(book ? _bookRoot.transform : _root.transform, false);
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
                SetFill(c, 0f);
            }
            if (c.SideArrow != null) c.SideArrow.SetActive((q.Flags & PromptSet.SideArrow) != 0);
            if (c.MiddleArrow != null) c.MiddleArrow.SetActive((q.Flags & PromptSet.MiddleArrow) != 0);
            c.Go.SetActive(true);
        }

        private static void SetFill(Copy c, float v)
        {
            if (c.Filled == v) return;
            c.Filled = v;
            _fillAmount(c.Fill, v);
        }

        public void Clear()
        {
            for (int i = 0; i < _copies.Count; i++)
            {
                if (_copies[i].Go != null) UnityEngine.Object.Destroy(_copies[i].Go);
                if (_copies[i].Picture != null) UnityEngine.Object.Destroy(_copies[i].Picture);
            }
            foreach (Mesh m in _meshes.Values) if (m != null) UnityEngine.Object.Destroy(m);
            _meshes.Clear();
            _copies.Clear();
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
            _cam = null;
            if (_bookRoot != null) UnityEngine.Object.Destroy(_bookRoot);
            _bookRoot = null;
            _bookCam = null;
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
                _fillAmount = Need(FastField.InstancePropertySetter<float>(sprite.GetProperty("fillAmount", Inst)), "fillAmount");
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

        /// The game's icons to copy, for the keys on the inventory's cards (Game/UiStage); empty when they are not as expected.
        public static List<Component> IconModels()
        {
            Bind();
            if (_missing.Length == 0) FindModels();
            return Models;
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
                    for (int k = 0; k < Models.Count && !known; k++) known = PropSet.KindOf(Models[k].name) == PropSet.KindOf(c.name) && Has(Models[k], "_label") == Has(c, "_label");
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
