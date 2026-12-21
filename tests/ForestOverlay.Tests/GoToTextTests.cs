using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class GoToTextTests
    {
        [Theory]
        [InlineData("-312 41 1207", -312f, 41f, 1207f)]
        [InlineData("-312, 41, 1207", -312f, 41f, 1207f)]
        [InlineData("-312.5,41,1207.25", -312.5f, 41f, 1207.25f)]
        public void ReadsAPlace(string text, float x, float y, float z)
        {
            Vector3 v;
            Assert.True(GoToText.TryRead(text, out v));
            Assert.Equal(new Vector3(x, y, z), v);
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        [InlineData("1 2")]
        [InlineData("1 2 3 4")]
        [InlineData("1-2 3 4")]
        [InlineData("1 2 99999")]
        [InlineData("NaN 2 3")]
        [InlineData("Infinity 2 3")]
        public void RefusesWhatIsNoPlace(string text)
        {
            Vector3 v;
            Assert.False(GoToText.TryRead(text, out v));
            Assert.Equal(Vector3.zero, v);
        }

        [Theory]
        [InlineData("", false)]
        [InlineData("-", false)]
        [InlineData("-3", false)]
        [InlineData("-312 41", false)]
        [InlineData("-312 -.", false)]
        [InlineData("-312, 41, 1207", false)]
        [InlineData("- 3", true)]
        [InlineData("1-2", true)]
        [InlineData("1 2 3 4", true)]
        [InlineData("1.2.3", true)]
        [InlineData("1 99999", true)]
        public void IsRedOnlyWhenTypingOnCannotMendIt(string text, bool red)
        {
            Assert.Equal(red, GoToText.Broken(text));
        }

        [Theory]
        [InlineData("", "-312 41 1207", "-312 41 1207")]
        [InlineData("5 5 5", "(1, 2, 3)", "1, 2, 3")]
        [InlineData("", "1\r\n2\r\n3\r\n", "1 2 3")]
        [InlineData("", "x=1 y=2 z=3", "1 2 3")]
        [InlineData("", "\u22121 2 \u22123", "-1 2 -3")]
        [InlineData("", "Vector3(1, 2, 3)", "1, 2, 3")]
        [InlineData("", "x1=10 y1=20 z1=30", "10 20 30")]
        [InlineData("", "spot_3: 1 2 3", "1 2 3")]
        [InlineData("", "1m 2m 3m", "1 2 3")]
        [InlineData("", "x=1.5e-05 y=2 z=3", "1.5 -05 2 3")]
        [InlineData("7", "no place", "7")]
        [InlineData("12 ", "41", "12 41")]
        [InlineData("12", "41", "12 41")]
        [InlineData("-", "41", "-41")]
        [InlineData("12", "", "12")]
        [InlineData("12", null, "12")]
        [InlineData("", "1.5e-05 2 3", "0.00 2.00 3.00")]
        [InlineData("", "1e3 2 3", "1000.00 2.00 3.00")]
        [InlineData("", "-1234.123456789, 123.123456789, -1234.123456789", "-1234.12 123.12 -1234.12")]
        public void Pastes(string had, string clip, string text)
        {
            Assert.Equal(text, GoToText.Paste(had, clip));
        }

        [Fact]
        public void APasteTooLongLeavesTheText()
        {
            Assert.Equal("7", GoToText.Paste("7", new string('1', 60)));
        }
    }

    public class CaretEditPutTests
    {
        [Fact]
        public void PutReplacesTheTextAndEscStillGivesBack()
        {
            CaretEdit e = new CaretEdit();
            e.Put("x");
            Assert.Equal("", e.Text);   // nothing types
            e.Begin(1, "old", false);
            e.SelectAll();
            e.Put("1 2 3");
            Assert.Equal("1 2 3", e.Text);
            Assert.False(e.AllSelected);
            Assert.Equal("old", e.Cancel());
        }
    }
}
