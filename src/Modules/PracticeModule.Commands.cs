using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // The command line's spot, restart and goto (T-1441), savespot and watch (T-2192): the Practice
    // tab's RESTART, Go to, NEW SPOT HERE and WATCH, and Views > WORLD's Go to, by name.
    public sealed partial class PracticeModule
    {
        private void DeclareCommands(CommandSet set)
        {
            set.Add(this, 100, new CommandDef
            {
                Name = "spot", Does = "Load a practice spot", Keywords = "practice load segment",
                Args = delegate { return new List<CommandArg> { CommandArg.Of("spot", SpotNames) }; },
                Run = LoadSpot,
            });
            set.Add(this, 110, new CommandDef
            {
                Name = "restart", Does = "Restart the spot", Keywords = "reset again",
                // a refusal is this method's own notice, a restart is on screen
                Run = delegate { if (TargetSpot != null) return StartSpot(TargetSpot); RestartTarget(); return CommandOutcome.Refused; },
            });
            set.Add(this, 120, new CommandDef
            {
                Name = "goto", Does = "Move the player", Keywords = "teleport tp coordinates position warp",
                Examples = new[] { "goto \"" + PlaneSites.All[0].Name + "\"", "goto ~ ~20 ~", "goto 1204 38 -560" },
                Args = GoToArgs, Run = GoToWords,
            });
            set.Add(this, 125, new CommandDef
            {
                Name = "savespot", Does = "Save a spot where you stand", Keywords = "new here practice add", Examples = new[] { "savespot Labskip" },
                Args = delegate { return new List<CommandArg> { new CommandArg("name", ArgKind.Text) { Optional = true, Hint = "Blank: the time of day" } }; },
                Run = SaveNamed,
            });
            set.Add(this, 127, Feature.Timing, new CommandDef
            {
                Name = "watch", Does = "Watch your best run of a spot", Keywords = "replay recording best",
                Args = delegate { return new List<CommandArg> { new CommandArg("spot", ArgKind.Pick) { Optional = true, Hint = "Blank: the spot you are on", Values = TimedSpotNames } }; },
                Run = WatchBest,
            });
            DeclareSpotCommands(set);
            DeclareOnlineCommands(set);
            set.AddFound(this, 10, delegate(string q) { return CommandReader.FoundRows("spot", false, q, SpotNames(), 3); });
        }

        private Segment SpotNamed(string name)
        {
            IList<Segment> all = _library.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i].HasSpawn && CommandReader.SameName(all[i].Name, name)) return all[i];
            return null;
        }

        private List<CommandValue> SpotNames()
        {
            List<CommandValue> l = new List<CommandValue>();
            for (int i = 0; i < _library.All.Count; i++)
                if (_library.All[i].HasSpawn && !string.IsNullOrEmpty(_library.All[i].Name)) l.Add(new CommandValue(_library.All[i].Name, ""));
            return l;
        }

        private CommandOutcome LoadSpot(IList<string> a)
        {
            Segment s = SpotNamed(a[0]);
            if (s == null) return CommandOutcome.Not("SPOT NOT LOADED", "it is gone");
            // the restart key goes with the list's pick: LOCAL opens on an own spot, ONLINE on a downloaded one
            if (!SegmentLibrary.IsCommunity(s)) ShowOwn(s);
            else
            {
                if (!ReferenceEquals(_selected, s)) Select(s);
                else ShowCopyOnline(s);
                RevealCopy(s);
            }
            return StartSpot(s);
        }

        private CommandOutcome StartSpot(Segment s)
        {
            // what a restart says only under its button
            bool run = _runMode != null && _savestates != null && IsRunSpot(s);
            string not = null;
            if (run && Ctx.RunStart == null) not = "restart the game";
            else if ((Ctx.RunStart != null && Ctx.RunStart.Busy) || (_savestates != null && _savestates.Busy)) not = NoticeRules.LoadRunning;
            else if (!run && !InPlay && !(_savestates != null && _savestates.HasStartState(s))) not = NoticeRules.LoadGameFirst;
            if (not != null) return CommandOutcome.Not("SPOT NOT LOADED", not);
            string why = BridgeRestart(s.Id);
            if (why == null) return CommandOutcome.Quiet;   // the load is on screen
            return Ctx.Run.Active ? CommandOutcome.Refused : CommandOutcome.Not("SPOT NOT LOADED", why);   // a run's refusal has its own notice
        }

        private const int NameMax = 60;   // as the EDIT page's Name row
        private const string NameTooLong = "a name is up to 60 letters";

        private CommandOutcome SaveNamed(IList<string> a)
        {
            const string not = NoticeRules.SpotNotSaved;
            if (!InPlay) return CommandOutcome.Not(not, NoticeRules.LoadGameFirst);
            if (CaveDoorWalk.On) return CommandOutcome.Not(not, NoticeRules.InADoor);
            string name = a.Count > 0 ? TypedName(a[0]) : "";
            if (name.Length > NameMax) return CommandOutcome.Not(not, NameTooLong);
            Segment s = SaveSpotHere(name);
            if (s == null) return CommandOutcome.Not(not, NoticeRules.LoadGameFirst);
            if (_status.Length > 0) return CommandOutcome.Not(not, "its file could not be written");
            return CommandOutcome.Done("SPOT SAVED", s.Name);
        }

        // --- watch -----------------------------------------------------------------------------

        private List<CommandValue> TimedSpotNames()
        {
            List<CommandValue> l = new List<CommandValue>();
            for (int i = 0; i < _library.All.Count; i++)
                if (_library.All[i].HasSpawn && _library.All[i].IsTimed && !string.IsNullOrEmpty(_library.All[i].Name)) l.Add(new CommandValue(_library.All[i].Name, ""));
            return l;
        }

        private Segment TimedSpotNamed(string name)
        {
            for (int i = 0; i < _library.All.Count; i++)
                if (_library.All[i].HasSpawn && _library.All[i].IsTimed && CommandReader.SameName(_library.All[i].Name, name)) return _library.All[i];
            return null;
        }

        private CommandOutcome WatchBest(IList<string> a)
        {
            const string not = "REPLAY NOT STARTED";
            Segment s = a.Count > 0 ? TimedSpotNamed(a[0]) : TargetSpot;
            if (s == null) return CommandOutcome.Not(not, a.Count > 0 ? "that spot is gone" : NoticeRules.PickSpotFirst);
            if (_runs == null || !_runs.Enabled) return CommandOutcome.Not(not, "replays are not there, see the log");
            List<Attempt> all = new List<Attempt>();
            _runs.OwnAttempts(s, all);
            Attempt best = RunCompare.Best(all);
            if (best == null) return CommandOutcome.Not(not, "no finished run of " + s.Name + " yet");
            if (_runs.Watching(best)) return CommandOutcome.Quiet;
            string why = _runs.WatchAttempt(best, s);   // the menu goes when the replay starts, not before a refusal
            return why.Length == 0 ? CommandOutcome.Quiet : CommandOutcome.Not(not, NoticeRules.Grey(why));
        }

        // --- goto ------------------------------------------------------------------------------

        // A place's name, or three numbers from the first letter that starts one.
        private List<CommandArg> GoToArgs(IList<string> words)
        {
            string first = words.Count > 1 ? words[1] : "";
            float v;
            bool rel;
            List<CommandArg> l = new List<CommandArg>();
            if (CommandReader.TryCoord(first, out v, out rel) && !CommandReader.NameWithNumber(words, 1, Places()))
            {
                l.Add(new CommandArg("x", ArgKind.Coord) { Hint = "~ is here, ~5 is 5 m further" });
                l.Add(new CommandArg("y", ArgKind.Coord) { Hint = "Up. ~ is here, ~5 is 5 m higher" });
                l.Add(new CommandArg("z", ArgKind.Coord) { Hint = "~ is here, ~5 is 5 m further" });
                return l;
            }
            CommandArg place = CommandArg.Of("place | x y z", Places);
            place.Hint = "Or three numbers, ~ is here";
            place.NoMatch = "No place \u201c" + first + "\u201d";
            l.Add(place);
            return l;
        }

        // The runner's spots, then the plane's crash sites.
        private List<CommandValue> Places()
        {
            List<CommandValue> l = SpotNames();
            for (int i = 0; i < PlaneSites.All.Length; i++) l.Add(new CommandValue(PlaneSites.All[i].Name, "PLANE"));
            return l;
        }

        private CommandOutcome GoToWords(IList<string> a)
        {
            const string not = "NOT MOVED";
            if (!CanGoTo) return CommandOutcome.Not(not, InPlay ? NoticeRules.LoadRunning : NoticeRules.LoadGameFirst);
            if (Ctx.Run.Active) { Ctx.Run.Refuse("go", "Go to"); return CommandOutcome.Refused; }
            Vector3 to;
            if (a.Count == 3)
            {
                Vector3 here = Ctx.Player.Transform.position;
                to = new Vector3(Coord(a[0], here.x), Coord(a[1], here.y), Coord(a[2], here.z));
                if (!GoToText.Within(to)) return CommandOutcome.Not(not, "no place is that far out");
                GoTo(to);
                return CommandOutcome.Done("MOVED TO " + CoordsText(to));
            }
            Segment s = SpotNamed(a[0]);
            if (s != null)
            {
                Host.CloseAllToGame();
                string why = BridgeGo(s.Id);
                return why == null ? CommandOutcome.Done("MOVED TO " + s.Name.ToUpperInvariant()) : CommandOutcome.Not(not, why);
            }
            for (int i = 0; i < PlaneSites.All.Length; i++)
            {
                PlaneSites.Site p = PlaneSites.All[i];
                if (p.Name != a[0]) continue;
                GoTo(new Vector3(p.X, p.Y + PlaneSites.WakeAbove, p.Z));
                return CommandOutcome.Done("MOVED TO " + p.Name.ToUpperInvariant());
            }
            return CommandOutcome.Not(not, "that place is gone");
        }

        private static float Coord(string text, float here)
        {
            float v;
            bool rel;
            CommandReader.TryCoord(text, out v, out rel);
            return rel ? here + v : v;
        }
    }
}
