using System;

namespace ForestOverlay.Data
{
    /// What became of the practice file this session (T-0474).
    ///   NotInstalled  no ForestOverlay.Practice.dll beside the run file
    ///   Loaded        loaded, its modules registered
    ///   RaceProfile   there, but the Race profile never loads it
    ///   OtherVersion  there, but not this run file's version
    ///   OtherBuild    there, but a Dev pack beside a Release run file or the reverse
    ///   Failed        there, but it would not load (the error is logged)
    public enum PackState { NotInstalled, Loaded, RaceProfile, OtherVersion, OtherBuild, Failed }

    /// The practice file's rules, pure (no Unity, no BepInEx; tested): when
    /// the run file loads ForestOverlay.Practice.dll, what the run report
    /// says and the startup log line.
    public static class PracticePackRules
    {
        public const string FileName = "ForestOverlay.Practice.dll";
        public const string AssemblyName = "ForestOverlay.Practice";
        /// The class in the practice file the run file asks for its modules.
        public const string EntryType = "ForestOverlay.Practice.Pack";

        /// The notices (the author's wording of 2026-12-04 / 2026-12-08 in the
        /// notice form, T-0761): red, the key opens Updates; yellow, a restart
        /// is not a key.
        public const string OtherVersionWhat = "PRACTICE TOOLS NOT LOADED";
        public const string OtherVersionWhy = "their file is another version";
        public const string DownloadedWhat = "PRACTICE FILE DOWNLOADED";
        public const string DownloadedWhy = "restart the game to use it";

        /// Before anything is loaded, from what is on disk. Both files are
        /// built together, so only the same version can run against this
        /// run file's internals: another one is never loaded. The build
        /// (Dev / Release) is checked once the file is loaded (SameBuild).
        public static PackState Decide(bool fileThere, Version fileVersion, Version ownVersion, bool raceProfile)
        {
            if (!fileThere) return PackState.NotInstalled;
            if (raceProfile) return PackState.RaceProfile;
            if (fileVersion == null || ownVersion == null || fileVersion != ownVersion) return PackState.OtherVersion;
            return PackState.Loaded;
        }

        /// Whether a pack built as `packConfig` ("Dev", "Release") may run
        /// beside a run file built as `ownConfig`: a Dev pack names the
        /// run file's dev types, a Release one misses its dev seams.
        public static bool SameBuild(string packConfig, string ownConfig)
        {
            return string.Equals(packConfig ?? "", ownConfig ?? "", StringComparison.OrdinalIgnoreCase);
        }

        /// Whether this launch downloads the practice file of its own
        /// version (author, 2026-12-08: an install updating from a one-file
        /// version keeps its practice tools). Never in the Race profile.
        /// A file of another version (an update whose practice download
        /// failed) is replaced; a missing one only on the first two-file
        /// launch of an install that ran before (`firstSplitLaunch`), so a
        /// runner who removes the file or installs the run file alone on a
        /// new game keeps it that way.
        public static bool ShouldFetch(PackState s, bool raceProfile, bool firstSplitLaunch)
        {
            if (raceProfile) return false;
            if (s == PackState.OtherVersion) return true;
            return s == PackState.NotInstalled && firstSplitLaunch;
        }

        /// Whether the one-time catch-up (`[Updates] PracticeFileChecked`)
        /// is settled on this launch with no download: a new install has
        /// nothing to catch up, and a practice file already beside the run
        /// file (any state but NotInstalled) needs none. Otherwise the flag
        /// is set only once the download succeeded, so one that did not run
        /// (startup network checks off, no coroutine runner, the Race
        /// profile) or failed is tried again at the next launch (checker,
        /// T-0474: setting it up front lost the practice tools for good).
        public static bool CatchUpSettled(PackState s, bool installExisted)
        {
            return !installExisted || s != PackState.NotInstalled;
        }

        /// The run report's `practicepack =` value.
        public static string ReportWords(PackState s)
        {
            if (s == PackState.Loaded) return RunReport.PackLoaded;
            if (s == PackState.NotInstalled) return RunReport.PackNotInstalled;
            return RunReport.PackNotLoaded;
        }

        /// The startup line, "Practice pack: ...".
        public static string LogLine(PackState s, Version fileVersion, Version ownVersion, int modules, string error)
        {
            switch (s)
            {
                case PackState.Loaded: return "Practice pack: loaded (" + FileName + " v" + Short(fileVersion) + ", " + modules + " modules).";
                case PackState.NotInstalled: return "Practice pack: not installed (no " + FileName + " beside the run file).";
                case PackState.RaceProfile: return "Practice pack: not loaded - the Race profile loads the run file's modules only (" + FileName + " v" + Short(fileVersion) + ").";
                case PackState.OtherVersion:
                    return "Practice pack: not loaded - " + FileName + " is v" + Short(fileVersion) + ", the run file v" + Short(ownVersion) + "; update both.";
                case PackState.OtherBuild:
                    return "Practice pack: not loaded - " + FileName + " is another build (" + (error ?? "Dev / Release") + "); deploy both from one build.";
                default: return "Practice pack: not loaded - " + (error ?? "it failed to load") + ".";
            }
        }

        /// "0.24.438" from 0.24.438.0; "?" for none.
        public static string Short(Version v)
        {
            if (v == null) return "?";
            return v.Revision > 0 ? v.ToString() : v.ToString(3);
        }
    }
}
