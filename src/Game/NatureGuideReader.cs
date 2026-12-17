using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    public sealed class NatureEntry
    {
        public string Name;
        public string Kind;       // CollectItem / InspectAnimal / InspectPlant
        public int PageIndex;     // into NatureGuideReader.Pages
        public bool Ticked;

        public object Source;     // the game's Entry, re-read for _ticked
        public string TickPath;   // hierarchy path, for the dump
    }

    public sealed class NaturePage
    {
        public string Name;
        public int Total;
        public int Ticked;
    }

    // ------------------------------------------------------------------
    // Reads the survival book's nature guide. INFO-ONLY.
    //
    // Confirmed from IL:
    //   TheForest.Player.TickOffSystem (on the player)
    //     Entry[] _entries
    //   TickOffSystem+Entry
    //     EntryType  _type        CollectItem / InspectAnimal / InspectPlant
    //     AnimalType _animalType  species, for the two Inspect kinds
    //     Int32      _itemId      for CollectItem
    //     Boolean    _ticked      set by the entry's own event handler
    //     GameObject _tickGo      the tick mark drawn on the book page
    //
    // The game does not record which page an entry is on. The tick mark
    // does, by where it sits in the hierarchy - see Data/PageGrouping.
    // ------------------------------------------------------------------
    public sealed class NatureGuideReader
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly ManualLogSource _log;
        private readonly Func<int, string> _itemName;

        private readonly List<NatureEntry> _entries = new List<NatureEntry>();
        private readonly List<NaturePage> _pages = new List<NaturePage>();

        private Type _hostType;
        private FieldInfo _entriesField;
        private FieldInfo _typeField, _animalField, _itemField, _tickedField, _tickGoField;
        private Func<object, bool> _tickedGet;   // every entry, once a second: no boxing
        private int _statusTicked = -1, _statusCount = -1;
        private bool _typesResolved;

        private Component _host;

        // Searching is a full object scan; at the main menu there is
        // nothing to find, so it is rate-limited rather than run each tick.
        private const float SearchInterval = 5f;
        private float _nextSearch;

        public IList<NatureEntry> Entries { get { return _entries; } }
        public IList<NaturePage> Pages { get { return _pages; } }
        public int TickedCount { get; private set; }
        public string Status { get; private set; }

        public NatureGuideReader(ManualLogSource log, Func<int, string> itemName)
        {
            _log = log;
            _itemName = itemName;
            Status = "not read yet";
        }

        public void Refresh()
        {
            if (!ResolveTypes()) return;

            // Fake-null after a save load: the old component is destroyed
            // and a new one exists, so the structure is rebuilt.
            if (_host == null)
            {
                _entries.Clear();
                _pages.Clear();
                TickedCount = 0;
                _statusCount = -1;   // Status is set below: the count line comes back with the guide

                if (Time.unscaledTime < _nextSearch) return;
                _nextSearch = Time.unscaledTime + SearchInterval;

                _host = FindHost();
                if (_host == null)
                {
                    Status = "nature guide not loaded (open a save first)";
                    return;
                }

                BuildStructure();
            }

            UpdateTicks();
            // Rebuilt when a count moves (once a second otherwise).
            if (TickedCount == _statusTicked && _entries.Count == _statusCount) return;
            _statusTicked = TickedCount;
            _statusCount = _entries.Count;
            Status = _entries.Count == 0
                ? "nature guide has no entries"
                : TickedCount + "/" + _entries.Count + " discovered";
        }

        // ------------------------------------------------------------------
        private bool ResolveTypes()
        {
            if (_typesResolved) return _entriesField != null;
            _typesResolved = true;

            _hostType = GameBridge.FindGameType("TheForest.Player.TickOffSystem");
            if (_hostType == null) { Status = "TickOffSystem not found in this game version"; return false; }

            _entriesField = _hostType.GetField("_entries", Flags);
            Type entry = _entriesField != null ? _entriesField.FieldType.GetElementType() : null;
            if (entry == null) { _entriesField = null; Status = "TickOffSystem._entries not found"; return false; }

            _typeField = entry.GetField("_type", Flags);
            _animalField = entry.GetField("_animalType", Flags);
            _itemField = entry.GetField("_itemId", Flags);
            _tickedField = entry.GetField("_ticked", Flags);
            _tickGoField = entry.GetField("_tickGo", Flags);

            _log.LogInfo("TickOffSystem bound. type:" + (_typeField != null) +
                         " animal:" + (_animalField != null) + " item:" + (_itemField != null) +
                         " ticked:" + (_tickedField != null) + " tickGo:" + (_tickGoField != null));

            if (_tickedField == null) { _entriesField = null; Status = "TickOffSystem entries have no _ticked"; return false; }
            _tickedGet = FastField.Instance<bool>(_tickedField);
            return true;
        }

        private Component FindHost()
        {
            // The title screen has no nature guide, and the full object scan
            // below cost ~12 ms every 5 s there (author's v0.24.11 log:
            // repeated "Slow tick: 'collectibles'" at the menu). No player
            // inventory = no game loaded = nothing to find.
            if (!GameLoaded()) return null;

            // The component sits under the player (player/ControllerObjects/
            // SpecialItems/TickOff): a walk of the player's own children
            // costs a fraction of the full scan, which took 18-22 ms in a
            // loaded game and 50-60 ms in a load (T-0796, tester 2026-12-17).
            // The scan stays as the fallback.
            Component own = FromPlayer();
            if (own != null) return own;

            UnityEngine.Object[] found;
            try { found = Resources.FindObjectsOfTypeAll(_hostType); }
            catch (Exception) { return null; }
            if (found == null) return null;

            // FindObjectsOfTypeAll also returns prefab assets; only a
            // component in a loaded scene is the live one.
            for (int i = 0; i < found.Length; i++)
            {
                Component c = found[i] as Component;
                if (c != null && c.gameObject.scene.IsValid()) return c;
            }

            return null;
        }

        private FieldInfo _playerInventory;   // static LocalPlayer.Inventory
        private FieldInfo _playerGo;          // static LocalPlayer.GameObject, the player root
        private bool _inventoryResolved;

        private Component FromPlayer()
        {
            if (_playerGo == null) return null;
            try
            {
                GameObject root = _playerGo.GetValue(null) as GameObject;
                if (root == null) return null;
                Component[] own = root.GetComponentsInChildren(_hostType, true);
                for (int i = 0; i < own.Length; i++)
                    if (own[i] != null) return own[i];
            }
            catch (Exception) { }
            return null;
        }

        private bool GameLoaded()
        {
            if (!_inventoryResolved)
            {
                _inventoryResolved = true;
                Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                if (local != null)
                {
                    _playerInventory = local.GetField("Inventory", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    _playerGo = local.GetField("GameObject", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                }
            }
            if (_playerInventory == null) return true;   // cannot tell: search as before
            try { return _playerInventory.GetValue(null) as UnityEngine.Object != null; }
            catch (Exception) { return true; }
        }

        private void BuildStructure()
        {
            IList array;
            try { array = _entriesField.GetValue(_host) as IList; }
            catch (Exception) { array = null; }
            if (array == null) return;

            List<int[]> chains = new List<int[]>(array.Count);
            List<GameObject> ticks = new List<GameObject>(array.Count);
            Dictionary<int, Transform> byId = new Dictionary<int, Transform>();

            for (int i = 0; i < array.Count; i++)
            {
                object src = array[i];
                if (src == null) continue;

                NatureEntry e = new NatureEntry();
                e.Source = src;
                e.Kind = Read(_typeField, src);
                e.Name = NameFor(src, e.Kind);

                GameObject tick = null;
                try { if (_tickGoField != null) tick = _tickGoField.GetValue(src) as GameObject; }
                catch (Exception) { }

                chains.Add(Chain(tick, byId));
                ticks.Add(tick);
                e.TickPath = tick != null ? PathOf(tick.transform) : "(no tick)";
                _entries.Add(e);
            }

            // Pages in book order: the page objects' sibling order.
            int[] pageIds = PageGrouping.PageIds(chains);

            // An entry with no tick is on no page: not part of the guide (the
            // game lists 44 for 43 ticks; the tab, counts, timer lines and the
            // 100% check all leave it out).
            int[] keep = PageGrouping.OnPage(pageIds);
            if (keep.Length < _entries.Count)
            {
                List<NatureEntry> kept = new List<NatureEntry>(keep.Length);
                List<GameObject> keptTicks = new List<GameObject>(keep.Length);
                int[] keptIds = new int[keep.Length];
                for (int i = 0; i < keep.Length; i++)
                {
                    kept.Add(_entries[keep[i]]);
                    keptTicks.Add(ticks[keep[i]]);
                    keptIds[i] = pageIds[keep[i]];
                }
                _log.LogInfo("Nature guide: " + (_entries.Count - keep.Length) + " entry(ies) with no page left out of the guide.");
                _entries.Clear();
                _entries.AddRange(kept);
                ticks = keptTicks;
                pageIds = keptIds;
            }
            List<int> order = new List<int>();

            for (int i = 0; i < pageIds.Length; i++)
                if (!order.Contains(pageIds[i])) order.Add(pageIds[i]);

            // Insertion sort rather than a capturing Sort delegate - closure
            // classes are a type-load risk on this Mono.
            for (int i = 1; i < order.Count; i++)
            {
                int id = order[i], key = SiblingIndex(byId, id), j = i - 1;
                while (j >= 0 && SiblingIndex(byId, order[j]) > key) { order[j + 1] = order[j]; j--; }
                order[j + 1] = id;
            }

            // The book's own page names (author, 2026-09-27: not the object
            // names, "15 0 Info Tick Off 1"). Every nature page is titled
            // "NATURE GUIDE"; the links leading to a page carry its name
            // ("PLANT LIFE 1" ... "ANIMALS 3", translated by the game).
            // Fallback: the printed title, numbered when repeated.
            List<string> titles = new List<string>();
            for (int p = 0; p < order.Count; p++)
            {
                Transform t;
                string title = order[p] != PageGrouping.NoPage && byId.TryGetValue(order[p], out t)
                    ? (LinkName(t) ?? PrintedTitle(t) ?? Tidy(t.name))
                    : "Other";
                titles.Add(title);
            }
            for (int p = 0; p < order.Count; p++)
            {
                int same = 0, number = 0;
                for (int q = 0; q < titles.Count; q++)
                {
                    if (titles[q] != titles[p]) continue;
                    same++;
                    if (q <= p) number = same;
                }
                NaturePage page = new NaturePage();
                page.Name = same > 1 ? titles[p] + " - page " + number : titles[p];
                _pages.Add(page);
            }

            for (int i = 0; i < _entries.Count; i++)
            {
                _entries[i].PageIndex = order.IndexOf(pageIds[i]);
                _pages[_entries[i].PageIndex].Total++;
            }

            int printed = UseBookNames(ticks, pageIds, byId);
            _log.LogInfo("Nature guide: " + _entries.Count + " entries on " + _pages.Count + " page(s), " +
                         printed + " named as printed in the book.");
        }

        // The names as the book prints them (author, 2026-09-27): each entry's
        // tick mark sits beside its name, a "TrTextMesh - NatureGuideL/R -
        // ..." text on the same page (bridge: Aloe's tick 5 cm from "ALOE").
        // The nearest one wins; an entry with no tick or page keeps its
        // item / animal name. Returns how many were named from the book.
        private int UseBookNames(List<GameObject> ticks, int[] pageIds, Dictionary<int, Transform> byId)
        {
            int named = 0;
            for (int i = 0; i < _entries.Count && i < ticks.Count; i++)
            {
                Transform page;
                if (ticks[i] == null || pageIds[i] == PageGrouping.NoPage || !byId.TryGetValue(pageIds[i], out page)) continue;

                Vector3 at = ticks[i].transform.position;
                TextMesh best = null;
                float bestDistance = float.MaxValue;
                TextMesh[] texts = page.GetComponentsInChildren<TextMesh>(true);
                for (int t = 0; t < texts.Length; t++)
                {
                    if (!texts[t].name.StartsWith("TrTextMesh - NatureGuide")) continue;
                    float d = (texts[t].transform.position - at).sqrMagnitude;
                    if (d < bestDistance) { bestDistance = d; best = texts[t]; }
                }
                string text = best != null ? best.text : null;
                if (string.IsNullOrEmpty(text) || text.Trim().Length == 0) continue;
                _entries[i].Name = TitleCase(text.Trim().Replace('\n', ' '));
                named++;
            }
            return named;
        }

        /// The text on a book link (SelectPageNumber.MyPageNew) that leads to
        /// this page, in title case; null when none has text.
        private static string LinkName(Transform page)
        {
            Transform book = page.parent;
            Type select = GameBridge.FindGameType("SelectPageNumber");
            FieldInfo target = select != null ? select.GetField("MyPageNew", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) : null;
            if (book == null || target == null) return null;
            // Page 1 is also linked from the index, the tabs and the crafting
            // guide as "NATURE GUIDE" (the section); the neighbouring page's
            // link names the page itself ("PLANT LIFE 1") - prefer that.
            string printed = PrintedTitle(page);
            string any = null;
            Component[] links = book.GetComponentsInChildren(select, true);
            for (int i = 0; i < links.Length; i++)
            {
                GameObject to = target.GetValue(links[i]) as GameObject;
                if (to == null || to.transform != page) continue;
                TextMesh mesh = links[i].GetComponentInChildren<TextMesh>(true);
                string text = mesh != null ? mesh.text : null;
                if (string.IsNullOrEmpty(text) || text.Trim().Length == 0) continue;
                string name = TitleCase(text.Trim());
                if (name != printed) return name;
                if (any == null) any = name;
            }
            return any;
        }

        /// The title text printed on a book page, in title case; null when
        /// the page has none.
        private static string PrintedTitle(Transform page)
        {
            for (int i = 0; i < page.childCount; i++)
            {
                Transform c = page.GetChild(i);
                if (!c.name.StartsWith("TrTextMesh - Title")) continue;
                TextMesh mesh = c.GetComponent<TextMesh>();
                string text = mesh != null ? mesh.text : null;
                if (string.IsNullOrEmpty(text) || text.Trim().Length == 0) continue;
                return TitleCase(text.Trim());
            }
            return null;
        }

        private static string TitleCase(string s)
        {
            char[] c = s.ToLowerInvariant().ToCharArray();
            bool start = true;
            for (int i = 0; i < c.Length; i++)
            {
                if (start && char.IsLetter(c[i])) c[i] = char.ToUpperInvariant(c[i]);
                start = c[i] == ' ' || c[i] == '-';
            }
            return new string(c);
        }

        private void UpdateTicks()
        {
            TickedCount = 0;
            for (int p = 0; p < _pages.Count; p++) _pages[p].Ticked = 0;

            for (int i = 0; i < _entries.Count; i++)
            {
                NatureEntry e = _entries[i];

                bool ticked;
                try { ticked = _tickedGet(e.Source); }
                catch (Exception) { ticked = false; }

                e.Ticked = ticked;
                if (!ticked) continue;

                TickedCount++;
                _pages[e.PageIndex].Ticked++;
            }
        }

        // ------------------------------------------------------------------
        private string NameFor(object src, string kind)
        {
            if (kind == "CollectItem" && _itemField != null)
            {
                int id;
                try { id = (int)_itemField.GetValue(src); }
                catch (Exception) { id = -1; }

                string item = id >= 0 ? _itemName(id) : null;
                return item != null ? Tidy(item) : "item " + id;
            }

            string species = Read(_animalField, src);
            // The game's own enum misspells it.
            if (species.StartsWith("Muhshroom", StringComparison.Ordinal))
                species = "Mushroom" + species.Substring("Muhshroom".Length);
            return Tidy(species);
        }

        private static string Read(FieldInfo f, object src)
        {
            if (f == null) return "";
            try
            {
                object v = f.GetValue(src);
                return v != null ? v.ToString() : "";
            }
            catch (Exception) { return ""; }
        }

        private static int[] Chain(GameObject tick, Dictionary<int, Transform> byId)
        {
            if (tick == null) return null;

            List<int> ids = new List<int>();
            for (Transform t = tick.transform; t != null; t = t.parent)
            {
                int id = t.GetInstanceID();
                ids.Add(id);
                byId[id] = t;
            }

            ids.Reverse();
            return ids.ToArray();
        }

        private static int SiblingIndex(Dictionary<int, Transform> byId, int id)
        {
            Transform t;
            return byId.TryGetValue(id, out t) ? t.GetSiblingIndex() : int.MaxValue;
        }

        private static string PathOf(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
            return path;
        }

        /// "GlaucousWingedGull" -> "Glaucous Winged Gull", "page_birds" -> "Page birds".
        public static string Tidy(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "unknown";

            StringBuilder sb = new StringBuilder(raw.Length + 4);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c == '_' || c == '-') { if (sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' '); continue; }

                if (i > 0 && char.IsUpper(c) && char.IsLower(raw[i - 1]) && sb[sb.Length - 1] != ' ')
                    sb.Append(' ');

                sb.Append(sb.Length == 0 ? char.ToUpperInvariant(c) : c);
            }

            return sb.ToString().Trim();
        }

#if DEV
        // ------------------------------------------------------------------
        /// Everything the reader sees, for refining page names and checking
        /// the grouping against the real book. Dev build only (T-0472).
        public string WriteDump()
        {
            string path = Path.Combine(GameDumper.DumpDirectory,
                                       "natureguide_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt");

            using (StreamWriter w = new StreamWriter(path, false, Encoding.UTF8))
            {
                w.WriteLine("# The Forest nature guide (TickOffSystem)");
                w.WriteLine("# generated " + DateTime.Now);
                w.WriteLine("# " + Status);
                w.WriteLine("# columns: page | name | kind | ticked | tick path");
                w.WriteLine();

                for (int i = 0; i < _entries.Count; i++)
                {
                    NatureEntry e = _entries[i];
                    w.WriteLine(_pages[e.PageIndex].Name + " | " + e.Name + " | " + e.Kind + " | " +
                                (e.Ticked ? "yes" : "no") + " | " + e.TickPath);
                }
            }

            _log.LogInfo("Nature guide -> " + path);
            return path;
        }
#endif
    }
}
