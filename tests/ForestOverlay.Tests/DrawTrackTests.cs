using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The overlay's own rows on a run's options pages (Data/DrawTrack, T-2256).
    // ------------------------------------------------------------------
    public class DrawTrackTests
    {
        private static DrawMark Words(string text, float x)
        {
            DrawMark m = new DrawMark();
            m.What = DrawMark.Words;
            m.X = x; m.Y = 200.25f; m.W = 40f; m.H = 37f;
            m.Color = 0xffffffff;
            m.Size = 14; m.Anchor = 5; m.Bold = true;
            m.Text = text;
            return m;
        }

        private static DrawMark Box(float x)
        {
            DrawMark m = new DrawMark();
            m.What = DrawMark.Box;
            m.X = x; m.W = 2f; m.H = 11f;
            m.Color = 0xe3c300db;
            m.Text = "";
            return m;
        }

        private static DrawTrack ThroughTheFile(DrawTrack d)
        {
            Attempt a = new Attempt();
            a.AnchorLabel = "x";
            a.Duration = 60f;
            RunSample s;
            s.T = 0f; s.P = Vector3.zero; s.Speed = 0f;
            a.Samples.Add(s);
            a.Drawn = d;
            return AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n')).Drawn;
        }

        [Fact]
        public void ADraggedSliderIsWhatWasDrawnThen()
        {
            DrawTrack d = new DrawTrack();
            d.Set(4f, new List<DrawMark> { Box(-10f), Words("50", 120f) });
            d.Set(4.5f, new List<DrawMark> { Box(-10f), Words("50", 120f) });   // the same: nothing
            d.Set(5f, new List<DrawMark> { Box(12.5f), Words("63", 120f) });
            d.Set(6f, null);
            d.Set(7f, null);
            Assert.Equal(3, d.Frames.Count);
            DrawTrack r = ThroughTheFile(d);
            Assert.Null(r.At(3.9f));
            int[] of = r.At(4.9f);
            Assert.Equal(2, of.Length);
            Assert.Equal("50", r.Marks[of[1]].Text);
            of = r.At(5.5f);
            Assert.Equal(12.5f, r.Marks[of[0]].X);
            Assert.Equal(0xe3c300dbu, r.Marks[of[0]].Color);
            DrawMark w = r.Marks[of[1]], want = Words("63", 120f);
            Assert.True(w.Same(ref want));
            Assert.Null(r.At(6f));
        }

        [Fact]
        public void AMarkThatComesAgainIsKeptOnce()
        {
            DrawTrack d = new DrawTrack();
            for (int i = 0; i < 10; i++) d.Set(i, new List<DrawMark> { Box(i % 2) });
            Assert.Equal(2, d.Marks.Count);
            Assert.Equal(10, d.Frames.Count);
        }

        [Fact]
        public void ATextWithABarOrMarkupComesBack()
        {
            DrawTrack d = new DrawTrack();
            DrawMark m = Words("a|b <color=#e3c300>c</color>\\", 0f);
            m.Rich = true;
            d.Set(1f, new List<DrawMark> { m });
            DrawTrack r = ThroughTheFile(d);
            DrawMark back = r.Marks[r.At(1f)[0]];
            Assert.True(back.Same(ref m));
        }

        [Fact]
        public void ABrokenLineDoesNotShiftTheOthers()
        {
            DrawTrack d = new DrawTrack();
            d.Parse("uf|0|t|x|1|1|1|ffffffff|14|5|1|A".Split('|'));   // broken: keeps its number
            d.Parse("uf|1|f|1|2|3|4|ffffffff".Split('|'));
            d.Parse("ud|1.000|0,1".Split('|'));
            d.Parse("ud|0.500|1".Split('|'));     // out of order
            d.Parse("ud|2.000|7".Split('|'));     // a mark that is not there
            Assert.Equal(new[] { 0, 1 }, d.At(3f));
            Assert.Equal('\0', d.Marks[0].What);
            Assert.Equal(DrawMark.Box, d.Marks[1].What);
        }

        [Fact]
        public void AFullTrackShowsNothingRatherThanSomeOfIt()
        {
            DrawTrack d = new DrawTrack();
            for (int i = 0; i <= DrawTrack.MaxMarks; i++) d.Set(i, new List<DrawMark> { Box(i) });
            Assert.Null(d.At(DrawTrack.MaxMarks));
            Assert.NotNull(d.At(DrawTrack.MaxMarks - 1));
        }

        [Fact]
        public void AnUploadWithoutActorsLeavesThemOut()
        {
            Attempt plain = new Attempt { AnchorLabel = "x" }, drawn = new Attempt { AnchorLabel = "x", Drawn = new DrawTrack() };
            plain.Samples.Add(new RunSample());
            drawn.Samples.Add(new RunSample());
            drawn.Drawn.Set(1f, new List<DrawMark> { Words("50", 120f) });
            string file = AttemptFormat.Write(drawn);
            Assert.Contains("\nud|", file);
            Assert.Equal(AttemptFormat.Write(plain), ActorSet.StripActors(file));
            Assert.True(DrawTrack.IsLine("ud") && DrawTrack.IsLine("uf"));
            Assert.False(UiTrack.IsLine("ud") || UiTrack.IsLine("uf"));
        }
    }
}
