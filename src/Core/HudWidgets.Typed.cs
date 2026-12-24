using System;
using System.Collections.Generic;
using ForestOverlay.Data;

namespace ForestOverlay.Core
{
    // The ticks of Edit HUD's list and its Values page by name, for the command line's `hud`
    // (T-2196): the pieces (Timer), the values (Speed), the items shown and, switched on, a new
    // item. The same rows and the same writes as the pages'; a feature that is off has none.
    public sealed partial class HudWidgets
    {
        private struct Typed
        {
            public string Name;
            public bool On;
            public IHudElement Piece;
            public int Line;         // a value's or an item's; -1 for a piece and a new item
            public string NewItem;   // the game's name of an item that has no row yet
        }

        private List<Typed> TypedRows(ModuleHost host, bool newItems)
        {
            List<Typed> l = new List<Typed>();
            _typedSeen.Clear();
            for (int i = 0; i < _elements.Count; i++)
                if (Offered(_elements[i])) Add(l, new Typed { Name = _elements[i].ElementName.text, On = _elements[i].ElementOn, Piece = _elements[i], Line = -1 });
            for (int i = 0; i < HudLines.All.Length; i++)
                if (ValueListed(i)) Add(l, new Typed { Name = HudLines.All[i].Name, On = _settings.Shows(i), Line = i });
            for (int s = 0; s < ItemValues.MaxSlots; s++)
            {
                string item = _settings.ItemName(s);
                if (item.Length > 0) Add(l, new Typed { Name = ItemWords.Say(item), On = _settings.Shows(HudLines.ItemFirst + s), Line = HudLines.ItemFirst + s });
            }
            if (newItems && EnsureCatalog(host))
                for (int i = 0; i < _catGame.Count; i++) Add(l, new Typed { Name = _catLabel[i], Line = -1, NewItem = _catGame[i] });
            return l;
        }

        private readonly Dictionary<string, bool> _typedSeen = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        // The first keeps a shared name.
        private void Add(List<Typed> l, Typed t)
        {
            if (_typedSeen.ContainsKey(t.Name)) return;
            _typedSeen[t.Name] = true;
            l.Add(t);
        }

        /// ON, OFF, or ITEM for one that would be added. `newItems`: those too.
        public List<CommandValue> TypedNames(ModuleHost host, bool newItems)
        {
            List<Typed> rows = TypedRows(host, newItems);
            List<CommandValue> l = new List<CommandValue>(rows.Count);
            for (int i = 0; i < rows.Count; i++) l.Add(new CommandValue(rows[i].Name, rows[i].NewItem != null ? "ITEM" : rows[i].On ? "ON" : "OFF"));
            return l;
        }

        /// Whether `name` is shown now; false for one that is not there.
        public bool TypedOn(ModuleHost host, string name)
        {
            List<Typed> rows = TypedRows(host, false);
            for (int i = 0; i < rows.Count; i++) if (CommandReader.SameName(rows[i].Name, name)) return rows[i].On;
            return false;
        }

        /// Ticks or unticks it; null when done, else why not.
        public string TypedSwitch(ModuleHost host, string name, bool on)
        {
            List<Typed> rows = TypedRows(host, true);
            for (int i = 0; i < rows.Count; i++)
            {
                Typed t = rows[i];
                if (!CommandReader.SameName(t.Name, name)) continue;
                if (t.Piece != null) { if (t.On != on) SwitchElement(t.Piece, on); return null; }
                if (t.NewItem != null) return !on || AddItem(_settings, t.NewItem) ? null : "all " + ItemValues.MaxSlots + " item values are in use";
                if (HeldByTimer(t.Line)) return "it is shown in the timer";
                _settings.SetShows(t.Line, on);
                return null;
            }
            return "it is not there now";
        }
    }
}
