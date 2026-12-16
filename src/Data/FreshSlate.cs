using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The fresh slate on upgrade (T-0756; author, 2026-12-13, I-0091:
    // "runners who upgrade should really just start on a fresh slate ...
    // I want them to experience the new interface", key binds included).
    //
    // Once, on the first launch of the version that brought the new timer
    // and HUD, an install that existed before gets the default look: every
    // HUD profile setting and the default layout (one new Default profile,
    // the old profiles kept in a folder beside it), the overlay's hotkeys
    // and the extra game bindings. Online choices, the runner's name and
    // id, runs, attempts and every other setting stay.
    //
    // A stamp in the config ([General] FreshSlate) says which reset an
    // install has had; a new install only writes it. A later look change
    // that wants another reset raises Current. Pure; linked into the tests.
    // ------------------------------------------------------------------
    public static class FreshSlate
    {
        /// The reset this version gives (0: none yet).
        public const int Current = 1;

        /// Where the old HUD profiles go, beside the hud folder.
        public const string KeptFolder = "hud-before-fresh-slate";

        /// The config sections reset whole (the HUD profile's settings go
        /// back through the profile itself): the hotkeys, the extra bindings.
        public static readonly string[] KeySections = { "Hotkeys", "Game controls" };

        public enum Step
        {
            /// Already had this reset.
            Nothing,
            /// A new install: nothing to reset, the stamp is written.
            StampOnly,
            /// An upgrade: reset, then the stamp.
            Reset,
        }

        /// What this launch does. `installExisted`: the config file was
        /// there before this launch wrote anything; `stamp`: its FreshSlate.
        public static Step Decide(bool installExisted, int stamp)
        {
            if (stamp >= Current) return Step.Nothing;
            return installExisted ? Step.Reset : Step.StampOnly;
        }

        /// Whether a config section is reset whole.
        public static bool ResetsSection(string section)
        {
            for (int i = 0; i < KeySections.Length; i++)
                if (string.Equals(KeySections[i], section, StringComparison.Ordinal)) return true;
            return false;
        }

        /// `wanted`, or wanted-2, wanted-3 ... the first that `taken` says is free.
        public static string FreeName(string wanted, Func<string, bool> taken)
        {
            if (taken == null || !taken(wanted)) return wanted;
            for (int n = 2; n < 1000; n++)
            {
                string s = wanted + "-" + n;
                if (!taken(s)) return s;
            }
            return wanted + "-" + DateTime.Now.Ticks;
        }
    }
}
