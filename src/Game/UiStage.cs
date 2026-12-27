using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The cards the runner saw over the inventory, in FIRST PERSON of their
    // replay (T-1281; Data/UiTrack, Game/UiWatch): copies of the game's own
    // with nothing on them but texts and pictures, each before a camera of
    // its own out of the world, filled piece by piece as the run says.
    // The game's cards, which hold the watcher's numbers, are not touched.
    // The keys on them are copies of the game's key icons, put where the run
    // says one stood (UiWatch.WalkIcon).
    //
    // A second one shows what the HUD showed at a building (T-1520): the
    // count over a blueprint, put on the screen from its place in the world as
    // the game's UiFollowTarget does it, and the HUD's own icons, where the
    // game has them. The watcher's own are hidden with their camera
    // (PromptStage.HideGame).
    //
    // The game's lines at the bottom left (T-1603) are a card of it, in every view, as the dial is:
    // each a copy of the game's own of that kind, at the place the watcher's grid has when it is
    // not away (Game/GameHudLines). They fade out while the replay bar is up (T-1608).
    //
    // The game's pause menu (T-1670) is a card too, of copies of the pieces the run saw and no others. There are
    // no panels to say what lies over what, so their order goes into the pieces' own depth, and every
    // piece hangs on the card alone, with the colour it was seen in.
    // ------------------------------------------------------------------
    public sealed class UiStage
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Any = Inst | BindingFlags.Static;

        private sealed class Piece
        {
            public int Widget;           // in the run's track
            public Component C;
            public Behaviour On;
            public int State = -1;
            public Quaternion Own;       // as the game has it turned
            public bool Turned;
            public Transform Base;       // what its place is from; null = the card
            public Transform Model;      // the game's own box of the ghost tint row
            public SwatchCopy Swatch;    // made when the run first shows it
        }

        private sealed class Card
        {
            public int Of;
            public GameObject Root;      // off = the card is not up
            public Transform Body;
            public Camera Cam;
            public PromptTrack Follow;   // how it follows; null = it does not
            public GameObject Model;     // the game's own, and the camera that draws it
            public Camera Eye;
            public float Alpha = 1f;     // of all of it
            public bool Moved;           // pieces changed and are not put in their places yet
            public readonly List<Piece> Pieces = new List<Piece>();   // parents first
        }

        private static bool _bound;
        private static Type _label, _sprite, _texture, _panel;
        private static PropertyInfo _width, _height, _color, _text, _spriteName, _fill, _picture, _depth;
        private static MethodInfo _anchor;

        private readonly List<Card> _cards = new List<Card>();
        private readonly Dictionary<string, Texture> _pictures = new Dictionary<string, Texture>();
        private readonly object[] _one = new object[1];
        private UiTrack _set;
        private ManualLogSource _log;
        private bool _saidPicture, _left;    // _left: not every card the run has could be made
        private object _hud;         // the one they are copies of
        private readonly Dictionary<Component, Transform> _boxes = new Dictionary<Component, Transform>();   // copies in the ghost tint row, with the game's own

        /// The cards over the inventory, or with `world` those at a building. Nothing said when the run holds none.
        public void Set(UiTrack set, bool world, ManualLogSource log)
        {
            Clear();
            if (set == null || !set.HasAny(world)) return;
            _log = log;
            Bind();
            _left = false;
            object hud = _hud = UiWatch.Hud();
            if (hud as UnityEngine.Object == null || UiWatch.WidgetType == null || _panel == null)
            {
                log.LogWarning("Replay cards: not shown, not found in the game: its interface.");
                return;
            }
            string said = "";
            for (int i = 0; i < UiTrack.Cards; i++)
            {
                if (i == UiTrack.Cursor || UiTrack.InWorld(i) != world || !set.Has(i)) continue;
                GameObject root = UiTrack.Placed(i) ? UiWatch.RootAt(hud, set.WhereOf(i)) : UiWatch.RootOf(hud, i);
                Camera eye = root != null ? UiWatch.EyeOf(hud, i) : null;
                if (eye == null) { _left = true; said += " card " + i + " is not in the game;"; continue; }
                Component follow = UiTrack.Follows(i) ? PromptWatch.FollowOn(root) : null;
                if (UiTrack.Follows(i) && follow == null) { _left = true; said += " card " + i + " does not follow anything;"; continue; }
                int missing;
                Card c;
                int had = _cards.Count;
                try { c = Make(set, i, root, eye, follow, out missing); }
                catch (Exception e)
                {
                    if (i < UiTrack.Lines) throw;
                    _left = true;
                    // The others are shown without them.
                    while (_cards.Count > had)
                    {
                        if (_cards[had].Root != null) UnityEngine.Object.Destroy(_cards[had].Root);
                        _cards.RemoveAt(had);
                    }
                    log.LogWarning("Replay cards: " + (i == UiTrack.Lines ? "the lines at the bottom left are" : "the pause menu is") + " not shown, a copy failed: " + e.GetType().Name + ": " + e.Message);
                    continue;
                }
                said += " card " + i + " with " + c.Pieces.Count + " piece(s)" + (missing > 0 ? ", " + missing + " not in the game" : "") + ", by " + eye.name + ";";
            }
            Pictures(hud);
            _set = set;
            log.LogInfo("Replay cards:" + said + " " + _pictures.Count + " item picture(s), " + set.States.Count + " state(s) in " + set.Count + " change(s).");
        }

        /// Set for this run before its start was loaded (T-2616): the cards are still copies of the HUD that is there,
        /// and stand where it has them now. False = Set is needed.
        public bool StillGood(UiTrack set)
        {
            if (set == null || !ReferenceEquals(_set, set) || _left || !ReferenceEquals(_hud, UiWatch.Hud()) || _hud as UnityEngine.Object == null) return false;
            for (int i = 0; i < _cards.Count; i++) if (_cards[i].Root == null || _cards[i].Model == null || _cards[i].Eye == null) return false;
            for (int i = 0; i < _cards.Count; i++)
            {
                Stand(_cards[i]);
                Place(_cards[i]);
            }
            return true;
        }

        // Turned and sized as the game's own.
        private static void Stand(Card c)
        {
            c.Body.localRotation = Quaternion.Inverse(c.Eye.transform.rotation) * c.Model.transform.rotation;   // the mat's cog stands turned
            c.Body.localScale = c.Model.transform.lossyScale;
        }

        // Seen as by the game's own camera, and where it is for one that stays there.
        private static void Place(Card c)
        {
            c.Cam.CopyFrom(c.Eye);
            c.Cam.transform.localPosition = Vector3.zero;
            c.Cam.transform.localRotation = Quaternion.identity;
            if (c.Of != UiTrack.Item && c.Of != UiTrack.Clothes && !UiTrack.InWorld(c.Of)) c.Cam.depth -= 0.5f;   // the cursor's copy has the same camera and lies over it
            c.Cam.enabled = true;   // with its object
            if (c.Follow == null && UiTrack.InWorld(c.Of))
                c.Body.localPosition = Quaternion.Inverse(c.Eye.transform.rotation) * ((c.Of == UiTrack.Lines ? GameHudLines.Home(c.Model.transform) : c.Model.transform.position) - c.Eye.transform.position);
        }

        /// The card is there to be shown.
        public bool Has(int card)
        {
            for (int i = 0; i < _cards.Count; i++) if (_cards[i].Of == card) return true;
            return false;
        }

        private Card Make(UiTrack set, int of, GameObject model, Camera eye, Component follow, out int missing)
        {
            Card c = new Card();
            c.Of = of;
            c.Model = model;
            c.Eye = eye;
            c.Root = new GameObject("ForestOverlay_Card" + of);
            _cards.Add(c);   // so that Clear takes it when the rest fails
            c.Root.SetActive(false);
            c.Root.layer = model.layer;
            GameHud.StandCopy(c.Root.transform, of < UiTrack.Holder ? 2 + of : -_cards.Count);   // 0 and 1 are the prompts and the cursor; near 0
            Dictionary<uint, int> widgets = new Dictionary<uint, int>();
            for (int i = 0; i < set.Widgets.Count; i++) if (set.Widgets[i].Card == of) widgets[set.Widgets[i].Path] = i;
            // Under the switched-off root nothing of it runs before it is bare.
            GameObject go;
            if (of == UiTrack.Lines || of == UiTrack.Pause)
            {
                go = new GameObject();
                go.layer = model.layer;
                go.transform.SetParent(c.Root.transform, false);
            }
            else
            {
                go = (GameObject)UnityEngine.Object.Instantiate(model, c.Root.transform);
                Bare(go);
            }
            go.name = "ForestOverlay_CardCopy";
            c.Root.AddComponent(_panel);
            c.Body = go.transform;
            Stand(c);

            List<Component> found = new List<Component>();
            List<uint> paths = new List<uint>();
            if (of == UiTrack.Pause) Flat(model, c.Body, widgets, found, paths);
            else UiWatch.Walk(c.Body, found, paths);
            // Drawn on the layer of its panel, which is now the root: one the camera sees.
            for (int i = 0; of == UiTrack.Pause && i < found.Count && (eye.cullingMask & (1 << c.Root.layer)) == 0; i++) c.Root.layer = found[i].gameObject.layer;
            if (of == UiTrack.Lines) TakeLines(c, set, widgets);
            Take(c, found, paths, widgets);
            if (widgets.Count > 0 && of < UiTrack.Lines) Made(c, widgets, found);
            if (widgets.Count > 0 && of != UiTrack.Pause) Keys(c, widgets);
            missing = widgets.Count;

            GameObject look = new GameObject("ForestOverlay_CardCamera");
            look.transform.SetParent(c.Root.transform, false);
            c.Cam = look.AddComponent<Camera>();
            if (follow != null)
            {
                c.Follow = new PromptTrack();
                PromptWatch.FollowScreen(follow, c.Follow);
            }
            Place(c);
            return c;
        }

        // As many of each kind of line as the run had up at once.
        private void TakeLines(Card c, UiTrack set, Dictionary<uint, int> widgets)
        {
            object hud = UiWatch.Hud();
            List<Component> found = new List<Component>();
            List<uint> paths = new List<uint>();
            UnityEngine.Object[] memory = null;
            for (int k = 0; k < set.Kinds.Count; k++)
            {
                string kind = set.Kinds[k];
                Transform model = UiWatch.LineModel(hud, kind, ref memory);
                if (model == null) { _log.LogWarning("Replay cards: the game has no '" + kind + "' here, the runner's are not shown."); continue; }
                int most = -1;
                for (int n = 0; n < MaxLines; n++)
                {
                    found.Clear();
                    paths.Clear();
                    UiWatch.WalkLine(model, UiWatch.LinePath(kind, n), found, paths);
                    for (int i = 0; i < paths.Count && most < n; i++) if (widgets.ContainsKey(paths[i])) most = n;
                }
                for (int n = 0; n <= most; n++)   // none left out: the keys on them are found by their order
                {
                    GameObject go = (GameObject)UnityEngine.Object.Instantiate(model.gameObject, c.Body);
                    go.name = kind;
                    Bare(go);
                    go.transform.localPosition = Vector3.zero;
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = Vector3.one;
                    found.Clear();
                    paths.Clear();
                    UiWatch.WalkLine(go.transform, UiWatch.LinePath(kind, n), found, paths);
                    Take(c, found, paths, widgets);
                }
            }
        }

        // The pieces of the pause menu the run saw, each copied alone from the watcher's own menu or the game's
        // model of what is not in it yet: the whole of it is some 1300 pieces, a run sees about a hundred.
        private void Flat(GameObject menu, Transform body, Dictionary<uint, int> widgets, List<Component> pieces, List<uint> its)
        {
            List<Component> found = new List<Component>();
            List<uint> paths = new List<uint>();
            UiWatch.Walk(menu.transform, found, paths);
            Transform[] all = menu.GetComponentsInChildren<Transform>(true);
            Transform list = null, options = null;
            for (int i = 0; i < all.Length && list == null; i++)
                if (all[i].name == PauseMenuLayout.Options) { options = all[i]; list = options.parent; }
            // The overlay's entry is put into the menu when it is first opened (Game/PauseMenuEntry).
            if (list != null && list.Find(PauseMenuLayout.EntryName) == null)
                UiWatch.WalkLine(options, UiWatch.PathTo(menu.transform, list) + "/" + PauseMenuLayout.EntryName + "#0", found, paths);
            // The game makes the options pages at the first click on OPTIONS (OptionMenuLoader.Awake).
            Transform prefab = null;
            Type loads = GameBridge.FindGameType("TheForest.UI.OptionMenuLoader");
            Component loader = loads != null ? menu.GetComponentInChildren(loads, true) : null;
            FieldInfo f = loader != null ? loads.GetField("_optionMenuPrefab", Inst) : null;
            object model = f != null ? f.GetValue(loader) : null;   // a Transform (live, 2026-12-23)
            GameObject whole = model as GameObject;
            if (whole != null) prefab = whole.transform;
            else if (model as Component != null) prefab = ((Component)model).transform;
            if (prefab == null) _log.LogInfo("Replay cards: the pause menu's options pages were not found.");
            else if (loader.transform.Find(prefab.name + "(Clone)") == null)
                UiWatch.WalkLine(prefab, UiWatch.PathTo(menu.transform, loader.transform) + "/" + prefab.name + "(Clone)#0", found, paths);

            PropertyInfo order = _panel.GetProperty("depth", Inst);
            if (order == null || order.PropertyType != typeof(int)) order = null;
            if (order == null || _depth == null) _log.LogWarning("Replay cards: the pause menu's panels may lie in the wrong order.");
            for (int i = 0; i < found.Count; i++)
            {
                if (!widgets.ContainsKey(paths[i])) continue;
                Transform of = found[i].transform, top = of;
                Component panel = null;
                for (Transform t = of; t != null && t != menu.transform.parent; t = t.parent)
                {
                    if (panel == null) panel = t.GetComponent(_panel);
                    top = t;
                }
                GameObject go = (GameObject)UnityEngine.Object.Instantiate(of.gameObject, body);
                for (int k = go.transform.childCount - 1; k >= 0; k--) UnityEngine.Object.DestroyImmediate(go.transform.GetChild(k).gameObject);
                Bare(go);
                Behaviour[] others = go.GetComponents<Behaviour>();
                for (int k = 0; k < others.Length; k++) if (!(others[k] is MonoBehaviour)) others[k].enabled = false;
                Renderer mesh = go.GetComponent<Renderer>();
                if (mesh != null) mesh.enabled = false;
                go.transform.localRotation = Quaternion.Inverse(top.rotation) * of.rotation;
                Component copy = go.GetComponent(UiWatch.WidgetType);
                if (order != null && _depth != null) _depth.SetValue(copy, (int)_depth.GetValue(copy, null) + (panel != null ? 1000 * (int)order.GetValue(panel, null) : 0), null);
                pieces.Add(copy);
                its.Add(paths[i]);
                if (!_label.IsInstanceOfType(copy) && SwatchCopy.RowOf(of, menu.transform) != null) _boxes[copy] = of;
            }
        }

        private const int MaxLines = 32;

        private static void Bare(GameObject go)
        {
            Type widget = UiWatch.WidgetType;
            MonoBehaviour[] scripts = go.GetComponentsInChildren<MonoBehaviour>(true);
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < scripts.Length; i++)
                    if (scripts[i] != null && !widget.IsInstanceOfType(scripts[i]) && (pass == 2 || !Needed(scripts[i], scripts))) UnityEngine.Object.DestroyImmediate(scripts[i]);
            for (int i = 0; i < scripts.Length; i++)
                if (scripts[i] != null && !widget.IsInstanceOfType(scripts[i])) throw new InvalidOperationException("the copy keeps the script " + scripts[i].GetType().Name);
            Collider[] solid = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < solid.Length; i++) UnityEngine.Object.DestroyImmediate(solid[i]);
        }

        private static readonly Dictionary<Type, List<Type>> Needs = new Dictionary<Type, List<Type>>();

        // Another script on its object cannot be without it: that one goes first, or Unity says an error (I-0874).
        private static bool Needed(MonoBehaviour script, MonoBehaviour[] scripts)
        {
            for (int i = 0; i < scripts.Length; i++)
            {
                MonoBehaviour other = scripts[i];
                if (other == null || ReferenceEquals(other, script) || other.gameObject != script.gameObject) continue;
                List<Type> needs;
                if (!Needs.TryGetValue(other.GetType(), out needs))
                {
                    needs = new List<Type>();
                    foreach (object a in other.GetType().GetCustomAttributes(typeof(RequireComponent), true))
                    {
                        RequireComponent r = (RequireComponent)a;
                        if (r.m_Type0 != null) needs.Add(r.m_Type0);
                        if (r.m_Type1 != null) needs.Add(r.m_Type1);
                        if (r.m_Type2 != null) needs.Add(r.m_Type2);
                    }
                    Needs[other.GetType()] = needs;
                }
                for (int k = 0; k < needs.Count; k++) if (needs[k].IsInstanceOfType(script)) return true;
            }
            return false;
        }

        // The pieces the game made while playing (the ring of a repair): copies of another piece of the card, hung on
        // something above that one (UiWatch names them "<its name>(Clone)"). The watcher's own game may not have made them yet.
        private void Made(Card c, Dictionary<uint, int> widgets, List<Component> pieces)
        {
            Dictionary<Transform, string> names = new Dictionary<Transform, string>();
            int had = pieces.Count;
            for (int i = 0; i < had && widgets.Count > 0; i++)
            {
                Transform of = pieces[i].transform;
                if (of == c.Body || of.name.IndexOf("(Clone)", StringComparison.Ordinal) >= 0) continue;
                for (Transform on = of.parent; on != null; on = on.parent)
                {
                    string at;
                    if (!names.TryGetValue(on, out at)) names[on] = at = UiWatch.PathTo(c.Body, on);
                    at += "/" + of.name + "(Clone)#";
                    bool any = false;
                    for (int n = 0; n < 4 && !any; n++) any = widgets.ContainsKey(BagTrack.PathHash(at + n));
                    for (int n = 0; any && n < MaxMade && widgets.Count > 0; n++)
                    {
                        uint path = BagTrack.PathHash(at + n);
                        if (!widgets.ContainsKey(path)) continue;
                        GameObject go = (GameObject)UnityEngine.Object.Instantiate(of.gameObject, on);
                        go.name = "ForestOverlay_Made";
                        List<Component> one = new List<Component>();
                        one.Add(go.GetComponent(UiWatch.WidgetType));
                        List<uint> its = new List<uint>();
                        its.Add(path);
                        Take(c, one, its, widgets);
                    }
                    if (on == c.Body) break;
                }
            }
        }

        private const int MaxMade = 32;

        // The key icons the run says stood on a place of the card: of every place and every kind
        // of icon, the ones whose pieces the run has.
        private void Keys(Card c, Dictionary<uint, int> widgets)
        {
            List<Component> models = PromptStage.IconModels();
            Transform[] places = c.Body.GetComponentsInChildren<Transform>(true);
            string[] names = new string[places.Length];
            for (int i = 0; i < places.Length; i++) names[i] = UiWatch.PathTo(c.Body, places[i]);
            List<Component> found = new List<Component>();
            List<uint> paths = new List<uint>();
            for (int i = 0; i < names.Length && widgets.Count > 0; i++)
                for (int m = 0; m < models.Count; m++)
                {
                    found.Clear();
                    paths.Clear();
                    UiWatch.WalkIcon(models[m], names[i], found, paths);
                    bool any = false;
                    for (int k = 0; k < paths.Count; k++) any |= widgets.ContainsKey(paths[k]);
                    if (!any) continue;
                    GameObject go = (GameObject)UnityEngine.Object.Instantiate(models[m].gameObject, c.Body);
                    go.name = "ForestOverlay_Key";
                    go.transform.localRotation = Quaternion.Inverse(c.Body.localRotation);   // upright on a turned card
                    Bare(go);
                    found.Clear();
                    UiWatch.Walk(go.transform, found, new List<uint>());   // in the same order
                    for (int k = 0; k < found.Count; k++)
                    {
                        found[k].gameObject.layer = c.Root.layer;
                        if (_depth != null) _depth.SetValue(found[k], (int)_depth.GetValue(found[k], null) + 1000, null);   // over the card's own
                    }
                    Take(c, found, paths, widgets);
                }
        }

        // The pieces the run drew become the card's; the others stay off.
        private void Take(Card c, List<Component> found, List<uint> paths, Dictionary<uint, int> widgets)
        {
            for (int i = 0; i < found.Count; i++)
            {
                Behaviour on = (Behaviour)found[i];
                // Every object on and every piece off, so that the run alone says what shows; and
                // none tied to another, which would move it back.
                for (Transform t = found[i].transform; t != null && t != c.Root.transform; t = t.parent) if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                if (_anchor != null) _anchor.Invoke(found[i], new object[] { null });
                on.enabled = false;
                int n;
                if (!widgets.TryGetValue(paths[i], out n)) continue;
                Piece p = new Piece();
                p.Widget = n;
                p.C = found[i];
                p.On = on;
                p.Own = found[i].transform.localRotation;
                _boxes.TryGetValue(found[i], out p.Model);
                if (c.Of == UiTrack.Lines) p.Base = UiWatch.BaseOf(found[i].transform, c.Body);
                c.Pieces.Add(p);
                widgets.Remove(paths[i]);
            }
        }

        /// The cards at t; `shown` false = none. `view`: the eyes, for a card that stands in the world.
        /// `lines`: how much of the lines at the bottom left shows, 0 to 1. `paused`: the runner's pause menu is up.
        public void Show(float t, bool shown, Camera view, float lines, bool paused)
        {
            if (_set == null) return;
            for (int i = 0; i < _cards.Count; i++) Show(_cards[i], t, shown && (paused || _cards[i].Of != UiTrack.Pause), view, _cards[i].Of == UiTrack.Lines ? lines : 1f);
        }

        private void Show(Card c, float t, bool shown, Camera view, float alpha)
        {
            if (c.Root == null) return;
            shown |= c.Of == UiTrack.Lines;
            bool faded = alpha != c.Alpha;
            c.Alpha = alpha;
            bool any = false;
            for (int i = 0; shown && i < c.Pieces.Count; i++)
            {
                Piece p = c.Pieces[i];
                int state = _set.StateAt(p.Widget, t);
                any |= state >= 0;
                if (state == p.State)
                {
                    if (faded && state >= 0 && p.Base == null) Tint(p, _set.States[state], alpha);
                    continue;
                }
                p.State = state;
                c.Moved = true;   // kept while the card is not up: its place may be behind the eyes
                if (p.On.enabled != state >= 0) p.On.enabled = state >= 0;
                if (state >= 0) Fill(p, _set.States[state], alpha);
                if (p.Model != null) Swatch(c, p, state >= 0 ? OptionRows.SwatchColour(_set.States[state].Text) : null);
            }
            any &= alpha > 0f;
            Vector3 v = Vector3.zero;
            bool still = UiTrack.InWorld(c.Of) && c.Follow == null;   // stands where it was put
            if (c.Follow != null) any = any && view != null && _set.FollowAt(c.Of, t, out v) && GameHud.OnScreen(view, v, c.Follow, out v);
            else any = any && (still || _set.PlaceAt(c.Of, t, out v));
            if (any)
            {
                if (!still) c.Body.localPosition = GameHud.Before(c.Cam, v.x, v.y, v.z);
                // All of them again: one that moves takes those below it along.
                if (c.Moved) for (int i = 0; i < c.Pieces.Count; i++) if (c.Pieces[i].State >= 0) Put(c, c.Pieces[i], _set.States[c.Pieces[i].State]);
                c.Moved = false;
            }
            if (c.Root.activeSelf != any) c.Root.SetActive(any);
        }

        // The two cubes of the ghost tint row, in the run's colour; null = none.
        private void Swatch(Card c, Piece p, float[] colour)
        {
            if (p.Swatch == null)
            {
                if (colour == null) return;
                string none;
                try { p.Swatch = SwatchCopy.Make(p.Model, c.Root.transform, c.Body, c.Cam, out none); }
                catch (Exception e) { none = e.GetType().Name + ": " + e.Message; }
                if (p.Swatch == null)
                {
                    p.Model = null;
                    _log.LogWarning("Replay cards: the ghost building tint's swatch is not shown, " + none + ".");
                    return;
                }
            }
            p.Swatch.Colour(colour);
        }

        // Its colour. What hangs on another piece fades with that one, as in the game's own fades.
        private void Tint(Piece p, UiState s, float alpha)
        {
            Color c = new Color32((byte)(s.Color >> 24), (byte)(s.Color >> 16), (byte)(s.Color >> 8), (byte)s.Color);
            if (p.Base == null) c.a *= alpha;
            Set(_color, p.C, c);
        }

        private void Fill(Piece p, UiState s, float alpha)
        {
            Tint(p, s, alpha);
            if (_label.IsInstanceOfType(p.C)) Set(_text, p.C, s.Text);
            else if (_sprite.IsInstanceOfType(p.C))
            {
                if (s.Pic.Length > 0) Set(_spriteName, p.C, s.Pic);
                Set(_fill, p.C, s.Fill);
            }
            else if (_texture.IsInstanceOfType(p.C))
            {
                Texture pic;
                if (_pictures.TryGetValue(s.Pic, out pic) && pic != null) Set(_picture, p.C, pic);
                else if (s.Pic.Length == 0) p.On.enabled = false;
                else
                {
                    p.On.enabled = false;   // rather none than another item's
                    if (!_saidPicture) _log.LogWarning("Replay cards: the picture '" + s.Pic + "' is not in the game here.");
                    _saidPicture = true;
                }
            }
            // After the text, which may give a label a size of its own.
            Set(_width, p.C, s.W);
            Set(_height, p.C, s.H);
        }

        private void Set(PropertyInfo what, Component on, object value)
        {
            if (what == null) return;
            _one[0] = value;
            what.GetSetMethod(true).Invoke(on, _one);
        }

        private static void Put(Card c, Piece p, UiState s)
        {
            Transform t = p.C.transform;
            if (t == c.Body) return;   // it is the card
            if (s.Turned) { t.rotation = c.Body.rotation * Quaternion.Euler(0f, 0f, s.Turn); p.Turned = true; }
            else if (p.Turned) { t.localRotation = p.Own; p.Turned = false; }
            Vector3 whole = c.Body.lossyScale, up = t.parent.lossyScale;
            t.position = (p.Base != null ? p.Base : c.Body).TransformPoint(s.P);
            t.localScale = new Vector3(Over(s.Sx * whole.x, up.x), Over(s.Sy * whole.y, up.y), 1f);
            if (p.Swatch != null) p.Swatch.Place(s.P, s.Sx);
        }

        private static float Over(float whole, float parent) { return Mathf.Abs(parent) > 1e-9f ? whole / parent : 1f; }

        // The items' pictures by name, from the game's own list of what a card says of an item.
        private void Pictures(object hud)
        {
            object cache = null;
            PropertyInfo p = hud.GetType().GetProperty("InventoryItemsInfoCache", Any);
            if (p != null) cache = p.GetValue(hud, null);
            else
            {
                FieldInfo f = hud.GetType().GetField("InventoryItemsInfoCache", Any);
                if (f != null) cache = f.GetValue(hud);
            }
            IDictionary all = cache as IDictionary;
            FieldInfo icon = null;
            if (all != null)
                foreach (object info in all.Values)
                {
                    if (info == null) continue;
                    if (icon == null) icon = info.GetType().GetField("_icon", Inst);
                    Take(icon != null ? icon.GetValue(info) as Texture : null);
                }
            for (int i = 0; i < _cards.Count; i++)
                for (int k = 0; k < _cards[i].Pieces.Count; k++)
                    if (_picture != null && _texture.IsInstanceOfType(_cards[i].Pieces[k].C)) Take(_picture.GetValue(_cards[i].Pieces[k].C, null) as Texture);
        }

        private void Take(Texture t) { if (t != null && !_pictures.ContainsKey(t.name)) _pictures[t.name] = t; }

        private static void Bind()
        {
            if (_bound) return;
            _bound = true;
            Type widget = UiWatch.WidgetType;
            _label = GameBridge.FindGameType("UILabel");
            _sprite = GameBridge.FindGameType("UISprite");
            _texture = GameBridge.FindGameType("UITexture");
            _panel = _label != null && _sprite != null && _texture != null ? GameBridge.FindGameType("UIPanel") : null;
            _width = Settable(widget, "width");
            _height = Settable(widget, "height");
            _color = Settable(widget, "color");
            _text = Settable(_label, "text");
            _spriteName = Settable(_sprite, "spriteName");
            _fill = Settable(_sprite, "fillAmount");
            _picture = Settable(_texture, "mainTexture");
            _depth = Settable(widget, "depth");
            if (_depth != null && _depth.PropertyType != typeof(int)) _depth = null;
            _anchor = widget != null ? widget.GetMethod("SetAnchor", Inst, null, new[] { typeof(Transform) }, null) : null;
        }

        private static PropertyInfo Settable(Type type, string name)
        {
            PropertyInfo p = type != null ? type.GetProperty(name, Inst) : null;
            return p != null && p.GetSetMethod(true) != null ? p : null;
        }

        public void Clear()
        {
            for (int i = 0; i < _cards.Count; i++)
            {
                for (int k = 0; k < _cards[i].Pieces.Count; k++) if (_cards[i].Pieces[k].Swatch != null) _cards[i].Pieces[k].Swatch.Clear();
                if (_cards[i].Root != null) UnityEngine.Object.Destroy(_cards[i].Root);
            }
            _cards.Clear();
            _boxes.Clear();
            _pictures.Clear();
            _set = null;
            _hud = null;
            _saidPicture = false;
        }
    }
}
