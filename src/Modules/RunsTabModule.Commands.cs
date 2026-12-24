using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;

namespace ForestOverlay.Modules
{
    // The command line's run (T-1441): PLAY on a category's page, by name, its page's difficulty
    // and plane spawn after it (T-2194). The run file's alone:
    // with the practice file loaded no run can be started, so there is no command for it.
    public sealed partial class RunsTabModule
    {
        private void DeclareCommands(CommandSet set)
        {
            set.Add(this, 30, new CommandDef
            {
                Name = "run", Does = "Start a run", Keywords = "category start attempt play",
                Args = RunArgs, Run = PlayNamed,
            });
        }

        // The category, then what its page has beside it. Left out, each is as it is picked there.
        private List<CommandArg> RunArgs(IList<string> words)
        {
            List<CommandValue> names = PlayableNames();
            CommandValue named = words.Count > 1 ? CommandReader.Exact(words[1], names) : null;
            RunCategory cat = named != null ? CategoryNamed(named.Text) : null;
            List<CommandArg> l = new List<CommandArg> { CommandArg.Of("category", delegate { return names; }) };
            if (named != null && !RunWords.Picks(cat)) return l;
            string difficulty = "", spawn = "";
            if (cat != null) _runMode.PicksOf(cat, out difficulty, out spawn);
            List<CommandValue> diffs = cat != null ? RunWords.Difficulties(cat, difficulty) : new List<CommandValue>();
            List<CommandValue> spawns = cat != null ? RunWords.Spawns(spawn, cat.Spawn) : new List<CommandValue>();
            CommandArg d = new CommandArg(RunWords.Difficulty, ArgKind.Pick) { Optional = true, Hint = "Blank: as on its page", Values = delegate { return diffs; } };
            CommandArg s = new CommandArg(RunWords.Spawn, ArgKind.Pick) { Optional = true, Hint = "Blank: as on its page", Values = delegate { return spawns; } };
            if (cat == null) { l.Add(d); l.Add(s); return l; }   // its help
            bool spawnFirst = RunWords.SpawnFirst(words.Count > 2 ? words[2] : "", diffs);
            l.Add(spawnFirst ? s : d);
            if (diffs.Count > 0) l.Add(spawnFirst ? d : s);
            return l;
        }

        private RunCategory CategoryNamed(string name)
        {
            List<RunCategory> all = _runMode.Categories;
            for (int i = 0; i < all.Count; i++) if (CategoryList.NotRunnable(all[i]).Length == 0 && CommandReader.SameName(all[i].Name, name)) return all[i];
            return null;
        }

        private List<CommandValue> PlayableNames()
        {
            List<CommandValue> l = new List<CommandValue>();
            List<RunCategory> all = _runMode.Categories;
            for (int i = 0; i < all.Count; i++) if (CategoryList.NotRunnable(all[i]).Length == 0) l.Add(new CommandValue(all[i].Name, ""));
            return l;
        }

        private CommandOutcome PlayNamed(IList<string> a)
        {
            RunCategory cat = CategoryNamed(a[0]);
            if (_runMode.AttemptOpen) return CommandOutcome.Not(NoticeRules.RunNotStarted, "a run is on, end it first");
            if (cat == null || _runMode.StartBusy || !_runMode.PickCategory(cat)) return CommandOutcome.Not(NoticeRules.RunNotStarted, "a load is running");
            for (int i = 1; i < a.Count; i++)
            {
                string difficulty = RunWords.DifficultyOf(cat, a[i]), marker = RunWords.MarkerOf(a[i]);
                if (!(difficulty != null ? _runMode.SetDifficulty(difficulty) : _runMode.SetSpawn(marker ?? "")))
                    return CommandOutcome.Not(NoticeRules.RunNotStarted, "no " + a[i] + " in " + cat.Name);
            }
            if (_runMode.StartBlockedReason.Length > 0) return CommandOutcome.Not(NoticeRules.RunNotStarted, NoticeRules.Grey(_runMode.StartBlockedReason));
            // what would make it not valid is said in the Runs tab's own box, which needs the tab on screen
            if (_runMode.PlayWarnings().Count > 0) { OpenMyTab(); TabShown(true); OpenCategory(cat); }
            PlayNow("the command line");
            return CommandOutcome.Quiet;
        }
    }
}
