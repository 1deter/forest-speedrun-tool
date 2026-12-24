using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Runs a typed line (T-1441): its commands one after another, each read
    // when its turn comes (one before it may have changed what it can be),
    // the first that is not done ending the line. A runner's own command
    // (alias) runs the line it stands for; one that leads back to itself
    // stops at MaxDepth.
    // ------------------------------------------------------------------
    public static class CommandRunner
    {
        public const int MaxDepth = 8;

        /// Runs `line`; `outcomes` gets what each command did. False when one was not done.
        /// `reader` gives the commands as they are now (an alias just made is one). `wipes`: the
        /// runner has confirmed a command that destroys something; else such a one is refused.
        public static bool Run(string line, Func<CommandReader> reader, bool wipes, List<CommandOutcome> outcomes)
        {
            return Run(line, reader, wipes, outcomes, 0);
        }

        private static bool Run(string line, Func<CommandReader> reader, bool wipes, List<CommandOutcome> outcomes, int depth)
        {
            if (depth > MaxDepth) return Stop(outcomes, "it leads back to itself");
            List<CommandWord> parts = CommandReader.Split(line ?? "");
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i].Text.Trim().Length == 0) continue;
                CommandRead r = reader().Read(parts[i].Text, 0, false);
                string renamed = r.Faults.Count > 0 ? SettingNames.Renamed(parts[i].Text) : null;
                if (renamed != null) r = reader().Read(renamed, 0, false);
                if (r.Faults.Count > 0) return Stop(outcomes, r.Faults[0].Text);
                if (r.Missing != null) return Stop(outcomes, r.Cmd.Name + " needs " + r.Missing.Shown);
                if (r.Cmd.Own)
                {
                    if (!Run(r.Cmd.Line, reader, wipes, outcomes, depth + 1)) return false;
                    continue;
                }
                if (r.Cmd.Wipes != null && !wipes) return Stop(outcomes, r.Cmd.Name + " runs from the command line only");
                CommandOutcome o = r.Cmd.Run(r.Args) ?? CommandOutcome.Quiet;
                outcomes.Add(o);
                if (!o.Ok) return false;
            }
            return true;
        }

        private static bool Stop(List<CommandOutcome> outcomes, string why)
        {
            outcomes.Add(CommandOutcome.Not("COMMAND NOT RUN", why));
            return false;
        }

        /// What of `line` destroys something, its own commands' lines included; null when nothing does.
        public static string Wipes(string line, CommandReader reader) { return Wipes(line, reader, 0); }

        private static string Wipes(string line, CommandReader reader, int depth)
        {
            if (depth > MaxDepth) return null;
            List<CommandWord> parts = CommandReader.Split(line ?? "");
            for (int i = 0; i < parts.Count; i++)
            {
                List<CommandWord> w = CommandReader.Words(parts[i].Text);
                CommandDef c = w.Count > 0 ? reader.Find(w[0].Text) : null;
                if (c == null) continue;
                string s = c.Own ? Wipes(c.Line, reader, depth + 1) : c.Wipes;
                if (s != null) return s;
            }
            return null;
        }
    }
}
