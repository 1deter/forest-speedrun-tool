using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;

namespace ForestOverlay.Modules
{
    // The command line's online spots (T-2195): ONLINE's DOWNLOAD, REMOVE and DELETE ONLINE and the EDIT
    // page's On the site, by name. The same acts through the same checks; what the page asks in its box,
    // and the send, take Enter twice here (CommandDef.Wipes), so none of those runs from a key.
    // The website's list is asked for when one of these is typed, by ONLINE's own rule, not before.
    public sealed partial class PracticeModule
    {
        private void DeclareOnlineCommands(CommandSet set)
        {
            set.Add(this, 160, Feature.Online, new CommandDef
            {
                Name = "downloadspot", Does = "Download an online spot", Keywords = "online website get",
                Args = delegate { return SpotArg(Downloadable, null, OnlineHint(), "No online spot to download"); },
                Run = DownloadTyped,
            });
            set.Add(this, 161, Feature.Online, new CommandDef
            {
                Name = "sendspot", Does = "Put a spot online", Keywords = "online website share upload", Wipes = "Sends the spot and its saved runs to the website",
                Args = delegate { return SpotArg(Sendable, BlankIsHere, "", "No timed spot of this runner"); },
                Run = SendTyped,
            });
            set.Add(this, 162, Feature.Online, new CommandDef
            {
                Name = "removespot", Does = "Remove a downloaded spot", Keywords = "online copy delete", Wipes = "Removes the downloaded copy and its start",
                Args = delegate { return SpotArg(Copies, null, "", "No downloaded spot"); },
                Run = RemoveTyped,
            });
            set.Add(this, 163, Feature.Online, new CommandDef
            {
                Name = "deleteonline", Does = "Take a spot off the website", Keywords = "online website spot remove", Wipes = "Deletes the spot and all its runs on the website",
                Args = delegate { return SpotArg(Deletable, null, OnlineHint(), "No spot of this runner online"); },
                Run = DeleteTyped,
            });
        }

        // --- the lists: a name each, its id behind it when two have the same -------------------

        private delegate void Listing(List<string> names, List<string> ids, List<string> infos);

        // `blank`: what the name left out means, null when it can't be.
        // `asking`: the website's list is not here yet, and why ("" it is, or is not needed).
        private List<CommandArg> SpotArg(Listing list, string blank, string asking, string none)
        {
            bool any = Any(list);
            if (asking.Length > 0) none = asking;
            return new List<CommandArg>
            {
                new CommandArg("spot", ArgKind.Pick)
                {
                    Optional = blank != null, Hint = !any ? none : blank ?? "",
                    Values = delegate { List<string> ids; return Listed(list, out ids); },
                    NoMatch = any ? null : none,
                },
            };
        }

        // No row yet: the website is being asked, or could not be read.
        private string OnlineHint()
        {
            return _community == null || _community.WebListKnown ? "" : _community.WebStatus.TrimEnd('.');
        }

        private bool Any(Listing list)
        {
            List<string> n = new List<string>();
            list(n, new List<string>(), new List<string>());
            return n.Count > 0;
        }

        private List<CommandValue> Listed(Listing list, out List<string> ids)
        {
            if (_community != null && (list == Downloadable || list == Deletable || list == Sendable)) _community.WebEnsureFresh();
            List<string> names = new List<string>(), infos = new List<string>();
            ids = new List<string>();
            list(names, ids, infos);
            names = OnlineSpots.Named(names, ids);
            List<CommandValue> l = new List<CommandValue>(names.Count);
            for (int i = 0; i < names.Count; i++) l.Add(new CommandValue(names[i], infos[i]));
            return l;
        }

        private string IdOf(Listing list, string name)
        {
            List<string> ids;
            List<CommandValue> l = Listed(list, out ids);
            for (int i = 0; i < l.Count; i++) if (CommandReader.SameName(l[i].Text, name)) return ids[i];
            return null;
        }

        private static string By(SiteSpot s) { return s.By.Length > 0 ? "BY " + s.By.ToUpperInvariant() : ""; }

        private void Downloadable(List<string> names, List<string> ids, List<string> infos)
        {
            for (int i = 0; _community != null && i < _community.WebSpots.Count; i++)
            {
                CommunityModule.WebEntry e = _community.WebSpots[i];
                if (!CanDownload(e)) continue;
                names.Add(e.Spot.Name); ids.Add(e.Spot.Id); infos.Add(By(e.Spot));
            }
        }

        private void Deletable(List<string> names, List<string> ids, List<string> infos)
        {
            if (_community == null || _upload == null || !_upload.CanSignIn) return;
            string own = _community.OwnRunnerId();
            for (int i = 0; i < _community.WebSpots.Count; i++)
            {
                SiteSpot s = _community.WebSpots[i].Spot;
                if (!SiteSpots.IsOwner(s, own)) continue;
                names.Add(s.Name); ids.Add(s.Id); infos.Add(s.Runs + (s.Runs == 1 ? " RUN" : " RUNS"));
            }
        }

        private void Copies(List<string> names, List<string> ids, List<string> infos) { Local(names, ids, infos, true); }
        private void Sendable(List<string> names, List<string> ids, List<string> infos) { Local(names, ids, infos, false); }

        private void Local(List<string> names, List<string> ids, List<string> infos, bool copies)
        {
            for (int i = 0; i < _library.All.Count; i++)
            {
                Segment s = _library.All[i];
                if (SegmentLibrary.IsCommunity(s) != copies || (!copies && (!s.IsTimed || !MayBeOnSite(s, IsFullRun(s))))) continue;
                names.Add(s.Name); ids.Add(s.Id);
                infos.Add(!copies && _community != null && _community.WebSpotById(s.Id) != null ? "ONLINE" : "");
            }
        }

        // --- the acts --------------------------------------------------------------------------

        private const string WebAsked = "the website is being asked, try again";
        private CommunityModule.WebEntry _typedGet;   // the download under way: its end is said from Tick

        private CommandOutcome DownloadTyped(IList<string> a)
        {
            const string not = "SPOT NOT DOWNLOADED";
            CommunityModule.WebEntry e = OnlineEntry(IdOf(Downloadable, a[0]));
            if (e == null) return CommandOutcome.Not(not, "it is gone");
            if (_community.WebBusy) return CommandOutcome.Not(not, WebAsked);
            _community.WebAdd(e);
            if (!_community.WebBusy) return CommandOutcome.Not(not, "no website address");
            _typedGet = e;
            return CommandOutcome.Quiet;
        }

        private int _onlineSeen = -1;
        private string _onlineSaid;

        private void TickOnlineCommands()
        {
            if (_community == null) return;
            if (_community.WebVersion != _onlineSeen || !ReferenceEquals(_community.WebStatus, _onlineSaid))
            {
                _onlineSeen = _community.WebVersion;
                _onlineSaid = _community.WebStatus;
                Ctx.Commands.ValuesChanged();   // an open line lists them
            }
            if (_typedGet == null || _community.WebBusy) return;
            CommunityModule.WebEntry e = _typedGet;
            _typedGet = null;
            bool here = OnlineLocal(e.Spot.Id) != null;
            string why = Short(e.Message.text, "Not downloaded: ");
            if (here) Ctx.Notice.Show(NoticeKind.Happened, "SPOT DOWNLOADED", why.Length > 0 ? e.Spot.Name + ", " + why : e.Spot.Name);
            else Ctx.Notice.Show(NoticeKind.NotDone, "SPOT NOT DOWNLOADED", why);
        }

        // A sentence of the page's under its own capitals: without what those say already, and the full stop.
        private static string Short(string text, string without)
        {
            string s = (text ?? "").Trim().TrimEnd('.');
            if (s.StartsWith(without, StringComparison.Ordinal)) s = s.Substring(without.Length);
            return s.Length == 0 ? s : NoticeRules.Grey(s);
        }

        private CommandOutcome SendTyped(IList<string> a)
        {
            const string not = "SPOT NOT SENT";
            Segment s = a.Count > 0 ? OwnById(IdOf(Sendable, a[0])) : TargetSpot;
            if (s == null) return CommandOutcome.Not(not, a.Count > 0 ? "that spot is gone" : NoticeRules.PickSpotFirst);
            if (SegmentLibrary.IsCommunity(s)) return CommandOutcome.Not(not, "it is a downloaded one");
            if (!MayBeOnSite(s, IsFullRun(s))) return CommandOutcome.Not(not, s.CopyOfRun.Length > 0 ? "a copy of a full run can't go online" : "a full run can't go online");
            if (_upload == null) return CommandOutcome.Not(not, "sending is not there, see the log");
            if (_community != null && _community.WebSpotById(s.Id) != null) return CommandOutcome.Not(not, "it is online already");
            string said;
            bool queued = UploadSaved(s, out said);
            if (!queued) return CommandOutcome.Not(not, Short(said, "Not sent: "));
            return CommandOutcome.Done(_upload.SendOn ? "SENDING " + s.Name.ToUpperInvariant() : "SPOT WAITS", _upload.SendOn ? "" : Short(said, ""));
        }

        private CommandOutcome RemoveTyped(IList<string> a)
        {
            const string not = "SPOT NOT REMOVED";
            string id = IdOf(Copies, a[0]);
            Segment copy = id != null ? OnlineCopy(id) : null;
            if (copy == null || _community == null) return CommandOutcome.Not(not, "it is gone");
            if (_community.WebBusy) return CommandOutcome.Not(not, WebAsked);
            string name = copy.Name;
            // the website may not list it (any more), or was not read
            CommunityModule.WebEntry e = OnlineEntry(copy.Id) ?? new CommunityModule.WebEntry { Spot = new SiteSpot { Id = copy.Id, Name = name }, Added = true };
            RemoveCopy(e);
            return OnlineCopy(id) == null ? CommandOutcome.Done("SPOT REMOVED", name) : CommandOutcome.Not(not, Short(e.Message.text, "Not saved: "));
        }

        private CommandOutcome DeleteTyped(IList<string> a)
        {
            const string not = "SPOT NOT DELETED";
            string id = IdOf(Deletable, a[0]);
            if (id == null) return CommandOutcome.Not(not, "it is not online");
            if (_upload.Deleting) return CommandOutcome.Not(not, "another is being deleted");
            string name = a[0], said = "";
            _upload.DeleteFromSite(id, delegate(string text) { said = text; }, delegate(bool gone)
            {
                Ctx.Notice.Show(gone ? NoticeKind.Happened : NoticeKind.NotDone, gone ? "SPOT OFF THE WEBSITE" : not, gone ? name : Short(said, "Not deleted: "));
            });
            return CommandOutcome.Quiet;   // the website's answer is said when it is there
        }
    }
}
