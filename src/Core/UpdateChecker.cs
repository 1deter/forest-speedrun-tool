using System;
using ForestOverlay.Data;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BepInEx.Logging;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Checks GitHub for a newer release and stages the download.
    //
    // WHY UnityWebRequest AND NOT WebClient/HttpWebRequest
    // This runs on Unity 5.6's Mono, which is the .NET 3.5 profile. Its
    // TLS stack predates TLS 1.2, and GitHub requires TLS 1.2 - so
    // HttpWebRequest to api.github.com fails at the handshake, usually
    // with a misleading "The request was aborted: Could not create
    // SSL/TLS secure channel". UnityWebRequest goes through Unity's
    // native HTTP stack, which uses the OS TLS and does support 1.2.
    // Confirmed present in this build's UnityEngine.dll (Get/Send/
    // isDone/downloadHandler).
    //
    // WHY THIS ONLY STAGES THE FILE
    // Windows will not let a loaded assembly be overwritten, and our own
    // DLL is loaded by definition. So the download lands beside the
    // plugin as ForestOverlay.dll.pending, and the preloader patcher
    // (patcher/UpdaterPatcher.cs, installed by Core/UpdaterInstaller)
    // moves it into place on the next launch, before plugins load. A
    // plugin running under another file name (a browser's
    // ForestOverlay(1).dll) moves itself aside: Data/UpdateStaging.
    //
    // CHANNELS AND HASHES (T-0475, author 2026-12-08)
    // Every tag is a pre-release; GitHub's "latest" is the stable channel,
    // which only the author moves (scripts/promote.py). `Newest` (Settings >
    // Network) follows the newest pre-release instead. Every DLL downloaded
    // is checked against the release's SHA256SUMS.txt (Data/ReleaseHashes)
    // and refused when it differs or the release publishes none.
    // ------------------------------------------------------------------
    public sealed class UpdateChecker
    {
        public const string Repo = "1deter/forest-speedrun-tool";

        // Where every update request goes (Data/UpdateUrls, T-0864): null =
        // GitHub. Only the Dev build can set it (cfg [Network]
        // DevUpdateBaseUrl, for the T-0612 rig); the Release build has the
        // constant null, so its addresses are exactly GitHub's as before.
#if DEV
        public string BaseOverride { get; set; }
#else
        private const string BaseOverride = null;
#endif

        /// Follow the newest pre-release instead of the stable channel; read
        /// at each Check (Settings > Network).
        public bool Newest { get; set; }

        // DownloadRetry: the release lists the DLL but it is not downloadable
        // yet (404 for a short while after publishing) - UpdateModule retries.
        public enum Status { Idle, Checking, UpToDate, UpdateAvailable, Publishing, Downloading, DownloadRetry, Staged, Failed }

        private readonly ManualLogSource _log;
        private readonly string _currentVersion;

        public Status State { get; private set; }
        public string LatestVersion { get; private set; }
        public string Message { get; private set; }
        public string DownloadUrl { get; private set; }
        /// The release's practice file (T-0474); null when it has none.
        public string PracticeUrl { get; private set; }

        /// The latest release's notes - its CHANGELOG.md section, which CI
        /// puts in the release - as plain text; null when it has none.
        public string ReleaseNotes { get; private set; }

        // What this session already downloaded, so a later Check does not
        // offer the same version again (author, v0.22.2: Check after a
        // Download re-offered it, endlessly).
        private string _stagedVersion;
        private string _stagedPath;
        private string _ownName = UpdateStaging.PluginFile;

        public UpdateChecker(ManualLogSource log, string currentVersion)
        {
            _log = log;
            _currentVersion = currentVersion;
            State = Status.Idle;
            Message = "not checked";
        }

        public IEnumerator Check()
        {
            State = Status.Checking;
            Message = "checking...";

            string json = null;
            IEnumerator fetch = Fetch(Newest ? UpdateUrls.Newest(Repo, BaseOverride) : UpdateUrls.Latest(Repo, BaseOverride), delegate(string body) { json = body; });
            while (fetch.MoveNext()) yield return fetch.Current;

            if (json == null)
            {
                State = Status.Failed;
                yield break;
            }

            string tag = ReleaseJson.ExtractString(json, "tag_name");
            if (string.IsNullOrEmpty(tag))
            {
                State = Status.Failed;
                Message = ReleaseJson.DescribeError(json);
                _log.LogWarning("Update check: " + Message);
                yield break;
            }

            LatestVersion = tag.TrimStart('v', 'V');
            DownloadUrl = ReleaseJson.ExtractAssetUrl(json, "ForestOverlay.dll");
            PracticeUrl = ReleaseJson.ExtractAssetUrl(json, UpdateStaging.PracticeFile);
            ReleaseNotes = ReleaseJson.ExtractNotes(json);

            int cmp = ReleaseJson.CompareVersions(LatestVersion, _currentVersion);

            if (cmp <= 0)
            {
                State = Status.UpToDate;
                Message = "up to date (v" + _currentVersion + ")";
            }
            else if (string.IsNullOrEmpty(DownloadUrl))
            {
                // GitHub publishes the release before CI attaches the DLL,
                // and caches the API answer for about a minute, so a check
                // just after a release sees it empty. UpdateModule retries.
                State = Status.Publishing;
                Message = "v" + LatestVersion + " is still being published - checking again shortly";
            }
            else if (LatestVersion == _stagedVersion && File.Exists(_stagedPath))
            {
                State = Status.Staged;
                Message = StagedMessage();
            }
            else
            {
                State = Status.UpdateAvailable;
                Message = "v" + LatestVersion + " available (installed: " + _currentVersion + ")";
            }

            _log.LogInfo("Update check: " + Message + (Newest ? " (test versions)" : ""));
        }

        /// Stop the automatic download retries, leaving the update
        /// available to try again by hand.
        public void GiveUpRetrying(string message)
        {
            State = Status.UpdateAvailable;
            Message = message;
            _log.LogWarning("Update download: " + message);
        }

        // Only promise "restart" when the patcher that does the install is
        // really there - an unconditional "restart to apply" once left
        // runners on the old version.
        private string StagedMessage()
        {
            return UpdaterInstaller.Installed
                ? "v" + LatestVersion + " downloaded - restart the game to install it"
                : "v" + LatestVersion + " downloaded - close the game, delete " + _ownName + ", " +
                  "rename ForestOverlay.dll" + UpdateStaging.PendingSuffix + " to ForestOverlay.dll";
        }

        public IEnumerator Download(string pluginDllPath)
        {
            if (string.IsNullOrEmpty(DownloadUrl))
            {
                State = Status.Failed;
                Message = "no download url";
                yield break;
            }

            State = Status.Downloading;
            Message = "downloading v" + LatestVersion + "...";

            byte[] data = null;
            IEnumerator fetch = FetchBytes(DownloadUrl, delegate(byte[] body) { data = body; });
            while (fetch.MoveNext()) yield return fetch.Current;

            if (State == Status.Failed) yield break;

            // NOT PUBLISHED YET. Right after a release, the API can list the
            // DLL while the download URL still answers 404 with the 9-byte
            // body "Not Found" - Unity 5.6's UnityWebRequest does not treat
            // a 404 as an error. That used to surface as "not a DLL" and
            // stop; it is a wait, so say so and let UpdateModule retry.
            if (_lastResponseCode == 404 || data == null || data.Length == 0 ||
                (!IsDll(data) && data.Length < 4096))
            {
                State = Status.DownloadRetry;
                Message = "v" + LatestVersion + " is not downloadable yet (GitHub answered " +
                          (_lastResponseCode > 0 ? _lastResponseCode.ToString() : "empty") +
                          ") - retrying shortly";
                _log.LogInfo("Update download: " + Message);
                yield break;
            }

            // Sanity check before writing anything: a managed DLL starts
            // with "MZ". Writing whatever came back would otherwise turn a
            // captive-portal HTML page into a corrupt plugin.
            if (!IsDll(data))
            {
                State = Status.Failed;
                Message = "downloaded file is not a DLL - ignoring";
                _log.LogWarning("Update download: " + Message + " (" + data.Length + " bytes, HTTP " + _lastResponseCode + ")");
                yield break;
            }

            // THE HASH (T-0475). A release whose list is not downloadable yet
            // (published a moment ago) is a wait like the DLL's 404; a
            // mismatch or a release that publishes no hash is refused.
            Dictionary<string, string> sums = null;
            IEnumerator fetchSums = FetchSums(LatestVersion, delegate(Dictionary<string, string> m) { sums = m; });
            while (fetchSums.MoveNext()) yield return fetchSums.Current;
            if (State == Status.Failed) yield break;
            string why;
            ReleaseHashes.Verdict gate = ReleaseHashes.Gate(sums, _lastResponseCode, true, UpdateStaging.PluginFile, data, out why);
            if (gate == ReleaseHashes.Verdict.Wait)
            {
                State = Status.DownloadRetry;
                Message = "v" + LatestVersion + " is still being published - checking again shortly";   // the Publishing state's text, unchanged
                _log.LogInfo("Update download: " + Message + " (" + why + ")");
                yield break;
            }
            if (gate == ReleaseHashes.Verdict.Refuse)
            {
                State = Status.Failed;
                Message = "v" + LatestVersion + " not installed: the download does not match the release";
                _log.LogWarning("Update download: " + Message + " - " + why);
                yield break;
            }

            try
            {
                _ownName = Path.GetFileName(pluginDllPath);
                UpdateStaging.Result staged = UpdateStaging.Stage(pluginDllPath, data);
                _stagedVersion = LatestVersion;
                _stagedPath = staged.Pending;
                State = Status.Staged;
                Message = StagedMessage();
                _log.LogInfo("Update download: " + Message + " (" + Path.GetFileName(staged.Pending) + ")");
                if (staged.Aside != null)
                    _log.LogInfo("Update: this plugin runs as " + _ownName + ", which the installer does not update - " +
                                 "moved it to " + Path.GetFileName(staged.Aside) + " (the backup); the update installs as ForestOverlay.dll.");
                else if (staged.AsideError != null)
                    _log.LogWarning("Update: could not move " + _ownName + " aside (" + staged.AsideError + ") - " +
                                    "the next launch renames the extra copy instead.");
            }
            catch (Exception ex)
            {
                State = Status.Failed;
                Message = "could not write update: " + ex.Message;
                _log.LogWarning("Update download: " + Message);
                yield break;
            }

            // The practice file beside it goes with it (T-0474): staged the
            // same way, installed by the patcher. A failure here leaves the
            // run file's update staged; the next launch finds the practice
            // file at the old version and fetches its own (FetchPracticeFile).
            if (!File.Exists(UpdateStaging.PracticePath(pluginDllPath))) yield break;
            if (string.IsNullOrEmpty(PracticeUrl))
            {
                _log.LogWarning("Update download: v" + LatestVersion + " has no " + UpdateStaging.PracticeFile + " - the practice tools stay off until it has.");
                yield break;
            }
            // Not DOWNLOADED yet: the tab would offer the restart, and one
            // taken now leaves the practice file behind at the old version.
            State = Status.Downloading;
            Message = "downloading v" + LatestVersion + "...";
            IEnumerator pack = StagePracticeFile(pluginDllPath, sums);
            while (pack.MoveNext()) yield return pack.Current;
            State = Status.Staged;   // the run file's update stands, whatever became of it
            Message = StagedMessage();
        }

        /// The update's practice file (PracticeUrl), staged beside the run file's; logs why not.
        private IEnumerator StagePracticeFile(string pluginDllPath, Dictionary<string, string> sums)
        {
            byte[] pack = null;
            IEnumerator fetchPack = FetchBytes(PracticeUrl, delegate(byte[] body) { pack = body; });
            while (fetchPack.MoveNext()) yield return fetchPack.Current;
            if (State == Status.Failed || pack == null || !IsDll(pack))
            {
                _log.LogWarning("Update download: " + UpdateStaging.PracticeFile + " not downloaded (HTTP " + _lastResponseCode + ") - fetched again after the restart.");
                yield break;
            }
            string packRefused;
            if (ReleaseHashes.Gate(sums, 200, false, UpdateStaging.PracticeFile, pack, out packRefused) != ReleaseHashes.Verdict.Accept)
            {
                _log.LogWarning("Update download: " + UpdateStaging.PracticeFile + " refused: " + packRefused + " - fetched again after the restart.");
                yield break;
            }
            try
            {
                File.WriteAllBytes(UpdateStaging.PracticePendingPath(pluginDllPath), pack);
                _log.LogInfo("Update download: " + UpdateStaging.PracticeFile + " staged too (" + pack.Length + " bytes).");
            }
            catch (Exception ex)
            {
                _log.LogWarning("Update download: " + UpdateStaging.PracticeFile + " not staged (" + ex.Message + ") - fetched again after the restart.");
            }
        }

        /// The practice file of this version, straight into place beside
        /// the run file (it is not loaded, so it can be written): an install
        /// updating from a one-file version, or a practice file left at
        /// another version (Data/PracticePackRules.ShouldFetch). `done` gets
        /// null when it is in place, else why not. Runs on its own checker
        /// (Modules/UpdateModule), never the one whose check may be running.
        public IEnumerator FetchPracticeFile(string pluginDllPath, Action<string> done)
        {
            string url = UpdateUrls.Asset(Repo, BaseOverride, _currentVersion, UpdateStaging.PracticeFile);
            byte[] data = null;
            Status before = State;
            string message = Message;
            IEnumerator fetch = FetchBytes(url, delegate(byte[] body) { data = body; });
            while (fetch.MoveNext()) yield return fetch.Current;
            string error = null;
            if (State == Status.Failed) error = Message;
            else if (data == null || !IsDll(data)) error = "not downloadable (HTTP " + _lastResponseCode + ")";
            if (error == null)
            {
                Dictionary<string, string> sums = null;
                IEnumerator fetchSums = FetchSums(_currentVersion, delegate(Dictionary<string, string> m) { sums = m; });
                while (fetchSums.MoveNext()) yield return fetchSums.Current;
                if (State == Status.Failed) error = Message;
                else
                {
                    string refused;
                    if (ReleaseHashes.Gate(sums, _lastResponseCode, false, UpdateStaging.PracticeFile, data, out refused) != ReleaseHashes.Verdict.Accept)
                        error = "refused: " + refused;
                }
            }
            // A failure must not stand for the next fetch.
            State = before;
            Message = message;
            if (error == null)
            {
                string path = UpdateStaging.PracticePath(pluginDllPath);
                string temp = path + UpdateStaging.PendingSuffix + ".tmp";
                try
                {
                    File.WriteAllBytes(temp, data);
                    if (File.Exists(path)) File.Delete(path);
                    File.Move(temp, path);
                }
                catch (Exception ex) { error = "not written: " + ex.Message; }
                finally { try { if (File.Exists(temp)) File.Delete(temp); } catch (Exception) { } }
            }
            if (error == null) _log.LogInfo("Update: " + UpdateStaging.PracticeFile + " v" + _currentVersion + " downloaded - the practice tools load from the next launch.");
            else _log.LogWarning("Update: " + UpdateStaging.PracticeFile + " v" + _currentVersion + " " + error + ".");
            if (done != null) done(error);
        }

        /// Asks the patcher to remove the practice file at the next launch
        /// (T-0475; the UI is T-0562's); false with the reason when the
        /// marker could not be written. Undone by CancelPracticeRemoval.
        public static bool StagePracticeRemoval(string pluginDllPath, ManualLogSource log, out string error)
        {
            error = null;
            try
            {
                File.WriteAllText(UpdateStaging.PracticeRemovePath(pluginDllPath), "Removed by the updater at the next launch (T-0475).");
                log.LogInfo("Update: " + UpdateStaging.PracticeFile + " is removed at the next launch.");
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                log.LogWarning("Update: " + UpdateStaging.PracticeFile + " removal not staged: " + ex.Message);
                return false;
            }
        }

        public static void CancelPracticeRemoval(string pluginDllPath, ManualLogSource log)
        {
            string marker = UpdateStaging.PracticeRemovePath(pluginDllPath);
            try
            {
                if (!File.Exists(marker)) return;
                File.Delete(marker);
                log.LogInfo("Update: " + UpdateStaging.PracticeFile + " stays (its removal was cancelled).");
            }
            catch (Exception ex) { log.LogWarning("Update: " + UpdateStaging.PracticeFile + " removal not cancelled: " + ex.Message); }
        }

        /// At startup: removes what the old naming left behind. A plugin
        /// running as ForestOverlay.dll renames any other ForestOverlay
        /// assembly in its folder to .old (two copies would both load); a
        /// plugin under another name deletes its stale "<name>.pending",
        /// which the patcher never installs. Logs what it did.
        public static void TidyPluginFolder(string ownPath, ManualLogSource log)
        {
            try
            {
                string dir = Path.GetDirectoryName(ownPath);
                string[] files = Directory.GetFiles(dir);
                for (int i = 0; i < files.Length; i++)
                {
                    string name = Path.GetFileName(files[i]);
                    if (string.Equals(files[i], ownPath, StringComparison.OrdinalIgnoreCase)) continue;

                    if (UpdateStaging.IsStalePending(name))
                    {
                        File.Delete(files[i]);
                        log.LogInfo("Updater: deleted " + name + " - a download staged under a name the installer never picks up.");
                        continue;
                    }

                    if (!UpdateStaging.IsCanonical(ownPath) || !UpdateStaging.MaybeStrayCopy(name)) continue;
                    string asm;
                    try { asm = System.Reflection.AssemblyName.GetAssemblyName(files[i]).Name; }
                    catch (Exception) { continue; }
                    if (asm != UpdateStaging.AssemblyName) continue;

                    string aside = files[i] + UpdateStaging.AsideSuffix;
                    if (File.Exists(aside)) File.Delete(aside);
                    File.Move(files[i], aside);
                    log.LogInfo("Updater: renamed " + name + " to " + Path.GetFileName(aside) +
                                " - a second copy of this plugin (this one is ForestOverlay.dll).");
                }
            }
            catch (Exception ex)
            {
                log.LogWarning("Updater: plugin folder tidy failed: " + ex.Message);
            }
        }

        private static bool IsDll(byte[] data)
        {
            return data.Length >= 2 && data[0] == 0x4D && data[1] == 0x5A;
        }

        /// The running download, 0..1 (downloadProgress; T-0562).
        public float Progress;

        // HTTP status of the last FetchBytes, or 0 when unknown.
        private long _lastResponseCode;

        // The hash list of one version, kept once read (asked again only
        // while it is missing).
        private string _sumsVersion;
        private Dictionary<string, string> _sums;

        /// The hash list of `version`: empty when the release publishes none
        /// (404, or a body without hash lines); State is Failed on a
        /// network error, as FetchBytes leaves it.
        private IEnumerator FetchSums(string version, Action<Dictionary<string, string>> done)
        {
            if (_sums != null && _sums.Count > 0 && _sumsVersion == version) { done(_sums); yield break; }
            byte[] body = null;
            IEnumerator fetch = FetchBytes(UpdateUrls.Asset(Repo, BaseOverride, version, ReleaseHashes.File), delegate(byte[] b) { body = b; });
            while (fetch.MoveNext()) yield return fetch.Current;
            Dictionary<string, string> map = ReleaseHashes.Parse(body == null ? null : System.Text.Encoding.UTF8.GetString(body));
            _sumsVersion = version;
            _sums = map;
            done(map);
        }

        // ------------------------------------------------------------------
        private IEnumerator Fetch(string url, Action<string> onDone)
        {
            byte[] bytes = null;
            IEnumerator e = FetchBytes(url, delegate(byte[] b) { bytes = b; });
            while (e.MoveNext()) yield return e.Current;

            if (bytes != null) onDone(System.Text.Encoding.UTF8.GetString(bytes));
        }

        // Reflection rather than a direct reference, so a build against the
        // CI stub assembly (which may not expose UnityWebRequest) still
        // compiles, and a future Unity API rename degrades to a logged
        // warning instead of a hard failure.
        private IEnumerator FetchBytes(string url, Action<byte[]> onDone)
        {
            Type requestType = Type.GetType("UnityEngine.Networking.UnityWebRequest, UnityEngine");
            if (requestType == null)
            {
                State = Status.Failed;
                Message = "UnityWebRequest unavailable in this build";
                _log.LogWarning("Update: " + Message);
                yield break;
            }

            object request = null;
            _lastResponseCode = 0;
            Progress = 0f;
            try
            {
                System.Reflection.MethodInfo get = requestType.GetMethod(
                    "Get", new Type[] { typeof(string) });
                request = get.Invoke(null, new object[] { url });

                // GitHub rejects requests without a User-Agent.
                System.Reflection.MethodInfo setHeader = requestType.GetMethod("SetRequestHeader");
                if (setHeader != null)
                    setHeader.Invoke(request, new object[] { "User-Agent", "ForestOverlay" });

                System.Reflection.MethodInfo send = requestType.GetMethod("Send")
                                                 ?? requestType.GetMethod("SendWebRequest");
                send.Invoke(request, null);
            }
            catch (Exception ex)
            {
                State = Status.Failed;
                Message = "request failed: " + ex.Message;
                _log.LogWarning("Update: " + Message);
                yield break;
            }

            System.Reflection.PropertyInfo isDone = requestType.GetProperty("isDone");
            System.Reflection.PropertyInfo progressProp = requestType.GetProperty("downloadProgress");
            StallTimeout timeout = new StallTimeout(30f, Time.unscaledTime);

            while (!(bool)isDone.GetValue(request, null))
            {
                if (progressProp != null) Progress = (float)progressProp.GetValue(request, null);
                if (timeout.Expired(Time.unscaledTime, Progress))
                {
                    State = Status.Failed;
                    Message = "timed out";
                    _log.LogWarning("Update request timed out: " + url);
                    yield break;
                }
                yield return null;
            }

            try
            {
                System.Reflection.PropertyInfo errorProp = requestType.GetProperty("error");
                string error = errorProp != null ? errorProp.GetValue(request, null) as string : null;

                if (!string.IsNullOrEmpty(error))
                {
                    State = Status.Failed;
                    Message = "network error: " + error;
                    _log.LogWarning("Update: " + Message + "  (" + url + ")");
                    yield break;
                }

                System.Reflection.PropertyInfo codeProp = requestType.GetProperty("responseCode");
                if (codeProp != null) _lastResponseCode = Convert.ToInt64(codeProp.GetValue(request, null));

                object handler = requestType.GetProperty("downloadHandler").GetValue(request, null);
                byte[] data = handler.GetType().GetProperty("data").GetValue(handler, null) as byte[];
                onDone(data);
            }
            catch (Exception ex)
            {
                State = Status.Failed;
                Message = "response unreadable: " + ex.Message;
                _log.LogWarning("Update: " + Message);
            }
        }
    }
}
