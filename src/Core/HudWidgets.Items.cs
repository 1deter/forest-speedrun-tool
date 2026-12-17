using System.Collections.Generic;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Tracked items in Edit HUD's Values list (T-0752; mock
    // docs/mocks/T-0712-lists.html, screens vals / add / item). A tracked
    // item is a value like Speed: a tick row with its name and a > to its
    // own page (Place, Text before / after, Hide at 0, an x to remove it).
    // Under the values a + row turns into a text field: letters in order
    // find any item the game has (Data/ItemSearch), the matched letters
    // yellow, the first row picked; Up / Down move the pick, Enter adds,
    // Esc cancels. The rows exist while Edit HUD is open only. The slots
    // behind them: Data/ItemValues, Core/HudSettings, HudLines.
    // ------------------------------------------------------------------
    public sealed partial class HudWidgets
    {
        private const int VisibleResults = 7;
        private const int PlusSize = 11, ResultSize = 11;   // the mock's 16 and 15 px at the window's 1.40625 px a unit

        private readonly GUIContent[] _itemNames = new GUIContent[ItemValues.MaxSlots];
        private readonly List<string> _slotNames = new List<string>();
        private readonly List<string> _excluded = new List<string>();

        private bool _adding;
        private string _addQuery = "", _addBuilt;
        private int _addPick, _addTop;
        private readonly List<int> _found = new List<int>();
        private readonly List<int> _hitAt = new List<int>();
        private readonly List<ResultRow> _rows = new List<ResultRow>();

        // The game's items by the name a runner reads, built once the game's list answers.
        private readonly List<string> _catGame = new List<string>();
        private readonly List<string> _catLabel = new List<string>();
        private int _catFrom = -1;
        private readonly GUIContent _catNote = new GUIContent("");
        private string _catNoteFor;

        private sealed class ResultRow
        {
            public GUIContent[] Parts;
            public bool[] Hit;
        }

        private static readonly GUIContent PlusText = new GUIContent("+");
        private static readonly GUIContent PlusItemText = new GUIContent("+  Item");
        private static readonly GUIContent AddHint = new GUIContent("Type an item");
        private readonly object _addField = new object();
        private static readonly GUIContent NoMatchText = new GUIContent("No item matches.");
        private static readonly GUIContent FullText = new GUIContent("All 12 item values are in use.");
        private static readonly GUIContent HideAtZeroText = new GUIContent("Hide at 0");
        private static readonly GUIContent RemoveText = new GUIContent("REMOVE");
        private static GUIStyle _hitStyle, _restStyle, _pickStyle;
        private static object _itemStylesFor;

        private static void EnsureItemStyles()
        {
            if (_hitStyle != null && ReferenceEquals(_itemStylesFor, UiKit.Palette)) return;
            _itemStylesFor = UiKit.Palette;
            _hitStyle = UiKit.Style(EditRows.Label);
            _hitStyle.normal.textColor = UiKit.Accent;
            _hitStyle.fontSize = ResultSize;
            _restStyle = UiKit.Style(EditRows.Label);
            _restStyle.normal.textColor = MenuRows.Dim;
            _restStyle.fontSize = ResultSize;
            _pickStyle = UiKit.Style(_restStyle);
            _pickStyle.normal.textColor = Color.white;
        }

        private GUIContent ItemContent(HudSettings settings, int slot)
        {
            GUIContent c = _itemNames[slot];
            if (c == null) _itemNames[slot] = c = new GUIContent("");
            string name = ItemWords.Say(settings.ItemName(slot));
            if (!string.Equals(c.text, name)) c.text = name;
            return c;
        }

        /// Closes the add field (the page was left, the window closed).
        private void CloseAdd()
        {
            if (_adding) MenuRows.CancelTyping();
            _adding = false;
            _addQuery = "";
            _addBuilt = null;
            _found.Clear();
        }

        // --- the rows under the values --------------------------------------------

        private float DrawItemRows(float y, float w, HudSettings settings, ModuleHost host)
        {
            EnsureItemStyles();
            for (int s = 0; s < ItemValues.MaxSlots; s++)
            {
                if (settings.ItemName(s).Length == 0) continue;
                int line = HudSettings.ItemLine(s);
                bool shown = settings.Shows(line), ticked;
                GUIContent where = IsFree(line) ? FreeWord : IsDocked(line) ? TimerWord : NoWord;
                if (EditRows.Link(ref y, w, shown ? 1 : 0, ItemContent(settings, s), where, false, out ticked))
                {
                    _valueLine = line;
                    OpenText(line);
                    CloseAdd();
                    GoTo(Page.Value);
                    return y;
                }
                if (ticked != shown) settings.SetShows(line, ticked);
            }
            settings.ItemNames(_slotNames);
            if (ItemValues.FreeSlot(_slotNames) < 0)
            {
                y += UiText.Draw(0f, y + 4f, w, FullText, UiKit.HintStyle) + 4f;
                return y;
            }
            return _adding ? DrawAdd(y, w, settings, host) : DrawPlus(y, w);
        }

        private float DrawPlus(float y, float w)
        {
            // "+  Item" dim on its own row (no button box, T-0773; the mock's row.plus, T-0912)
            if (MenuRows.Action(new Rect(0f, y, MenuRows.ActionWidth(PlusItemText, PlusSize) + 8f, EditRows.LinkH - 4f), PlusItemText, PlusSize, true, TextAnchor.MiddleLeft, MenuRows.Dim, Color.white, false))
            {
                _adding = true;
                _addQuery = "";
                _addBuilt = null;
                _addPick = 0;
                _addTop = 0;
            }
            return y + EditRows.LinkH;
        }

        private float DrawAdd(float y, float w, HudSettings settings, ModuleHost host)
        {
            if (!EnsureCatalog(host))
            {
                // The game's list is not read yet: say so, with the way back.
                string status = host != null && host.Context.Inventory != null ? host.Context.Inventory.CatalogStatus : null;
                if (!ReferenceEquals(status, _catNoteFor))
                {
                    _catNoteFor = status;
                    _catNote.text = "The game's item list is not read yet" + (string.IsNullOrEmpty(status) ? "." : " (" + status + ").");
                }
                y += UiText.Draw(0f, y + 4f, w, _catNote, UiKit.HintStyle) + 4f;
                if (MenuRows.Action(new Rect(0f, y, MenuRows.ActionWidth(CancelText, 11), 26f), CancelText, 11, true, TextAnchor.MiddleLeft)) CloseAdd();
                return y + 30f;
            }

            // The field: no box, the + then the letters with the yellow caret (the kit's typed line,
            // T-0773). Up / Down move the pick, Enter adds the picked row, Esc cancels.
            Event e = Event.current;
            if (e != null && e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.DownArrow) { MovePick(1); e.Use(); }
                else if (e.keyCode == KeyCode.UpArrow) { MovePick(-1); e.Use(); }
            }
            MenuRows.Text(new Rect(0f, y, 16f, EditRows.RowH), PlusText, 15, TextAnchor.MiddleLeft, MenuRows.Yellow, false);
            string typed;
            float fy = y;
            CaretEdit.Result r = MenuRows.FieldRow(16f, ref fy, w - 16f, MenuRows.SideRow, _addField, AddHint, true, out typed);
            if (r == CaretEdit.Result.Cancel) { CloseAdd(); return y; }
            if (r == CaretEdit.Result.Commit) { _addQuery = typed; if (!string.Equals(_addBuilt, _addQuery)) SearchNow(settings); ConfirmAdd(settings); return y; }
            if (!string.Equals(typed, _addQuery)) _addQuery = typed;
            y += EditRows.RowH + 4f;

            if (!ReferenceEquals(_addBuilt, _addQuery) && !string.Equals(_addBuilt, _addQuery)) SearchNow(settings);

            if (_found.Count == 0)
            {
                y += UiText.Draw(0f, y, w, NoMatchText, UiKit.HintStyle) + 2f;
                return y;
            }
            int last = Mathf.Min(_found.Count, _addTop + VisibleResults);
            for (int k = _addTop; k < last; k++)
            {
                if (DrawResult(ref y, w, k, settings)) return y;
            }
            return y;
        }

        // A result row: dim capitals, the typed letters yellow; the picked one white on a faint fill (the mock's
        // row.m / .sel, T-0912). True when it was clicked and added.
        private bool DrawResult(ref float y, float w, int k, HudSettings settings)
        {
            Rect row = new Rect(0f, y, w, EditRows.RowH - 2f);
            if (k == _addPick)
            {
                Color keep = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.08f);
                WinPx.DrawTexture(row, Texture2D.whiteTexture);
                GUI.color = keep;
            }
            ResultRow rr = _rows[k];
            GUIStyle plain = k == _addPick ? _pickStyle : _restStyle;
            float x = 6f;
            for (int p = 0; p < rr.Parts.Length; p++)
            {
                GUIStyle st = rr.Hit[p] ? _hitStyle : plain;
                float cw = WinPx.CalcSize(st, rr.Parts[p]).x;
                WinPx.Label(new Rect(x, y, cw + 2f, row.height), rr.Parts[p], st);
                x += cw - st.padding.horizontal;
            }
            bool hit = WinPx.Button(row, GUIContent.none, GUIStyle.none);
            y += EditRows.RowH;
            if (hit)
            {
                _addPick = k;
                ConfirmAdd(settings);
                return true;
            }
            return false;
        }

        private void MovePick(int d)
        {
            if (_found.Count == 0) return;
            _addPick = Mathf.Clamp(_addPick + d, 0, _found.Count - 1);
            if (_addPick < _addTop) _addTop = _addPick;
            if (_addPick >= _addTop + VisibleResults) _addTop = _addPick - VisibleResults + 1;
        }

        // The query changed: the matches again, the first one picked; rows rebuilt (not per frame).
        private void SearchNow(HudSettings settings)
        {
            _addBuilt = _addQuery;
            _excluded.Clear();
            for (int s = 0; s < ItemValues.MaxSlots; s++)
            {
                string n = settings.ItemName(s);
                if (n.Length > 0) _excluded.Add(ItemWords.Say(n));
            }
            ItemSearch.Find(_addQuery, _catLabel, _excluded, _found);
            _addPick = 0;
            _addTop = 0;
            while (_rows.Count < _found.Count) _rows.Add(new ResultRow());
            for (int k = 0; k < _found.Count; k++) BuildRow(_rows[k], _catLabel[_found[k]]);   // shown as capitals, matched on the label
        }

        // The name cut where the matched letters start and stop.
        private void BuildRow(ResultRow row, string label)
        {
            ItemSearch.Match(_addQuery, label, _hitAt);
            string shown = ItemSearch.Caps(label);
            List<GUIContent> parts = new List<GUIContent>();
            List<bool> hits = new List<bool>();
            int start = 0;
            bool hit = _hitAt.Count > 0 && _hitAt[0] == 0;
            for (int i = 1; i <= label.Length; i++)
            {
                bool h = i < label.Length && _hitAt.Contains(i);
                if (i < label.Length && h == hit) continue;
                parts.Add(new GUIContent(shown.Substring(start, i - start)));
                hits.Add(hit);
                start = i;
                hit = h;
            }
            row.Parts = parts.ToArray();
            row.Hit = hits.ToArray();
        }

        private void ConfirmAdd(HudSettings settings)
        {
            if (_addPick < 0 || _addPick >= _found.Count) return;
            string name = _catGame[_found[_addPick]];
            CloseAdd();
            settings.ItemNames(_slotNames);
            int slot = ItemValues.FreeSlot(_slotNames);
            if (slot < 0 || ItemValues.SlotOf(_slotNames, name) >= 0) return;
            string key = ItemValues.ShowKey(slot);
            settings.SetItem(slot, name, false, true);
            _layout.Remove(key);
            _layout.SetText(key, ItemValues.DefaultBefore(ItemWords.Say(name)), "");
            Rebuild();
            Save();
            if (_log != null) _log.LogInfo("Edit HUD: item value " + name + " added.");
        }

        private bool EnsureCatalog(ModuleHost host)
        {
            InventoryReader inv = host != null ? host.Context.Inventory : null;
            if (inv == null || !inv.CatalogReady) return false;
            IList<ItemInfo> cat = inv.Catalog;
            if (cat.Count == _catFrom) return true;
            _catFrom = cat.Count;
            _catGame.Clear();
            _catLabel.Clear();
            for (int i = 0; i < cat.Count; i++)
            {
                if (cat[i].Name == null || !InventoryReader.IsRealItem(cat[i].Id)) continue;
                bool dup = false;
                for (int j = 0; j < _catGame.Count && !dup; j++) dup = string.Equals(_catGame[j], cat[i].Name, System.StringComparison.OrdinalIgnoreCase);
                if (dup) continue;
                _catGame.Add(cat[i].Name);
                _catLabel.Add(ItemWords.Say(cat[i].Name));
            }
            _addBuilt = null;
            return true;
        }

        // --- an item's own page: what the value page adds ---------------------------------

        private float DrawItemExtras(float y, float w, HudSettings settings, int line)
        {
            EnsureItemStyles();
            int slot = line - HudLines.ItemFirst;
            bool hide = settings.ItemHidesAtZero(slot);
            if (EditRows.Tick(ref y, w, hide, HideAtZeroText) != hide)
            {
                settings.SetItemHidesAtZero(slot, !hide);
                if (_log != null) _log.LogInfo("Edit HUD: item value " + settings.ItemName(slot) + " hide at 0 " + (!hide ? "on" : "off") + ".");
            }
            // REMOVE: bare capitals alone at the row's right, no label (the mock's last row, T-0912)
            RowLook rk = MenuRows.SideRow;
            float aw = MenuRows.ActionWidth(RemoveText, rk.Value);
            bool remove = MenuRows.Action(new Rect(w - rk.Edge - aw, y, aw, rk.H), RemoveText, rk.Value, true, TextAnchor.MiddleRight);
            y += rk.H;
            if (remove)
            {
                string name = settings.ItemName(slot);
                CloseText();
                _layout.Remove(ItemValues.ShowKey(slot));
                settings.ClearItem(slot);
                Rebuild();
                Save();
                if (_log != null) _log.LogInfo("Edit HUD: item value " + name + " removed.");
                GoTo(Page.Values);
                return y;
            }
            return y;
        }
    }
}
