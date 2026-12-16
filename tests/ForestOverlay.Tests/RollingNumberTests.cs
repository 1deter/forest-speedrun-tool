using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The rolling number and the pick-up notice (T-0752).
    public class RollingNumberTests
    {
        private static readonly RollCell[] Cells = new RollCell[RollingNumber.MaxDigits];

        [Fact]
        public void Reset_ShowsTheNumberStill()
        {
            var r = new RollingNumber();
            r.Reset(120);
            Assert.False(r.Rolling(0f));
            int n = r.Fill(5f, Cells);
            Assert.Equal(3, n);
            Assert.Equal(1, Cells[0].New); Assert.Equal(1, Cells[0].Old);
            Assert.False(Cells[2].Rolling);
        }

        [Fact]
        public void Step_RollsOnlyTheDigitThatChanged_ThenSettles()
        {
            var r = new RollingNumber();
            r.Reset(119);
            r.Set(120, 10f);
            Assert.True(r.Rolling(10.1f));
            int n = r.Fill(10.1f, Cells);
            Assert.Equal(3, n);
            Assert.False(Cells[0].Rolling);
            Assert.True(Cells[1].Rolling); Assert.Equal(1, Cells[1].Old); Assert.Equal(2, Cells[1].New);
            Assert.True(Cells[2].Rolling); Assert.Equal(9, Cells[2].Old); Assert.Equal(0, Cells[2].New);
            Assert.InRange(Cells[2].Offset, 0.01f, 0.99f);
            Assert.False(r.Rolling(10.36f));
            r.Fill(10.4f, Cells);
            Assert.False(Cells[2].Rolling);
            Assert.Equal(0, Cells[2].New);
        }

        [Fact]
        public void Ease_StartsAtZeroEndsAtOneAndSlowsDown()
        {
            Assert.Equal(0f, RollingNumber.Ease(0f));
            Assert.Equal(1f, RollingNumber.Ease(1f));
            Assert.True(RollingNumber.Ease(0.5f) > 0.5f);
            Assert.True(RollingNumber.Ease(0.9f) - RollingNumber.Ease(0.8f) < RollingNumber.Ease(0.2f) - RollingNumber.Ease(0.1f));
        }

        [Fact]
        public void NewLeadingDigit_ComesInFromNothing()
        {
            var r = new RollingNumber();
            r.Reset(99);
            r.Set(100, 0f);
            int n = r.Fill(0.1f, Cells);
            Assert.Equal(3, n);
            Assert.Equal(-1, Cells[0].Old); Assert.Equal(1, Cells[0].New);
            Assert.Equal(9, Cells[1].Old); Assert.Equal(0, Cells[1].New);
        }

        [Fact]
        public void SameValue_IsNoStep_AndNegativeStopsAtZero()
        {
            var r = new RollingNumber();
            r.Reset(5);
            r.Set(5, 1f);
            Assert.False(r.Rolling(1.1f));
            r.Set(-3, 2f);
            Assert.Equal(0, r.Value);
        }

        [Fact]
        public void DigitHelpers()
        {
            Assert.Equal(1, RollingNumber.Digits(0));
            Assert.Equal(3, RollingNumber.Digits(195));
            Assert.Equal(5, RollingNumber.DigitAt(195, 0));
            Assert.Equal(1, RollingNumber.DigitAt(195, 2));
        }
    }

    public class PickupNoticeTests
    {
        [Fact]
        public void One_ShowsNameAndPlusOne_AndRollsToTheTotal()
        {
            var n = new PickupNotice();
            Assert.False(n.Visible(0f));
            n.Add("Katana", 1, 120, 10f);
            Assert.True(n.Visible(10.1f));
            Assert.Equal("Katana", n.Name);
            Assert.Equal(1, n.Plus);
            Assert.True(n.Roll.Rolling(10.1f));
            Assert.Equal(120, n.Roll.Value);
        }

        [Fact]
        public void InARow_PlusCountsUp_NameChanges_AndItKeepsRolling()
        {
            var n = new PickupNotice();
            n.Add("Katana", 1, 120, 10f);
            n.Add("Machete", 1, 121, 11f);
            n.Add("Rope", 1, 122, 12f);
            Assert.Equal(3, n.Plus);
            Assert.Equal("Rope", n.Name);
            Assert.Equal(122, n.Roll.Value);
            Assert.True(n.Roll.Rolling(12.1f));
        }

        [Fact]
        public void FadesAboutThreeSecondsAfterTheLast_ThenTheNextStartsOver()
        {
            var n = new PickupNotice();
            n.Add("Katana", 1, 120, 10f);
            Assert.Equal(1f, n.Alpha(11f), 3);
            Assert.Equal(1f, n.Alpha(12.9f), 3);
            Assert.InRange(n.Alpha(13.2f), 0.01f, 0.99f);
            Assert.False(n.Visible(13.6f));
            Assert.Equal(0f, n.Alpha(14f));
            n.Add("Axe", 1, 121, 20f);
            Assert.Equal(1, n.Plus);
            Assert.Equal(121, n.Roll.Value);
        }

        [Fact]
        public void FadesIn_AndALateOneRestartsTheHold()
        {
            var n = new PickupNotice();
            n.Add("A", 1, 1, 0f);
            Assert.True(n.Alpha(0.05f) < 1f);
            n.Add("B", 1, 2, 2.9f);
            Assert.Equal(1f, n.Alpha(5f), 3);
            Assert.Equal(2, n.Plus);
        }
    }

    public class PickupCountTests
    {
        [Fact]
        public void FirstReadingIsABaseline_ThenARiseIsAFind()
        {
            var c = new PickupCount();
            Assert.Equal(0, c.Step(4, true, true));
            Assert.Equal(1, c.Step(5, true, true));
            Assert.Equal(0, c.Step(5, true, true));
        }

        [Fact]
        public void AFullLoad_ViewNotReadYet_ComesBackSilently()
        {
            // Run 41: 5 drawings, the view is not loaded during and after the load, then 5 again.
            var c = new PickupCount();
            c.Step(5, true, true);
            Assert.Equal(0, c.Step(0, false, true));
            Assert.Equal(0, c.Step(0, false, true));
            Assert.Equal(0, c.Step(5, true, true));
            Assert.Equal(1, c.Step(6, true, true));
        }

        [Fact]
        public void ARealZero_ARestart_ThenTheFirstPieceIsAFind()
        {
            // Checker, run 41 fix: 5 -> a restart reads a real 0 -> the first drawing shows.
            var c = new PickupCount();
            c.Step(5, true, true);
            Assert.Equal(0, c.Step(0, true, true));
            Assert.Equal(1, c.Step(1, true, true));
        }

        [Fact]
        public void NotReady_TakesTheCountWithoutAFind()
        {
            var c = new PickupCount();
            c.Step(1, true, true);
            Assert.Equal(0, c.Step(3, true, false));
            Assert.Equal(0, c.Step(3, true, true));
        }
    }

    public class PickupSourceTests
    {
        [Fact]
        public void FirstReadingIsSilent_ThenARiseIsReported()
        {
            var s = new PickupSource();
            bool allow = s.Begin(3, true);
            Assert.False(allow);
            Assert.False(s.Step(0, true, allow));   // all held at once: baseline
            allow = s.Begin(3, true);
            Assert.True(allow);
            Assert.False(s.Step(0, true, allow));
            Assert.True(s.Step(1, true, allow));
        }

        [Fact]
        public void ResetOrAReaderGoneMakesTheNextReadingABaseline()
        {
            var s = new PickupSource();
            s.Begin(2, true); s.Step(0, false, false); s.Step(1, false, false);
            s.Reset();
            bool allow = s.Begin(2, true);
            Assert.False(allow);
            Assert.False(s.Step(0, true, allow));
            Assert.False(s.Begin(0, true));   // the reader is gone (a load)
            allow = s.Begin(2, true);
            Assert.False(allow);
        }

        [Fact]
        public void NotReady_StaysBaseline()
        {
            var s = new PickupSource();
            s.Begin(1, false);
            bool allow = s.Begin(1, false);
            Assert.False(allow);
            Assert.False(s.Step(0, true, allow));
            allow = s.Begin(1, true);
            Assert.False(s.Step(0, true, allow));   // already latched while not ready
        }
    }

    public class PickupGateTests
    {
        [Fact]
        public void NotReady_UntilSettledInTheWorld()
        {
            var g = new PickupGate();
            g.Observe(false, 0f);
            Assert.False(g.Ready(1f, -1f));
            g.Observe(true, 10f);
            Assert.False(g.Ready(12f, -1f));
            Assert.True(g.Ready(10f + PickupGate.Settle + 0.1f, -1f));
        }

        [Fact]
        public void ALoad_StartsTheWaitAgain()
        {
            var g = new PickupGate();
            g.Observe(true, 0f);
            Assert.True(g.Ready(20f, -1f));
            g.Observe(false, 21f);
            g.Observe(true, 22f);
            Assert.False(g.Ready(23f, -1f));
            Assert.True(g.Ready(28f, -1f));
        }

        [Fact]
        public void ARestore_SilencesItForAWhile()
        {
            var g = new PickupGate();
            g.Observe(true, 0f);
            Assert.False(g.Ready(21f, 20f));
            Assert.True(g.Ready(26f, 20f));
        }
    }
}
