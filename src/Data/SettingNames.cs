using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // What the command line's `set` calls a setting (T-1441): its label in
    // small letters, Edit HUD's with their piece in front ("timer backdrop"),
    // and two that would read the same with their group's heading. Pure.
    // ------------------------------------------------------------------
    public static class SettingNames
    {
        /// Not a picked value's page, nor an edited spot's: their rows are about what is picked there.
        public static bool Offers(int page)
        {
            return page != SettingsPages.EditColumn && page != SettingsPages.EditValue
                && page != SettingsPages.PracticeEditLeft && page != SettingsPages.PracticeEditRight;
        }

        /// The feature whose tab the page is on (its rows' own feature is the registry's to test).
        public static Feature PageFeature(int page)
        {
            return page == SettingsPages.ViewsRunLines || page == SettingsPages.ViewsRunLinesB || page == SettingsPages.ViewsReplay ? Feature.Views : Feature.None;
        }

        public static string Of(int page, string label)
        {
            string piece = page == SettingsPages.EditTimer ? "timer " : page == SettingsPages.EditResults ? "finish screen " : page == SettingsPages.EditInputs ? "inputs " : "";
            return piece + label.ToLowerInvariant();
        }

        /// An overlay feature's tick is "feature timing": its bare name is a tab's or a page's.
        public static string Of(SettingGroup group, string label)
        {
            return ReferenceEquals(group, SettingGroups.Features) ? "feature " + label.ToLowerInvariant() : Of(group.Page, label);
        }

        /// names[i], or with its group's heading in front when another setting has the same.
        public static string Apart(IList<string> names, int i, string heading)
        {
            if (string.IsNullOrEmpty(heading)) return names[i];
            for (int k = 0; k < names.Count; k++)
                if (k != i && string.Equals(names[k], names[i], StringComparison.Ordinal)) return heading.ToLowerInvariant() + " " + names[i];
            return names[i];
        }
    }
}
