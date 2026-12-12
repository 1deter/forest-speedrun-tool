using System;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Who is running: the Steam name by default and a stable id for the
    // attempts they record (author, 2026-09-27: "steam name first", people
    // new to the tool would never fill a field in).
    //
    // The runner id is random, made once per install (T-0478; REVIEW.md
    // item 10). It was a hash of the Steam id until then, but Steam ids are
    // a 32-bit space, so the public `r-...` id mapped back to the Steam
    // profile in minutes. LegacySteamRunnerId is that old hash, kept only
    // to recognise the runner's own attempts recorded under it and restamp
    // their runs; the site moves the runner's rows to the random id before
    // anything new is sent (RunUploadModule's move, /api/runner/rekey).
    //
    // Reached by reflection like every game type: Steamworks.NET's
    // SteamFriends.GetPersonaName / SteamUser.GetSteamID (bridge,
    // 2026-09-27: both answer in game). No Steam = null.
    // ------------------------------------------------------------------
    public static class RunnerIdentity
    {
        /// The Steam persona name, or null.
        public static string SteamName()
        {
            object v = CallStatic("Steamworks.SteamFriends", "GetPersonaName");
            string s = v as string;
            return string.IsNullOrEmpty(s) ? null : s;
        }

        /// The id before T-0478: "r-" + 16 hex digits of a hash of the
        /// Steam id, or null. Never stamped on a new attempt once the site
        /// has moved the runner (RunTimerModule.RunnerIdNow).
        public static string LegacySteamRunnerId()
        {
            object v = CallStatic("Steamworks.SteamUser", "GetSteamID");
            if (v == null) return null;
            string text = v.ToString();
            ulong id;
            if (!ulong.TryParse(text, out id) || id == 0) return null;
            return HashId("steam:" + text);
        }

        /// A fresh runner id (made once per install, kept in the config).
        public static string RandomRunnerId()
        {
            return "r-" + Guid.NewGuid().ToString("N").Substring(0, 16);
        }

        public static string HashId(string text)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes("forestoverlay-runner|" + text));
                StringBuilder sb = new StringBuilder("r-", 18);
                for (int i = 0; i < 8; i++) sb.Append(h[i].ToString("x2"));
                return sb.ToString();
            }
        }

        private static object CallStatic(string typeName, string method)
        {
            try
            {
                Type t = GameBridge.FindGameType(typeName);
                if (t == null) return null;
                MethodInfo m = t.GetMethod(method, BindingFlags.Static | BindingFlags.Public, null, Type.EmptyTypes, null);
                return m == null ? null : m.Invoke(null, null);
            }
            catch (Exception) { return null; }
        }
    }
}
