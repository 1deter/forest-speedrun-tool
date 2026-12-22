using System;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The key prompts a run's runner saw (Data/PromptTrack, T-1192).
    // ------------------------------------------------------------------
    public class PromptTrackTests
    {
        private static Attempt Run(PromptSet set)
        {
            Attempt a = new Attempt();
            a.AnchorLabel = "x";
            a.Duration = 60f;
            RunSample s;
            s.T = 0f; s.P = Vector3.zero; s.Speed = 0f;
            a.Samples.Add(s);
            a.Prompts = set;
            return a;
        }

        private static PromptTrack Take(PromptSet set, float t)
        {
            return set.Add(t, "Take", "TextIcon", PromptSet.FillShown, new Vector3(1f, 2f, 3f), 0.1f, 1.45f, float.PositiveInfinity, new Vector3(0f, 0.05f, 0f), 0.0012345f);
        }

        [Fact]
        public void TheLinesComeBackAndOlderReadersLoseNothing()
        {
            PromptSet set = new PromptSet();
            PromptTrack q = Take(set, 1f);
            set.Move(q, 1.5f, new Vector3(1.01f, 2f, 3f));   // a centimetre: not kept
            set.Move(q, 3f, new Vector3(2f, 2f, 3f));
            set.Hold(q, 1.2f, 1.6f, 0.8f);
            set.Hold(q, 2f, 2.5f, 0.97f);
            set.Gone(q, 4f);
            Take(set, 5f);

            string text = AttemptFormat.Write(Run(set));
            Attempt b = AttemptFormat.Parse(text.Split('\n'));

            Assert.Equal(2, b.Prompts.Prompts.Count);
            PromptTrack r = b.Prompts.Prompts[0];
            Assert.Equal("Take", r.Action);
            Assert.Equal("TextIcon", r.Icon);
            Assert.Equal(PromptSet.FillShown, r.Flags);
            Assert.Equal(0.1f, r.Drop, 3);
            Assert.Equal(1.45f, r.Near, 3);
            Assert.Equal(1000f, r.Far, 3);
            Assert.Equal(0.001235f, r.Size, 6);
            Assert.Equal(0.05f, r.Screen.y, 3);
            Assert.True(r.ShownAt(3.9f));
            Assert.False(r.ShownAt(4f));
            Assert.Equal(1f, r.At(1.4f).x, 3);
            Assert.Equal(2f, r.At(3.5f).x, 3);
            Assert.Equal(2, r.Holds.Count);
            Assert.Equal(float.MaxValue, b.Prompts.Prompts[1].Until);
            Assert.Equal(text, AttemptFormat.Write(b));
        }

        [Fact]
        public void TheBarFillsAtTheRecordedPaceAndIsEmptyBetweenHolds()
        {
            PromptSet set = new PromptSet();
            PromptTrack q = Take(set, 0f);
            set.Hold(q, 1f, 1.4f, 0.8f);
            set.Hold(q, 2f, 2.25f, 0.5f);
            set.Hold(q, 2f, 2.5f, 1f);   // the same hold goes on
            Assert.Equal(2, q.Holds.Count);
            Assert.Equal(0f, q.FillAt(0.9f));
            Assert.Equal(0.4f, q.FillAt(1.2f), 3);
            Assert.Equal(0f, q.FillAt(1.5f));   // let go
            Assert.Equal(0.5f, q.FillAt(2.25f), 3);
            Assert.Equal(0f, q.FillAt(2.6f));   // done
        }

        [Fact]
        public void OneThatStayedThenMovedDoesNotDrift()
        {
            PromptSet set = new PromptSet();
            PromptTrack q = Take(set, 0f);
            for (int i = 1; i <= 50; i++) set.Move(q, i * 0.1f, q.P);
            set.Move(q, 5.1f, q.P + new Vector3(0.5f, 0f, 0f));
            Assert.Equal(1f, q.At(4.9f).x, 3);
            Assert.Equal(1.5f, q.At(5.1f).x, 3);
        }

        [Fact]
        public void BrokenLinesAreSkipped()
        {
            PromptSet set = new PromptSet();
            foreach (string l in new[] { "q|0|x", "q|1|1|Take|I|0|1|2|3|0|1|2|1|0|0|0", "qe|0|3", "q|0|1|Take|I|0|1|2|3|0|1|2|1|0|0|0", "qf|0|2|1|1", "qf|0|2|3", "qp|0|2|1|2", "qe|5|3", "qe|0|0.5" })
                set.Parse(l.Split('|'));
            Assert.Single(set.Prompts);
            Assert.Empty(set.Prompts[0].Holds);
            Assert.Null(set.Prompts[0].Way);
            Assert.Equal(float.MaxValue, set.Prompts[0].Until);
        }

        [Fact]
        public void OneUpAtTheRunsEndIsFoundBehindLaterOnes()
        {
            PromptSet set = new PromptSet();
            PromptTrack a = Take(set, 1f);
            Take(set, 10f);                       // to the run's end
            PromptTrack c = Take(set, 12f);
            set.Gone(a, 2f);
            set.Gone(c, 13f);
            int[] on = new int[4];
            Assert.Equal(1, set.ShownAt(1.5f, on));
            Assert.Equal(2, set.ShownAt(12.5f, on));
            Assert.Equal(1, set.ShownAt(50f, on));
            Assert.Equal(1, on[0]);
            Assert.Equal(0, set.ShownAt(5f, on));
        }

        [Fact]
        public void FirstAfterFindsThePlaceInTime()
        {
            PromptSet set = new PromptSet();
            Take(set, 1f); Take(set, 2f); Take(set, 2f); Take(set, 4f);
            Assert.Equal(0, set.FirstAfter(0.5f));
            Assert.Equal(3, set.FirstAfter(2f));
            Assert.Equal(4, set.FirstAfter(9f));
        }
    }
}
