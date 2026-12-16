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
        private const string AddControl = "foAddItem";
        private const int VisibleResults = 7;

        private readonly GUIContent[] _itemNames = new GUIContent[ItemValues.MaxSlots];
        private readonly List<string> _slotNames = new List<string>();
        private readonly List<string> _excluded = new List<string>();

        private bool _adding, _focusAdd;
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
        private static readonly GUIContent NoMatchText = new GUIContent("No item matches.");
        private static readonly GUIContent FullText = new GUIContent("All 12 item values are in use.");
        private static readonly GUIContent HideAtZeroText = new GUIContent(" Hide at 0");
        private static readonly GUIContent RemoveText = new GUIContent("x");
        private static readonly GUIContent DashText = new GUIContent("-");
        private static GUIStyle _plusStyle, _hitStyle, _removeStyle;
        private static object _itemStylesFor;

        private static void EnsureItemStyles()
        {
            if (_plusStyle != null && ReferenceEquals(_itemStylesFor, UiKit.Palette)) return;
            _itemStylesFor = UiKit.Palette;
            _plusStyle = UiKit.Style(EditRows.Label);
            _plusStyle.fontSize = 20;
            _plusStyle.padding = new RectOffset(11, 0, 0, 0);
            _plusStyle.normal.textColor = UiKit.DimColour;
            _plusStyle.hover.textColor = UiKit.Accent;
            _hitStyle = UiKit.Style(EditRows.Label);
            _hitStyle.normal.textColor = UiKit.Accent;
            _removeStyle = UiKit.Style(EditRows.Label);
            _removeStyle.alignment = TextAnchor.MiddleCenter;
            _removeStyle.normal.textColor = UiKit.DimColour;
            _removeStyle.hover.textColor = UiKit.Accent;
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
            if (WinPx.Button(new Rect(0f, y, w, EditRows.LinkH - 4f), PlusText, _plusStyle))
            {
                _adding = true;
                _focusAdd = true;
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
                if (WinPx.Button(new Rect(0f, y, w, 26f), CancelText)) CloseAdd();
                return y + 30f;
            }

            // The keys: Enter adds the picked row, Esc cancels, Up / Down move the pick.
            Event e = Event.current;
            if (e != null && e.type == EventType.KeyDown && GUI.GetNameOfFocusedControl() == AddControl)
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { ConfirmAdd(settings); e.Use(); return y; }
                if (e.keyCode == KeyCode.Escape) { CloseAdd(); e.Use(); return y; }
                if (e.keyCode == KeyCode.DownArrow) { MovePick(1); e.Use(); }
                else if (e.keyCode == KeyCode.UpArrow) { MovePick(-1); e.Use(); }
            }

            Rect field = new Rect(0f, y, w, EditRows.RowH);
            GUI.SetNextControlName(AddControl);
            string q = WinPx.TextField(field, _addQuery, 30);
            if (_focusAdd) { _focusAdd = false; GUI.FocusControl(AddControl); }
            if (!string.Equals(q, _addQuery)) _addQuery = q;
            Color keep = GUI.color;
            GUI.color = UiKit.Accent;
            WinPx.DrawTexture(new Rect(0f, y + EditRows.RowH - 3f, w, 2f), Texture2D.whiteTexture);
            GUI.color = keep;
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

        // A result row: the picked one has the accent edge and a faint fill; true when it was clicked and added.
        private bool DrawResult(ref float y, float w, int k, HudSettings settings)
        {
            Rect row = new Rect(0f, y, w, EditRows.RowH - 2f);
            if (k == _addPick)
            {
                Color keep = GUI.color;
                GUI.color = new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, 0.18f);
                WinPx.DrawTexture(row, Texture2D.whiteTexture);
                GUI.color = UiKit.Accent;
                WinPx.DrawTexture(new Rect(0f, y, 3f, row.height), Texture2D.whiteTexture);
                GUI.color = keep;
            }
            ResultRow rr = _rows[k];
            GUIStyle plain = EditRows.Label;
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
            for (int k = 0; k < _found.Count; k++) BuildRow(_rows[k], _catLabel[_found[k]]);
        }

        // The name cut where the matched letters start and stop.
        private void BuildRow(ResultRow row, string label)
        {
            ItemSearch.Match(_addQuery, label, _hitAt);
            List<GUIContent> parts = new List<GUIContent>();
            List<bool> hits = new List<bool>();
            int start = 0;
            bool hit = _hitAt.Count > 0 && _hitAt[0] == 0;
            for (int i = 1; i <= label.Length; i++)
            {
                bool h = i < label.Length && _hitAt.Contains(i);
                if (i < label.Length && h == hit) continue;
                parts.Add(new GUIContent(label.Substring(start, i - start)));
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
            y += 6f;
            if (WinPx.Button(new Rect(w - 30f, y, 30f, 26f), RemoveText, _removeStyle))
            {
                string name = settings.ItemName(slot);
                CloseText();
                _layout.Remove(ItemValues.ShowKey(slot));
                settings.ClearItem(slot);
                Rebuild();
                Save();
                if (_log != null) _log.LogInfo("Edit HUD: item value " + name + " removed.");
                GoTo(Page.Values);
                return y + 30f;
            }
            return y + 30f;
        }
    }
}
