using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // How captured sleepers lay (T-1254). The file must stay readable for a
    // version before it, which refuses a cannibal with more behind its /s.
    // ------------------------------------------------------------------
    public class SleepPoseTests
    {
        private const string Plain = "0:mutant_male/0/L@1,2,3/90/130/s";
        private const string Pose = "262.5/1/-123456789,0.25/0,0/77,1";

        [Fact]
        public void AnEntryCarriesItsPose()
        {
            EnemyRecord r;
            Assert.True(EnemyRecord.TryDecode(Plain + "/" + Pose, out r));
            Assert.True(r.Asleep);
            Assert.Equal(130, r.Health);
            Assert.Equal(262.5f, r.Pose.Yaw, 3);
            Assert.Equal(1, r.Pose.Draw);
            Assert.Equal(new[] { -123456789, 0, 77 }, r.Pose.Hash);
            Assert.Equal(new[] { 0.25f, 0f, 1f }, r.Pose.Time);
            Assert.Equal(Plain + "/" + Pose, r.Encode());

            Assert.True(EnemyRecord.TryDecode(Plain, out r));
            Assert.Null(r.Pose);
        }

        [Theory]
        [InlineData("x/0/1,0")]
        [InlineData("90/0")]
        [InlineData("90/0/1")]
        [InlineData("90/0/a,0")]
        public void ABadPoseCostsThePoseOnly(string pose)
        {
            EnemyRecord r;
            Assert.True(EnemyRecord.TryDecode(Plain + "/" + pose, out r));
            Assert.True(r.Asleep);
            Assert.Null(r.Pose);
        }

        [Fact]
        public void TheFileKeepsPosesOnALineOfTheirOwn()
        {
            SavestateFile s = new SavestateFile();
            s.Data = "AAAA";
            // A kind named /s stays whole.
            s.Enemies = new List<string> { "0:a/s/b@1,2,3/0/91", Plain + "/" + Pose, Plain };
            string text = s.Write();
            Assert.Contains("enemies = 0:a/s/b@1,2,3/0/91;" + Plain + ";" + Plain + "\n", text.Replace("\r", ""));
            Assert.Contains("sleepers = 1=" + Pose + "\n", text.Replace("\r", ""));
            string error;
            Assert.Equal(s.Enemies, SavestateFile.Parse(text, out error).Enemies);
            Assert.Null(error);

            s.Enemies = new List<string> { Plain };
            Assert.DoesNotContain("sleepers", s.Write());
        }

        [Fact]
        public void APoseForNobodyAsleepIsLeftOut()
        {
            List<string> e = new List<string> { "0:a@1,2,3/0/91", Plain };
            SleepPose.Together(e, "0=" + Pose + ";7=" + Pose + ";1=rubbish;nothing;-1=" + Pose);
            Assert.Equal(new[] { "0:a@1,2,3/0/91", Plain }, e);
            SleepPose.Together(null, "0=" + Pose);
        }

        [Theory]
        [InlineData(3.25f, true, 0.25f)]
        [InlineData(3.25f, false, 1f)]
        [InlineData(0.5f, false, 0.5f)]
        [InlineData(-1f, true, 0f)]
        [InlineData(float.NaN, false, 0f)]
        public void WhereAStateStartsAgain(float at, bool loops, float want)
        {
            Assert.Equal(want, SleepPose.TimeOf(at, loops), 4);
        }

        [Fact]
        public void ThePoseIsGivenOnceTheBodyIsOnAndAgainUntilItStood()
        {
            SleepPoseHold h = new SleepPoseHold();
            Assert.False(h.Step(false, false));
            Assert.True(h.Step(true, true));       // at once, also in the right state: its place in it may be another
            Assert.False(h.Step(true, true));
            Assert.True(h.Step(true, false));      // the game's reset threw it out
            for (int i = 0; i < SleepPoseHold.Enough; i++) { Assert.False(h.Done); Assert.False(h.Step(true, true)); }
            Assert.True(h.Done);
            Assert.True(h.Held);
            Assert.Equal(2, h.Times);
            Assert.False(h.Step(true, false));     // the game has it: it may wake
        }

        [Theory]
        [InlineData(true, 20f, 1.8f, true)]
        [InlineData(true, 20f, 3f, false)]       // never for good
        [InlineData(true, 20f, -1f, false)]      // the clock of another scene
        [InlineData(true, 400f, 1.8f, false)]    // so far off its body stays off
        [InlineData(false, 20f, 1.8f, false)]    // awake
        public void TheWorldRunsUntilTheyLie(bool asleep, float away, float since, bool want)
        {
            Assert.Equal(want, new SleepPoseHold().KeepsTheWorldRunning(asleep, away, since));
        }

        [Fact]
        public void OneThatLiesNoLongerKeepsTheWorldRunning()
        {
            SleepPoseHold h = new SleepPoseHold();
            h.Step(true, false);
            Assert.True(h.KeepsTheWorldRunning(true, 20f, 1f));
            for (int i = 0; i < SleepPoseHold.Enough; i++) h.Step(true, true);
            Assert.False(h.KeepsTheWorldRunning(true, 20f, 1f));
        }

        [Fact]
        public void ABodyThatNeverTakesItIsLeftAlone()
        {
            SleepPoseHold h = new SleepPoseHold();
            for (int i = 0; i < SleepPoseHold.Most; i++) Assert.True(h.Step(true, false));
            Assert.False(h.Step(true, false));
            Assert.True(h.Done);
            Assert.False(h.Held);
        }

        // T-2281, second mend: turned on after it lay.
        [Fact]
        public void ASleeperIsTurnedBackForAsLongAsSomethingTurnsIt()
        {
            SleepTurnHold h = new SleepTurnHold();
            for (float t = 0f; t < 3f; t += 0.1f) Assert.True(h.Step(t, 7f, true, false, false));
            Assert.False(h.Step(3.1f, 0f, true, false, false));
            Assert.False(h.Over);
            Assert.True(h.Step(3.5f, 2f, true, false, false));   // it went on
            Assert.False(h.Step(4.4f, 0f, true, false, false));
            Assert.False(h.Over);
            h.Step(4.6f, 0f, true, false, false);
            Assert.True(h.Over);
            Assert.False(h.Step(4.7f, 90f, true, false, false));
            Assert.Equal(3.5f, h.Last);
        }

        [Fact]
        public void OneThatNobodyTurnsIsLetGoAfterTheFirstMoment()
        {
            SleepTurnHold h = new SleepTurnHold();
            Assert.False(h.Step(1.1f, 0f, true, false, false));
            Assert.False(h.Over);
            h.Step(1.2f, 0f, true, false, false);
            Assert.True(h.Over);
        }

        [Fact]
        public void BeforeAWaitStandsItIsKeptThoughNothingTurnsIt()
        {
            SleepTurnHold h = new SleepTurnHold();
            h.Step(2.4f, 0f, true, true, false);
            Assert.False(h.Over);
            Assert.True(h.Step(2.4f, 5f, true, true, false));
        }

        [Fact]
        public void OneWokenEarlyIsWaitedForAndOneWokenLaterIsLetGo()
        {
            SleepTurnHold h = new SleepTurnHold();
            Assert.True(h.Step(0.1f, 90f, true, false, false));
            Assert.False(h.Step(0.4f, 90f, false, false, false));
            Assert.False(h.Over);
            Assert.True(h.Step(0.7f, 90f, true, false, false));
            Assert.False(h.Step(1.3f, 30f, false, false, false));
            Assert.True(h.Over);
        }

        [Fact]
        public void OneNotAsleepYetIsTurnedInTheFirstMomentOnly()
        {
            SleepTurnHold h = new SleepTurnHold();
            Assert.True(h.Step(0.1f, 90f, false, false, false));
            Assert.False(h.Step(1.3f, 90f, false, false, false));
            Assert.False(h.Over);
            Assert.True(h.Step(1.8f, 90f, true, false, false));   // the body of a world just loaded
            SleepTurnHold late = new SleepTurnHold();
            late.Step(SleepTurnHold.Late, 90f, false, false, false);
            Assert.True(late.Over);
        }

        [Fact]
        public void ADeadOneIsLetGoAndNoneIsHeldForever()
        {
            SleepTurnHold h = new SleepTurnHold();
            Assert.False(h.Step(0.2f, 90f, true, false, true));
            Assert.True(h.Over);
            SleepTurnHold l = new SleepTurnHold();
            Assert.False(l.Step(SleepTurnHold.Longest, 90f, true, false, false));
            Assert.True(l.Over);
        }
    }
}
