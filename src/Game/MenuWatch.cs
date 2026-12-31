using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What the runner has open in a timed run, for the replay (T-1193 the
    // survival book, T-1194 the inventory; Data/MenuTrack). Read-only.
    //
    // THE VIEW is read each frame (PlayerInventory.CurrentView), the cursor
    // and its buttons in every view but the world, the rest only while the
    // book or the bag is open.
    //
    // THE BAG (IL, game-notes *The book and the inventory as a replay sees
    // them*): there is no "item under the cursor" to read, so the view that
    // was entered last is kept by a patch, and counts while the game has it
    // enabled. The mat is the crafting cog's list of ingredients; a made
    // item becomes one of them.
    //
    // THE BOOK: which of its parts are drawn (the page, its ticks, what the
    // cursor is on), the texts on it, where it is held from the eyes, and
    // what moves or lights up in it (Game/BookWatch).
    // While it opens and closes the game draws another one, in the runner's
    // hand, with an animator of its own (live 2026-12-22, game-notes): that
    // one's state, which goes on up to 0.4 s after the view is World again.
    // ------------------------------------------------------------------
    public static class MenuWatch
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const float ReadEvery = 0.1f, WordsEvery = 0.5f, HandEvery = 0.05f, FindEvery = 1f;

        public static string Status = "not installed";

        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static Func<object> _inventory, _player;
        private static Func<object, int> _view;
        private static Func<Vector3> _cursor;
        private static Type _views;
        private static int _world, _bag, _bookView, _pauseView = int.MinValue;
        private static readonly Dictionary<int, string> ViewNames = new Dictionary<int, string>();

        private static PropertyInfo _storage, _ingredients, _recipe;
        private static FieldInfo _cog;
        private static Func<object, int> _itemId, _ingredientId, _ingredientAmount;
        private static Func<object, bool> _onMat;
        private static Behaviour _over;

        /// For Game/BagWatch, which reads what the inventory shows: whether
        /// it is open in the frame just read, whose it is, and the item the
        /// cursor was last on.
        public static bool BagOpen { get; private set; }
        public static bool AnyOpen { get; private set; }
        public static bool PauseOpen { get; private set; }
        public static object Inventory { get; private set; }
        public static Behaviour Over { get { return _over; } }

        private static readonly List<int> Mat = new List<int>();

        private static Type _controllerType;
        private static FieldInfo _realBook, _realOpen, _handBook;
        private static Component _controller;
        private static GameObject _book;
        private static Renderer[] _parts = new Renderer[0];
        private static bool[] _drawn = new bool[0];
        private static TextMesh[] _words = new TextMesh[0];
        private static int[] _wordPart = new int[0];   // the renderer that draws each
        private static string[] _wordsWere = new string[0];
        private static string _bitsWere;
        private static readonly BookWatch Moves = new BookWatch();
        private static Type _link;
        private static bool _placed, _reading;   // _reading: the open book is drawn in the run now
        private static GameObject _hand;
        private static Renderer _handLook;
        private static Animator _handAnim;
        private static bool _handOn;
        private static int _handState, _handNext;
        private static float _nextHand, _nextFind;
        private static Vector3 _p;
        private static Quaternion _q;

        private static MenuTrack _set;     // the run it is in
        private static float _next, _nextWords;
        private static bool _off, _open;
        private static MenuTrack _offFor;   // the run whose reading failed; the next one is tried again (T-1365)

        public static void Install(ManualLogSource log, string harmonyId)
        {
            _log = log;
            try
            {
                string missing = Bind(harmonyId);
                _off = _view == null || _inventory == null;
                Status = (_off ? "off" : "watching the book and the inventory") + (missing.Length > 0 ? ", not found: " + missing : "");
            }
            catch (Exception e) { _off = true; Status = "error: " + e.Message; }
            if (log != null) log.LogInfo("Replay menus: " + Status + ".");
        }

        private static string Bind(string harmonyId)
        {
            string missing = "";
            Type lp = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            FieldInfo inventory = lp != null ? lp.GetField("Inventory", Stat) : null;
            if (inventory == null) return "LocalPlayer.Inventory";
            _inventory = FastField.Static<object>(inventory);
            _player = FastField.Static<object>(lp.GetField("GameObject", Stat));

            Type inv = inventory.FieldType;
            PropertyInfo view = inv.GetProperty("CurrentView", Inst);
            _views = inv.GetNestedType("PlayerViews", BindingFlags.Public | BindingFlags.NonPublic);
            if (view == null || _views == null) return "CurrentView";
            _view = FastField.InstanceProperty<int>(view);
            _world = Number("World", ref missing);
            _bag = Number("Inventory", ref missing);
            _bookView = Number("Book", ref missing);
            _pauseView = Number("Pause", ref missing);

            Type input = GameBridge.FindGameType("TheForest.Utils.Input");
            PropertyInfo cursor = input != null ? input.GetProperty("mousePosition", Stat, null, typeof(Vector3), Type.EmptyTypes, null) : null;
            MethodInfo place = cursor != null ? cursor.GetGetMethod(true) : null;
            if (place != null) _cursor = (Func<Vector3>)Delegate.CreateDelegate(typeof(Func<Vector3>), place);
            else missing += " Input.mousePosition";

            _storage = inv.GetProperty("CurrentStorage", Inst);
            _cog = inv.GetField("_craftingCog", Inst);
            if (_cog != null)
            {
                _ingredients = _cog.FieldType.GetProperty("Ingredients", Inst);
                _recipe = _cog.FieldType.GetProperty("HasValideRecipe", Inst);
                Type list = _ingredients != null ? _ingredients.PropertyType : null;
                Type one = list != null && list.IsGenericType ? list.GetGenericArguments()[0] : null;
                if (one != null)
                {
                    _ingredientId = FastField.Instance<int>(one.GetField("_itemID", Inst));
                    _ingredientAmount = FastField.Instance<int>(one.GetField("_amount", Inst));
                }
            }
            if (_storage == null) missing += " CurrentStorage";
            if (_ingredientId == null || _ingredientAmount == null) missing += " the mat's ingredients";
            if (_recipe == null) missing += " HasValideRecipe";

            Type item = GameBridge.FindGameType("TheForest.Items.Inventory.InventoryItemView") ?? GameBridge.FindGameType("InventoryItemView");
            MethodInfo enter = item != null ? item.GetMethod("OnMouseEnterCollider", Inst, null, Type.EmptyTypes, null) : null;
            if (item != null)
            {
                _itemId = FastField.Instance<int>(item.GetField("_itemId", Inst));
                _onMat = FastField.Instance<bool>(item.GetField("_isCraft", Inst));
            }
            if (enter != null && _itemId != null)
            {
                _harmony = new Harmony(harmonyId + ".menuwatch");
                _harmony.Patch(enter, null, new HarmonyMethod(typeof(MenuWatch).GetMethod("EnterPostfix", Stat)));
            }
            else missing += " InventoryItemView.OnMouseEnterCollider";

            _link = GameBridge.FindGameType("SelectPageNumber");
            if (_link == null) missing += " SelectPageNumber";
            _controllerType = GameBridge.FindGameType("survivalBookController");
            if (_controllerType != null)
            {
                _realBook = _controllerType.GetField("survivalBookReal", Inst);
                _realOpen = _controllerType.GetField("realBookOpen", Inst);
                _handBook = _controllerType.GetField("survivalBookAnimated", Inst);
            }
            if (_realBook == null || _realOpen == null) missing += " survivalBookController.survivalBookReal / realBookOpen";
            if (_handBook == null) missing += " survivalBookController.survivalBookAnimated";
            return missing.Trim();
        }

        private static int Number(string view, ref string missing)
        {
            if (Enum.IsDefined(_views, view)) return Convert.ToInt32(Enum.Parse(_views, view));
            missing += " PlayerViews." + view;
            return int.MinValue;
        }

        public static void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            _over = null;
            BagOpen = AnyOpen = PauseOpen = false;
            Inventory = null;
            _set = null;
            _book = null;
            _controller = null;
            _hand = null;
            _handLook = null;
            _handAnim = null;
            _handOn = _reading = false;
        }

        // Read-only; never throws into the game.
        private static void EnterPostfix(object __instance)
        {
            _over = __instance as Behaviour;
        }

        // --- reading ---------------------------------------------------------------

        /// RunRecorder.PropSource, at the end of the frame.
        public static void Read(RunRecorder run, float t, bool full)
        {
            BagOpen = AnyOpen = PauseOpen = false;
            if (_off) return;
            object inv = _inventory();
            if (inv as UnityEngine.Object == null) return;
            int view = _view(inv);
            if (view == _world && !_open && !_handOn) return;
            MenuTrack set = run.Menus();
            if (set == null || ReferenceEquals(set, _offFor)) return;
            if (!ReferenceEquals(set, _set))
            {
                // Another run: what is open now is in it from its first frame.
                _set = set;
                _next = _nextWords = 0f;
                _placed = _reading = _handOn = false;
                _nextHand = _nextFind = 0f;
                for (int i = 0; i < _wordsWere.Length; i++) _wordsWere[i] = null;
            }
            try
            {
                set.Set(t, MenuTrack.View, view == _world ? "" : Name(view));
                bool bag = view == _bag;
                Inventory = inv;
                BagOpen = bag;
                AnyOpen = view != _world;
                PauseOpen = view == _pauseView;
                ReadMouse(set, t, view != _world);
                if (bag) ReadHover(set, t); else ClearBag(set, t);
                if (view == _bookView || _handOn) ReadHand(set, t);
                _open = view != _world;
                if (!_open) { ClearBook(set, t); return; }
                if (_reading && view != _bookView) ClearBook(set, t);   // the bag was opened out of it
                // The one in the hand and the open one change places in one frame.
                bool swaps = view == _bookView && (_reading ? _book == null || !_book.activeInHierarchy : _controller != null);
                if (t < _next && !swaps)
                {
                    if (_reading && view == _bookView && _book != null) Moves.Read(set, t);
                    return;
                }
                _next = t + ReadEvery;
                if (bag) ReadBag(set, inv, t);
                if (view == _bookView) ReadBook(set, t);
            }
            catch (Exception e)
            {
                _offFor = set;   // not tried again each frame; what was open does not stay open in the replay
                _open = BagOpen = AnyOpen = PauseOpen = false;
                set.Set(t, MenuTrack.View, "");
                ReadMouse(set, t, false);
                ClearBag(set, t);
                ClearBook(set, t);
                set.Set(t, MenuTrack.Hand, "");
                _handOn = false;
                if (_log != null) _log.LogWarning("Replay menus: off for this run, a reading failed: " + e.GetType().Name + ": " + e.Message);
            }
        }

        // Each frame a menu is open. The game's own cursor (Utils.Input): in the
        // bag and the book it is a picture the game moves, not the system's.
        private static void ReadMouse(MenuTrack set, float t, bool open)
        {
            if (!open || _cursor == null || Screen.height <= 0)
            {
                set.PointOff(t);
                set.Set(t, MenuTrack.Buttons, "");
                return;
            }
            Vector3 p = _cursor();
            set.Point(t, (p.x - Screen.width * 0.5f) / Screen.height, (p.y - Screen.height * 0.5f) / Screen.height);
            int held = (Input.GetMouseButton(0) ? 1 : 0) | (Input.GetMouseButton(1) ? 2 : 0);
            set.Set(t, MenuTrack.Buttons, held == 0 ? "" : held == 1 ? "1" : held == 2 ? "2" : "3");
        }

        private static string Name(int view)
        {
            string name;
            if (!ViewNames.TryGetValue(view, out name)) ViewNames[view] = name = Enum.GetName(_views, view) ?? view.ToString(CultureInfo.InvariantCulture);
            return name;
        }

        // The item every frame: the cursor crosses several in a tenth of a second.
        private static Behaviour _named;
        private static string _name = "";

        private static void ReadHover(MenuTrack set, float t)
        {
            bool on = _over != null && _over.enabled && _over.gameObject.activeInHierarchy;
            if (on && !ReferenceEquals(_over, _named))
            {
                _named = _over;
                _name = (_onMat != null && _onMat(_over) ? "m" : "") + _itemId(_over).ToString(CultureInfo.InvariantCulture);
            }
            set.Set(t, MenuTrack.Hover, on ? _name : "");
        }

        private static void ReadBag(MenuTrack set, object inv, float t)
        {
            object cog = _cog != null ? _cog.GetValue(inv) : null;
            object storage = _storage != null ? _storage.GetValue(inv, null) : null;
            set.Set(t, MenuTrack.Storage, storage as UnityEngine.Object == null || ReferenceEquals(storage, cog) ? "" : storage.GetType().Name);
            if (cog as UnityEngine.Object == null) return;
            if (_ingredientId != null && _ingredientAmount != null)
            {
                Mat.Clear();
                IEnumerable list = _ingredients.GetValue(cog, null) as IEnumerable;
                if (list != null)
                    foreach (object one in list)
                    {
                        if (one == null) continue;
                        int id = _ingredientId(one), at = 0;
                        while (at < Mat.Count && Mat[at] < id) at += 2;
                        Mat.Insert(at, id);
                        Mat.Insert(at + 1, _ingredientAmount(one));
                    }
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < Mat.Count; i += 2)
                    sb.Append(i > 0 ? "," : "").Append(Mat[i].ToString(CultureInfo.InvariantCulture)).Append(':').Append(Mat[i + 1].ToString(CultureInfo.InvariantCulture));
                set.Set(t, MenuTrack.Mat, sb.ToString());
            }
            if (_recipe != null) set.Set(t, MenuTrack.Recipe, (bool)_recipe.GetValue(cog, null) ? "1" : "");
        }

        private static void ReadBook(MenuTrack set, float t)
        {
            if (_realBook == null || _realOpen == null) return;
            if (!FindController(t)) return;
            GameObject book = _realBook.GetValue(_controller) as GameObject;
            if (book == null || !book.activeInHierarchy || !(bool)_realOpen.GetValue(_controller)) { ClearBook(set, t); return; }
            if (!ReferenceEquals(book, _book))
            {
                _book = book;
                _parts = book.GetComponentsInChildren<Renderer>(true);
                _drawn = new bool[_parts.Length];
                _words = book.GetComponentsInChildren<TextMesh>(true);
                _wordsWere = new string[_words.Length];
                Dictionary<GameObject, int> at = new Dictionary<GameObject, int>(_parts.Length);
                for (int i = 0; i < _parts.Length; i++) at[_parts[i].gameObject] = i;
                _wordPart = new int[_words.Length];
                for (int i = 0; i < _words.Length; i++) { int part; _wordPart[i] = at.TryGetValue(_words[i].gameObject, out part) ? part : -1; }
                _bitsWere = null;
                Moves.Look(book, _parts, _link);
            }
            bool other = Moves.Shown(_drawn) || _bitsWere == null;
            if (other)
            {
                _bitsWere = MenuTrack.Bits(_drawn, _drawn.Length);
                _nextWords = 0f;   // another page: its numbers with it
                Moves.Drawn(_drawn);
            }
            set.Set(t, MenuTrack.Book, _bitsWere);
            if (other || !_reading) Moves.Read(set, t);   // else in the next frame: not both in one
            _reading = true;
            Camera eyes = Camera.main;
            if (eyes != null)
            {
                Transform e = eyes.transform, b = book.transform;
                Vector3 p = e.InverseTransformPoint(b.position);
                Quaternion q = Quaternion.Inverse(e.rotation) * b.rotation;
                if (!_placed || (p - _p).sqrMagnitude > 0.002f * 0.002f || Quaternion.Angle(q, _q) > 0.3f)
                {
                    _placed = true;
                    _p = p;
                    _q = q;
                    set.Set(t, MenuTrack.Place, MenuTrack.PlaceText(p, new Turn(q.x, q.y, q.z, q.w)));
                }
            }
            if (t < _nextWords) return;
            _nextWords = t + WordsEvery;
            for (int i = 0; i < _words.Length; i++)
            {
                if (_wordPart[i] < 0 || !_drawn[_wordPart[i]] || _words[i] == null) continue;   // one not drawn is read as it comes on
                string text = _words[i].text ?? "";
                if (text == _wordsWere[i]) continue;
                _wordsWere[i] = text;
                set.Set(t, MenuTrack.Words, MenuTrack.WordsText(i, text));
            }
        }

        private static void ClearBag(MenuTrack set, float t)
        {
            set.Set(t, MenuTrack.Hover, "");
            set.Set(t, MenuTrack.Storage, "");
            set.Set(t, MenuTrack.Mat, "");
            set.Set(t, MenuTrack.Recipe, "");
        }

        private static void ClearBook(MenuTrack set, float t)
        {
            set.Set(t, MenuTrack.Book, "");
            set.Set(t, MenuTrack.Place, "");
            _placed = _reading = false;
        }

        // The script both books hang on. Looked for when the book is first opened.
        private static bool FindController(float t)
        {
            if (_controller != null) return true;
            if (_controllerType == null || t < _nextFind) return false;
            _nextFind = t + FindEvery;
            _controller = Controller(_player != null ? _player() as GameObject : null);
            _hand = _controller != null && _handBook != null ? _handBook.GetValue(_controller) as GameObject : null;
            _handLook = _hand != null ? _hand.GetComponent<Renderer>() : null;
            _handAnim = _controller != null ? _controller.GetComponent<Animator>() : null;
            if (_controller != null && (_handLook == null || _handAnim == null) && _log != null)
                _log.LogWarning("Replay menus: the book in the hand is not recorded, " + (_handLook == null ? "it" : "its animator") + " was not found.");
            return _controller != null;
        }

        private static Component Controller(GameObject player)
        {
            return player != null && _controllerType != null ? player.GetComponentInChildren(_controllerType, true) : null;
        }

        /// The live player's two books, for the copy (Game/HandBookCopy): the
        /// object the one in the hand moves by, its picture, and the open one.
        public static bool Books(out Transform moves, out GameObject hand, out GameObject real)
        {
            moves = null;
            hand = real = null;
            Component c = Controller(_player != null ? _player() as GameObject : null);
            if (c == null || _handBook == null || _realBook == null) return false;
            moves = c.transform;
            hand = _handBook.GetValue(c) as GameObject;
            real = _realBook.GetValue(c) as GameObject;
            return hand != null;
        }

        private static void ReadHand(MenuTrack set, float t)
        {
            bool on = FindController(t) && _handLook != null && _handAnim != null && _hand.activeInHierarchy && _handLook.enabled && _handAnim.isActiveAndEnabled;
            if (!on)
            {
                if (_handOn) set.Set(t, MenuTrack.Hand, "");
                _handOn = false;
                return;
            }
            AnimatorStateInfo now = _handAnim.GetCurrentAnimatorStateInfo(0);
            bool fades = _handAnim.IsInTransition(0);
            AnimatorStateInfo next = fades ? _handAnim.GetNextAnimatorStateInfo(0) : now;
            int to = fades ? next.fullPathHash : 0;
            if (_handOn && t < _nextHand && now.fullPathHash == _handState && to == _handNext) return;
            if (!_handOn)
            {
                Material page = _handLook.sharedMaterial;
                if (page != null) set.Set(t, MenuTrack.HandPage, MenuTrack.PageName(page.name));
            }
            _handOn = true;
            _nextHand = t + HandEvery;
            AnimLayerState s = new AnimLayerState();
            s.Hash = _handState = now.fullPathHash;
            s.Time = now.normalizedTime;
            s.Next = _handNext = to;
            if (fades)
            {
                s.NextTime = next.normalizedTime;
                s.P = _handAnim.GetAnimatorTransitionInfo(0).normalizedTime;
            }
            set.Set(t, MenuTrack.Hand, MenuTrack.HandText(s));
        }
    }
}
