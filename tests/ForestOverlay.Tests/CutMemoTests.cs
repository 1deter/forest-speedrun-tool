using System;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // A split name too long for its column ends in "..." in the timer and the
    // finish panel (T-0779; mock T-0712-timer screens long / longr), cut only
    // when the name, the room or the font changes - never per frame.
    public class CutMemoTests
    {
        private int _calls;

        private float Width(string s)
        {
            _calls++;
            return s.Length * 10f;
        }

        [Fact]
        public void ASplitNameKeepsItsNumberAfterTheDots()
        {
            CutMemo one = new CutMemo(true), two = new CutMemo(true);
            one.Update("CHECKPOINT 1", 90f, 16, Width);
            two.Update("CHECKPOINT 2", 90f, 16, Width);
            Assert.Equal("CHEC... 1", one.Text);
            Assert.Equal("CHEC... 2", two.Text);
        }

        [Fact]
        public void TooNarrowForALetterTheNumberStillShows()
        {
            // 10 px a letter: "C... 2" is 60, "... 2" 50, "2" 10.
            Assert.Equal("... 2", TextCut.NumberedEllipsis("CHECKPOINT 2", 55f, Width));
            Assert.Equal("13", TextCut.NumberedEllipsis("CHECKPOINT 13", 25f, Width));
            Assert.Equal("C... 1", TextCut.NumberedEllipsis("CHECKPOINT 1", 60f, Width));
        }

        [Fact]
        public void AShortNameIsDrawnWhole()
        {
            CutMemo m = new CutMemo();
            Assert.True(m.Update("PLANE", 100f, 16, Width));
            Assert.Equal("PLANE", m.Text);
        }

        [Fact]
        public void ALongNameEndsInAnEllipsisInsideItsColumn()
        {
            CutMemo m = new CutMemo();
            string name = "CAVE 2 ROPE SKIP AND THE LONG WAY DOWN";
            m.Update(name, 120f, 16, Width);
            Assert.EndsWith("...", m.Text);
            Assert.True(m.Text.Length * 10f <= 120f, m.Text);
            Assert.StartsWith("CAVE 2", m.Text);
        }

        [Fact]
        public void NothingIsMeasuredAgainUntilSomethingChanges()
        {
            CutMemo m = new CutMemo();
            string name = "CAVE 2 ROPE SKIP AND THE LONG WAY DOWN";
            m.Update(name, 120f, 16, Width);
            int after = _calls;
            for (int i = 0; i < 100; i++) Assert.False(m.Update(name, 120f, 16, Width));
            // An equal string from elsewhere is the same name.
            Assert.False(m.Update(new string(name.ToCharArray()), 120f, 16, Width));
            Assert.Equal(after, _calls);
        }

        [Fact]
        public void ANewNameRoomOrFontCutsAgain()
        {
            CutMemo m = new CutMemo();
            string name = "CAVE 2 ROPE SKIP AND THE LONG WAY DOWN";
            m.Update(name, 120f, 16, Width);
            string narrow = m.Text;
            Assert.True(m.Update(name, 400f, 16, Width));         // a wider panel: the whole name
            Assert.Equal(name, m.Text);
            int calls = _calls;
            Assert.False(m.Update(name, 400f, 18, Width));        // a new font size measures again, same text
            Assert.True(_calls > calls);
            Assert.True(m.Update("KEYCARD", 400f, 18, Width));
            Assert.Equal("KEYCARD", m.Text);
            Assert.True(m.Update(name, 120f, 16, Width));
            Assert.Equal(narrow, m.Text);
        }

        [Fact]
        public void NoNameIsEmpty()
        {
            CutMemo m = new CutMemo();
            m.Update(null, 100f, 16, Width);
            Assert.Equal("", m.Text);
        }
    
        [Fact]
        public void ANameWithNoRoomForAnEllipsisFallsBackToItsWord()
        {
            // T-0781 (T-0773's accept): the Runs board's runner-name filter, OWN RUNS
            CutMemo m = new CutMemo();
            m.Update("SOMEONE", 20f, 10, Width, "OWN RUNS");
            Assert.Equal("OWN RUNS", m.Text);
            m.Update("SOMEONE", 50f, 10, Width, "OWN RUNS");
            Assert.Equal("SO...", m.Text);
            m.Update("SOMEONE", 100f, 10, Width, "OWN RUNS");
            Assert.Equal("SOMEONE", m.Text);
        }
    }
}
