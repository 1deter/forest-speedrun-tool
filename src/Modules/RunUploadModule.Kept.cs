using System;
using System.IO;
using System.Text;
using BepInEx.Configuration;
using ForestOverlay.Data;

namespace ForestOverlay.Modules
{
    // The runner kept outside the game folder (T-1059; Data/KeptRunner):
    // %APPDATA%\ForestOverlay\runner.txt. Written whenever the website knows
    // this install, read once at startup when the config has no token.
    public sealed partial class RunUploadModule
    {
        /// Sets the install's runner id (RunTimerModule owns the config entry).
        public Action<string> SetRunnerId;

        // What the file holds for this site, as last written or read.
        private string _keptId, _keptToken, _keptLinked, _keptUrl;
        private bool _keptRefused;
        // The site a 401 came from: _tokenBad outlives a change of Url.
        private string _refusedBy;
        // The site that gave the token: the config's Url can point elsewhere (a local test).
        private ConfigEntry<string> _tokenSite;
        private bool _keptFailed;

        private static string KeptPath()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return string.IsNullOrEmpty(root) ? null : Path.Combine(Path.Combine(root, KeptRunner.FolderName), KeptRunner.FileName);
        }

        private static string ReadKept(string path)
        {
            SafeFile.Recover(path);
            return File.Exists(path) ? File.ReadAllText(path) : "";
        }

        /// A config with no token (a reinstall, a deleted config): the runner
        /// this PC had on the same website comes back, instead of the first
        /// finished run registering a second one.
        private void BringBackRunner()
        {
            _tokenSite = Ctx.Config.Bind("Site", "TokenSite", "", "The website that gave the Token (set by itself).");
            if (!string.IsNullOrEmpty(_token.Value))
            {
                if (string.IsNullOrEmpty(_tokenSite.Value)) _tokenSite.Value = _url.Value;   // a token from before T-1059
                return;
            }
            if (SetRunnerId == null) return;
            try
            {
                string path = KeptPath();
                if (path == null) return;
                KeptRunner k = KeptRunner.Find(ReadKept(path), _url.Value);
                if (k == null) return;
                SetRunnerId(k.RunnerId);
                TakeToken(k.Token);
                if (LinkedName.Length == 0) _linked.Value = k.LinkedName;
                _moved.Value = true;   // only a runner under their random id is kept
                Remember(k.RunnerId, false);
                Ctx.Log.LogInfo("Upload: this PC's runner " + k.RunnerId + " is back - the config had none, the copy outside the game folder did.");
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Upload: the kept runner could not be read: " + ex.Message); }
        }

        /// A token given by the current site (a registration, the kept copy).
        private void TakeToken(string token)
        {
            _token.Value = token;
            _tokenSite.Value = _url.Value;
        }

        private void Remember(string id, bool refused)
        {
            _keptRefused = refused;
            _keptId = id;
            _keptToken = _token.Value;
            _keptLinked = _linked.Value;
            _keptUrl = _url.Value;
        }

        /// Every frame, a few compares: the copy follows the config. A token
        /// its own website refused is dropped, or it would come back for good
        /// after the runner cleared it to register again.
        private void TickKept()
        {
            if (!_tokenBad) _refusedBy = null;
            else if (_refusedBy == null) _refusedBy = _url.Value;
            if (_keptFailed || string.IsNullOrEmpty(_token.Value) || HoldsLegacyId || RunnerIdNow == null) return;
            string id = RunnerIdNow();
            bool refused = _tokenBad && _refusedBy == _url.Value;
            if (_keptRefused == refused && _keptId == id && _keptToken == _token.Value && _keptLinked == _linked.Value && _keptUrl == _url.Value) return;
            try
            {
                string path = KeptPath();
                if (path == null) { _keptFailed = true; return; }
                string text = ReadKept(path);
                string now = KeptRunner.Next(text, _url.Value, _tokenSite.Value, _token.Value, id, _linked.Value, refused);
                Remember(id, refused);
                if (now == text) return;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                SafeFile.WriteAllText(path, now, new UTF8Encoding(false));
                if (refused) Ctx.Log.LogInfo("Upload: the kept copy of the refused token is removed.");
                else Ctx.Log.LogInfo("Upload: runner " + id + " kept outside the game folder, so a reinstall stays the same runner.");
            }
            catch (Exception ex)
            {
                _keptFailed = true;   // not every frame: tried again next start
                Ctx.Log.LogWarning("Upload: the runner could not be kept outside the game folder: " + ex.Message);
            }
        }
    }
}
