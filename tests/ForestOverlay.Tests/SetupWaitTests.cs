using System.Collections;
using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class SetupWaitTests
    {
        private float _time;
        private int _frame = 100;
        private readonly List<string> _did = new List<string>();

        // As the game's: in a cave a wait first, then the work, a frame, the end.
        private IEnumerator Setup(bool cave)
        {
            if (cave) yield return new object();
            _did.Add("sent away");
            yield return null;
            _did.Add("built");
        }

        private SetupWait Of(bool cave) { return new SetupWait(Setup(cave), delegate { return _time; }, delegate { return _frame; }); }

        private bool Frame(SetupWait w, float dt)
        {
            _frame++;
            _time += dt;
            return w.MoveNext();
        }

        [Fact]
        public void OnTheSurfaceItRunsAsItIs()
        {
            SetupWait w = Of(false);
            Assert.True(w.MoveNext());
            Assert.Equal(new[] { "sent away" }, _did);
            Assert.Equal(0, SetupWait.Drop(_frame));
            Assert.False(Frame(w, 0.02f));
            Assert.Equal(new[] { "sent away", "built" }, _did);
            Assert.True(w.Done);
        }

        [Fact]
        public void InACaveItStartsAfterThreeSeconds()
        {
            SetupWait w = Of(true);
            Assert.True(w.MoveNext());
            Assert.Null(w.Current);
            Assert.True(Frame(w, 2.9f));
            Assert.Empty(_did);
            Assert.True(Frame(w, 0.2f));
            Assert.Equal(new[] { "sent away" }, _did);
            Assert.Equal(0, SetupWait.Drop(_frame));   // begun: not to be stopped halfway
            Assert.False(Frame(w, 0f));
        }

        [Fact]
        public void DroppedInItsWait_ItNeverRuns()
        {
            SetupWait w = Of(true);
            w.MoveNext();
            Assert.Equal(1, SetupWait.Drop(_frame));
            Assert.False(Frame(w, 10f));
            Assert.True(w.Done);
            Assert.Empty(_did);
            Assert.False(Frame(w, 10f));
            Assert.Equal(0, SetupWait.Drop(_frame));
        }

        [Fact]
        public void Hurried_ItRunsInItsNextFrame_AlsoWithTimeStopped()
        {
            SetupWait w = Of(true);
            w.MoveNext();
            List<SetupWait> waits = new List<SetupWait>();
            SetupWait.Unfinished(_frame, waits);
            Assert.Equal(new[] { w }, waits);
            w.Hurry();
            Assert.True(Frame(w, 0f));
            Assert.Equal(new[] { "sent away" }, _did);
            Assert.False(w.Done);
            waits.Clear();
            SetupWait.Unfinished(_frame, waits);   // at it: a restore waits for its end
            Assert.Equal(new[] { w }, waits);
            Assert.False(Frame(w, 0f));
            Assert.True(w.Done);
            waits.Clear();
            SetupWait.Unfinished(_frame, waits);
            Assert.Empty(waits);
        }

        // The game's loop: it waits until no cannibal is left, also for ones that came after it began.
        private IEnumerator HeldOpen() { while (true) yield return null; }

        [Fact]
        public void HeldOpenByNewCannibals_NobodyWaitsForIt()
        {
            SetupWait w = new SetupWait(HeldOpen(), delegate { return _time; }, delegate { return _frame; });
            w.MoveNext();
            List<SetupWait> open = new List<SetupWait>();
            SetupWait.Unfinished(_frame, open);
            Assert.Equal(new[] { w }, open);   // the old ones are still going
            Assert.True(Frame(w, 1f));
            Assert.False(w.Through);
            Assert.True(Frame(w, 0.6f));
            Assert.True(w.Through);
            Assert.False(w.Done);
            open.Clear();
            SetupWait.Unfinished(_frame, open);
            Assert.Empty(open);
        }

        private IEnumerator CaveHeldOpen() { yield return new object(); while (true) yield return null; }

        [Fact]
        public void AfterItsCaveWait_ItIsWaitedForWhileItSendsThemAway()
        {
            SetupWait w = new SetupWait(CaveHeldOpen(), delegate { return _time; }, delegate { return _frame; });
            w.MoveNext();
            Assert.True(Frame(w, 3.1f));   // the wait is over: from here on they go
            Assert.False(w.Through);
            Assert.True(Frame(w, 1.6f));
            Assert.True(w.Through);
        }

        [Fact]
        public void OneWhoseSceneIsGoneIsNotWaitedFor()
        {
            SetupWait w = Of(true);
            w.MoveNext();
            _frame += 50;
            List<SetupWait> waits = new List<SetupWait>();
            SetupWait.Unfinished(_frame, waits);
            Assert.Empty(waits);
        }
    }
}
