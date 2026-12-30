using System.Text;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // What moves and lights up in a run's open book (Data/BookMoves, T-2256).
    // ------------------------------------------------------------------
    public class BookMovesTests
    {
        private static BookPose Pose(float y)
        {
            BookPose p;
            p.P = new Vector3(0.1f, y, 0f);
            p.S = new Vector3(1f, 1f, 1f);
            p.R = Turn.None;
            return p;
        }

        private static string Text(params object[] each)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < each.Length; i += 2) BookMoves.AddPose(sb, 1500, (int)each[i], Pose((float)each[i + 1]));
            return sb.ToString();
        }

        private static MenuTrack ThroughTheFile(MenuTrack m)
        {
            Attempt a = new Attempt();
            a.AnchorLabel = "x";
            a.Duration = 60f;
            RunSample s;
            s.T = 0f; s.P = Vector3.zero; s.Speed = 0f;
            a.Samples.Add(s);
            a.Menus = m;
            return AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n')).Menus;
        }

        [Fact]
        public void ATabRisesEvenlyFromWhereItStood()
        {
            MenuTrack m = new MenuTrack();
            m.Set(5f, MenuTrack.Lies, Text(7, 1f, 9, 2f));
            m.Set(8f, MenuTrack.Lies, Text(7, 1f));     // at rest until here
            m.Set(8.1f, MenuTrack.Lies, Text(7, 1.5f));
            BookMoves b = new BookMoves(ThroughTheFile(m));
            Assert.Equal(1500, b.Objects);
            Assert.Equal(new[] { 7, 9 }, b.Movers);
            Assert.Equal(1f, b.PoseAt(0, 0f).P.y, 4);      // before its first value: as that one says
            Assert.Equal(1f, b.PoseAt(0, 7f).P.y, 4);
            Assert.Equal(1.25f, b.PoseAt(0, 8.05f).P.y, 3);
            Assert.Equal(1.5f, b.PoseAt(0, 20f).P.y, 4);
            Assert.Equal(1f, b.PoseAt(0, 6f).P.y, 4);      // a jump back
            Assert.Equal(2f, b.PoseAt(1, 20f).P.y, 4);
        }

        [Fact]
        public void ALongStayIsNoSlide()
        {
            MenuTrack m = new MenuTrack();
            m.Set(5f, MenuTrack.Lies, Text(7, 1f));
            m.Set(9f, MenuTrack.Lies, Text(7, 3f));
            Assert.Equal(1f, new BookMoves(m).PoseAt(0, 8.9f).P.y, 4);
        }

        [Fact]
        public void ATabIsDrawnWithTheMaterialItHad()
        {
            MenuTrack m = new MenuTrack();
            m.Set(5f, MenuTrack.Ink, BookMoves.InkText(1500, 7, "Tab_Fire"));
            m.Set(5.1f, MenuTrack.Ink, BookMoves.InkText(1500, 7, "Tab_Fire=lit"));
            BookMoves b = new BookMoves(ThroughTheFile(m));
            Assert.Equal(new[] { 7 }, b.Lit);
            Assert.Equal("Tab_Fire", b.InkAt(0, 0f));
            Assert.Equal("Tab_Fire=lit", b.InkAt(0, 6f));
            Assert.Equal(new[] { "Tab_Fire", "Tab_Fire=lit" }, b.Inks());
        }

        [Fact]
        public void ALinkHasTheColourTheGameGaveIt()
        {
            MenuTrack m = new MenuTrack();
            m.Set(5f, MenuTrack.Tint, BookMoves.TintText(1500, 7, new BookTint { R = 0.8f, G = 0.8f, B = 0.8f, A = 0.2f }));
            m.Set(6f, MenuTrack.Tint, BookMoves.TintText(1500, 7, new BookTint()));
            m.Set(7f, MenuTrack.Tint, "1500:9=1,2");   // broken
            BookMoves b = new BookMoves(ThroughTheFile(m));
            Assert.Equal(1500, b.Objects);
            Assert.Equal(new[] { 7 }, b.Tinted);
            Assert.False(b.TintAt(0, 4f).Any);
            Assert.True(b.TintAt(0, 5.5f).Same(new BookTint { R = 0.8f, G = 0.8f, B = 0.8f, A = 0.2f }));
            Assert.False(b.TintAt(0, 6f).Any);
        }

        [Fact]
        public void APlansOutlineHasAColourOfItsOwn()
        {
            BookTint both = new BookTint { R = 0.1f, G = 0.1f, B = 0.2f, A = 0.1f, LineR = 0.3f, LineG = 0.2f, LineB = 0.4f, LineA = 0.5f };
            BookTint line = new BookTint { LineA = 0.5f };
            MenuTrack m = new MenuTrack();
            m.Set(5f, MenuTrack.Tint, BookMoves.TintText(1500, 7, both));
            m.Set(6f, MenuTrack.Tint, BookMoves.TintText(1500, 7, line));
            m.Set(7f, MenuTrack.Tint, "1500:7=1,2,3,4,5");   // broken
            BookMoves b = new BookMoves(ThroughTheFile(m));
            Assert.True(b.TintAt(0, 5f).Same(both));
            Assert.True(b.TintAt(0, 9f).Same(line));
            Assert.False(b.TintAt(0, 9f).Fill);
        }

        [Fact]
        public void BrokenValuesAndAnotherBookAreTold()
        {
            MenuTrack m = new MenuTrack();
            m.Set(1f, MenuTrack.Lies, "x");
            m.Set(2f, MenuTrack.Lies, "10:3=1,2");
            m.Set(3f, MenuTrack.Ink, "10:=a");
            BookMoves b = new BookMoves(m);
            Assert.Empty(b.Movers);
            Assert.Empty(b.Lit);
            Assert.Equal(10, b.Objects);
            m.Set(4f, MenuTrack.Lies, "11:3=1,2");
            Assert.Equal(-1, new BookMoves(m).Objects);
            Assert.Equal(0, new BookMoves(new MenuTrack()).Objects);
        }

        [Fact]
        public void SmallScalesKeepTheirPlaces()
        {
            StringBuilder sb = new StringBuilder();
            BookPose p = Pose(0.00123456f);
            BookMoves.AddPose(sb, 5, 2, p);
            int n;
            BookPose r;
            Assert.True(BookMoves.ReadPose(sb.ToString().Substring(2), out n, out r));
            Assert.Equal(2, n);
            Assert.InRange(r.P.y, 0.0012345f, 0.0012347f);
        }
    }
}
