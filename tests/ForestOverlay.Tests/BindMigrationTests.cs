using System;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0783 (checker): a config written before the new mode defaults still holds the old
    // ones; a bind still on its OLD default moves to the NEW one once, a custom bind stays.
    public class BindMigrationTests
    {
        // A few key names as ints, as HotkeyMap's KeyCode parse would give them.
        private static int Code(string name)
        {
            switch (name.ToLowerInvariant())
            {
                case "none": return 0;
                case "backspace": return 8;
                case "delete": return 127;
                case "r": return 114;
                case "leftarrow": return 276;
                case "rightarrow": return 275;
                case "rightshift": return 303;
                case "leftshift": return 304;
                case "mouse1": return 324;
                case "f9": return 290;
            }
            return -1;
        }

        private static readonly Func<string, int> C = Code;

        [Fact]
        public void A_bind_on_its_old_default_moves_to_the_new_one()
        {
            Assert.Equal("Mouse1", BindMigration.Apply("Backspace", BindMigration.OldDefault("zone.undo"), "Mouse1", C));
            Assert.Equal("Backspace", BindMigration.Apply("Delete", BindMigration.OldDefault("zone.remove"), "Backspace", C));
            Assert.Equal("LeftArrow", BindMigration.Apply("LeftShift + LeftArrow", BindMigration.OldDefault("replay.back5"), "LeftArrow", C));
        }

        [Fact]
        public void The_old_default_reads_the_same_in_any_case_or_shift_side()
        {
            Assert.Equal("Mouse1", BindMigration.Apply("backspace", "Backspace", "Mouse1", C));
            Assert.Equal("None", BindMigration.Apply("RightShift + R", "LeftShift + R", "None", C));
        }

        [Fact]
        public void A_custom_bind_stays()
        {
            Assert.Equal("F9", BindMigration.Apply("F9", "Backspace", "Mouse1", C));
            Assert.Equal("R", BindMigration.Apply("R", "LeftShift + R", "None", C));     // the held key is part of the bind
            Assert.Equal("not a key", BindMigration.Apply("not a key", "Backspace", "Mouse1", C));
        }

        [Fact]
        public void Only_the_changed_binds_have_an_old_default()
        {
            Assert.Equal("Backspace", BindMigration.OldDefault("zone.undo"));
            Assert.Equal("LeftArrow", BindMigration.OldDefault("replay.back"));
            Assert.Null(BindMigration.OldDefault("zone.place"));
            Assert.Null(BindMigration.OldDefault("replay.pause"));
            // T-0523: the turn binds are back on R / Shift + R, their old default: nothing moves.
            Assert.Null(BindMigration.OldDefault("zone.turnLeft"));
            Assert.Null(BindMigration.OldDefault("zone.turnRight"));
            Assert.Equal("R", BindMigration.Apply("R", BindMigration.OldDefault("zone.turnRight"), "R", C));
        }

        [Fact]
        public void Each_bind_moves_once()
        {
            string done = "";
            Assert.False(BindMigration.Done(done, "zone.undo"));
            done = BindMigration.MarkDone(done, "zone.undo");
            done = BindMigration.MarkDone(done, "replay.back");
            done = BindMigration.MarkDone(done, "zone.undo");
            Assert.Equal("zone.undo,replay.back", done);
            Assert.True(BindMigration.Done(done, "zone.undo"));
            Assert.True(BindMigration.Done(done, "replay.back"));
            Assert.False(BindMigration.Done(done, "replay.back5"));
            Assert.False(BindMigration.Done(done, "zone"));
        }
    }
}
