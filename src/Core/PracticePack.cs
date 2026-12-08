using System;
using System.IO;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // ForestOverlay.Practice.dll (T-0474; docs/decisions.md *Refactor and
    // race build*): the optional practice file beside the run file. Not a
    // BepInEx plugin of its own (BepInEx never loads a plugins-folder DLL
    // with no plugin type) - the run file loads it, in Awake before its
    // modules are built, and only when its version and build are this
    // file's (Data/PracticePackRules): the two are built together and the
    // practice file uses this one's types, so another one is never loaded.
    // ------------------------------------------------------------------
    public static class PracticePack
    {
        public static PackState State { get; private set; }
        /// The loaded practice file, null when none is: its code is ours
        /// (Game/RunIntegrity, Game/ExternalModWatch do not list it).
        public static Assembly Assembly { get; private set; }
        public static string FilePath { get; private set; }
        public static Version FileVersion { get; private set; }
        public static string Error { get; private set; }

        /// The overlay's config file was there before this launch (set first
        /// thing in Plugin.Awake): an install that ran before, which may be
        /// updating from a one-file version (Modules/UpdateModule fetches
        /// its practice file once).
        public static bool InstallExisted;

        /// The run report's `practicepack =` value.
        public static string ReportWords { get { return PracticePackRules.ReportWords(State); } }
        public static bool Loaded { get { return State == PackState.Loaded; } }

        /// Finds and loads the practice file beside `runFilePath`; its entry,
        /// or null when it is not installed, another version or build, left
        /// out by the Race profile or failed to load. Logs only a failure:
        /// Plugin logs LogLine once the modules are built.
        public static IModulePack Load(string runFilePath, bool raceProfile, ManualLogSource log)
        {
            Assembly = null;
            Error = null;
            FileVersion = null;
            try
            {
                FilePath = Path.Combine(Path.GetDirectoryName(runFilePath), PracticePackRules.FileName);
                bool there = File.Exists(FilePath);
                Version own = typeof(PracticePack).Assembly.GetName().Version;
                if (there)
                {
                    // Read without loading: a pack of another version never enters the domain.
                    try { FileVersion = AssemblyName.GetAssemblyName(FilePath).Version; }
                    catch (Exception ex) { Error = "its file is not readable (" + ex.Message + ")"; State = PackState.Failed; return null; }
                }
                State = PracticePackRules.Decide(there, FileVersion, own, raceProfile);
                if (State != PackState.Loaded) return null;

                Assembly asm = Assembly.LoadFile(FilePath);
                string packBuild = BuildOf(asm), ownBuild = BuildOf(typeof(PracticePack).Assembly);
                if (!PracticePackRules.SameBuild(packBuild, ownBuild))
                {
                    State = PackState.OtherBuild;
                    Error = "the practice file is " + packBuild + ", the run file " + ownBuild;
                    return null;
                }
                Type entry = asm.GetType(PracticePackRules.EntryType, false);
                IModulePack pack = entry != null ? Activator.CreateInstance(entry) as IModulePack : null;
                if (pack == null)
                {
                    State = PackState.Failed;
                    Error = "it has no " + PracticePackRules.EntryType;
                    return null;
                }
                Assembly = asm;
                return pack;
            }
            catch (Exception ex)
            {
                State = PackState.Failed;
                Error = ex.GetType().Name + ": " + ex.Message;
                if (log != null) log.LogWarning("Practice pack: " + ex);
                return null;
            }
        }

        /// The configuration an assembly was built in ("Release", "Dev"),
        /// from the attribute the SDK writes; "" when it has none.
        private static string BuildOf(Assembly asm)
        {
            object[] a = asm.GetCustomAttributes(typeof(AssemblyConfigurationAttribute), false);
            return a.Length > 0 ? ((AssemblyConfigurationAttribute)a[0]).Configuration : "";
        }

        public static string LogLine(int modules)
        {
            return PracticePackRules.LogLine(State, FileVersion, typeof(PracticePack).Assembly.GetName().Version, modules, Error);
        }

        /// Whether `asm` is the run file or the practice file it loaded.
        public static bool IsOurs(Assembly asm)
        {
            return asm != null && (asm == typeof(PracticePack).Assembly || (Assembly != null && asm == Assembly));
        }

        /// Whether `path` is the practice file this session loaded.
        public static bool IsPackFile(string path)
        {
            return Assembly != null && !string.IsNullOrEmpty(path) && !string.IsNullOrEmpty(FilePath)
                && string.Equals(Path.GetFullPath(path), Path.GetFullPath(FilePath), StringComparison.OrdinalIgnoreCase);
        }
    }
}
