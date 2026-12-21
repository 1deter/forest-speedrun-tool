using System;
using System.IO;
using System.Text;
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
            if (!string.IsNullOrEmpty(_token.Value) || SetRunnerId == null) return;
            try
            {
                string path = KeptPath();
                if (path == null) return;
                KeptRunner k = KeptRunner.Find(ReadKept(path), _url.Value);
                if (k == null) return;
                SetRunnerId(k.RunnerId);
                _token.Value = k.Token;
                if (LinkedName.Length == 0) _linked.Value = k.LinkedName;
                _moved.Value = true;   // only a runner under their random id is kept
                Remember(k.RunnerId);
                Ctx.Log.LogInfo("Upload: this PC's runner " + k.RunnerId + " is back - the config had none, the copy outside the game folder did.");
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Upload: the kept runner could not be read: " + ex.Message); }
        }

        private void Remember(string id)
        {
            _keptId = id;
            _keptToken = _token.Value;
            _keptLinked = _linked.Value;
            _keptUrl = _url.Value;
        }

        /// Every frame, four compares: the copy follows the config. A token
        /// the website refused is dropped, or it would come back for good
        /// after the runner cleared it to register again.
        private void TickKept()
        {
            if (_keptFailed || string.IsNullOrEmpty(_token.Value) || HoldsLegacyId || RunnerIdNow == null) return;
            bool drop = _tokenBad;
            string id = drop ? null : RunnerIdNow();
            if (_keptId == id && _keptToken == _token.Value && _keptLinked == _linked.Value && _keptUrl == _url.Value) return;
            try
            {
                string path = KeptPath();
                if (path == null) { _keptFailed = true; return; }
                string text = ReadKept(path), now;
                if (drop)
                {
                    KeptRunner had = KeptRunner.Find(text, _url.Value);
                    now = had != null && had.Token == _token.Value ? KeptRunner.Without(text, _url.Value) : text;
                }
                else
                {
                    KeptRunner k = new KeptRunner();
                    k.Url = _url.Value; k.RunnerId = id; k.Token = _token.Value; k.LinkedName = LinkedName;
                    now = KeptRunner.With(text, k);
                }
                if (now != text)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    SafeFile.WriteAllText(path, now, new UTF8Encoding(false));
                    Ctx.Log.LogInfo(drop ? "Upload: the kept copy of the refused token is removed."
                                         : "Upload: runner " + id + " kept outside the game folder, so a reinstall stays the same runner.");
                }
                Remember(id);
            }
            catch (Exception ex)
            {
                _keptFailed = true;   // not every frame: tried again next start
                Ctx.Log.LogWarning("Upload: the runner could not be kept outside the game folder: " + ex.Message);
            }
        }
    }
}
