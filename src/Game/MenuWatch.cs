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
    // cursor is on), the texts on it, and where it is held from the eyes.
    // ------------------------------------------------------------------
    public static class MenuWatch
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const float ReadEvery = 0.1f, WordsEvery = 0.5f;

        public static string Status = "not installed";

        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static Func<object> _inventory, _player;
        private static Func<object, int> _view;
        private static Func<Vector3> _cursor;
        private static Type _views;
        private static int _world, _bag, _bookView;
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
        public static object Inventory { get; private set; }
        public static Behaviour Over { get { return _over; } }

        private static readonly List<int> Mat = new List<int>();

        private static Type _controllerType;
        private static FieldInfo _realBook, _realOpen;
        private static Component _controller;
        private static GameObject _book;
        private static Renderer[] _parts = new Renderer[0];
        private static bool[] _drawn = new bool[0];
        private static TextMesh[] _words = new TextMesh[0];
        private static string[] _wordsWere = new string[0];
        private static string _bitsWere;
        private static bool _placed;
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

            _controllerType = GameBridge.FindGameType("survivalBookController");
            if (_controllerType != null)
            {
                _realBook = _controllerType.GetField("survivalBookReal", Inst);
                _realOpen = _controllerType.GetField("realBookOpen", Inst);
            }
            if (_realBook == null || _realOpen == null) missing += " survivalBookController.survivalBookReal / realBookOpen";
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
            BagOpen = AnyOpen = false;
            Inventory = null;
            _set = null;
            _book = null;
            _controller = null;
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
            BagOpen = AnyOpen = false;
            if (_off) return;
            object inv = _inventory();
            if (inv as UnityEngine.Object == null) return;
            int view = _view(inv);
            if (view == _world && !_open) return;
            MenuTrack set = run.Menus();
            if (set == null || ReferenceEquals(set, _offFor)) return;
            if (!ReferenceEquals(set, _set))
            {
                // Another run: what is open now is in it from its first frame.
                _set = set;
                _next = _nextWords = 0f;
                _placed = false;
                for (int i = 0; i < _wordsWere.Length; i++) _wordsWere[i] = null;
            }
            try
            {
                set.Set(t, MenuTrack.View, view == _world ? "" : Name(view));
                bool bag = view == _bag;
                Inventory = inv;
                BagOpen = bag;
                AnyOpen = view != _world;
                ReadMouse(set, t, view != _world);
                if (bag) ReadHover(set, t); else ClearBag(set, t);
                _open = view != _world;
                if (!_open) { ClearBook(set, t); return; }
                if (t < _next) return;
                _next = t + ReadEvery;
                if (bag) ReadBag(set, inv, t);
                if (view == _bookView) ReadBook(set, t);
            }
            catch (Exception e)
            {
                _offFor = set;   // not tried again each frame; what was open does not stay open in the replay
                _open = BagOpen = AnyOpen = false;
                set.Set(t, MenuTrack.View, "");
                ReadMouse(set, t, false);
                ClearBag(set, t);
                ClearBook(set, t);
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
            if (_controller == null)
            {
                GameObject player = _player != null ? _player() as GameObject : null;
                _controller = player != null ? player.GetComponentInChildren(_controllerType, true) : null;
                if (_controller == null) return;
            }
            GameObject book = _realBook.GetValue(_controller) as GameObject;
            if (book == null || !book.activeInHierarchy || !(bool)_realOpen.GetValue(_controller)) { ClearBook(set, t); return; }
            if (!ReferenceEquals(book, _book))
            {
                _book = book;
                _parts = book.GetComponentsInChildren<Renderer>(true);
                _drawn = new bool[_parts.Length];
                _words = book.GetComponentsInChildren<TextMesh>(true);
                _wordsWere = new string[_words.Length];
            }
            for (int i = 0; i < _parts.Length; i++) _drawn[i] = _parts[i] != null && _parts[i].enabled && _parts[i].gameObject.activeInHierarchy;
            string bits = MenuTrack.Bits(_drawn, _drawn.Length);
            if (bits != _bitsWere) _nextWords = 0f;   // another page: its numbers with it
            _bitsWere = bits;
            set.Set(t, MenuTrack.Book, bits);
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
                if (_words[i] == null || !_words[i].gameObject.activeInHierarchy) continue;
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
            _placed = false;
        }
    }
}
