using System;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Moving a bind off a default that changed (T-0783, the checker's
    // minor): every bind is a BepInEx config entry, so a config written
    // before a new default still holds the old one. A stored bind still
    // equal to its OLD default moves to the NEW default, once per bind (the
    // bind's id goes into a done list kept in the config, so a runner who
    // binds the old key again later keeps it); a bind the runner changed
    // stays. Pure, tested; Core/HotkeyMap applies it as each bind is added.
    // ------------------------------------------------------------------
    public static class BindMigration
    {
        /// The binds whose default changed, with the default they had before (config text).
        /// T-0783: the zone editor's right click undo, Backspace remove; the replay's arrows
        /// 5 s and Shift + the arrows 1 s. (T-0523 put the turn binds back on R / Shift + R,
        /// their old default, so they are not here: nothing to move.)
        private static readonly string[] Ids =
        {
            "zone.undo", "zone.remove",
            "replay.back", "replay.forward", "replay.back5", "replay.forward5",
        };
        private static readonly string[] Olds =
        {
            "Backspace", "Delete",
            "LeftArrow", "RightArrow", "LeftShift + LeftArrow", "LeftShift + RightArrow",
        };

        /// The default `id` had before, or null when it never changed.
        public static string OldDefault(string id)
        {
            for (int i = 0; i < Ids.Length; i++) if (string.Equals(Ids[i], id, StringComparison.Ordinal)) return Olds[i];
            return null;
        }

        /// True when `id` is in the done list ("zone.undo,replay.back").
        public static bool Done(string done, string id)
        {
            if (string.IsNullOrEmpty(done) || string.IsNullOrEmpty(id)) return false;
            string[] parts = done.Split(',');
            for (int i = 0; i < parts.Length; i++) if (string.Equals(parts[i].Trim(), id, StringComparison.Ordinal)) return true;
            return false;
        }

        /// The done list with `id` added.
        public static string MarkDone(string done, string id)
        {
            if (Done(done, id)) return done;
            return string.IsNullOrEmpty(done) ? id : done + "," + id;
        }

        /// The bind's text after the rule: `newDefault` when `stored` reads as the same keys as
        /// `oldDefault` (by `code`, as KeyChord.Parse: case and the held key's side do not
        /// matter), else `stored` unchanged. A stored text that is not a key stays (it already
        /// reads as the default).
        public static string Apply(string stored, string oldDefault, string newDefault, Func<string, int> code)
        {
            if (oldDefault == null || stored == null) return stored;
            int sh, sk, oh, ok;
            if (!KeyChord.Parse(stored, code, out sh, out sk)) return stored;
            if (!KeyChord.Parse(oldDefault, code, out oh, out ok)) return stored;
            return sh == oh && sk == ok ? newDefault : stored;
        }
    }
}
