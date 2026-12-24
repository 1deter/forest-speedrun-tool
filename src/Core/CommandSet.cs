using System;
using System.Collections.Generic;
using ForestOverlay.Data;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The commands of the typed command line (T-1441): a module declares
    // each of its own once, in Initialise, as it does its settings
    //
    //   ctx.Commands.Add(this, 100, new CommandDef { Name = "god", Does = "Take no
    //                          damage", Args = ..., Run = ... });
    //
    // and Modules/CommandLineModule offers it. A command is there only while
    // its feature is on (OVERLAY FEATURES, T-1250) and its module is alive;
    // one that throws is dropped and logged, the rest go on. What the
    // practice file's modules declare is not in the run file, so no practice
    // command can be typed there. Data/CommandLine reads a line.
    // ------------------------------------------------------------------
    public sealed class CommandSet
    {
        private sealed class Entry
        {
            public OverlayModule Owner;
            public Feature Gate;
            public CommandDef Def;
            public Func<string, List<CommandRow>> Found;
            public int Order;
            public bool Dead;
        }

        private readonly ModuleContext _ctx;
        private readonly List<Entry> _all = new List<Entry>();

        /// The runner's own named lines (alias), after every command declared; one whose name is taken is not there.
        public Func<List<CommandDef>> Own;

        /// The menu takes the screen: the line goes if it is still open (Shift + Enter).
        public Action CloseLine = delegate { };
        public Func<bool> LineOpen = delegate { return false; };

        /// Goes up when a list a command offers has changed by itself (the website answered): an open line reads it again.
        public int ValuesVersion { get; private set; }
        public void ValuesChanged() { ValuesVersion++; }

        public CommandSet(ModuleContext ctx) { _ctx = ctx; }

        /// `order`: its place in the list, lower first.
        public void Add(OverlayModule owner, int order, CommandDef def) { Add(owner, order, owner.Feature, def); }

        /// `gate`: the feature it needs when that is not its module's.
        public void Add(OverlayModule owner, int order, Feature gate, CommandDef def)
        {
            Entry e = new Entry { Owner = owner, Order = order, Gate = gate, Def = def };
            // the one place where a module's code runs from the line: a throw drops that command
            Func<IList<string>, List<CommandArg>> args = def.Args;
            Func<IList<string>, CommandOutcome> run = def.Run;
            if (args != null)
                def.Args = delegate(IList<string> words)
                {
                    try { return args(words); }
                    catch (Exception ex) { Drop(e, "reading its words", ex); return null; }
                };
            def.Run = delegate(IList<string> words)
            {
                try { return run(words); }
                catch (Exception ex) { Drop(e, "running", ex); return CommandOutcome.Not("COMMAND NOT RUN", e.Def.Name + " failed, see the log"); }
            };
            Place(e);
        }

        private void Place(Entry e)
        {
            int at = _all.Count;
            while (at > 0 && _all[at - 1].Order > e.Order) at--;
            _all.Insert(at, e);
        }

        /// What a plain word can name besides a command (a spot, a setting): rows under FOUND.
        public void AddFound(OverlayModule owner, int order, Func<string, List<CommandRow>> found)
        {
            Place(new Entry { Owner = owner, Order = order, Gate = owner.Feature, Found = found });
        }

        private void Drop(Entry e, string doing, Exception ex)
        {
            e.Dead = true;
            _ctx.Log.LogError("Command line: '" + e.Def.Name + "' threw while " + doing + " and is off until restart: " + ex);
        }

        /// The module was disabled: its commands go with it.
        public void OwnerFailed(OverlayModule m)
        {
            for (int i = 0; i < _all.Count; i++) if (ReferenceEquals(_all[i].Owner, m)) _all[i].Dead = true;
        }

        private bool Shows(Entry e) { return !e.Dead && OverlayFeatures.Shows(_ctx.Features, e.Gate); }

        /// The commands as they are now, in their order.
        public CommandReader Reader()
        {
            List<CommandDef> l = new List<CommandDef>();
            for (int i = 0; i < _all.Count; i++) if (_all[i].Def != null && Shows(_all[i])) l.Add(_all[i].Def);
            if (Own != null) l.AddRange(Own());
            return new CommandReader(l, Found);
        }

        private List<CommandRow> Found(string q)
        {
            List<CommandRow> rows = new List<CommandRow>();
            for (int i = 0; i < _all.Count; i++)
            {
                Entry e = _all[i];
                if (e.Found == null || !Shows(e)) continue;
                try { rows.AddRange(e.Found(q)); }
                catch (Exception ex)
                {
                    e.Dead = true;
                    _ctx.Log.LogError("Command line: " + e.Owner.Id + "'s names threw and are off until restart: " + ex);
                }
            }
            return rows;
        }
    }
}
