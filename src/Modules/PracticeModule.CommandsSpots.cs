using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;

namespace ForestOverlay.Modules
{
    // The command line's changes to a spot (T-2197): the EDIT page's Name, DUPLICATE, DELETE and SAVE HERE
    // and the TIMES page's CLEAR TIMES, by name, and `edit`, which opens the page itself: splits and zones
    // are set there, by looking at them. What the page can ask about in its box takes Enter twice here.
    public sealed partial class PracticeModule
    {
        private const string BlankIsHere = "Blank: the spot you are on", NoOwnSpot = "No spot saved here", ItIsGone = "that spot is gone";

        private void DeclareSpotCommands(CommandSet set)
        {
            set.Add(this, 140, new CommandDef
            {
                Name = "edit", Does = "Open a spot's EDIT page", Keywords = "practice spot change splits zones triggers timed",
                Args = delegate { return SpotArg(Own, BlankIsHere, "", NoOwnSpot); }, Run = EditTyped,
            });
            set.Add(this, 141, new CommandDef
            {
                Name = "renamespot", Does = "Rename a spot", Keywords = "practice name change", Examples = new[] { "renamespot Labskip Labskip late" },
                Args = delegate
                {
                    List<CommandArg> l = SpotArg(OwnNamed, null, "", NoOwnSpot);
                    l.Add(new CommandArg("name", ArgKind.Text) { Hint = "The new name" });
                    return l;
                },
                Run = RenameTyped,
            });
            set.Add(this, 142, new CommandDef
            {
                Name = "duplicatespot", Does = "Copy a spot", Keywords = "practice clone",
                Args = delegate { return SpotArg(Every, BlankIsHere, "", "No spot here"); }, Run = DuplicateTyped,
            });
            set.Add(this, 143, new CommandDef
            {
                Name = "starthere", Does = "Save a spot's start where you stand", Keywords = "practice spot save here state move", Wipes = "Replaces the spot's start, its times may no longer compare",
                Args = delegate { return SpotArg(OwnNamed, BlankIsHere, "", NoOwnSpot); }, Run = StartHereTyped,
            });
            set.Add(this, 144, Feature.Timing, new CommandDef
            {
                Name = "cleartimes", Does = "Delete a spot's times", Keywords = "practice spot attempts golds reset", Wipes = "Deletes its attempts, their recordings and the golds",
                Args = delegate { return SpotArg(OwnTimed, null, "", "No timed spot"); }, Run = ClearTimesTyped,
            });
            set.Add(this, 145, new CommandDef
            {
                Name = "deletespot", Does = "Delete a spot", Keywords = "practice remove", Wipes = "Deletes the spot with its attempts and golds",
                Args = delegate { return SpotArg(Own, null, "", NoOwnSpot); }, Run = DeleteSpotTyped,
            });
        }

        private void Own(List<string> names, List<string> ids, List<string> infos) { Spots(names, ids, infos, true, false, false); }
        // not a full run: its name and start are the category's
        private void OwnNamed(List<string> names, List<string> ids, List<string> infos) { Spots(names, ids, infos, true, true, false); }
        private void OwnTimed(List<string> names, List<string> ids, List<string> infos) { Spots(names, ids, infos, true, false, true); }
        private void Every(List<string> names, List<string> ids, List<string> infos) { Spots(names, ids, infos, false, false, false); }

        private void Spots(List<string> names, List<string> ids, List<string> infos, bool own, bool notFull, bool timed)
        {
            for (int i = 0; i < _library.All.Count; i++)
            {
                Segment s = _library.All[i];
                bool copy = SegmentLibrary.IsCommunity(s);
                if ((own && copy) || (notFull && IsFullRun(s)) || (timed && !s.IsTimed)) continue;
                names.Add(s.Name); ids.Add(s.Id); infos.Add(copy ? "ONLINE" : "");
            }
        }

        /// The spot a line names; left out, the one the restart key takes. Null: `why`.
        private Segment SpotOf(Listing list, IList<string> a, out string why)
        {
            why = a.Count > 0 ? ItIsGone : NoticeRules.PickSpotFirst;
            if (a.Count == 0) return TargetSpot;
            string id = IdOf(list, a[0]);
            return id != null ? _library.ById(id) : null;
        }

        private static string TypedName(string text) { return text.Trim().Trim('"').Trim(); }

        // --- the acts --------------------------------------------------------------------------

        /// An own spot picked from a typed line: LOCAL opens on it, Find empty and its row in view.
        private void ShowOwn(Segment s)
        {
            if (_confirm.Open) CloseAsk();   // it asked about the page as it was
            ShowPage((int)SpotPage.Local);
            if (!ReferenceEquals(_selected, s)) Select(s);
            ClearFind();
            _collapsed[SegmentLibrary.CategoryKey(IsFullRun(s) ? FullRunsGroup : s.Category)] = false;
            RebuildVisible();
            for (int i = 0; i < _rows.Count; i++) if (ReferenceEquals(_rows[i].Entry, s)) _listFirst = i > 3 ? i - 3 : 0;   // its row in view
        }

        private CommandOutcome EditTyped(IList<string> a)
        {
            const string not = "EDIT NOT OPENED";
            string why;
            Segment s = SpotOf(Own, a, out why);
            if (s == null) return CommandOutcome.Not(not, why);
            if (SegmentLibrary.IsCommunity(s)) return CommandOutcome.Not(not, "a downloaded spot has no EDIT page, duplicate it");
            Ctx.Commands.CloseLine();
            ShowOwn(s);
            _view = SpotView.Edit;
            OpenMyTab();
            return CommandOutcome.Quiet;
        }

        private CommandOutcome RenameTyped(IList<string> a)
        {
            const string not = "SPOT NOT RENAMED";
            string id = IdOf(OwnNamed, a[0]), name = TypedName(a[1]);
            Segment s = id != null ? OwnById(id) : null;
            if (s == null) return CommandOutcome.Not(not, ItIsGone);
            if (name.Length == 0) return CommandOutcome.Not(not, "no name");
            if (name.Length > NameMax) return CommandOutcome.Not(not, NameTooLong);
            if (name == s.Name) return CommandOutcome.Not(not, "it has that name");
            Rename(s, name);
            _regroupAt = -1f;
            FlushAutosave();
            RebuildVisible();
            // the new name stands and is written later, or once the spot has a start
            return CommandOutcome.Done("SPOT RENAMED", _unsaved.Contains(s) ? name + ", not saved yet" : name);
        }

        private CommandOutcome DuplicateTyped(IList<string> a)
        {
            const string not = "SPOT NOT DUPLICATED";
            string why;
            Segment s = SpotOf(Every, a, out why);
            if (s == null) return CommandOutcome.Not(not, why);
            if (!ReferenceEquals(_selected, s)) Select(s);
            Duplicate();
            string said = Short(_status, "");
            Segment made = _selected;
            ShowPage((int)SpotPage.Local);   // the copy is the runner's own, whichever page the spot is on
            _selected = made;
            RebuildVisible();
            return CommandOutcome.Done("SPOT DUPLICATED", said.Length > 0 ? made.Name + ", " + said : made.Name);
        }

        private CommandOutcome StartHereTyped(IList<string> a)
        {
            const string not = "START NOT SAVED";
            string why;
            Segment s = SpotOf(OwnNamed, a, out why);
            if (s == null) return CommandOutcome.Not(not, why);
            if (SegmentLibrary.IsCommunity(s)) return CommandOutcome.Not(not, "a downloaded spot keeps its start, duplicate it");
            if (IsFullRun(s)) return CommandOutcome.Not(not, "a full run's start is the category's");
            if (_savestates == null) return CommandOutcome.Not(not, "savestates are not there, see the log");
            if (!InPlay) return CommandOutcome.Not(not, NoticeRules.LoadGameFirst);
            if (_savestates.Busy) return CommandOutcome.Not(not, NoticeRules.LoadRunning);
            if (CaveDoorWalk.On) return CommandOutcome.Not(not, NoticeRules.InADoor);
            if (!_library.IsIdAvailable(s.Id, s)) FreshId(s);   // the start state is named after it
            CaptureStartNow(s, delegate(string error)
            {
                Ctx.Notice.Show(error == null ? NoticeKind.Happened : NoticeKind.NotDone, error == null ? "START SAVED" : not, error == null ? s.Name : Short(error, "Not saved: "));
            });
            return CommandOutcome.Quiet;   // said when it is written
        }

        private CommandOutcome ClearTimesTyped(IList<string> a)
        {
            const string not = "TIMES NOT CLEARED";
            string id = IdOf(OwnTimed, a[0]);
            Segment s = id != null ? OwnById(id) : null;
            if (s == null) return CommandOutcome.Not(not, ItIsGone);
            if (_runs == null) return CommandOutcome.Not(not, "timing is not there, see the log");
            List<Attempt> all = new List<Attempt>();
            _runs.OwnAttempts(s, all);
            _runs.OwnUnfinished(s, all);
            if (all.Count == 0 && _attempts.GoldsStamp(s.Id) <= 0) return CommandOutcome.Not(not, s.Name + " has none");
            ClearTimesNow(s);
            return _status.Length == 0 ? CommandOutcome.Done("TIMES CLEARED", s.Name) : CommandOutcome.Not(not, Short(_status, ""));
        }

        private CommandOutcome DeleteSpotTyped(IList<string> a)
        {
            const string not = "SPOT NOT DELETED";
            string id = IdOf(Own, a[0]);
            Segment s = id != null ? OwnById(id) : null;
            if (s == null) return CommandOutcome.Not(not, ItIsGone);
            if (_zoneEditor == null) _zoneEditor = Host.Find<ZoneEditorModule>();
            if (_zoneEditor != null && ReferenceEquals(_zoneEditor.EditedSegment, s)) return CommandOutcome.Not(not, "its zones are being edited");
            Segment picked = _selected;
            string name = s.Name;
            _selected = s;   // Delete takes the pick
            Delete();
            _edFor = null;
            string said = Short(_status, "");
            bool gone = OwnById(id) == null;
            if (picked != null && !ReferenceEquals(picked, s)) _selected = _library.All.Contains(picked) ? picked : _library.ById(picked.Id);
            if (!gone) return CommandOutcome.Not(not, "its file could not be written");
            return CommandOutcome.Done("SPOT DELETED", said.Length > 0 ? name + ", " + said : name);
        }
    }
}
