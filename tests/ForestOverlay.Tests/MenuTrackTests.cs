using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The book and the inventory of a run (Data/MenuTrack, T-1193, T-1194).
    // ------------------------------------------------------------------
    public class MenuTrackTests
    {
        private static Attempt Run(MenuTrack set)
        {
            Attempt a = new Attempt();
            a.AnchorLabel = "x";
            a.Duration = 60f;
            RunSample s;
            s.T = 0f; s.P = Vector3.zero; s.Speed = 0f;
            a.Samples.Add(s);
            a.Menus = set;
            return a;
        }

        [Fact]
        public void TheCursorGoesWhereItWentInFewLines()
        {
            MenuTrack m = new MenuTrack();
            // Still, a straight sweep, still, gone; 60 readings a second.
            for (int i = 0; i <= 600; i++)
            {
                float t = 5f + i / 60f;
                float x = t < 7f ? -0.5f : t < 8f ? -0.5f + (t - 7f) : 0.5f;
                m.Point(t, x, 0.25f);
            }
            m.PointOff(15.1f);
            m.PointOff(15.2f);   // gone already
            Assert.InRange(m.Of(MenuTrack.Cursor).Count, 4, 8);

            MenuTrack b = AttemptFormat.Parse(AttemptFormat.Write(Run(m)).Split('\n')).Menus;
            float px, py;
            Assert.False(b.CursorAt(4.9f, out px, out py));
            for (int i = 0; i <= 600; i++)
            {
                float t = 5f + i / 60f;
                float x = t < 7f ? -0.5f : t < 8f ? -0.5f + (t - 7f) : 0.5f;
                Assert.True(b.CursorAt(t, out px, out py));
                Assert.InRange(px, x - 0.002f, x + 0.002f);
                Assert.InRange(py, 0.2499f, 0.2501f);
            }
            Assert.False(b.CursorAt(15.1f, out px, out py));
        }

        [Fact]
        public void ACursorStillThereAtTheRunsEndKeepsItsLastWay()
        {
            MenuTrack m = new MenuTrack();
            for (int i = 0; i <= 30; i++) m.Point(1f + i / 60f, i * 0.01f, 0f);
            m.End();
            float x, y;
            Assert.True(m.CursorAt(1.5f, out x, out y));
            Assert.InRange(x, 0.298f, 0.302f);
        }

        [Fact]
        public void ABrokenCursorLineIsNoCursor()
        {
            MenuTrack m = new MenuTrack();
            foreach (string l in new[] { "m|1|p|0.1", "m|2|p|a,b", "m|3|p|99,0" }) m.Parse(l.Split('|'));
            float x, y;
            for (int i = 1; i < 5; i++) Assert.False(m.CursorAt(i, out x, out y));
        }

        [Fact]
        public void TheLinesComeBackAndOlderReadersLoseNothing()
        {
            MenuTrack m = new MenuTrack();
            m.Set(1f, MenuTrack.View, "Inventory");
            m.Set(1.1f, MenuTrack.Hover, "37");
            m.Set(1.2f, MenuTrack.Hover, "37");   // no change
            m.Set(1.3f, MenuTrack.Hover, "m54");
            m.Set(1.4f, MenuTrack.Mat, "37:2,54:1");
            m.Set(1.4f, MenuTrack.Recipe, "1");
            m.Set(2f, MenuTrack.Hover, "");
            m.Set(2f, MenuTrack.View, "");
            m.Set(3f, MenuTrack.Words, "4=Trees | cut: 7");

            string text = AttemptFormat.Write(Run(m));
            MenuTrack b = AttemptFormat.Parse(text.Split('\n')).Menus;

            Assert.Equal(8, b.Count);
            Assert.Equal("", b.ValueAt(MenuTrack.View, 0.9f));
            Assert.Equal("Inventory", b.ValueAt(MenuTrack.View, 1.9f));
            Assert.Equal("", b.ValueAt(MenuTrack.View, 2f));
            Assert.Equal("37", b.ValueAt(MenuTrack.Hover, 1.25f));
            Assert.Equal("m54", b.ValueAt(MenuTrack.Hover, 1.9f));
            Assert.Equal("37:2,54:1", b.ValueAt(MenuTrack.Mat, 9f));
            Assert.Equal("4=Trees   cut: 7", b.ValueAt(MenuTrack.Words, 9f));
            Assert.Equal(text, AttemptFormat.Write(AttemptFormat.Parse(text.Split('\n'))));
        }

        [Fact]
        public void NothingIsKeptOfAThingThatWasNeverThere()
        {
            MenuTrack m = new MenuTrack();
            m.Set(1f, MenuTrack.Hover, "");
            m.Set(1f, 'z', "x");
            Assert.True(m.Empty);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4)]
        [InlineData(131)]
        public void TheBooksPartsComeBack(int count)
        {
            bool[] on = new bool[count];
            for (int i = 0; i < count; i++) on[i] = i % 3 == 0;
            bool[] back = new bool[count];
            Assert.True(MenuTrack.ReadBits(MenuTrack.Bits(on, count), back));
            Assert.Equal(on, back);
        }

        [Theory]
        [InlineData("")]
        [InlineData("5:11")]    // another book
        [InlineData("4:")]
        [InlineData("4:x")]
        [InlineData("4:11")]
        public void AnotherBooksPartsAreRefused(string value)
        {
            Assert.False(MenuTrack.ReadBits(value, new bool[4]));
        }

        [Fact]
        public void ThePlaceComesBack()
        {
            Vector3 p;
            Turn r;
            Assert.True(MenuTrack.ReadPlace(MenuTrack.PlaceText(new Vector3(0.1f, -0.25f, 0.4f), new Turn(0f, 0.6f, 0f, 0.8f)), out p, out r));
            Assert.Equal(-0.25f, p.y, 3);
            Assert.Equal(0.8f, r.W, 3);
            Assert.False(MenuTrack.ReadPlace("", out p, out r));
            Assert.False(MenuTrack.ReadPlace("1,2,3,4,5,6,NaN", out p, out r));
        }

        [Theory]
        [InlineData("Trees cut\n7\n")]
        [InlineData("a \\n is no break")]
        [InlineData("x=y")]
        [InlineData("")]
        public void ATextKeepsItsLinesThroughTheFile(string text)
        {
            MenuTrack m = new MenuTrack();
            m.Set(1f, MenuTrack.Words, MenuTrack.WordsText(12, text));
            MenuTrack b = AttemptFormat.Parse(AttemptFormat.Write(Run(m)).Split('\n')).Menus;
            int n;
            string back;
            Assert.True(MenuTrack.ReadWords(b.ValueAt(MenuTrack.Words, 2f), out n, out back));
            Assert.Equal(12, n);
            Assert.Equal(text, back);
        }

        [Fact]
        public void TheBookMovesEvenlyBetweenCloseKeysAndStaysAfterALongRest()
        {
            MenuTrack m = new MenuTrack();
            m.Set(1f, MenuTrack.Place, MenuTrack.PlaceText(new Vector3(0f, 0f, 0f), Turn.None));
            m.Set(1.2f, MenuTrack.Place, MenuTrack.PlaceText(new Vector3(0.2f, 0f, 0f), Turn.None));
            m.Set(5f, MenuTrack.Place, MenuTrack.PlaceText(new Vector3(0.6f, 0f, 0f), Turn.None));
            m.Set(6f, MenuTrack.Place, "");
            Vector3 p;
            Turn r;
            Assert.False(m.PlaceAt(0.5f, out p, out r));
            Assert.True(m.PlaceAt(1.1f, out p, out r));
            Assert.Equal(0.1f, p.x, 3);
            Assert.True(m.PlaceAt(4.9f, out p, out r));
            Assert.Equal(0.2f, p.x, 3);
            Assert.True(m.PlaceAt(5.95f, out p, out r));
            Assert.Equal(0.6f, p.x, 3);
            Assert.False(m.PlaceAt(6f, out p, out r));
        }

        private static AnimLayerState Clip(int hash, float time, int next, float nextTime, float p)
        {
            AnimLayerState s = new AnimLayerState();
            s.Hash = hash; s.Time = time; s.Next = next; s.NextTime = nextTime; s.P = p;
            return s;
        }

        [Fact]
        public void TheBookInTheHandComesBackThroughTheFile()
        {
            MenuTrack m = new MenuTrack();
            m.Set(1f, MenuTrack.HandPage, MenuTrack.PageName("Page 3 (Instance) (Instance)"));
            m.Set(1f, MenuTrack.Hand, MenuTrack.HandText(Clip(-1012480871, 0.1f, 0, 0f, 0f)));
            m.Set(1.05f, MenuTrack.Hand, MenuTrack.HandText(Clip(-1012480871, 0.2f, 0, 0f, 0f)));
            m.Set(1.1f, MenuTrack.Hand, MenuTrack.HandText(Clip(-1012480871, 0.3f, 77, 0.1f, 0.25f)));
            m.Set(1.15f, MenuTrack.Hand, MenuTrack.HandText(Clip(-1012480871, 0.4f, 77, 0.2f, 0.75f)));
            m.Set(1.2f, MenuTrack.Hand, MenuTrack.HandText(Clip(77, 0.3f, 0, 0f, 0f)));
            m.Set(2f, MenuTrack.Hand, "");
            MenuTrack b = AttemptFormat.Parse(AttemptFormat.Write(Run(m)).Split('\n')).Menus;
            Assert.Equal("Page 3", b.ValueAt(MenuTrack.HandPage, 1.5f));
            AnimLayerState s;
            Assert.False(b.HandAt(0.9f, out s));
            Assert.True(b.HandAt(1.025f, out s));
            Assert.Equal(-1012480871, s.Hash);
            Assert.Equal(0.15f, s.Time, 3);
            Assert.Equal(1f, s.Weight);
            Assert.True(b.HandAt(1.075f, out s));     // the next key fades: as it was
            Assert.Equal(0.2f, s.Time, 3);
            Assert.Equal(0, s.Next);
            Assert.True(b.HandAt(1.125f, out s));
            Assert.Equal(77, s.Next);
            Assert.Equal(0.15f, s.NextTime, 3);
            Assert.Equal(0.5f, s.P, 3);
            Assert.True(b.HandAt(1.9f, out s));       // a long way to the next: it stands
            Assert.Equal(77, s.Hash);
            Assert.Equal(0.3f, s.Time, 3);
            Assert.False(b.HandAt(2f, out s));
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        [InlineData("5")]
        [InlineData("x,1")]
        [InlineData("5,NaN")]
        [InlineData("5,1,6")]
        [InlineData("5,1,6,0.1,x")]
        public void ABrokenBookInTheHandIsNotDrawn(string value)
        {
            AnimLayerState s;
            Assert.False(MenuTrack.ReadHand(value, out s));
            Assert.Equal(0, s.Hash);
        }

        [Fact]
        public void TheBagOpenedOutOfTheBookShowsNoBook()
        {
            MenuTrack m = new MenuTrack();
            m.Set(1f, MenuTrack.View, "Book");
            Assert.Equal(-1, m.BookAt(1.1f));
            m.Set(1.5f, MenuTrack.Book, "4:1");
            m.Set(2f, MenuTrack.View, "Inventory");
            m.Set(4f, MenuTrack.View, "");
            m.Set(4f, MenuTrack.Book, "");
            Assert.Equal(0, m.BookAt(1.9f));
            Assert.Equal(-1, m.BookAt(2f));
            Assert.Equal(-1, m.BookAt(4f));
        }

        [Fact]
        public void BrokenLinesAreSkipped()
        {
            MenuTrack m = new MenuTrack();
            foreach (string l in new[] { "m|1|v", "m|x|v|Book", "m|2|v|Book", "m|1|v|Pause", "m|3|zz|1", "m|3|z|1" }) m.Parse(l.Split('|'));
            Assert.Equal(1, m.Count);
            Assert.Equal("Book", m.ValueAt(MenuTrack.View, 5f));
        }
    }
}
