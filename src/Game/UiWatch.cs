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
    // The game's cards over the inventory in a timed run, for its replay
    // (T-1281; Data/UiTrack). Read-only.
    //
    // THE CARDS (IL, tasks/notes/pc-2026-12-22-il/real-inventory.md, 3):
    // HudGui puts one beside the hovered item 0.2 s after the cursor came,
    // once, and fills it from the watcher's own amounts and wear. So every
    // piece of it that is drawn is read as it is: text, picture, bar, size,
    // place and colour. The cursor's picture is a card too: the game
    // switches between several under HudGui.MouseSprite.
    //
    // THE KEYS on a card (a mouse, a letter) are not in it: the game puts
    // one of its pooled key icons over the card (Game/PromptWatch), so those
    // that stand on a piece of a card are read as pieces of it.
    //
    // OUT OF THE MENUS (T-1520; live 2026-12-23, game-notes *What the HUD
    // shows at a building*) the same for what the HUD shows at a building: the
    // count over a blueprint, a trap's, and all the HUD's own icons. Drawn by
    // the key icons' camera; the first two stand on something in the world, and
    // so do HudGui.HolderWidgets, one for each kind of holder (logs, sticks, a cage).
    //
    // THE OTHERS (a drying rack, 2026-12-23: missing in a replay) are not named here but looked for, once
    // when the HUD is new: every part below its camera with a UiFollowTarget of its own is a card
    // (UiTrack.Extra on), so a kind nobody thought of is in the run too. A key that stands on a part of the
    // HUD that is none is said in the log, once each.
    //
    // THE LINES AT THE BOTTOM LEFT (T-1603; game-notes *The bottom-left HUD messages*) are a card too:
    // what is switched on in HudGui.Grid, in every view and menu, since the grid itself is off with
    // the bag. The game takes them from a pool, so each that comes up is named by its kind and which of
    // that kind it is, not by its place in the grid.
    //
    // THE PAUSE MENU (T-1670; game-notes *How the pause menu is built*) is the last card, read only while the
    // game's view is Pause: every text and picture of it that is switched on, looked for ten times a second,
    // since the game makes the options pages at the first click on OPTIONS. Its panels fade and cut off by
    // themselves, so what counts is whether the game shows a piece (UIWidget.isVisible) and how strongly
    // (finalAlpha). The option rows our own dropdowns and sliders are drawn over (Game/OptionMenus) are in it
    // as the game has them.
    //
    // PIECES MADE LATER (the ring of a repair: clones made at the first one, IL
    // and live): a drawn piece on which, or beside which, more hangs than when it was
    // listed has that part listed again.
    //
    // COST: a card that is up is read as
    // it comes or moves, and ten times a second; every frame for half a second
    // after a piece or a key of it came or went (a craft changes several).
    // The HUD's own icons are always up and are hundreds of pieces, nearly
    // all of them off: each frame looks at those that are drawn and at the
    // next few of the others (AtOnce), and at all only when one came or went
    // or a key did. The game's parts are listed one card a frame.
    // ------------------------------------------------------------------
    public static class UiWatch
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const float ReadEvery = 0.1f;

        // A field of HudGui, and one inside it ("" = none); in UiTrack's order. With a "/" it is a place
        // below the HUD's camera instead: the mat's hints and its grey cog, which no known field names.
        private static readonly string[] Fields = { "_inventoryItemInfoView", "_clothingItemInfoView", "ClickToRemoveInfo", "ClickToEquipInfo", "MouseSprite",
                                                    "ToggleableHud/Inventory/CraftingMatIcons", "ToggleableHud/Inventory/CraftingReceipeBacking",
                                                    "BuildingIngredientsFollow", "TrapReArmIngredientsFollow", "AlwaysOnHud/ActionIconCamera/ActionIcons/IconHolder/IconsAndText" };
        private static readonly string[] Inner = { "_root", "_root", "", "", "", "", "", "", "", "" };

        private sealed class Piece
        {
            public Component C;
            public Behaviour On;
            public uint Path;
            public bool Label, Sprite, Texture;
            public int Track = -1;      // in this run
            public bool Drawn;
            public UiState Was;
            public Color Tint;
            public Texture Pic;
            public Transform At, Over;  // itself and what it hangs on
            public int Kids, OverKids;  // how many hung on them when they were listed
            public bool Made;           // by the game while playing
            public Transform Base;      // of a line: the piece it hangs on; null = its place is from the card
            public Component Panel;     // of the pause menu: the panel it is drawn in
            public bool Seen;
        }

        private sealed class Card
        {
            public GameObject Root;
            public Camera Eye;
            public Component Follow;
            public Piece[] Pieces = new Piece[0];
            public bool Up, Holding;
            public Vector3 At;
            public float Next, Lively;
            public int Relisted;
            public int From;     // where the look at the pieces that are off goes on
            public readonly List<Key> Keys = new List<Key>();
            public readonly List<Line> Lines = new List<Line>();
            public Dictionary<Component, Piece> Known;   // of the pause menu: all it ever showed; Pieces = those on now
            public float Last;
        }

        // One of the lines at the bottom left. The game uses them again, so it is kept.
        private sealed class Line
        {
            public Transform T;
            public string Kind, Path;
            public int Slot = -1;       // which of its kind it is, of those up at once
            public Piece[] Pieces = new Piece[0];
            public bool Up;
            public float Last, Lively;
        }

        // One of the game's key icons on one place of a card. Both come back, so it is kept.
        private sealed class Key
        {
            public Component Icon;
            public Transform On;
            public Piece[] Pieces;
            public bool Up, Seen;
        }

        private static readonly List<Component> Icons = new List<Component>();
        private static readonly List<Transform> IconsOn = new List<Transform>();
        private const int MaxKeys = 64;   // of a card
        private const int AtOnce = 64;    // pieces that are off looked at in one frame
        private const float LivelyFor = 0.5f;
        private const int MaxRelisted = 500;   // of a card: a safety stop

        private static ManualLogSource _log;
        private static bool _bound, _off;
        private static UiTrack _offFor;   // the run whose reading failed; the next one is tried again (T-1365)
        private static string _missing = "";
        private static Type _widget, _label, _sprite, _texture, _panel;
        private static Func<object, bool> _visible;             // of a widget; null = not found, as the next two
        private static Func<object, float> _whole, _panelWhole;  // finalAlpha of a widget, of a panel
        private static Func<object, int> _width, _height;
        private static Func<object, Color> _color;
        private static Func<object, string> _text, _spriteName;
        private static Func<object, float> _fill;
        private static Func<object, Texture> _picture;
        private static object _hud;
        private static readonly Card[] All = new Card[UiTrack.Cards];
        private static UiTrack _set;

        public static void Install(ManualLogSource log) { _log = log; }

        public static void Uninstall()
        {
            _hud = null;
            _set = null;
            for (int i = 0; i < All.Length; i++) All[i] = null;
        }

        // --- the game's parts, for the replay's copy too --------------------------------

        public static Type WidgetType { get { Bind(); return _widget; } }

        public static object Hud() { return GameBridge.ReadStaticField("TheForest.Utils.Scene", "HudGui"); }

        /// The camera that draws the game's HUD; null when it is not there.
        public static Camera HudCamera() { return Field(Hud(), "GuiCamC") as Camera; }

        /// What draws the game's icons over places in the world; null when the game has none.
        public static Behaviour MarkLayer()
        {
            Camera hud = HudCamera();
            return hud != null ? hud.GetComponent("GUILayer") as Behaviour : null;
        }

        /// The card's object in the game's interface; null when it is not there.
        public static GameObject RootOf(object hud, int card)
        {
            if (card == UiTrack.Lines)
            {
                Component grid = Field(hud, "Grid") as Component;
                return grid != null ? grid.gameObject : null;
            }
            if (card == UiTrack.Pause) return Field(hud, "PauseMenu") as GameObject;
            if (card >= UiTrack.Extra) return card - UiTrack.Extra < Extra.Count ? RootAt(hud, Extra[card - UiTrack.Extra]) : null;
            if (card >= UiTrack.Holder)
            {
                Array holders = Field(hud, "HolderWidgets") as Array;
                int n = card - UiTrack.Holder;
                object one = holders != null && n < holders.Length ? holders.GetValue(n) : null;
                Component on = one as Component;
                return on != null ? on.gameObject : one as GameObject;
            }
            if (Fields[card].IndexOf('/') >= 0)
            {
                Camera gui = Field(hud, "GuiCamC") as Camera;
                Transform t = gui != null ? gui.transform.Find(Fields[card]) : null;
                return t != null ? t.gameObject : null;
            }
            object o = Field(hud, Fields[card]);
            if (Inner[card].Length > 0) o = Field(o, Inner[card]);
            Component c = o as Component;
            return c != null ? c.gameObject : o as GameObject;
        }

        /// The object at a place below the HUD's camera (PathTo); null when it is not there.
        public static GameObject RootAt(object hud, string path)
        {
            Camera gui = Field(hud, "GuiCamC") as Camera;
            Transform at = gui != null && path != null ? gui.transform : null;
            string[] steps = at != null ? path.Split('/') : new string[0];
            for (int s = 1; s < steps.Length && at != null; s++)   // the path starts with a "/"
            {
                int mark = steps[s].LastIndexOf('#'), n;
                if (mark < 0 || !int.TryParse(steps[s].Substring(mark + 1), out n)) return null;
                string name = steps[s].Substring(0, mark);
                Transform next = null;
                for (int i = 0; i < at.childCount && next == null; i++) if (at.GetChild(i).name == name && n-- == 0) next = at.GetChild(i);
                at = next;
            }
            return at != null && at != gui.transform ? at.gameObject : null;
        }

        // The places of the cards from UiTrack.Extra on. Kept when the game builds its HUD anew: a card's number stays its own.
        private static readonly List<string> Extra = new List<string>();

        // Those of them below the HUD's own icons: they are not read with these too.
        private static readonly List<Transform> InIcons = new List<Transform>();

        private static bool Own(int card, Transform t)
        {
            if (card != UiTrack.Icons) return false;
            for (int i = 0; i < InIcons.Count; i++) if (InIcons[i] != null && t.IsChildOf(InIcons[i])) return true;
            return false;
        }

        private static void NotOwn(int card, List<Component> found, List<uint> paths)
        {
            for (int k = found.Count - 1; k >= 0; k--) if (Own(card, found[k].transform)) { found.RemoveAt(k); paths.RemoveAt(k); }
        }

        private static void FindExtra(object hud)
        {
            InIcons.Clear();
            GameObject icons = RootOf(hud, UiTrack.Icons);
            Camera gui = Field(hud, "GuiCamC") as Camera;
            if (gui == null) return;
            List<Transform> known = new List<Transform>();
            for (int i = UiTrack.Blueprint; i < UiTrack.Extra; i++)
            {
                GameObject root = i != UiTrack.Icons ? RootOf(hud, i) : null;
                if (root != null && PromptWatch.FollowOn(root) != null) known.Add(root.transform);   // else it is no card
            }
            List<Component> all = PromptWatch.Followers(gui.transform);   // parents first
            int more = 0;
            for (int i = 0; i < all.Count; i++)
            {
                Transform t = all[i].transform;
                bool own = t != gui.transform;
                for (int k = 0; k < known.Count && own; k++) own = !t.IsChildOf(known[k]) && !known[k].IsChildOf(t);
                if (!own) continue;
                known.Add(t);
                string path = PathTo(gui.transform, t);
                if (!Extra.Contains(path))
                {
                    if (Extra.Count >= UiTrack.Extras) { more++; continue; }
                    Extra.Add(path);
                }
                if (icons != null && t.IsChildOf(icons.transform)) InIcons.Add(t);
            }
            if (more > 0) NotFound("room for " + more + " more");
        }

        /// The one of the interface's cameras that draws it. Both draw the same layer, each what is
        /// before it: the hovered item's card is placed for the key icons' camera (IL), the rest is the HUD's.
        public static Camera EyeOf(object hud, int card)
        {
            if (card == UiTrack.Pause)   // it has its own; another in it draws the ghost tint's swatches
            {
                GameObject menu = RootOf(hud, card);
                Transform eye = menu != null ? menu.transform.Find("Camera") : null;
                return eye != null ? eye.GetComponent<Camera>() : null;
            }
            return Field(hud, card == UiTrack.Item || card == UiTrack.Clothes || (UiTrack.InWorld(card) && card != UiTrack.Lines) ? "ActionIconCams" : "GuiCamC") as Camera;
        }

        private static object Field(object of, string name)
        {
            if (of == null || (of is UnityEngine.Object && (UnityEngine.Object)of == null)) return null;
            FieldInfo f = of.GetType().GetField(name, Inst);
            return f != null ? f.GetValue(of) : null;
        }

        /// The pieces below `root`, parents first, each with its number from
        /// the names above it (BagTrack.PathHash). `root` itself is "".
        public static void Walk(Transform root, List<Component> pieces, List<uint> paths)
        {
            Bind();
            if (_widget != null) Below(root, "", pieces, paths);
        }

        /// The pieces of a key icon that stands on the place `on` (PathTo) of a card.
        public static void WalkIcon(Component icon, string on, List<Component> pieces, List<uint> paths)
        {
            Bind();
            if (_widget != null) Below(icon.transform, on + "!" + PropSet.KindOf(icon.name), pieces, paths);
        }

        /// The pieces of a line at the bottom left, or of the game's model of one; `path`: LinePath.
        public static void WalkLine(Transform line, string path, List<Component> pieces, List<uint> paths)
        {
            Bind();
            if (_widget != null) Below(line, path, pieces, paths);
        }

        public static string LinePath(string kind, int slot) { return "/" + kind + "#" + slot; }

        /// "05 Got Item(Clone)003" -> "05 Got Item".
        public static string LineKind(string name)
        {
            int at = name.IndexOf("(Clone)", StringComparison.Ordinal);
            return at > 0 ? name.Substring(0, at) : name;
        }

        /// The nearest piece `t` hangs on, up to and with `top`; null = none.
        public static Transform BaseOf(Transform t, Transform top)
        {
            while (t != top)
            {
                t = t.parent;
                if (t == null) return null;
                if (t.GetComponent(_widget) != null) return t;
            }
            return null;
        }

        /// The game's own of a kind of line, to copy; null when it has none now. `memory`: null at first, kept
        /// by the caller for its other kinds.
        public static Transform LineModel(object hud, string kind, ref UnityEngine.Object[] memory)
        {
            GameObject grid = RootOf(hud, UiTrack.Lines);
            List<Transform> all = new List<Transform>();
            for (int i = 0; grid != null && i < grid.transform.childCount; i++) all.Add(grid.transform.GetChild(i));
            foreach (FieldInfo f in hud.GetType().GetFields(Inst))   // HudGui.BuildMissionWidget and the like: not in the grid
            {
                if (!typeof(Component).IsAssignableFrom(f.FieldType) && f.FieldType != typeof(GameObject)) continue;
                object o = f.GetValue(hud);
                Component c = o as Component;
                GameObject go = o as GameObject;
                if (c != null) all.Add(c.transform);
                else if (go != null) all.Add(go.transform);
            }
            Transform found = Named(all, kind);
            if (found != null) return found;
            if (Models.TryGetValue(kind, out found) && found != null) return found;
            // Else anywhere in memory: about 25 ms, at most once as a replay is set up.
            if (memory == null) memory = Resources.FindObjectsOfTypeAll(_widget);
            all.Clear();
            string bare = Unnumbered(kind);
            for (int i = 0; i < memory.Length && bare.Length > 0; i++)
                for (Transform t = ((Component)memory[i]).transform.parent; t != null; t = t.parent) if (Unnumbered(t.name) == bare) { all.Add(t); break; }
            found = Named(all, kind);
            if (found != null && !found.gameObject.scene.IsValid()) Models[kind] = found;   // an asset is the same for every replay
            return found;
        }

        private static readonly Dictionary<string, Transform> Models = new Dictionary<string, Transform>();

        // By its whole name, else by what follows the number the grid sorts by, which the game may have put there.
        private static Transform Named(List<Transform> all, string kind)
        {
            for (int i = 0; i < all.Count; i++) if (LineKind(all[i].name) == kind) return all[i];
            string bare = Unnumbered(kind);
            for (int i = 0; i < all.Count && bare.Length > 0; i++) if (Unnumbered(all[i].name) == bare) return all[i];
            return null;
        }

        private static string Unnumbered(string name) { return LineKind(name).TrimStart('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', ' '); }

        /// `t` below `root` as Below names it.
        public static string PathTo(Transform root, Transform t)
        {
            if (t == root) return "";
            int n = 0;
            string name = t.name;
            for (int i = 0; i < t.parent.childCount; i++)
            {
                Transform c = t.parent.GetChild(i);
                if (c == t) break;
                if (c.name == name) n++;
            }
            return PathTo(root, t.parent) + "/" + name + "#" + n;
        }

        private static void Below(Transform t, string path, List<Component> pieces, List<uint> paths)
        {
            Component own = t.GetComponent(_widget);
            if (own != null) { pieces.Add(own); paths.Add(BagTrack.PathHash(path)); }
            Dictionary<string, int> seen = null;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform c = t.GetChild(i);
                string name = c.name;
                int n = 0;
                if (seen == null) seen = new Dictionary<string, int>();
                seen.TryGetValue(name, out n);
                seen[name] = n + 1;
                Below(c, path + "/" + name + "#" + n, pieces, paths);
            }
        }

        private static void Bind()
        {
            if (_bound) return;
            _bound = true;
            _widget = GameBridge.FindGameType("UIWidget");
            _label = GameBridge.FindGameType("UILabel");
            _sprite = GameBridge.FindGameType("UISprite");
            _texture = GameBridge.FindGameType("UITexture");
            _width = Get<int>(_widget, "width");
            _height = Get<int>(_widget, "height");
            _color = Get<Color>(_widget, "color");
            _text = Get<string>(_label, "text");
            _spriteName = Get<string>(_sprite, "spriteName");
            _fill = Get<float>(_sprite, "fillAmount");
            _picture = Get<Texture>(_texture, "mainTexture");
            _panel = GameBridge.FindGameType("UIPanel");
            _visible = _widget != null ? FastField.InstanceProperty<bool>(_widget.GetProperty("isVisible", Inst)) : null;
            _whole = Alpha(_widget);
            _panelWhole = Alpha(_panel);
        }

        private static Func<object, float> Alpha(Type type)
        {
            if (type == null) return null;
            FieldInfo f = type.GetField("finalAlpha", Inst);
            return f != null ? FastField.Instance<float>(f) : FastField.InstanceProperty<float>(type.GetProperty("finalAlpha", Inst));
        }

        private static Func<object, T> Get<T>(Type type, string property)
        {
            Func<object, T> get = type != null ? FastField.InstanceProperty<T>(type.GetProperty(property, Inst)) : null;
            if (get == null) _missing += (_missing.Length > 0 ? ", " : "") + property;
            return get;
        }

        // --- reading ---------------------------------------------------------------------

        /// RunRecorder.PropSource, at the end of the frame, after MenuWatch.
        public static void Read(RunRecorder run, float t, bool full)
        {
            if (_off) return;
            UiTrack set = run.Ui();
            if (set == null || ReferenceEquals(set, _offFor)) return;
            try { ReadInto(set, t); }
            catch (Exception e)
            {
                _offFor = set;   // not tried again each frame; what is up goes, or it would stand to the replay's end
                try { if (ReferenceEquals(set, _set)) for (int i = 0; i < All.Length; i++) if (All[i] != null && All[i].Up) Away(All[i], t); }
                catch (Exception) { }
                if (_log != null) _log.LogWarning("Replay cards: off for this run, a reading failed: " + e.GetType().Name + ": " + e.Message);
            }
        }

        private static void ReadInto(UiTrack set, float t)
        {
            object hud = Hud();
            if (hud as UnityEngine.Object == null) return;
            if (!ReferenceEquals(hud, _hud)) First(hud);
            if (_off) return;
            if (_listed < All.Length) List(hud);
            if (!ReferenceEquals(set, _set))
            {
                _set = set;
                for (int i = 0; i < All.Length; i++)
                {
                    if (All[i] == null) continue;
                    All[i].Up = false;
                    All[i].Next = All[i].Lively = 0f;
                    Forget(All[i].Pieces);
                    for (int k = 0; k < All[i].Lines.Count; k++) { All[i].Lines[k].Up = false; Forget(All[i].Lines[k].Pieces); }
                    for (int k = 0; k < All[i].Keys.Count; k++) { All[i].Keys[k].Up = false; Forget(All[i].Keys[k].Pieces); }
                }
            }
            bool menu = MenuWatch.AnyOpen;
            for (int i = 0; i < All.Length; i++)
            {
                Card c = All[i];
                if (c == null) continue;
                if (i == UiTrack.Lines)
                {
                    try { ReadLines(set, c, t); }
                    catch (Exception e)   // the others go on
                    {
                        All[i] = null;
                        Away(c, t);
                        if (_log != null) _log.LogWarning("Replay cards: the lines at the bottom left are off until the next load, a reading failed: " + e.GetType().Name + ": " + e.Message);
                    }
                    continue;
                }
                if (i == UiTrack.Pause)
                {
                    try { ReadPause(set, c, t); }
                    catch (Exception e)
                    {
                        All[i] = null;
                        Away(c, t);
                        if (_log != null) _log.LogWarning("Replay cards: the pause menu is off until the next load, a reading failed: " + e.GetType().Name + ": " + e.Message);
                    }
                    continue;
                }
                bool world = UiTrack.InWorld(i);
                Vector3 on = Vector3.zero;
                bool up = c.Root != null && c.Root.activeInHierarchy &&
                          (world ? !menu && c.Eye.enabled && (!UiTrack.Follows(i) || PromptWatch.FollowPlace(c.Follow, out on)) : menu && (i == UiTrack.Cursor || MenuWatch.BagOpen));
                if (!up) { if (c.Up) Away(c, t); continue; }
                bool moved = !c.Up;
                if (i >= UiTrack.Extra && !c.Up) set.Tell(i, Extra[i - UiTrack.Extra]);
                if (UiTrack.Follows(i)) set.Follow(t, i, on, moved);
                if (i != UiTrack.Cursor && !world)   // where the cursor is, MenuWatch reads
                {
                    Vector3 at = c.Root.transform.position;
                    if (!c.Up || (at - c.At).sqrMagnitude > 1e-10f)
                    {
                        moved = true;
                        c.At = at;
                        Vector3 v = c.Eye.WorldToViewportPoint(at);
                        if (Screen.height > 0) set.Place(t, i, new Vector3((v.x - 0.5f) * Screen.width / Screen.height, v.y - 0.5f, v.z));
                    }
                }
                c.Up = true;
                bool due = moved || t >= c.Next || t < c.Lively;
                if (world && c.Holding | (c.Holding = PromptWatch.Holding)) due = true;   // a key's bar fills in half a second; once more after it
                bool few = i == UiTrack.Icons, all = moved || !few;
                int from = c.From, to = from + AtOnce;
                if (few) c.From = to < c.Pieces.Length ? to : 0;
                if (few || !due)
                    for (int k = 0; k < c.Pieces.Length; k++)
                    {
                        Piece p = c.Pieces[k];
                        if ((few && !p.Drawn && (k < from || k >= to)) || Drawn(p) == p.Drawn) continue;
                        due = all = true;
                        break;
                    }
                if (i != UiTrack.Cursor && ReadKeys(set, c, i, t, due)) due = all = true;
                else if (due && !moved && t < c.Next && t >= c.Lively) c.Lively = t + LivelyFor;
                if (!due) continue;
                c.Next = t + ReadEvery;
                Transform more = null;
                for (int k = 0; k < c.Pieces.Length; k++)
                {
                    Piece p = c.Pieces[k];
                    if (!all && !p.Drawn) continue;
                    ReadPiece(set, c, i, p, t, Vector3.zero);
                    if (more != null || !p.Drawn || i == UiTrack.Cursor || c.Relisted >= MaxRelisted) continue;
                    if (p.At != c.Root.transform && p.Over != null && p.Over.childCount != p.OverKids) more = p.Over;
                    else if (p.At.childCount != p.Kids) more = p.At;
                }
                if (more != null) Relist(set, c, i, more, t);
            }
            if (!menu && _listed == All.Length && Time.unscaledTime >= _keysNext) LookForKeys(hud);
        }

        private static float _keysNext;
        private static readonly HashSet<int> Said = new HashSet<int>();

        // A key on a part of the HUD that no card has: the replay misses it and what it stands beside.
        private static void LookForKeys(object hud)
        {
            _keysNext = Time.unscaledTime + 0.5f;
            Icons.Clear();
            IconsOn.Clear();
            PromptWatch.OnHud(Icons, IconsOn);
            for (int n = 0; n < IconsOn.Count; n++)
            {
                Transform on = IconsOn[n];
                bool has = false;
                for (int i = UiTrack.Blueprint; i < All.Length && !has; i++) has = All[i] != null && All[i].Up && All[i].Root != null && on.IsChildOf(All[i].Root.transform);
                if (has || !Said.Add(on.GetInstanceID())) continue;
                Camera gui = Field(hud, "GuiCamC") as Camera;
                if (_log != null) _log.LogInfo("Replay cards: a key on the HUD is not recorded, it stands on " + (gui != null && on.IsChildOf(gui.transform) ? PathTo(gui.transform, on) : on.name) + ".");
            }
        }

#if DEV
        // For a tester: what HudGui names that no card has.
        private static void SayFields(object hud)
        {
            string s = "";
            foreach (FieldInfo f in hud.GetType().GetFields(Inst))
            {
                object v = f.GetValue(hud);
                IEnumerable many = v as IList;
                if (many == null) many = new[] { v };
                foreach (object o in many)
                {
                    Component c = o as Component;
                    GameObject go = c != null ? c.gameObject : o as GameObject;
                    if (go == null) continue;
                    bool has = false;
                    for (int i = 0; i < All.Length && !has; i++) has = All[i] != null && All[i].Root != null && go.transform.IsChildOf(All[i].Root.transform);
                    if (!has) { s += (s.Length > 0 ? ", " : "") + f.Name; break; }
                }
            }
            if (_log != null) _log.LogInfo("Replay cards: HudGui's fields on no card: " + s + ".");
        }
#endif

        private static void ReadPause(UiTrack set, Card c, float t)
        {
            bool up = MenuWatch.PauseOpen && c.Root != null && c.Root.activeInHierarchy;
            if (!up) { if (c.Up) Away(c, t); return; }
            bool look = !c.Up || t >= c.Next;
            c.Up = true;
            // A slide of an options page is a thousand states: they leave room for the rest of the run.
            if (!look && (t >= c.Lively || t < c.Last + LineStep || set.States.Count > UiTrack.MaxStates / 2)) return;
            c.Last = t;
            if (look)
            {
                c.Next = t + ReadEvery;
                FindPause(c, t);
            }
            int before = set.Count;
            for (int k = 0; k < c.Pieces.Length; k++) ReadPiece(set, c, UiTrack.Pause, c.Pieces[k], t, Vector3.zero);
            if (set.Count != before) c.Lively = t + LivelyFor;   // it slides, fades, lights up
        }

        // What is switched on in it now. What went is hidden first: a list the game makes anew has the same names.
        private static void FindPause(Card c, float t)
        {
            if (c.Known == null) c.Known = new Dictionary<Component, Piece>();
            Found.Clear();
            Found.AddRange(c.Root.GetComponentsInChildren(_widget, false));
            OptionMenus.Numbers(Found);   // off in the game, ours is drawn there
            List<Component> on = Found;
            List<Piece> now = new List<Piece>(on.Count);
            for (int k = 0; k < on.Count; k++)
            {
                Piece p;
                if (!c.Known.TryGetValue(on[k], out p))
                {
                    p = Pieces(new List<Component> { on[k] }, new List<uint> { BagTrack.PathHash(PathTo(c.Root.transform, on[k].transform)) })[0];
                    for (Transform at = on[k].transform; _panel != null && at != null && p.Panel == null; at = at.parent) p.Panel = at.GetComponent(_panel);
                    c.Known[on[k]] = p;
                }
                if (!p.Label && !p.Sprite && !p.Texture) continue;   // it draws nothing
                p.Seen = true;
                now.Add(p);
            }
            for (int k = 0; k < c.Pieces.Length; k++)
            {
                Piece p = c.Pieces[k];
                if (p.Seen) continue;
                if (p.Drawn) _set.Hide(t, p.Track);
                p.Drawn = false;
                p.Track = -1;
                if (p.C == null) c.Known.Remove(p.C);
            }
            c.Pieces = now.ToArray();
            for (int k = 0; k < c.Pieces.Length; k++) c.Pieces[k].Seen = false;
        }

        private static readonly List<Component> Found = new List<Component>();

        // Whether the player sees a piece of the pause menu, and in which colour, its panel's fade in it.
        private static bool InPause(Piece p, out Color tint, out string number, out Vector3 away)
        {
            tint = Color.clear;
            number = null;
            away = Vector3.zero;
            if (p.C == null) return false;
            if (!p.C.gameObject.activeInHierarchy)
            {
                if (!p.Label || !OptionMenus.Number(p.C, out number, out away)) return false;
                tint = _color(p.C);
                if (p.Panel != null && _panelWhole != null) tint.a *= _panelWhole(p.Panel);
                return tint.a > 0.001f;
            }
            bool ours = OptionMenus.Cleared(p.C, out tint) || (!p.On.enabled && OptionMenus.Covers(p.On));
            if (!ours && (!p.On.enabled || (_visible != null && !_visible(p.C)))) return false;
            if (tint.a <= 0f) tint = _color(p.C);
            if (!ours) { if (_whole != null) tint.a = _whole(p.C); }
            else if (p.Panel != null && _panelWhole != null) tint.a *= _panelWhole(p.Panel);   // off, so the game keeps no count of its own
            return tint.a > 0.001f;
        }

        private const float LineStep = 1f / 30f;   // of a line that moves
        private static readonly List<Transform> On = new List<Transform>();

        private static void ReadLines(UiTrack set, Card c, float t)
        {
            if (c.Root == null || !c.Root.activeInHierarchy || !c.Eye.enabled) { if (c.Up) Away(c, t); return; }
            c.Up = true;
            On.Clear();
            Transform grid = c.Root.transform;
            for (int i = 0, n = grid.childCount; i < n; i++)
            {
                Transform child = grid.GetChild(i);
                if (child.gameObject.activeSelf) On.Add(child);
            }
            // Those that went first: one that comes in the same frame can be the same number.
            for (int k = c.Lines.Count - 1; k >= 0; k--)
            {
                Line line = c.Lines[k];
                if (line.Up && !Has(On, line.T)) { line.Up = false; Hide(line.Pieces, t); }
                if (line.T == null && !line.Up) c.Lines.RemoveAt(k);
            }
            bool due = t >= c.Next || t < c.Lively;
            if (t >= c.Next) c.Next = t + ReadEvery;
            for (int i = 0; i < On.Count; i++)
            {
                Line line = null;
                for (int k = 0; k < c.Lines.Count && line == null; k++) if (ReferenceEquals(c.Lines[k].T, On[i])) line = c.Lines[k];
                if (line == null)
                {
                    line = new Line();
                    line.T = On[i];
                    line.Kind = LineKind(On[i].name);
                    c.Lines.Add(line);
                }
                bool came = !line.Up;
                if (came) Start(set, c, line, t);
                bool read = came || t >= line.Last + (t < line.Lively ? LineStep : ReadEvery);
                for (int k = 0; k < line.Pieces.Length && !read; k++) read = Drawn(line.Pieces[k]) != line.Pieces[k].Drawn;
                if (!read) continue;
                line.Last = t;
                int before = set.Count;
                for (int k = 0; k < line.Pieces.Length; k++) ReadPiece(set, c, UiTrack.Lines, line.Pieces[k], t, Vector3.zero);
                if (set.Count != before) { line.Lively = t + LivelyFor; due = true; }   // it slides or fades
            }
            ReadKeys(set, c, UiTrack.Lines, t, due);
        }

        private static bool Has(List<Transform> all, Transform t)
        {
            for (int i = 0; i < all.Count; i++) if (ReferenceEquals(all[i], t)) return true;
            return false;
        }

        private static void Start(UiTrack set, Card c, Line line, float t)
        {
            line.Up = true;
            int slot = 0;
            for (int k = 0; k < c.Lines.Count; k++)
                if (c.Lines[k] != line && c.Lines[k].Up && c.Lines[k].Slot == slot && c.Lines[k].Kind == line.Kind) { slot++; k = -1; }
            set.Kind(line.Kind);
            if (slot == line.Slot) return;
            line.Slot = slot;
            line.Path = LinePath(line.Kind, slot);
            List<Component> found = new List<Component>();
            List<uint> paths = new List<uint>();
            WalkLine(line.T, line.Path, found, paths);
            line.Pieces = Pieces(found, paths);
            for (int k = 0; k < found.Count; k++) line.Pieces[k].Base = BaseOf(found[k].transform, line.T);
            // The keys on it are named by it.
            for (int k = c.Keys.Count - 1; k >= 0; k--)
            {
                if (c.Keys[k].On != null && !c.Keys[k].On.IsChildOf(line.T)) continue;
                if (c.Keys[k].Up) Gone(c.Keys[k], t);
                c.Keys.RemoveAt(k);
            }
        }

        // `t` below the card as the run names it.
        private static string PlaceIn(Card c, Transform t)
        {
            for (int k = 0; k < c.Lines.Count; k++) if (c.Lines[k].Up && c.Lines[k].T != null && t.IsChildOf(c.Lines[k].T)) return c.Lines[k].Path + PathTo(c.Lines[k].T, t);
            return PathTo(c.Root.transform, t);
        }

        // More hangs on `at` than when it was listed.
        private static void Relist(UiTrack set, Card c, int card, Transform at, float t)
        {
            c.Relisted++;
            List<Component> found = new List<Component>();
            List<uint> paths = new List<uint>();
            Below(at, PathTo(c.Root.transform, at), found, paths);
            NotOwn(card, found, paths);
            for (int k = found.Count - 1; k >= 0; k--)
                for (int n = 0; n < c.Pieces.Length; n++)
                    if (ReferenceEquals(c.Pieces[n].C, found[k])) { found.RemoveAt(k); paths.RemoveAt(k); break; }
            Piece[] made = Pieces(found, paths);
            List<Piece> all = new List<Piece>(c.Pieces.Length + made.Length);
            for (int n = 0; n < c.Pieces.Length; n++)
            {
                Piece p = c.Pieces[n];
                if (p.C == null && !p.Drawn) continue;   // gone from the game, and hidden in the run
                if (ReferenceEquals(p.Over, at)) p.OverKids = at.childCount;
                if (ReferenceEquals(p.At, at)) p.Kids = at.childCount;
                all.Add(p);
            }
            all.AddRange(made);
            c.Pieces = all.ToArray();
            for (int n = 0; n < made.Length; n++) ReadPiece(set, c, card, made[n], t, Vector3.zero);
        }

        private static void Forget(Piece[] pieces)
        {
            for (int k = 0; k < pieces.Length; k++) { pieces[k].Track = -1; pieces[k].Drawn = false; }
        }

        // True when one came or went.
        private static bool ReadKeys(UiTrack set, Card c, int card, float t, bool due)
        {
            bool changed = false;
            Icons.Clear();
            IconsOn.Clear();
            PromptWatch.On(c.Root.transform, Icons, IconsOn);
            for (int n = Icons.Count - 1; n >= 0; n--) if (Own(card, IconsOn[n])) { Icons.RemoveAt(n); IconsOn.RemoveAt(n); }
            for (int k = 0; k < c.Keys.Count; k++)
            {
                Key key = c.Keys[k];
                key.Seen = false;
                for (int n = 0; n < Icons.Count && !key.Seen; n++) key.Seen = ReferenceEquals(key.Icon, Icons[n]) && ReferenceEquals(key.On, IconsOn[n]);
                // Before the new ones are read: another icon of its kind in its place has the same pieces in the run.
                if (key.Up && !key.Seen) { Gone(key, t); changed = true; }
            }
            for (int n = 0; n < Icons.Count; n++)
            {
                Key key = null;
                for (int k = 0; k < c.Keys.Count && key == null; k++) if (ReferenceEquals(c.Keys[k].Icon, Icons[n]) && ReferenceEquals(c.Keys[k].On, IconsOn[n])) key = c.Keys[k];
                if (key == null)
                {
                    if (c.Keys.Count >= MaxKeys)
                    {
                        int free = 0;
                        while (free < c.Keys.Count && c.Keys[free].Up) free++;
                        if (free == c.Keys.Count) continue;
                        c.Keys.RemoveAt(free);
                    }
                    key = new Key();
                    key.Icon = Icons[n];
                    key.On = IconsOn[n];
                    List<Component> found = new List<Component>();
                    List<uint> paths = new List<uint>();
                    WalkIcon(key.Icon, PlaceIn(c, key.On), found, paths);
                    key.Pieces = Pieces(found, paths);
                    for (int k = 0; k < found.Count && card == UiTrack.Lines; k++) key.Pieces[k].Base = BaseOf(found[k].transform, key.Icon.transform);
                    c.Keys.Add(key);
                }
                if (key.Up && !due) continue;
                changed |= !key.Up;
                key.Up = true;
                // On what moves with the camera the icon may be a frame behind the place it stands on.
                Vector3 late = UiTrack.Follows(card) ? key.On.position - key.Icon.transform.position : Vector3.zero;
                for (int k = 0; k < key.Pieces.Length; k++) ReadPiece(set, c, card, key.Pieces[k], t, late);
            }
            if (changed) c.Lively = t + LivelyFor;
            return changed;
        }

        private static void Gone(Key key, float t)
        {
            key.Up = false;
            Hide(key.Pieces, t);
        }

        private static void Hide(Piece[] pieces, float t)
        {
            for (int k = 0; k < pieces.Length; k++)
            {
                if (pieces[k].Drawn) _set.Hide(t, pieces[k].Track);
                pieces[k].Drawn = false;
            }
        }

        private static void Away(Card c, float t)
        {
            c.Up = false;
            Hide(c.Pieces, t);
            for (int k = 0; k < c.Lines.Count; k++) if (c.Lines[k].Up) { c.Lines[k].Up = false; Hide(c.Lines[k].Pieces, t); }
            for (int k = 0; k < c.Keys.Count; k++) if (c.Keys[k].Up) Gone(c.Keys[k], t);
        }

        private static void First(object hud)
        {
            Bind();
            _hud = hud;
            _none = _missing;
            _pieces = _listed = 0;
            _mat = RootOf(hud, UiTrack.Mat);
            Said.Clear();
            FindExtra(hud);
            _off = _missing.Length > 0;
            for (int i = 0; i < All.Length; i++) All[i] = null;
            if (_off && _log != null) _log.LogInfo("Replay cards: off, not found: " + _none + ".");
        }

        private static string _none = "";    // what First and List did not find
        private static int _pieces, _listed;
        private static GameObject _mat;

        // The next card's parts.
        private static void List(object hud)
        {
            Card c = null;
            while (c == null && _listed < All.Length)
            {
                int i = _listed++;
                All[i] = c = CardOf(hud, i);
                if (c != null) _pieces += c.Pieces.Length;
            }
            if (_listed < All.Length) return;
#if DEV
            SayFields(hud);
#endif
            if (_log != null) _log.LogInfo("Replay cards: watching " + _pieces + " piece(s), " + Extra.Count + " part(s) of the HUD found by what they stand on" + (_none.Length > 0 ? ", not found: " + _none : "") + ".");
        }

        private static Card CardOf(object hud, int i)
        {
            GameObject root = RootOf(hud, i);
            Camera eye = root != null ? EyeOf(hud, i) : null;
            if (i >= UiTrack.Extra && i < UiTrack.Lines && root == null)
            {
                if (i - UiTrack.Extra < Extra.Count) NotFound(NameOf(i));
                return null;
            }
            if (i >= UiTrack.Holder && i < UiTrack.Extra)
            {
                if (i == UiTrack.Holder && !(Field(hud, "HolderWidgets") is Array)) NotFound("HolderWidgets");
                if (root == null) return null;   // the game has fewer
                for (int k = UiTrack.Holder; k < i; k++) if (All[k] != null && ReferenceEquals(All[k].Root, root)) return null;
            }
            if ((i == UiTrack.Remove || i == UiTrack.Equip) && root != null && _mat != null && root.transform.IsChildOf(_mat.transform)) return null;   // read with the others beside the mat
            if (root == null || (eye == null && i != UiTrack.Cursor)) { NotFound(NameOf(i) + (root != null ? "'s camera" : "")); return null; }
            Card c = new Card();
            c.Root = root;
            c.Eye = eye;
            c.Follow = UiTrack.Follows(i) ? PromptWatch.FollowOn(root) : null;
            if (UiTrack.Follows(i) && c.Follow == null) { NotFound("what " + NameOf(i) + " stands on"); return null; }
            if (i == UiTrack.Lines || i == UiTrack.Pause) return c;   // each is listed as it comes up
            List<Component> found = new List<Component>();
            List<uint> paths = new List<uint>();
            Walk(root.transform, found, paths);
            NotOwn(i, found, paths);
            c.Pieces = Pieces(found, paths);
            return c;
        }

        private static string NameOf(int card) { return card < Fields.Length ? Fields[card] : card < UiTrack.Extra ? "HolderWidgets " + (card - UiTrack.Holder) : card < UiTrack.Lines ? Extra[card - UiTrack.Extra] : card == UiTrack.Lines ? "Grid" : "PauseMenu"; }

        private static void NotFound(string what) { _none += (_none.Length > 0 ? ", " : "") + what; }

        private static bool Drawn(Piece p) { return p.C != null && p.On.enabled && p.C.gameObject.activeInHierarchy; }

        private static Piece[] Pieces(List<Component> found, List<uint> paths)
        {
            Piece[] all = new Piece[found.Count];
            for (int k = 0; k < all.Length; k++)
            {
                Piece p = new Piece();
                p.C = found[k];
                p.On = found[k] as Behaviour;
                p.Path = paths[k];
                p.At = found[k].transform;
                p.Over = p.At.parent;
                p.Kids = p.At.childCount;
                p.OverKids = p.Over != null ? p.Over.childCount : 0;
                p.Made = found[k].name.IndexOf("(Clone)", StringComparison.Ordinal) >= 0;
                p.Label = _label != null && _label.IsInstanceOfType(p.C);
                p.Sprite = _sprite != null && _sprite.IsInstanceOfType(p.C);
                p.Texture = _texture != null && _texture.IsInstanceOfType(p.C);
                all[k] = p;
            }
            return all;
        }

        private static void ReadPiece(UiTrack set, Card c, int card, Piece p, float t, Vector3 late)
        {
            Color seen = Color.clear;
            string number = null;
            if (card == UiTrack.Pause ? !InPause(p, out seen, out number, out late) : !Drawn(p))
            {
                if (p.Drawn) set.Hide(t, p.Track);
                p.Drawn = false;
                return;
            }
            bool cursor = card == UiTrack.Cursor;   // only which picture it is
            UiState s = new UiState();
            Color tint = p.Tint;
            if (!cursor)
            {
                s.W = _width(p.C);
                s.H = _height(p.C);
                tint = card == UiTrack.Pause ? seen : _color(p.C);
                if (p.Label) s.Text = number ?? (card == UiTrack.Pause ? OptionMenus.Shown(p.C, _text(p.C)) : _text(p.C));
                else if (card == UiTrack.Pause) s.Text = OptionMenus.SwatchOf(p.C);   // of a box, as a picture has no words
                if (p.Sprite) { s.Pic = _spriteName(p.C); s.Fill = _fill(p.C); }
                if (p.Texture)
                {
                    Texture pic = _picture(p.C);
                    s.Pic = ReferenceEquals(pic, p.Pic) ? p.Was.Pic : pic != null ? pic.name : "";   // a name makes garbage
                    p.Pic = pic;
                }
                Transform root = c.Root.transform, at = p.C.transform;
                s.P = (p.Base != null ? p.Base : root).InverseTransformPoint(at.position + late);
                // In quarters of a pixel of the game's 720, so that the next line that slides in is the same states again.
                if (card == UiTrack.Lines) s.P = new Vector3(Mathf.Round(s.P.x * 4f) / 4f, Mathf.Round(s.P.y * 4f) / 4f, Mathf.Round(s.P.z * 4f) / 4f);
                Vector3 whole = root.lossyScale, own = at.lossyScale;
                s.Sx = Mathf.Abs(whole.x) > 1e-9f ? own.x / whole.x : 1f;
                s.Sy = Mathf.Abs(whole.y) > 1e-9f ? own.y / whole.y : 1f;
                // Turned on the screen (the parts of a ring). One the game made has it always: the
                // watcher's own may stand otherwise.
                Quaternion q = Quaternion.Inverse(root.rotation) * at.rotation;
                if (p.Made || Mathf.Abs(q.z) > 0.001f)
                {
                    Vector3 e = q.eulerAngles;
                    if ((e.x < 1f || e.x > 359f) && (e.y < 1f || e.y > 359f)) { s.Turned = true; s.Turn = Mathf.Repeat(Mathf.Round(e.z * 10f) / 10f, 360f); }
                }
            }
            if (p.Drawn && s.W == p.Was.W && s.H == p.Was.H && s.Text == p.Was.Text && s.Pic == p.Was.Pic && Mathf.Abs(s.Fill - p.Was.Fill) < 0.002f &&
                (s.P - p.Was.P).sqrMagnitude < 0.01f && Mathf.Abs(s.Sx - p.Was.Sx) < 0.005f && Mathf.Abs(s.Sy - p.Was.Sy) < 0.005f && s.Turned == p.Was.Turned && Mathf.Abs(s.Turn - p.Was.Turn) < 0.5f && Same(tint, p.Tint)) return;
            p.Tint = tint;
            s.Color = Number(tint);
            if (p.Track < 0) p.Track = set.Add(card, p.Path);
            if (p.Track < 0) return;   // the run holds no more
            p.Was = s;
            p.Drawn = true;
            set.Draw(t, p.Track, s);
        }

        private static bool Same(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f && Mathf.Abs(a.a - b.a) < 0.02f;
        }

        private static uint Number(Color c)
        {
            Color32 b = c;
            return ((uint)b.r << 24) | ((uint)b.g << 16) | ((uint)b.b << 8) | b.a;
        }
    }
}
