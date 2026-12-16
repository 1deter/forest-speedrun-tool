using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ChangeLinesTests
    {
        [Fact]
        public void PreReleaseBulletsKeepTheirTagAndSortNewChangedFixed()
        {
            List<ChangeLine> l = ChangeLines.Parse(
                "- Fixed: A run ends right.\n- New: The 100% tab.\n- Changed: Deaths is a page.\n- New: Hold a key.");
            Assert.Equal(4, l.Count);
            Assert.Equal(ChangeLines.New, l[0].Tag); Assert.Equal("The 100% tab.", l[0].Text);
            Assert.Equal(ChangeLines.New, l[1].Tag); Assert.Equal("Hold a key.", l[1].Text);
            Assert.Equal(ChangeLines.Changed, l[2].Tag);
            Assert.Equal(ChangeLines.Fixed, l[3].Tag); Assert.Equal("A run ends right.", l[3].Text);
        }

        [Fact]
        public void StableHeadingsTagTheirBullets()
        {
            // PlainNotes has already taken the #s off; the raw form works too.
            List<ChangeLine> l = ChangeLines.Parse("Fixed\n- One fix.\n\n### New\n- A thing.\nChanged:\n- Moved.");
            Assert.Equal(3, l.Count);
            Assert.Equal(ChangeLines.New, l[0].Tag); Assert.Equal("A thing.", l[0].Text);
            Assert.Equal(ChangeLines.Changed, l[1].Tag);
            Assert.Equal(ChangeLines.Fixed, l[2].Tag); Assert.Equal("One fix.", l[2].Text);
        }

        [Fact]
        public void UntaggedLinesComeLastWithNoTag()
        {
            List<ChangeLine> l = ChangeLines.Parse("A plain sentence.\n- Fixed: x\n- Just a bullet: with a colon");
            Assert.Equal(3, l.Count);
            Assert.Equal(ChangeLines.Fixed, l[0].Tag);
            Assert.Null(l[1].Tag); Assert.Equal("A plain sentence.", l[1].Text);
            Assert.Null(l[2].Tag); Assert.Equal("Just a bullet: with a colon", l[2].Text);
        }

        [Fact]
        public void AWrappedBulletJoinsItsLine()
        {
            List<ChangeLine> l = ChangeLines.Parse("- New: first half\n  second half\n- Fixed: y");
            Assert.Equal(2, l.Count);
            Assert.Equal("first half second half", l[0].Text);
        }

        [Fact]
        public void NoNotesIsNoLines()
        {
            Assert.Empty(ChangeLines.Parse(null));
            Assert.Empty(ChangeLines.Parse("\n \n"));
        }

        [Fact]
        public void TheRealChangelogParses()
        {
            string notes = ReleaseJson.PlainNotes(
                "- Changed: The HUD is lean.\r\n- New: A run that is not valid says why.\r\n- Fixed: Boards show rows again.\r\n");
            List<ChangeLine> l = ChangeLines.Parse(notes);
            Assert.Equal(new[] { ChangeLines.New, ChangeLines.Changed, ChangeLines.Fixed }, new[] { l[0].Tag, l[1].Tag, l[2].Tag });
        }
    }
}
