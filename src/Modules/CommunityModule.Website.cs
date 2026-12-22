using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Website spots (author, 2026-10-05: "less manual downloading"): the
    // spots runners uploaded to forest.deter.cloud, listed in the Practice
    // tab's Import view; one click adds one read-only under the category
    // "Website", the way community entries are (Duplicate = own copy; the
    // runner's own ids win; the same id is the same original, so the
    // site's board - their best run - compares on it as before).
    //
    // Only what the site keeps: the segment, no start state, no attempts
    // (Data/SiteSpots). Written to segments/website.txt. The list is asked
    // for when the Import view opens, at most every WebRecheckAfter
    // (T-0254, no button); a spot is fetched on its Add, and a downloaded
    // copy follows the website by itself (T-0983: a few copies per list read,
    // round-robin, on their own flag so a click is never held up).
    // ------------------------------------------------------------------
    public sealed partial class CommunityModule
    {
        public sealed class WebEntry
        {
            public SiteSpot Spot;
            public bool Added;   // a read-only copy in website.txt
            public bool Mine;    // in the runner's own list (same id)
            public readonly GUIContent Label = new GUIContent("");
            /// The ONLINE list's row: the name and the best time (T-0762 stage 3).
            public readonly GUIContent Title = new GUIContent(""), BestText = new GUIContent("");
            /// The answer to the last click on this row, shown under it.
            public readonly GUIContent Message = new GUIContent("");
        }

        public readonly List<WebEntry> WebSpots = new List<WebEntry>();
        public string WebStatus = "";
        public bool WebBusy { get; private set; }
        private bool _autoRunning;   // a background update pass is going (not WebBusy: a click goes first)
        private int _autoNext;       // the round-robin cursor over the downloaded copies
        private const int AutoPerPass = 4;

        private const float WebRecheckAfter = 120f;
        private const float WebRetryAfter = 45f;
        private bool _webFailLogged;
        private float _webAskedAt = -1f;
        private float _webRetryAt;   // nothing asks before this (a failed read)

        /// Overlay features > Online (T-0786): off, nothing asks the website and its list is not shown.
        public bool Online { get { return Host.FeatureShown(ForestOverlay.Data.Feature.Online); } }

        private void WebOpened()
        {
            if (!Online) return;
            if (WebBusy || Time.unscaledTime < _webRetryAt || (_webAskedAt >= 0f && Time.unscaledTime < _webAskedAt + WebRecheckAfter)) return;
            WebRefresh();
        }

        private bool _webLoaded;

        /// The list was read at least once this session (Share's status line).
        public bool WebListKnown { get { return _webLoaded; } }

        /// The website's entry for a spot id; null when not listed. No allocation.
        public SiteSpot WebSpotById(string id)
        {
            for (int i = 0; i < WebSpots.Count; i++)
                if (WebSpots[i].Spot.Id == id) return WebSpots[i].Spot;
            return null;
        }

        /// Practice's Share row asks for the list as the Import view does
        /// (same refresh switch, same recheck interval).
        public void WebEnsureFresh()
        {
            if (Ctx.Network.Refresh.Value) WebOpened();
        }

        /// An upload went through: read the list again at the next ask.
        public void WebInvalidate() { _webAskedAt = -1f; }

        private string WebBase
        {
            get
            {
                RunUploadModule up = Host.Find<RunUploadModule>();
                return up != null ? up.SiteUrl : null;
            }
        }

        private void WebRefresh()
        {
            if (WebBusy) return;
            string site = WebBase;
            if (string.IsNullOrEmpty(site)) { WebStatus = "No website address."; return; }
            WebBusy = true;
            _webAskedAt = Time.unscaledTime;
            WebStatus = "Asking the website...";
            Ctx.Runner.StartCoroutine(WebListRoutine(SiteSpots.ListUrl(site)));
        }

        private IEnumerator WebListRoutine(string url)
        {
            long code = 0;
            string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", url, null, null, null, 20f,
                delegate(long c, string b, string e) { code = c; body = b; error = e; }));
            WebBusy = false;
            List<SiteSpot> list = code == 200 ? SiteSpots.Parse(body) : null;
            if (list == null)
            {
                string why = code == 0 ? (error ?? "no answer") : "answer " + code;
                WebStatus = "Could not read the website (" + why + ").";
                // Ask again in WebRetryAfter, not at the next draw (Practice's
                // Share row asks every frame); one log line per failure streak.
                _webAskedAt = -1f;
                _webRetryAt = Time.unscaledTime + WebRetryAfter;
                if (!_webFailLogged) Ctx.Log.LogWarning("Website spots: list: " + why + ".");
                _webFailLogged = true;
                yield break;
            }

            HashSet<string> have = WebIds();
            PracticeModule practice = Host.Find<PracticeModule>();
            HashSet<string> own = practice != null ? practice.OwnIds() : new HashSet<string>();
            WebSpots.Clear();
            for (int i = 0; i < list.Count; i++)
            {
                WebEntry e = new WebEntry();
                e.Spot = list[i];
                e.Added = have.Contains(e.Spot.Id);
                e.Mine = own.Contains(e.Spot.Id);
                WebSpots.Add(e);
            }
            WebRelabel();
            _webLoaded = true;
            _webFailLogged = false;
            _webRetryAt = 0f;
            WebStatus = list.Count == 0 ? "No runner spots on the website yet." : list.Count + " spot(s) on the website.";
            Ctx.Log.LogInfo("Website spots: " + list.Count + " listed.");
            if (!_autoRunning) Ctx.Runner.StartCoroutine(WebAutoUpdate());
        }

        public void WebAdd(WebEntry entry)
        {
            if (WebBusy || entry == null) return;
            string site = WebBase;
            if (string.IsNullOrEmpty(site)) return;
            PracticeModule practice = Host.Find<PracticeModule>();
            Segment mine = practice != null ? practice.OwnById(entry.Spot.Id) : null;
            bool owner = practice != null && SiteSpots.IsOwner(entry.Spot, RunnerId());
            if (mine != null && !owner)
            {
                Say(entry, AlreadyLocal);
                return;
            }
            WebBusy = true;
            Say(entry, "");   // the copy lands in the list; only a failure is said (T-1068)
            Ctx.Runner.StartCoroutine(WebAddRoutine(entry, SiteSpots.FileUrl(site, entry.Spot.Id), owner));
        }

        private IEnumerator WebAddRoutine(WebEntry entry, string url, bool owner)
        {
            long code = 0;
            string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", url, null, null, null, 30f,
                delegate(long c, string b, string e) { code = c; body = b; error = e; }));
            WebBusy = false;

            string perr = null;
            SegmentBundle bundle = code == 200 && body != null ? SegmentBundle.Parse(body, out perr, null) : null;
            if (bundle == null)
            {
                string why = code == 0 ? (error ?? "no answer") : code == 200 ? (perr ?? "not a spot file") : "answer " + code;
                Say(entry, "Not downloaded: " + why + ".");
                Ctx.Log.LogWarning("Website spots: '" + entry.Spot.Id + "': " + why + ".");
                yield break;
            }
            if (!string.Equals(bundle.Segment.Id, entry.Spot.Id, StringComparison.OrdinalIgnoreCase))
            {
                Say(entry, "Not downloaded: the website sent another spot.");
                Ctx.Log.LogWarning("Website spots: asked for '" + entry.Spot.Id + "', got '" + bundle.Segment.Id + "'.");
                yield break;
            }
            if (owner) { OwnArrived(entry, bundle); yield break; }

            WebStore(entry, bundle, entry.Added, false);
        }

        /// The fetched spot into website.txt (replacing its copy), the row relabelled and the answer said.
        /// `auto`: the website's copy changed and the downloaded one followed by itself (T-0983).
        private bool WebStore(WebEntry entry, SegmentBundle bundle, bool update, bool auto)
        {
            List<Segment> all = WebRead();
            for (int i = all.Count - 1; i >= 0; i--)
                if (string.Equals(all[i].Id, entry.Spot.Id, StringComparison.OrdinalIgnoreCase)) all.RemoveAt(i);
            all.Add(bundle.Segment);
            string err = WebWrite(all);
            if (err != null) { Say(entry, "Not saved: " + err); return false; }
            entry.Added = true;
            WebRelabel();
            string state = WebStartState(bundle);
            // The list shows the copy (T-1068): only a start that did not come with it is said. A background update says
            // nothing, so it never blanks the answer to the runner's own click.
            if (!auto) Say(entry, StateProblem(state));
            Ctx.Log.LogInfo("Website spots: " + (auto ? "auto-updated" : update ? "updated" : "added") + " '" + entry.Spot.Id + "'" +
                            (state.Length > 0 ? ", " + state : "") + ".");
            return true;
        }

        /// After the list is read: a few downloaded spots (AutoPerPass, round-robin over the list reads) are
        /// fetched and, when the website's copy differs from the one here (the segment or its start state),
        /// replaced by itself - no button (T-0983). Own flag, so a click's fetch never waits for this.
        private IEnumerator WebAutoUpdate()
        {
            _autoRunning = true;
            try
            {
                IEnumerator inner = WebAutoUpdateBody();
                while (inner.MoveNext()) yield return inner.Current;
            }
            finally { _autoRunning = false; }
        }

        private IEnumerator WebAutoUpdateBody()
        {
            List<WebEntry> todo = new List<WebEntry>();
            for (int i = 0; i < WebSpots.Count; i++)
                if (WebSpots[i].Added && !WebSpots[i].Mine) todo.Add(WebSpots[i]);
            string site = WebBase;
            if (string.IsNullOrEmpty(site) || todo.Count == 0) yield break;
            List<Segment> all = WebRead();   // once per pass; read again after a store
            int count = todo.Count < AutoPerPass ? todo.Count : AutoPerPass;
            int start = _autoNext % todo.Count;
            _autoNext = (start + count) % todo.Count;
            for (int n = 0; n < count; n++)
            {
                WebEntry entry = todo[(start + n) % todo.Count];
                long code = 0;
                string body = null, error = null;
                yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", SiteSpots.FileUrl(site, entry.Spot.Id), null, null, null, 30f,
                    delegate(long c, string b, string e) { code = c; body = b; error = e; }));
                // the list may have been read again, or the copy removed, while this waited
                if (!entry.Added || entry.Mine || !WebSpots.Contains(entry)) continue;
                string perr = null;
                SegmentBundle bundle = code == 200 && body != null ? SegmentBundle.Parse(body, out perr, null) : null;
                // a failed check is quiet: the copy stays, the next list read tries again
                if (bundle == null || !string.Equals(bundle.Segment.Id, entry.Spot.Id, StringComparison.OrdinalIgnoreCase)) continue;
                Segment local = null;
                for (int i = 0; i < all.Count; i++)
                    if (string.Equals(all[i].Id, entry.Spot.Id, StringComparison.OrdinalIgnoreCase)) { local = all[i]; break; }
                string have = null;
                bool canRead = false;
                try { SavestateModule sv = Host.Find<SavestateModule>(); if (sv != null) { have = sv.ReadStartStateText(bundle.Segment); canRead = true; } }
                catch (Exception) { }
                if (!SiteSpots.CopyNeedsStore(bundle.Segment, local, bundle.StartState, have, canRead)) continue;
                if (WebStore(entry, bundle, true, true)) all = WebRead();
            }
        }

        // --- the runner's own spot (T-0265 / T-0218) --------------------------------

        /// Who this install uploads as; null when unknown.
        public string OwnRunnerId() { return RunnerId(); }

        private string RunnerId()
        {
            RunUploadModule up = Host.Find<RunUploadModule>();
            return up != null ? up.SiteRunnerId() : null;   // the old id until the move (T-0651)
        }

        /// The website's copy of the runner's own spot arrived: back into
        /// their list when it is not there; when it is, the same says so and
        /// a different one is asked about in the shared confirm box (T-0827).
        private void OwnArrived(WebEntry entry, SegmentBundle bundle)
        {
            PracticeModule practice = Host.Find<PracticeModule>();
            if (practice == null) return;
            Segment mine = practice.OwnById(entry.Spot.Id);
            if (mine == null) { TakeOwn(entry, bundle, null); return; }
            entry.Mine = true;
            WebRelabel();
            if (SiteSpots.SameAsOwn(bundle.Segment, mine))
            {
                Say(entry, SameAsSite);
                Ctx.Log.LogInfo("Website spots: own '" + entry.Spot.Id + "' is the same as the website's.");
                return;
            }
            Say(entry, "");   // the box asks
            Ctx.Log.LogInfo("Website spots: own '" + entry.Spot.Id + "' differs from the website's - Replace? asked.");
            SegmentBundle fetched = bundle;
            WebEntry ask = entry;
            practice.AskReplaceOwn(delegate
            {
                PracticeModule p = Host.Find<PracticeModule>();
                Segment now = p != null ? p.OwnById(ask.Spot.Id) : null;
                if (now != null) TakeOwn(ask, fetched, now);
            });
        }

        /// The website's copy into the runner's own list, same id: `mine`
        /// (their entry, or null) is replaced keeping its start state; a
        /// spot added back takes the website's start state. A read-only
        /// copy of it in website.txt goes (the start state is the id's and
        /// stays).
        private void TakeOwn(WebEntry entry, SegmentBundle bundle, Segment mine)
        {
            PracticeModule practice = Host.Find<PracticeModule>();
            if (practice == null) return;
            Segment incoming = bundle.Segment;
            string state = mine != null ? KeepOwnStartState(incoming, mine, bundle.StartState) : WebStartState(bundle);

            List<Segment> all = WebRead();
            int before = all.Count;
            for (int i = all.Count - 1; i >= 0; i--)
                if (string.Equals(all[i].Id, incoming.Id, StringComparison.OrdinalIgnoreCase)) all.RemoveAt(i);
            string err = all.Count != before ? WebWrite(all) : null;
            if (err != null) { Say(entry, "Not saved: " + err); return; }

            err = practice.TakeOwnFromWebsite(incoming);
            entry.Added = false;
            entry.Mine = true;
            WebRelabel();
            // an own spot taken changes nothing on this pane, so the answer is said (check 11): what it is now, or the start's problem
            if (err != null) Say(entry, "Not saved: " + err + ".");
            else { string sp = StateProblem(state); Say(entry, sp.Length > 0 ? sp : mine != null ? SameAsSite : NowLocal); }
            Ctx.Log.LogInfo("Website spots: own '" + incoming.Id + "' " + (mine != null ? "replaced by the website's" : "added back") +
                            (state.Length > 0 ? ", " + state : "") + (err != null ? " - not saved: " + err : "") + ".");
        }

        /// T-0218: the runner's start state stays - the file (kept by its
        /// id) and the route's hash; with no file here the website's is
        /// written only when it is the one the route was timed from.
        private string KeepOwnStartState(Segment incoming, Segment mine, string siteState)
        {
            incoming.StartState = mine.StartState;
            SavestateModule savestates = Host.Find<SavestateModule>();
            if (savestates == null) return "";
            try
            {
                if (savestates.ReadStartStateText(mine) != null) return "the start state kept";
                if (siteState != null && incoming.StartState.Length > 0)
                {
                    string perr;
                    SavestateFile f = SavestateFile.Parse(siteState, out perr);
                    if (f != null && f.StateMatches(incoming.StartState))
                    {
                        string err = savestates.WriteStartStateText(incoming, siteState);
                        return err == null ? "start state" : "start state not written: " + err;
                    }
                }
                return incoming.StartState.Length > 0 ? "no start saved: restarts only teleport" : "";
            }
            catch (Exception ex) { return "start state failed: " + ex.Message; }
        }

        public const string AlreadyLocal = "Already in LOCAL.";
        public const string SameAsSite = "Same as the website's.", NowLocal = "Now in LOCAL.";

        /// True for a line that says the spot has a local copy: it goes when that copy is deleted.
        public static bool SaysLocal(string text) { return text == AlreadyLocal || text == SameAsSite || text == NowLocal; }

        /// What to say about a taken spot's start state: nothing when it came or was kept, else the reason as a sentence.
        private static string StateProblem(string state)
        {
            if (string.IsNullOrEmpty(state) || state == "start state" || state == "the start state kept") return "";
            return char.ToUpperInvariant(state[0]) + state.Substring(1) + ".";
        }

        private void Say(WebEntry entry, string text)
        {
            for (int i = 0; i < WebSpots.Count; i++)
                if (!ReferenceEquals(WebSpots[i], entry)) WebSpots[i].Message.text = "";
            entry.Message.text = text;
        }

        /// The spot's start state from the website (T-0194): written as the
        /// segment's own, so a restart restores it like a community spot's.
        /// Without one, a left-over state that is not the route's goes (a
        /// state that is the route's - a community pack's - stays). Returns
        /// "start state", "" (none), or what went wrong.
        private string WebStartState(SegmentBundle bundle)
        {
            SavestateModule savestates = Host.Find<SavestateModule>();
            if (savestates == null) return "";
            Segment s = bundle.Segment;
            bool hashed = s.StartState.Length > 0;   // DeleteStartState clears it
            try
            {
                if (bundle.StartState == null)
                {
                    string have = savestates.ReadStartStateText(s);
                    if (have != null)
                    {
                        string perr;
                        SavestateFile f = SavestateFile.Parse(have, out perr);
                        if (hashed && f != null && f.StateMatches(s.StartState)) return "start state";
                        savestates.DeleteStartState(s);
                    }
                    return hashed ? "no start on the website yet: restarts only teleport" : "";
                }
                if (savestates.ReadStartStateText(s) == bundle.StartState) return "start state";
                string err = savestates.WriteStartStateText(s, bundle.StartState);
                return err == null ? "start state" : "start state not written: " + err;
            }
            catch (Exception ex) { return "start state failed: " + ex.Message; }
        }

        public void WebRemove(WebEntry entry)
        {
            if (WebBusy || entry == null) return;
            List<Segment> all = WebRead();
            int before = all.Count;
            for (int i = all.Count - 1; i >= 0; i--)
                if (string.Equals(all[i].Id, entry.Spot.Id, StringComparison.OrdinalIgnoreCase)) all.RemoveAt(i);
            if (all.Count == before) { entry.Added = false; WebRelabel(); return; }
            string err = WebWrite(all);
            if (err != null) { Say(entry, "Not saved: " + err); return; }
            // Its start state goes with it - unless the id is in the
            // runner's own list too (theirs; kept by the same id).
            SavestateModule savestates = Host.Find<SavestateModule>();
            PracticeModule practice = Host.Find<PracticeModule>();
            Segment gone = new Segment();
            gone.Id = entry.Spot.Id;
            bool own = practice != null && practice.OwnById(gone.Id) != null;
            if (!own && savestates != null && savestates.HasStartState(gone)) savestates.DeleteStartState(gone);
            entry.Added = false;
            WebRelabel();
            Say(entry, "");   // the copy is gone from LOCAL (T-1068)
            Ctx.Log.LogInfo("Website spots: removed '" + entry.Spot.Id + "'.");
        }

        /// Counts every change of the list or of a row's labels: the ONLINE page rebuilds its rows when it moves.
        public int WebVersion { get; private set; }

        private void WebRelabel()
        {
            WebVersion++;
            for (int i = 0; i < WebSpots.Count; i++)
            {
                SiteSpot s = WebSpots[i].Spot;
                WebSpots[i].Title.text = s.Name;
                WebSpots[i].BestText.text = float.IsNaN(s.Best) ? "" : Format(s.Best);
                StringBuilder sb = new StringBuilder(s.Name);
                if (s.By.Length > 0) sb.Append("  by ").Append(s.By);
                sb.Append("  -  ").Append(s.Runs).Append(s.Runs == 1 ? " run" : " runs");
                if (!float.IsNaN(s.Best)) sb.Append(", best ").Append(Format(s.Best));
                if (WebSpots[i].Added) sb.Append("  [added]");
                else if (WebSpots[i].Mine) sb.Append("  [in the local list]");
                WebSpots[i].Label.text = sb.ToString();
            }
        }

        private static string Format(float seconds)
        {
            int m = (int)(seconds / 60f);
            return m + ":" + (seconds - m * 60f).ToString("00.00", System.Globalization.CultureInfo.InvariantCulture);
        }

        private string WebPath { get { return Path.Combine(_segmentsDir, SiteSpots.SegmentFile); } }

        private List<Segment> WebRead()
        {
            List<Segment> list = new List<Segment>();
            try
            {
                if (File.Exists(WebPath))
                    list.AddRange(SegmentFormat.ParseAll(File.ReadAllLines(WebPath, Encoding.UTF8), null));
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Website spots: " + SiteSpots.SegmentFile + " unreadable: " + ex.Message); }
            return list;
        }

        private HashSet<string> WebIds()
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<Segment> all = WebRead();
            for (int i = 0; i < all.Count; i++) ids.Add(all[i].Id);
            return ids;
        }

        /// Writes the file (or deletes it when empty) and reloads it in the
        /// Practice tab; an error text, or null.
        private string WebWrite(List<Segment> all)
        {
            try
            {
                if (all.Count == 0) { if (File.Exists(WebPath)) File.Delete(WebPath); }
                else
                {
                    if (!Directory.Exists(_segmentsDir)) Directory.CreateDirectory(_segmentsDir);
                    File.WriteAllText(WebPath, SiteSpots.SegmentFileText(all), Encoding.UTF8);
                }
                PracticeModule practice = Host.Find<PracticeModule>();
                if (practice != null) practice.ReloadCommunity();
                return null;
            }
            catch (Exception ex)
            {
                Ctx.Log.LogWarning("Website spots: " + SiteSpots.SegmentFile + " not written: " + ex.Message);
                return ex.Message;
            }
        }
    }
}
