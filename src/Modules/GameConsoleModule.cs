using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The command line's give, remove, heal, speed, time, enemies and spawn,
    // and the game's own console commands under them (T-1443; mock docs/mocks/
    // T-0713-command-line.html rev 2, decisions.md *The command line*).
    // PRACTICE ONLY: in the practice file, so none of it can be typed in the
    // run file. Which of the game's commands are there: Game/GameConsole.Sort;
    // what each takes: Data/ConsoleCommands. Ours win a name the game has
    // too; its version is `game <name>`.
    // ------------------------------------------------------------------
    public sealed class GameConsoleModule : OverlayModule
    {
        public override string Id { get { return "gameconsole"; } }
        public override string DisplayName { get { return "Game console"; } }
        public override ModuleKind Kind { get { return ModuleKind.Practice; } }
        public override Feature Feature { get { return Feature.Game; } }
        public override bool IsPracticeOnly { get { return true; } }

        // The game's commands with a name of ours: goto (Practice), enemies (here).
        private static readonly string[] Shared = { "goto", "enemies" };

        private GameConsole _game;
        private SavestateModule _savestates;
        private readonly Dictionary<string, CommandDef> _both = new Dictionary<string, CommandDef>();
        private int _order = 1000;   // after every command of ours

        public override void Initialise(ModuleContext ctx)
        {
            base.Initialise(ctx);
            _game = new GameConsole(ctx.Log);
            DeclareOurs(ctx.Commands);
        }

        public override void Tick()
        {
            if (_game.Sorted) return;
            _game.Sort(Offer);
            if (_game.Sorted) DeclareByGame(Ctx.Commands);
        }

        public override void Shutdown() { _game.Close(); }

        public override void FeatureTurnedOff(Feature f) { if (f == Feature) _game.Close(); }   // the lamp with it

        /// The lamp again after a replay (T-2517): it hung on the player before WATCH.
        public void LampAgain()
        {
            string said;
            if (_game == null || GameConsole.LampOn() || !Host.FeatureShown(Feature) || !_game.Has("cavelight")) return;
            if (!_game.Run("cavelight", "on", out said)) Ctx.Log.LogWarning("Game console: the cavelight lamp not back after the replay - " + said + ".");
            else Ctx.Log.LogInfo("Game console: the cavelight lamp is back after the replay.");
        }

        // --- the game's -----------------------------------------------------------------------

        private void Offer(string row)
        {
            string name = ConsoleCommands.NameOf(ConsoleCommands.MethodOf(row));
            CommandDef def = new CommandDef { Name = name, Game = true, Does = "", Wipes = ConsoleCommands.Wipes(name), Run = delegate(IList<string> a) { return RunGame(name, a.Count > 0 ? a[0] : null); } };
            CommandArg arg = null;
            if (row.IndexOf('|') >= 0)
                def.Args = delegate
                {
                    if (arg == null) arg = ConsoleCommands.ArgOf(row, GameConsole.NamesOf);
                    return new List<CommandArg> { arg };
                };
            if (Array.IndexOf(Shared, name) >= 0) _both[name] = def;
            else Ctx.Commands.Add(this, _order++, def);
        }

        private CommandOutcome RunGame(string name, string arg)
        {
            string not = "GAME  " + name.ToUpperInvariant() + " NOT DONE";
            CommandOutcome no = Held(not);
            if (no != null) return no;
            string line = arg == null ? name : name + " " + arg;
            string said;
            Ctx.Practice.Mark("game console: " + line);
            bool ok = _game.Run(name, arg != null && arg.IndexOf('"') == 0 && arg.LastIndexOf('"') == arg.Length - 1 ? arg.Trim('"') : arg, out said);
            return ok ? CommandOutcome.Done("GAME  " + line.ToUpperInvariant(), said) : CommandOutcome.Not(not, said);
        }

        // A game must be loaded, with no load running, and no run on.
        private CommandOutcome Held(string not)
        {
            if (!Ctx.Player.Found || PlayerRef.AtTitleScreen) return CommandOutcome.Not(not, NoticeRules.LoadGameFirst);
            if (_savestates == null) _savestates = Host.Find<SavestateModule>();
            if ((_savestates != null && _savestates.Busy) || (Ctx.RunStart != null && Ctx.RunStart.Busy)) return CommandOutcome.Not(not, NoticeRules.LoadRunning);
            return Ctx.Run.Active ? CommandOutcome.Not(not, "a run is on") : null;
        }

        // --- ours -----------------------------------------------------------------------------

        private void DeclareOurs(CommandSet set)
        {
            set.Add(this, 130, new CommandDef
            {
                Name = "give", Does = "Add an item", Keywords = "item add spawn inventory", Examples = new[] { "give stick 5", "give \"plane axe\"" },
                Args = ItemArgs, Run = delegate(IList<string> a) { return Give(a, 1); },
            });
            set.Add(this, 135, new CommandDef
            {
                Name = "remove", Does = "Take an item away", Keywords = "item delete inventory", Examples = new[] { "remove stick 5" },
                Args = ItemArgs, Run = delegate(IList<string> a) { return Give(a, -1); },
            });
            set.AddFound(this, 20, delegate(string q) { return CommandReader.FoundRows("give", true, q, Items(), 3); });
            set.Add(this, 200, new CommandDef
            {
                Name = "speed", Does = "Game speed", Keywords = "timescale slow fast time", Examples = new[] { "speed 0.5" },
                Args = delegate
                {
                    CommandArg times = CommandArg.Num("times", 0.1f, 10f, false);
                    times.Now = CommandArg.Text(Time.timeScale);
                    times.Hint = "1 is normal";
                    return new List<CommandArg> { times };
                },
                Run = Speed,
            });
            set.Add(this, 210, new CommandDef
            {
                Name = "time", Does = "Time of day", Keywords = "clock day night hour", Examples = new[] { "time night", "time 6" },
                Args = delegate
                {
                    CommandArg when = CommandArg.Words("when", ConsoleCommands.Times, null);
                    when.OrNumber = true;
                    when.Max = 24f;
                    when.Hint = "Or an hour, 0 to 24";
                    return new List<CommandArg> { when };
                },
                Run = SetTime,
            });
        }

        // Ours that a command of the game's does: there when that one can run.
        private void DeclareByGame(CommandSet set)
        {
            if (_game.Has("setstat"))
                set.Add(this, 140, new CommandDef
                {
                    Name = "heal", Does = "Fill health, energy, food and water", Keywords = "stats full health",
                    Run = delegate { return ByGame("setstat", "full", 1, "STATS FULL", "STATS NOT FILLED"); },
                });
            if (_both.ContainsKey("enemies"))
                set.Add(this, 220, new CommandDef
                {
                    Name = "enemies", Does = "Enemies in the world", Keywords = "cannibals mutants", Examples = new[] { "enemies off" },
                    Args = delegate { return new List<CommandArg> { CommandArg.Words("on | off", new[] { "on", "off" }, null) }; },
                    Run = delegate(IList<string> a) { return ByGame("enemies", a[0], 1, "ENEMIES " + a[0].ToUpperInvariant(), "ENEMIES NOT CHANGED"); },
                });
            if (Kinds().Count > 0)
                set.Add(this, 230, new CommandDef
                {
                    Name = "spawn", Does = "Make an enemy or an animal", Keywords = "enemy animal mutant cannibal create", Examples = new[] { "spawn " + Kinds()[Kinds().Count - 1].Text + " 3" },
                    Args = delegate
                    {
                        CommandArg count = CommandArg.Num("count", 1f, 20f, true);
                        count.Optional = true;
                        count.Hint = "Blank: 1";
                        return new List<CommandArg> { CommandArg.Of("what", Kinds), count };
                    },
                    Run = Spawn,
                });
            if (_both.Count > 0)
                set.Add(this, 240, new CommandDef
                {
                    Name = "game", Does = "The game's command of the same name", Keywords = "console",
                    Args = GameArgs, Run = delegate(IList<string> a) { return _both[a[0]].Run(new List<string>(a).GetRange(1, a.Count - 1)); },
                });
        }

        private List<CommandArg> GameArgs(IList<string> words)
        {
            List<CommandArg> l = new List<CommandArg>
            {
                CommandArg.Of("command", delegate
                {
                    List<CommandValue> v = new List<CommandValue>();
                    for (int i = 0; i < Shared.Length; i++) if (_both.ContainsKey(Shared[i])) v.Add(new CommandValue(Shared[i], _both[Shared[i]].Signature()));
                    return v;
                }),
            };
            CommandDef d;
            if (words.Count > 1 && _both.TryGetValue(words[1].ToLowerInvariant(), out d)) l.AddRange(d.ArgsFor(words));
            return l;
        }

        // `times` runs of a game's command, said in our words.
        private CommandOutcome ByGame(string name, string arg, int times, string done, string not)
        {
            CommandOutcome no = Held(not);
            if (no != null) return no;
            Ctx.Practice.Mark("command: " + name + " " + arg);
            string said;
            for (int i = 0; i < times; i++) if (!_game.Run(name, arg, out said)) return CommandOutcome.Not(not, said);
            return CommandOutcome.Done(done);
        }

        // --- items ----------------------------------------------------------------------------

        private List<CommandValue> Items()
        {
            Ctx.Inventory.BuildCatalog();
            List<CommandValue> l = new List<CommandValue>();
            IList<ItemInfo> all = Ctx.Inventory.Catalog;
            for (int i = 0; i < all.Count; i++) if (!string.IsNullOrEmpty(all[i].Name)) l.Add(new CommandValue(all[i].Name, ""));
            return l;
        }

        private List<CommandArg> ItemArgs(IList<string> words)
        {
            CommandArg count = CommandArg.Num("count", 1f, 99f, true);
            count.Optional = true;
            count.Hint = "Blank: 1";
            return new List<CommandArg> { CommandArg.Of("item", Items), count };
        }

        private CommandOutcome Give(IList<string> a, int sign)
        {
            string item = a[0].ToUpperInvariant(), not = item + (sign > 0 ? " NOT ADDED" : " NOT REMOVED");
            CommandOutcome no = Held(not);
            if (no != null) return no;
            int id = 0;
            IList<ItemInfo> all = Ctx.Inventory.Catalog;
            for (int i = 0; i < all.Count && id == 0; i++) if (CommandReader.SameName(all[i].Name, a[0])) id = all[i].Id;
            Ctx.Practice.Mark((sign > 0 ? "command: give " : "command: remove ") + a[0]);
            int n = GameTools.Give(id, sign * Count(a));
            if (n < 0) return CommandOutcome.Not(not, "the game's inventory was not found");
            if (n == 0) return CommandOutcome.Not(not, sign > 0 ? "you carry all you can" : "you have none");
            return CommandOutcome.Done(n + " " + item + (sign > 0 ? " ADDED" : " REMOVED"));
        }

        private static int Count(IList<string> a)
        {
            float n;
            return a.Count > 1 && CommandReader.TryNumber(a[1], out n) ? (int)n : 1;
        }

        // --- the world ------------------------------------------------------------------------

        private CommandOutcome Speed(IList<string> a)
        {
            const string not = "GAME SPEED NOT CHANGED";
            CommandOutcome no = Held(not);
            if (no != null) return no;
            if (Time.timeScale == 0f) return CommandOutcome.Not(not, "the game is paused");
            float v;
            CommandReader.TryNumber(a[0], out v);
            Ctx.Practice.Mark("command: speed " + a[0]);
            Time.timeScale = v;   // the game sets 1 again when its pause menu or inventory closes
            return CommandOutcome.Done("GAME SPEED " + CommandArg.Text(v));
        }

        private CommandOutcome SetTime(IList<string> a)
        {
            const string not = "TIME NOT CHANGED";
            CommandOutcome no = Held(not);
            if (no != null) return no;
            Ctx.Practice.Mark("command: time " + a[0]);
            return GameTools.SetTime(ConsoleCommands.Degrees(ConsoleCommands.Hour(a[0]))) ? CommandOutcome.Done("TIME " + a[0].ToUpperInvariant()) : CommandOutcome.Not(not, "the game's clock was not found");
        }

        private static readonly string[] SpawnBy = { "spawnenemy", "spawnanimal" }, SpawnKind = { "ENEMY", "ANIMAL" };

        // What the game's two spawn commands know, by the game's own words.
        private List<CommandValue> Kinds()
        {
            List<CommandValue> l = new List<CommandValue>();
            for (int s = 0; s < SpawnBy.Length; s++)
            {
                if (!_game.Has(SpawnBy[s])) continue;
                string[] words = ConsoleCommands.WordsOf(SpawnBy[s]);
                for (int i = 0; i < words.Length; i++) l.Add(new CommandValue(words[i], SpawnKind[s]));
            }
            return l;
        }

        private CommandOutcome Spawn(IList<string> a)
        {
            int n = Count(a);
            bool animal = Array.IndexOf(ConsoleCommands.WordsOf(SpawnBy[1]), a[0]) >= 0;
            string what = a[0].ToUpperInvariant();
            return ByGame(SpawnBy[animal ? 1 : 0], a[0], n, n + " " + what + " SPAWNED", what + " NOT SPAWNED");
        }
    }
}
