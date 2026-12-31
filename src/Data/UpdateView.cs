namespace ForestOverlay.Data
{
    /// The update checker's state as the Updates tab sees it (T-0760); the
    /// module maps UpdateChecker.Status onto it (Core is not visible here).
    public enum UpdatePhase { Idle, Checking, UpToDate, Available, Publishing, Downloading, Retry, Staged, Failed }

    /// The one action the left side offers (docs/mocks/T-0712-updates.html rev 5).
    public enum UpdateAction { None, Check, Update, Restart, TryAgain, Bar }

    /// What the Updates tab's version line shows: the headline version, one
    /// state tag (red only for NOT INSTALLED), the one action, and the grey
    /// reason under the line. Pure, so every state has a test.
    public struct UpdateLine
    {
        public bool ShowLatest;      // the headline is the newer release, not the installed one
        public string Tag;
        public bool TagRed;
        public UpdateAction Action;
        public bool ReasonFromMessage;   // the checker's message, shortened (Reason), goes under the line
        public string Reason;            // a fixed reason, or null
    }

    public static class UpdateView
    {
        public const string UpToDate = "UP TO DATE", Available = "AVAILABLE", Downloading = "DOWNLOADING",
            Downloaded = "DOWNLOADED", Waiting = "WAITING", NotChecked = "NOT CHECKED", Checking = "CHECKING",
            NotInstalled = "NOT INSTALLED";
        public const string StartupOff = "Startup check is off";
        public const string NoConnection = "No connection";
        public const string StillPublishing = "Still being published, trying again shortly";
        // The grey reason under the version line, from the mock (T-0712-updates.html `.why`: 10 px over it;
        // one line of it puts the Tool row 32 px lower, updates-err against updates-ok). In units (T-2207).
        public static readonly float ReasonTop = MenuFrame.Units(10f), ReasonBelow = MenuFrame.Units(4f);
        public const string NoNotes = "No changelog";

        /// `newer`: a release newer than the installed one is known (for
        /// Failed: and the last request was its download, not a re-check).
        /// `installer`: the patcher that installs on restart is there.
        /// `startupOff`: Settings' startup check was off and nothing was asked yet.
        /// `gaveUp`: the automatic retries stopped (the message says why).
        /// `publishRetriesLeft`: a publishing release is still asked again by itself.
        public static UpdateLine Of(UpdatePhase p, bool newer, bool installer, bool startupOff, bool gaveUp, bool publishRetriesLeft)
        {
            UpdateLine l = new UpdateLine();
            switch (p)
            {
                case UpdatePhase.Idle:
                    l.Tag = NotChecked; l.Action = UpdateAction.Check;
                    if (startupOff) l.Reason = StartupOff;
                    break;
                case UpdatePhase.Checking:
                    l.Tag = Checking; l.Action = UpdateAction.None;
                    break;
                case UpdatePhase.UpToDate:
                    l.Tag = UpToDate; l.Action = UpdateAction.Check;
                    break;
                case UpdatePhase.Available:
                    l.ShowLatest = true; l.Tag = Available;
                    l.Action = gaveUp ? UpdateAction.TryAgain : UpdateAction.Update;
                    l.ReasonFromMessage = gaveUp;
                    break;
                case UpdatePhase.Publishing:
                    l.ShowLatest = true; l.Tag = Waiting;
                    l.Action = publishRetriesLeft ? UpdateAction.None : UpdateAction.Check;
                    if (publishRetriesLeft) l.Reason = StillPublishing;
                    break;
                case UpdatePhase.Downloading:
                    l.ShowLatest = true; l.Tag = Downloading; l.Action = UpdateAction.Bar;
                    break;
                case UpdatePhase.Retry:
                    // the file is listed but not served yet: retried by itself, or by hand now
                    l.ShowLatest = true; l.Tag = Waiting; l.Action = UpdateAction.TryAgain;
                    l.Reason = StillPublishing;
                    break;
                case UpdatePhase.Staged:
                    l.ShowLatest = true; l.Tag = Downloaded;
                    // no installer: the by-hand steps stand where the action would be
                    if (installer) l.Action = UpdateAction.Restart;
                    else { l.Action = UpdateAction.None; l.ReasonFromMessage = true; }
                    break;
                case UpdatePhase.Failed:
                    if (newer) { l.ShowLatest = true; l.Tag = NotInstalled; l.TagRed = true; l.Action = UpdateAction.TryAgain; }
                    else { l.Tag = NotChecked; l.Action = UpdateAction.Check; }
                    l.ReasonFromMessage = true;
                    break;
            }
            return l;
        }

        public static string ActionText(UpdateAction a)
        {
            switch (a)
            {
                case UpdateAction.Check: return "CHECK FOR UPDATES";
                case UpdateAction.Update: return "UPDATE";
                case UpdateAction.Restart: return "RESTART TO INSTALL";
                case UpdateAction.TryAgain: return "TRY AGAIN";
                default: return "";
            }
        }

        /// The checker's message as the grey line: the version prefix it
        /// repeats goes ("v0.24.470 not installed: the download does not
        /// match" -> "The download does not match"), first letter capital.
        public static string Reason(string message, string latest)
        {
            if (string.IsNullOrEmpty(message)) return "";
            string s = message.Trim();
            // the request never got an answer: plain words, the detail is in the log
            if (s.StartsWith("network error", System.StringComparison.Ordinal) || s == "timed out" ||
                s.StartsWith("request failed", System.StringComparison.Ordinal)) return NoConnection;
            if (!string.IsNullOrEmpty(latest))
            {
                string v = "v" + latest;
                if (s.StartsWith(v + " ", System.StringComparison.Ordinal))
                {
                    s = s.Substring(v.Length).TrimStart();
                    if (s.StartsWith("not installed:", System.StringComparison.Ordinal)) s = s.Substring("not installed:".Length).TrimStart();
                    else if (s.StartsWith("downloaded - ", System.StringComparison.Ordinal)) s = s.Substring("downloaded - ".Length);
                }
            }
            if (s.Length == 0) return "";
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        /// The right column says NoNotes once a release was read (`latest` known)
        /// and it has no line for this version - the notes say nothing, or are an
        /// older release's (a build ahead of the release) - rather than stand empty
        /// (T-0811; audit 2026-12-17 updates-09). Not read yet (checking, not
        /// checked, failed): nothing, the left column says why.
        public static bool SaysNoNotes(string latest, int lineCount)
        {
            return latest != null && lineCount == 0;
        }

        /// The changelog shown is the latest release's; it says what this
        /// version changed only when that release is this one or newer (a
        /// Dev build ahead of the release shows none, I-0050).
        public static bool NotesApply(string latest, string installed)
        {
            return latest != null && ReleaseJson.CompareVersions(latest, installed) >= 0;
        }
    }
}
