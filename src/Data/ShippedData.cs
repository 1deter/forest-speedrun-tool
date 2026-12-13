using System;
using System.IO;
using System.Reflection;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Data files that ship inside the DLL.
    //
    // The 100% checklist (and once the community spot sets) used to reach
    // the config folder only through scripts/deploy.ps1. Anyone who installed
    // the way the README says - drop ForestOverlay.dll into plugins - got
    // an empty 100% tab and no explanation. Embedding them means every
    // install path (manual, auto-update, a future patcher) carries the
    // data, because the data is the DLL.
    //
    // Shipped files are owned by the plugin and rewritten whenever they
    // differ from the embedded copy, exactly as deploy.ps1 always did.
    // Personal files (my-spots.txt, my-segments.txt, anything else a user
    // adds) have different names and are never touched.
    // ------------------------------------------------------------------
    public static class ShippedData
    {
        /// Resource names are "shipped/<folder>/<file>", set in the csproj.
        private const string Prefix = "shipped/";

        /// The text of a shipped file as embedded in the DLL (not the copy
        /// in the config folder, which a runner may edit); null when it is
        /// not there or cannot be read.
        public static string ReadEmbedded(string relative)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream(Prefix + relative.Replace('\\', '/')))
                {
                    if (s == null) return null;
                    using (StreamReader r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd();
                }
            }
            catch (Exception) { return null; }
        }

        /// Files the plugin once shipped and no longer does (the author,
        /// 2026-12-12: the shared spot files contributed by pull request
        /// went). Removed from the config folder when they hold nothing
        /// but comments - the shipped copy never had a spot; a runner who
        /// wrote lines into it keeps it (read by the legacy spot import).
        private static readonly string[] Retired = { "locations/community-spots.txt" };

        public static void Install(string configDirectory, IDataLog log)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            string[] names = asm.GetManifestResourceNames();
            int written = 0, current = 0;

            for (int i = 0; i < names.Length; i++)
            {
                if (!names[i].StartsWith(Prefix, StringComparison.Ordinal)) continue;

                string relative = names[i].Substring(Prefix.Length).Replace('/', Path.DirectorySeparatorChar);
                string target = Path.Combine(configDirectory, relative);

                try
                {
                    string content;
                    using (Stream s = asm.GetManifestResourceStream(names[i]))
                    using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                        content = r.ReadToEnd();

                    if (File.Exists(target) && File.ReadAllText(target, Encoding.UTF8) == content)
                    {
                        current++;
                        continue;
                    }

                    string dir = Path.GetDirectoryName(target);
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllText(target, content, new UTF8Encoding(false));
                    written++;
                }
                catch (Exception ex)
                {
                    log.LogWarning("Shipped data: could not write " + relative + ": " + ex.Message);
                }
            }

            int removed = RemoveRetired(configDirectory, log);
            log.LogInfo("Shipped data: " + written + " file(s) written, " + current + " already current" +
                        (removed > 0 ? ", " + removed + " retired file(s) removed." : "."));
        }

        /// Deletes each Retired file that holds only blank and comment
        /// lines; returns how many went.
        public static int RemoveRetired(string configDirectory, IDataLog log)
        {
            int removed = 0;
            for (int i = 0; i < Retired.Length; i++)
            {
                string target = Path.Combine(configDirectory, Retired[i].Replace('/', Path.DirectorySeparatorChar));
                try
                {
                    if (!File.Exists(target) || !OnlyComments(File.ReadAllLines(target))) continue;
                    File.Delete(target);
                    removed++;
                }
                catch (Exception ex)
                {
                    log.LogWarning("Shipped data: could not remove the retired " + Retired[i] + ": " + ex.Message);
                }
            }
            return removed;
        }

        public static bool OnlyComments(string[] lines)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string l = lines[i].Trim();
                if (l.Length > 0 && l[0] != '#') return false;
            }
            return true;
        }
    }
}
