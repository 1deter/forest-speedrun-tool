using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Sending a finished run to speedrun.com from the game (T-1010;
    // decisions.md *The send's design*; docs/mocks/T-1010.html rev 2).
    //
    // The runner pastes their speedrun.com API key in Settings > GENERAL
    // (it also links the account on the website, option B); with the send
    // ticked, a valid official run of a category that follows a
    // speedrun.com one (RunCategory.Source "<category>" or
    // "<category>/<subcategory value>") can be sent from the finish panel
    // or later from the Runs tab. speedrun.com's API (github.com/
    // speedruncomorg/api, version1/runs.md *POST /runs*) has no drafts: a
    // send goes to the moderators' verification.
    //
    // A send is three calls: the game (its timing methods and platforms),
    // the category's variables (the subcategory's variable id), then
    // POST /runs with X-API-Key. The time goes as real time (decisions.md
    // *Ranked time stays real time*) when the game takes real time, else
    // as its default timing. Answers: 201 with the run; 400 with a list of
    // problems in words; 401 / 403 when the key is not taken. Deleting a sent
    // run and sending it again with another link: Data/SrcEdit (T-1033, T-1037).
    //
    // Everything here is pure (no Unity), so tested: the URLs, the key's
    // shape, the video link, the request body, the answers, the box's
    // states, and the file of sent runs. The key itself is never in a
    // string this file builds except the header the caller sets.
    // ------------------------------------------------------------------
    public static class SrcSend
    {
        public const string Game = "w6j5341j";   // The Forest on speedrun.com (site Categories.SpeedrunGame)
        public const string RealApi = "https://www.speedrun.com/api/v1";
        private static string _api = RealApi;
        public static string Api { get { return _api; } }

        /// Every request to a stand-in on this PC instead of speedrun.com (the Dev build's
        /// [Network] DevSrcApiUrl; scripts/fake-src.py), so a test sends and deletes nothing real. Only a
        /// loopback address: the key goes with the requests. Null or empty: speedrun.com. False with `why`.
        public static bool UseStandIn(string url, out string why)
        {
            string s = UpdateUrls.Normalize(url, out why);
            if (s == null) { _api = RealApi; return why == null; }
            Uri u;
            if (!Uri.TryCreate(s, UriKind.Absolute, out u) || !u.IsLoopback) { _api = RealApi; why = "not an address on this PC"; return false; }
            _api = s;
            return true;
        }

        /// speedrun.com's page where a signed-in user sees their API key (GET KEY). /api/auth answers 404
        /// now; settings/api lands on the signed-in user's own key page (the author, 2026-12-20).
        public const string KeyPage = "https://www.speedrun.com/settings/api";
        public const string KeyHeader = "X-API-Key";

        public static string ProfileUrl { get { return Api + "/profile"; } }
        public static string GameUrl { get { return Api + "/games/" + Game + "?embed=platforms"; } }
        public static string VariablesUrl(string category) { return Api + "/categories/" + Uri.EscapeDataString(category ?? "") + "/variables"; }
        public static string RunsUrl { get { return Api + "/runs"; } }
        public static string RunUrl(string runId) { return Api + "/runs/" + Uri.EscapeDataString(runId ?? ""); }

        /// The run page speedrun.com answers with, or its usual address when it gave none.
        public static string RunPage(string runId, string weblink)
        {
            if (!string.IsNullOrEmpty(weblink) && CategoryBoard.IsSpeedrunCom(weblink)) return weblink;
            return string.IsNullOrEmpty(runId) ? "" : "https://www.speedrun.com/run/" + Uri.EscapeDataString(runId);
        }

        /// A speedrun.com key as speedrun.com makes them: letters and digits only (the site checks the same, T-0653).
        public static bool LooksLikeKey(string key)
        {
            key = (key ?? "").Trim();
            if (key.Length < 8 || key.Length > 250) return false;
            for (int i = 0; i < key.Length; i++)
            {
                char c = key[i];
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))) return false;
            }
            return true;
        }

        /// The account name in GET /profile's answer, or null.
        public static string ProfileName(string json)
        {
            object v = JsonLite.Parse(json);
            string name = JsonLite.Str(v, "data", "names", "international");
            if (string.IsNullOrEmpty(name)) name = JsonLite.Str(v, "data", "name");
            if (string.IsNullOrEmpty(name)) name = JsonLite.Str(v, "data", "id");
            return string.IsNullOrEmpty(name) ? null : name;
        }

        // --- the video link -----------------------------------------------------

        public const int MaxLink = 500;

        /// What was pasted as a link speedrun.com takes (http or https, a host with a dot, no spaces;
        /// "youtu.be/x" gets https://), or null: NOT A LINK.
        public static string VideoLink(string pasted)
        {
            string s = (pasted ?? "").Trim();
            if (s.Length == 0 || s.Length > MaxLink) return null;
            for (int i = 0; i < s.Length; i++) if (char.IsWhiteSpace(s[i]) || char.IsControl(s[i])) return null;
            string lower = s.ToLowerInvariant();
            if (!lower.StartsWith("http://", StringComparison.Ordinal) && !lower.StartsWith("https://", StringComparison.Ordinal))
            {
                if (lower.IndexOf("://", StringComparison.Ordinal) >= 0) return null;
                s = "https://" + s;
            }
            Uri u;
            if (!Uri.TryCreate(s, UriKind.Absolute, out u)) return null;
            if (u.Scheme != "http" && u.Scheme != "https") return null;
            string host = u.Host;
            int dot = host.LastIndexOf('.');
            if (dot <= 0 || dot >= host.Length - 2) return null;
            return s;
        }

        /// A link as the box shows it: no scheme, no "www.".
        public static string ShownLink(string link)
        {
            string s = link ?? "";
            if (s.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) s = s.Substring(8);
            else if (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) s = s.Substring(7);
            if (s.StartsWith("www.", StringComparison.OrdinalIgnoreCase)) s = s.Substring(4);
            return s;
        }

        /// `s` cut at its start to fit `max` ("..." + its end), so the end of a long link stays readable (mock rev 1a).
        public static string CutStart(string s, float max, Func<string, float> width)
        {
            if (string.IsNullOrEmpty(s) || width(s) <= max) return s ?? "";
            int lo = 1, hi = s.Length, best = s.Length;
            while (lo <= hi)
            {
                int mid = (lo + hi) / 2;
                if (width("..." + s.Substring(mid)) <= max) { best = mid; hi = mid - 1; }
                else lo = mid + 1;
            }
            return "..." + s.Substring(best);
        }

        // --- what to send --------------------------------------------------------

        /// A category's speedrun.com source split: "<category>" or "<category>/<value>".
        public static bool SplitSource(string source, out string category, out string value)
        {
            category = ""; value = "";
            string s = (source ?? "").Trim();
            if (s.Length == 0) return false;
            int slash = s.IndexOf('/');
            if (slash < 0) { category = s; return true; }
            category = s.Substring(0, slash).Trim();
            value = s.Substring(slash + 1).Trim();
            return category.Length > 0;
        }

        /// What a send needs beside the run: read from speedrun.com before each send.
        public sealed class Plan
        {
            public string Category = "";
            public string Variable = "";   // "" = no subcategory value sent
            public string Value = "";
            public string Platform = "";   // "" = none sent
            public string TimeKey = "realtime";
        }

        /// The plan for `source` from the game's answer (GET /games/{id}?embed=platforms) and the
        /// category's variables (GET /categories/{id}/variables); null with `why` when it cannot be sent.
        public static Plan Resolve(string source, string gameJson, string variablesJson, out string why)
        {
            why = null;
            string cat, value;
            if (!SplitSource(source, out cat, out value)) { why = "this category is not a speedrun.com one"; return null; }
            Plan p = new Plan { Category = cat };

            object game = JsonLite.Parse(gameJson);
            if (JsonLite.Obj(game, "data") == null) { why = "no answer"; return null; }
            // the time: real time when the game takes it, else its default
            List<object> times = JsonLite.Arr(game, "data", "ruleset", "run-times");
            bool real = times == null;
            if (times != null) foreach (object t in times) if ((t as string) == "realtime") real = true;
            string def = JsonLite.Str(game, "data", "ruleset", "default-time");
            p.TimeKey = real ? "realtime" : string.IsNullOrEmpty(def) ? "realtime" : def;
            // the platform: PC, or the only one the game has
            List<object> plats = JsonLite.Arr(game, "data", "platforms", "data");
            if (plats != null)
            {
                foreach (object o in plats)
                    if (string.Equals(JsonLite.Str(o, "name"), "PC", StringComparison.OrdinalIgnoreCase)) { p.Platform = JsonLite.Str(o, "id") ?? ""; break; }
                if (p.Platform.Length == 0 && plats.Count == 1) p.Platform = JsonLite.Str(plats[0], "id") ?? "";
            }

            if (value.Length == 0) return p;
            object vars = JsonLite.Parse(variablesJson);
            List<object> list = JsonLite.Arr(vars, "data");
            if (list == null) { why = "no answer"; return null; }
            foreach (object v in list)
            {
                Dictionary<string, object> values = JsonLite.Obj(v, "values", "values");
                if (values == null || !values.ContainsKey(value)) continue;
                p.Variable = JsonLite.Str(v, "id") ?? "";
                p.Value = value;
                return p;
            }
            why = "speedrun.com no longer has this category's subcategory";
            return null;
        }

        /// The time as speedrun.com takes it: seconds with up to three decimals.
        public static string Seconds(long ms)
        {
            if (ms < 0) ms = 0;
            return (ms / 1000.0).ToString("0.###", CultureInfo.InvariantCulture);
        }

        /// The day of a unix ms time, UTC ("2026-12-19"): speedrun.com's run date is a UTC day.
        public static string Day(long unixMs)
        {
            return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(unixMs)
                .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        /// POST /runs's body.
        public static string Body(Plan p, long timerMs, string day, string video)
        {
            StringBuilder sb = new StringBuilder(256);
            sb.Append("{\"run\":{\"category\":").Append(JsonLite.Quote(p.Category));
            if (!string.IsNullOrEmpty(day)) sb.Append(",\"date\":").Append(JsonLite.Quote(day));
            if (p.Platform.Length > 0) sb.Append(",\"platform\":").Append(JsonLite.Quote(p.Platform));
            sb.Append(",\"verified\":false,\"times\":{").Append(JsonLite.Quote(p.TimeKey)).Append(':').Append(Seconds(timerMs)).Append('}');
            if (!string.IsNullOrEmpty(video)) sb.Append(",\"video\":").Append(JsonLite.Quote(video));
            if (p.Variable.Length > 0)
                sb.Append(",\"variables\":{").Append(JsonLite.Quote(p.Variable)).Append(":{\"type\":\"pre-defined\",\"value\":")
                  .Append(JsonLite.Quote(p.Value)).Append("}}");
            return sb.Append("}}").ToString();
        }

        // --- the answers ---------------------------------------------------------

        /// Deleted, Verified: Data/SrcEdit's (the run is off speedrun.com; it is verified and left alone).
        public enum Outcome { Sent, Refused, KeyBad, NoAnswer, Deleted, Verified }

        public sealed class Answer
        {
            public Outcome Kind;
            public string RunId = "", Weblink = "";
            /// Why it was not sent, in speedrun.com's words (at most MaxReason characters).
            public string Reason = "";
            /// The run on speedrun.com may have changed all the same (a delete with no answer).
            public bool Unsure;
        }

        public const int MaxReason = 140;
        public const string KeyNotAccepted = "Key not accepted";
        public const string NoAnswerWords = "no answer";

        // "Invalid API key", "X-API-Key", "apikey", "api_key"; not "keyboard" or "monkey"
        private static readonly Regex NamesKey = new Regex(@"(?<![a-z])(api)?keys?(?![a-z])", RegexOptions.IgnoreCase);

        public static bool WordsNameKey(string words) { return NamesKey.IsMatch(words ?? ""); }

        /// speedrun.com itself answered 401, or 403 in its own JSON: the key may be the reason.
        public static bool KeyRefused(long code, string body)
        {
            return code == 401 || (code == 403 && JsonLite.Parse(body) != null);
        }

        /// POST /runs's answer. `error`: the transport's error (no answer at all) or null.
        public static Answer Read(long code, string body, string error)
        {
            Answer a = new Answer();
            object v = JsonLite.Parse(body);
            if (code == 200 || code == 201)
            {
                a.RunId = JsonLite.Str(v, "data", "id") ?? "";
                a.Weblink = JsonLite.Str(v, "data", "weblink") ?? "";
                if (a.RunId.Length > 0) { a.Kind = Outcome.Sent; return a; }
            }
            // 401, or a 403 that names the key: the key is not taken. Another 403 (a banned account, sends locked)
            // is speedrun.com refusing this send with a good key: its own words, the key kept (checker, T-1010).
            // A 403 that is no JSON is a page from something in between (a proxy, Cloudflare): no answer (T-1051).
            if (KeyRefused(code, body) && (code == 401 || Problems(v).Length == 0 || NamesKey.IsMatch(Problems(v))))
            { a.Kind = Outcome.KeyBad; a.Reason = KeyNotAccepted; return a; }
            if (code == 0 || (v == null && (code >= 500 || code == 403)))
            {
                a.Kind = Outcome.NoAnswer;
                a.Reason = NoAnswerWords;
                return a;
            }
            a.Kind = Outcome.Refused;
            a.Reason = Problems(v);
            if (a.Reason.Length == 0) a.Reason = "speedrun.com answered " + code;
            return a;
        }

        /// The problems of a 400 answer as one line: its errors, else its message.
        public static string Problems(object answer)
        {
            List<string> parts = new List<string>();
            List<object> errors = JsonLite.Arr(answer, "errors");
            if (errors != null) foreach (object e in errors) { string s = e as string; if (!string.IsNullOrEmpty(s)) parts.Add(Tidy(s)); }
            if (parts.Count == 0)
            {
                string m = JsonLite.Str(answer, "message");
                if (!string.IsNullOrEmpty(m)) parts.Add(Tidy(m));
            }
            string all = string.Join("; ", parts.ToArray());
            return all.Length <= MaxReason ? all : all.Substring(0, MaxReason - 3).TrimEnd() + "...";
        }

        // speedrun.com's words without "speedrun.com:" (the box says who answered) and no trailing full stop
        private static string Tidy(string s)
        {
            s = s.Trim();
            if (s.StartsWith("speedrun.com:", StringComparison.OrdinalIgnoreCase)) s = s.Substring(13).Trim();
            while (s.EndsWith(".", StringComparison.Ordinal)) s = s.Substring(0, s.Length - 1);
            return s;
        }

        /// A sent run's state on speedrun.com (GET /runs/{id}): new, verified or rejected, the
        /// moderator's reason when rejected; false when the answer has none.
        public static bool ReadStatus(string json, out string status, out string reason)
        {
            object v = JsonLite.Parse(json);
            status = JsonLite.Str(v, "data", "status", "status") ?? "";
            reason = JsonLite.Str(v, "data", "status", "reason") ?? "";
            if (reason.Length > MaxReason) reason = reason.Substring(0, MaxReason - 3).TrimEnd() + "...";
            return status == Waiting || status == Verified || status == Rejected;
        }

        public const string Waiting = "new", Verified = "verified", Rejected = "rejected";
        /// The sent-runs file's own: the run is no longer on speedrun.com (T-1033); its link is kept for the next send.
        public const string Deleted = "deleted";

        /// Whether the finish panel and the Runs tab offer the send.
        /// Asked on every draw of the finish panel and the Runs tab, so no string is made.
        public static bool Offered(bool sendOn, bool keySaved, string source, bool valid)
        {
            return sendOn && keySaved && valid && HasSource(source);
        }

        /// A source with a category before any '/' (what SplitSource takes), without making a string.
        public static bool HasSource(string source)
        {
            if (source == null) return false;
            for (int i = 0; i < source.Length; i++)
            {
                char c = source[i];
                if (c == '/') return false;
                if (!char.IsWhiteSpace(c)) return true;
            }
            return false;
        }
    }

    /// The send box (mock T-1010 rev 2): a link pasted or not, the send under way, its answer; and once a
    /// run is on speedrun.com (mock T-1033 rev 2) its delete: asked, under way, done or not.
    public enum SrcBoxState { NoLink, Link, NotLink, Sending, Sent, NotSent, KeyBad, Asking, Deleting, Deleted, NotDeleted }

    /// The box's state, tested: what CTRL V, DEL, ENTER, ESC and an answer do.
    public sealed class SrcBox
    {
        public SrcBoxState State = SrcBoxState.NoLink;
        /// The link speedrun.com will get ("" none); kept through a failed send.
        public string Video = "";
        /// What was pasted when it was not a link (shown red).
        public string Pasted = "";
        public string Reason = "";
        public string RunId = "", Weblink = "";
        /// The run is on speedrun.com now: how it stands there, the moderator's reason, the link it has.
        public bool OnSrc;
        public string Status = "", Verdict = "", SentVideo = "";
        /// The last thing asked for was the delete (KeyBad reads NOT DELETED then).
        public bool AboutDelete;
        /// Bumped on every change, so a draw rebuilds its texts only then.
        public int Version;

        private SrcBoxState _before;   // Asking: where ESC goes back to

        public void Reset(string video)
        {
            Clear(video);
            State = Video.Length > 0 ? SrcBoxState.Link : SrcBoxState.NoLink;
        }

        /// The sent box (EDIT, SEND AGAIN): the run `r` as speedrun.com has it. A rejected run can go again
        /// at once, with the same link too (the reason may have been something else).
        public void ResetSent(SentRun r)
        {
            Clear(r.Video);
            OnSrc = true;
            Status = r.Status ?? "";
            Verdict = r.Reason ?? "";
            SentVideo = Video;
            RunId = r.SrcRunId ?? ""; Weblink = r.Weblink ?? "";
            string next = SrcSend.VideoLink(r.Next);   // a send again that did not go through: its link is still in
            if (next != null && next != SentVideo) { Video = next; State = SrcBoxState.Link; return; }
            State = Status != SrcSend.Rejected ? SrcBoxState.Sent : Video.Length > 0 ? SrcBoxState.Link : SrcBoxState.NoLink;
        }

        private void Clear(string video)
        {
            Video = SrcSend.VideoLink(video) ?? "";
            Pasted = "";
            Reason = "";
            RunId = ""; Weblink = "";
            OnSrc = false; AboutDelete = false;
            Status = ""; Verdict = ""; SentVideo = "";
            Version++;
        }

        /// A verified run is left alone: sent again it would lose its place on the board (mock VERIFIED).
        public bool Locked { get { return OnSrc && Status == SrcSend.Verified; } }

        /// CTRL V: a link replaces the one there; anything else is NOT A LINK. Not while something is under
        /// way, asked or deleted, nor on a verified run. The link the sent run has already is no change.
        public bool Paste(string text)
        {
            if (!CanPaste) return false;
            string link = SrcSend.VideoLink(text);
            Reason = "";
            if (link != null)
            {
                Video = link; Pasted = "";
                State = OnSrc && Status != SrcSend.Rejected && link == SentVideo ? SrcBoxState.Sent : SrcBoxState.Link;
            }
            else
            {
                Pasted = (text ?? "").Trim().Replace('\n', ' ').Replace('\r', ' ');
                if (Pasted.Length > 80) Pasted = Pasted.Substring(0, 80);
                Video = "";
                State = SrcBoxState.NotLink;
            }
            Version++;
            return true;
        }

        public bool CanPaste
        {
            get
            {
                return !Locked && (State == SrcBoxState.NoLink || State == SrcBoxState.Link || State == SrcBoxState.NotLink ||
                                   State == SrcBoxState.Sent || State == SrcBoxState.NotSent || State == SrcBoxState.KeyBad);
            }
        }

        /// SEND is yellow: a link, and nothing under way.
        public bool CanSend { get { return Video.Length > 0 && !Locked && (State == SrcBoxState.Link || State == SrcBoxState.NotSent); } }

        /// DEL: the run is on speedrun.com, not verified, and nothing is under way.
        public bool CanDelete
        {
            get
            {
                return OnSrc && !Locked && (State == SrcBoxState.Sent || State == SrcBoxState.Link || State == SrcBoxState.NoLink ||
                                            State == SrcBoxState.NotLink || State == SrcBoxState.NotSent);
            }
        }

        /// A request to speedrun.com is out.
        public bool Busy { get { return State == SrcBoxState.Sending || State == SrcBoxState.Deleting; } }

        /// BACK waits while sending or deleting, so the answer is never lost; the question is left first (StepBack).
        public bool CanLeave { get { return !Busy && State != SrcBoxState.Asking; } }

        public bool Begin()
        {
            if (!CanSend) return false;
            State = SrcBoxState.Sending;
            AboutDelete = false;
            Reason = "";
            Version++;
            return true;
        }

        /// DEL: asks once, where the keys are.
        public bool AskDelete()
        {
            if (!CanDelete) return false;
            _before = State;
            State = SrcBoxState.Asking;
            Version++;
            return true;
        }

        /// ESC on the question: the box as it was.
        public bool StepBack()
        {
            if (State != SrcBoxState.Asking) return false;
            State = _before;
            Version++;
            return true;
        }

        /// ENTER on the question, or TRY AGAIN after one that failed.
        public bool BeginDelete()
        {
            if (Locked || (State != SrcBoxState.Asking && State != SrcBoxState.NotDeleted)) return false;
            State = SrcBoxState.Deleting;
            AboutDelete = true;
            Reason = "";
            Version++;
            return true;
        }

        public void Answered(SrcSend.Answer a) { Answered(a, false); }

        /// The send's answer; `oldDeleted`: the run it replaces went first, so a send that failed leaves
        /// nothing on speedrun.com: the plain send box again, the reason saying so, the link kept.
        public void Answered(SrcSend.Answer a, bool oldDeleted)
        {
            if (State != SrcBoxState.Sending) return;
            Reason = a.Reason ?? "";
            if (oldDeleted) Gone();
            switch (a.Kind)
            {
                case SrcSend.Outcome.Sent:
                    State = SrcBoxState.Sent;
                    RunId = a.RunId; Weblink = a.Weblink;
                    OnSrc = true; Status = SrcSend.Waiting; Verdict = ""; SentVideo = Video;
                    break;
                case SrcSend.Outcome.KeyBad: State = SrcBoxState.KeyBad; break;
                case SrcSend.Outcome.Verified: Status = SrcSend.Verified; State = SrcBoxState.NotSent; break;
                default: State = SrcBoxState.NotSent; break;
            }
            if (oldDeleted && a.Kind != SrcSend.Outcome.Sent) Reason = SrcEdit.OldDeleted(Reason);
            else if (OnSrc && !a.Unsure && State == SrcBoxState.NotSent && !Locked) Reason = SrcEdit.OldStays(Reason);
            Version++;
        }

        /// The delete's answer.
        public void DeleteAnswered(SrcSend.Answer a)
        {
            if (State != SrcBoxState.Deleting) return;
            Reason = a.Reason ?? "";
            switch (a.Kind)
            {
                case SrcSend.Outcome.Deleted: State = SrcBoxState.Deleted; Gone(); break;
                case SrcSend.Outcome.KeyBad: State = SrcBoxState.KeyBad; break;
                case SrcSend.Outcome.Verified: Status = SrcSend.Verified; State = SrcBoxState.NotDeleted; break;
                default: State = SrcBoxState.NotDeleted; break;
            }
            Version++;
        }

        private void Gone() { OnSrc = false; Status = ""; Verdict = ""; RunId = ""; Weblink = ""; }
    }

    /// One run sent to speedrun.com, kept so the finish panel and the Runs tab say how it stands.
    public sealed class SentRun
    {
        public string AttemptId = "";
        public string SrcRunId = "";
        public string Weblink = "";
        public string Status = SrcSend.Waiting;   // new / verified / rejected / deleted
        public string Reason = "";
        public string Video = "";
        /// The link of a send again that has not gone through ("" none): the box opens with it.
        public string Next = "";
        /// The link the next send starts with.
        public string LinkNext { get { return Next.Length > 0 ? Next : Video; } }
        public long CheckedMs;                     // unix ms of the last status read
        /// What a notice names and its key opens (T-1034): the website's category id, its name, the time.
        public string CategoryId = "", Category = "";
        public long TimerMs;
        /// The runner knows how it ended: VERIFIED was shown, or the rejected run was opened.
        public bool Told;
    }

    /// The sent runs' file (one line each, tab-separated, "forest-src-sent 1" first). The last five fields came
    /// with T-1033; a line without them is a run whose end the runner has seen in the Runs tab.
    public static class SentRuns
    {
        public const string Header = "forest-src-sent 1";

        public static List<SentRun> Parse(string text)
        {
            List<SentRun> list = new List<SentRun>();
            if (string.IsNullOrEmpty(text)) return list;
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines.Length == 0 || lines[0].Trim() != Header) return list;
            for (int i = 1; i < lines.Length; i++)
            {
                string[] f = lines[i].Split('\t');
                if (f.Length < 7 || f[0].Length == 0 || f[1].Length == 0) continue;
                long checkedMs;
                long.TryParse(f[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out checkedMs);
                list.Add(new SentRun { AttemptId = f[0], SrcRunId = f[1], Weblink = f[2], Status = f[3], Reason = Un(f[4]), Video = f[5], CheckedMs = checkedMs });
                SentRun r = list[list.Count - 1];
                if (f.Length < 11) { r.Told = r.Status != SrcSend.Waiting; continue; }
                r.CategoryId = f[7]; r.Category = f[8];
                long.TryParse(f[9], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.TimerMs);
                r.Told = f[10] == "1";
                r.Next = f.Length > 11 ? f[11] : "";
            }
            return list;
        }

        public static string Write(List<SentRun> runs)
        {
            StringBuilder sb = new StringBuilder(Header).Append('\n');
            foreach (SentRun r in runs)
                sb.Append(Clean(r.AttemptId)).Append('\t').Append(Clean(r.SrcRunId)).Append('\t').Append(Clean(r.Weblink)).Append('\t')
                  .Append(Clean(r.Status)).Append('\t').Append(Esc(r.Reason)).Append('\t').Append(Clean(r.Video)).Append('\t')
                  .Append(r.CheckedMs.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(Clean(r.CategoryId)).Append('\t')
                  .Append(Clean(r.Category)).Append('\t').Append(r.TimerMs.ToString(CultureInfo.InvariantCulture)).Append('\t')
                  .Append(r.Told ? '1' : '0').Append('\t').Append(Clean(r.Next)).Append('\n');
            return sb.ToString();
        }

        /// The last send of an attempt while it is on speedrun.com, or null (none, or deleted since: an
        /// older send of it does not come back).
        public static SentRun Find(List<SentRun> runs, string attemptId)
        {
            SentRun r = Last(runs, attemptId);
            return r != null && r.Status != SrcSend.Deleted ? r : null;
        }

        /// The link the next send starts with: the last send's, a deleted one's too ("" none).
        public static string LinkFor(List<SentRun> runs, string attemptId)
        {
            SentRun r = Last(runs, attemptId);
            return r != null ? r.LinkNext : "";
        }

        /// A send of an attempt sent before starts with `video`: noted, so however it ends the link is there
        /// (a first send has no line yet). "": back to the link it has. False: nothing to write.
        public static bool KeepLink(List<SentRun> runs, string attemptId, string video)
        {
            SentRun r = Last(runs, attemptId);
            if (r == null) return false;
            string next = video == r.Video ? "" : video ?? "";
            if (next == r.Next) return false;
            r.Next = next;
            return true;
        }

        private static SentRun Last(List<SentRun> runs, string attemptId)
        {
            if (string.IsNullOrEmpty(attemptId)) return null;
            for (int i = runs.Count - 1; i >= 0; i--) if (runs[i].AttemptId == attemptId) return runs[i];
            return null;
        }

        private static string Clean(string s) { return (s ?? "").Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' '); }
        private static string Esc(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\n", "\\n").Replace("\r", ""); }

        private static string Un(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] != '\\' || i + 1 >= s.Length) { sb.Append(s[i]); continue; }
                char n = s[++i];
                sb.Append(n == 't' ? '\t' : n == 'n' ? '\n' : n);
            }
            return sb.ToString();
        }
    }
}
