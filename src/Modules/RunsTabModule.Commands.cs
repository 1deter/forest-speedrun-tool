using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;

namespace ForestOverlay.Modules
{
    // The command line's run (T-1441): PLAY on a category's page, by name. The run file's alone:
    // with the practice file loaded no run can be started, so there is no command for it.
    public sealed partial class RunsTabModule
    {
        private void DeclareCommands(CommandSet set)
        {
            set.Add(this, 30, new CommandDef
            {
                Name = "run", Does = "Start a run", Keywords = "category start attempt play",
                Args = delegate { return new List<CommandArg> { CommandArg.Of("category", PlayableNames) }; },
                Run = PlayNamed,
            });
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
            RunCategory cat = null;
            List<RunCategory> all = _runMode.Categories;
            for (int i = 0; i < all.Count && cat == null; i++) if (CommandReader.SameName(all[i].Name, a[0])) cat = all[i];
            if (_runMode.AttemptOpen) return CommandOutcome.Not(NoticeRules.RunNotStarted, "a run is on, end it first");
            if (cat == null || _runMode.StartBusy || !_runMode.PickCategory(cat)) return CommandOutcome.Not(NoticeRules.RunNotStarted, "a load is running");
            if (_runMode.StartBlockedReason.Length > 0) return CommandOutcome.Not(NoticeRules.RunNotStarted, NoticeRules.Grey(_runMode.StartBlockedReason));
            // what would make it not valid is said in the Runs tab's own box, which needs the tab on screen
            if (_runMode.PlayWarnings().Count > 0) { OpenMyTab(); TabShown(true); OpenCategory(cat); }
            PlayNow("the command line");
            return CommandOutcome.Quiet;
        }
    }
}
