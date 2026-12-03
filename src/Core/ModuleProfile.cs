namespace ForestOverlay.Core
{
    /// Which file a module belongs in (REVIEW.md step 8; decisions.md
    /// *Refactor and race build*): Core is the run file, Practice the optional
    /// practice file, Dev is in neither release file.
    public enum ModuleKind { Core, Practice, Dev }

    /// Which modules a session constructs (T-0471, `[General] Profile`):
    /// Practice builds every module (the default), Race only the Core kind -
    /// the run file as it will ship, so no practice or dev patch installs.
    public enum ModuleProfile { Practice, Race }

    /// Pure: no Unity, linked into the tests.
    public static class ModuleProfiles
    {
        /// Whether a module of this kind is constructed under this profile.
        public static bool Constructs(ModuleProfile profile, ModuleKind kind)
        {
            return profile != ModuleProfile.Race || kind == ModuleKind.Core;
        }

        /// The startup line: the profile, the modules built and skipped and
        /// the patched-method count (-1 = Harmony could not be asked).
        public static string StartupLine(ModuleProfile profile, int built, int skipped, int patched)
        {
            return "Profile: " + profile + ", " + built + " modules built, " + skipped + " skipped (" +
                   (profile == ModuleProfile.Race ? "Practice and Dev kinds" : "none") + "), " +
                   (patched < 0 ? "patched methods unknown" : patched + " patched methods") + ".";
        }
    }
}
