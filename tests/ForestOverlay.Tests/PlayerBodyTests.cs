using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The body against the zones (T-1348): any touch triggers, for every
    // shape, and a plain position is still the old point.
    // ------------------------------------------------------------------
    public class PlayerBodyTests
    {
        private const float R = GhostBody.TouchRadius;
        private const float H = GhostBody.FeetBelow;

        private static PlayerBody Standing(float x, float y, float z)
        {
            return PlayerBody.Of(new Vector3(x, y, z), float.NaN);
        }

        private static Trigger Zone(string text)
        {
            Trigger t;
            Assert.True(TriggerParser.Parse(text, out t));
            return t;
        }

        private static bool In(string zone, PlayerBody body)
        {
            return TriggerEvaluator.IsSatisfied(Zone(zone), body, null, null);
        }

        [Fact]
        public void ABoxIsTouchedByTheBodysSideOnEveryFace()
        {
            const string box = "box 0 0 0 5 3 2";
            Assert.True(In(box, Standing(5f + R - 0.01f, 0f, 0f)));
            Assert.False(In(box, Standing(5f + R + 0.01f, 0f, 0f)));
            Assert.True(In(box, Standing(0f, 0f, -2f - R + 0.01f)));
            Assert.False(In(box, Standing(0f, 0f, -2f - R - 0.01f)));
            Assert.False(In(box, new Vector3(5.01f, 0f, 0f)));   // a point: the old rule
            Assert.True(In(box, new Vector3(4.99f, 0f, 0f)));
        }

        [Fact]
        public void ABoxsCornerIsRoundedNotSquare()
        {
            const string box = "box 0 0 0 5 3 2";
            float d = R * 0.8f;   // R * 1.13 away diagonally
            Assert.False(In(box, Standing(5f + d, 0f, 2f + d)));
            d = R * 0.7f;         // R * 0.99
            Assert.True(In(box, Standing(5f + d, 0f, 2f + d)));
        }

        [Fact]
        public void ATurnedBoxIsMeasuredInItsOwnFrame()
        {
            const string box = "box 0 0 0 1 3 10 90";   // its depth runs along +x
            Assert.True(In(box, Standing(10f + R - 0.02f, 0f, 0f)));
            Assert.False(In(box, Standing(10f + R + 0.02f, 0f, 0f)));
            Assert.False(In(box, Standing(0f, 0f, 1f + R + 0.02f)));
        }

        [Fact]
        public void FeetAndHeadTouch()
        {
            const string box = "box 0 0 0 5 1 5";
            Assert.True(In(box, Standing(0f, 1f + H - 0.01f, 0f)));    // the feet drop into its top
            Assert.False(In(box, Standing(0f, 1f + H + 0.01f, 0f)));
            Assert.True(In(box, Standing(0f, -1f - H + 0.01f, 0f)));   // the head reaches its underside
            Assert.False(In(box, Standing(0f, -1f - H - 0.01f, 0f)));
        }

        [Fact]
        public void CrouchedTheHeadIsLowerAndTheFeetStay()
        {
            PlayerBody b = PlayerBody.Of(new Vector3(0f, 0f, 0f), 0.65f);
            Assert.Equal(H, b.Below);
            const string over = "box 0 3 0 5 2 5";   // its underside at y 1
            Assert.True(In(over, Standing(0f, 0f, 0f)));
            Assert.False(In(over, b));
            // A capsule read mid-change or odd never makes him taller or smaller than he can be.
            Assert.Equal(H, PlayerBody.Of(Vector3.zero, 9f).Above);
            Assert.Equal(GhostBody.CrouchedTop, PlayerBody.Of(Vector3.zero, -3f).Above);
        }

        [Fact]
        public void ASphereIsTouchedByTheNearestPartOfTheBody()
        {
            const string ball = "zone 0 0 0 3";
            Assert.True(In(ball, Standing(3f + R - 0.01f, 0f, 0f)));
            Assert.False(In(ball, Standing(3f + R + 0.01f, 0f, 0f)));
            Assert.True(In(ball, Standing(3f + R - 0.01f, 2f, 0f)));   // the ball's middle is still beside him
            Assert.True(In(ball, Standing(0f, 3f + H - 0.01f, 0f)));   // the feet on its top
            Assert.False(In(ball, Standing(0f, 3f + H + 0.01f, 0f)));
        }

        [Fact]
        public void APolygonIsTouchedAtItsEdgeAndHoldsInside()
        {
            const string poly = "poly 0 3 0 0 10 0 10 10 0 10";
            Assert.True(In(poly, Standing(5f, 0f, 5f)));
            Assert.True(In(poly, Standing(5f, 0f, -R + 0.01f)));
            Assert.False(In(poly, Standing(5f, 0f, -R - 0.01f)));
            Assert.False(In(poly, Standing(10f + R * 0.8f, 0f, 10f + R * 0.8f)));
            Assert.False(In(poly, Standing(5f, 3f + H + 0.01f, 5f)));
            Assert.False(In(poly, new Vector3(5f, 0f, -0.01f)));       // a point: the old rule
        }

        [Fact]
        public void AZoneYouStartInFiresAsYourMiddleLeavesIt()
        {
            Trigger start = Zone("box 0 0 0 5 3 5");
            TriggerState s = new TriggerState();
            Assert.False(TriggerEvaluator.Crossed(start, ref s, Standing(0f, 0f, 0f), null, null, null));
            Assert.False(TriggerEvaluator.Crossed(start, ref s, Standing(4.9f, 0f, 0f), null, null, null));
            Assert.True(TriggerEvaluator.Crossed(start, ref s, Standing(5.01f, 0f, 0f), null, null, null));
        }

        [Fact]
        public void ASpawnBesideTheStartZoneStartsOnWalkingIn()
        {
            Trigger start = Zone("box 0 0 0 5 3 5");
            TriggerState s = new TriggerState();
            Assert.False(TriggerEvaluator.Crossed(start, ref s, Standing(5.3f, 0f, 0f), null, null, null));   // touching, outside
            Assert.False(TriggerEvaluator.Crossed(start, ref s, Standing(5.1f, 0f, 0f), null, null, null));
            Assert.True(TriggerEvaluator.Crossed(start, ref s, Standing(4.9f, 0f, 0f), null, null, null));

            // Walking away does not start it; the next touch does.
            s = new TriggerState();
            TriggerEvaluator.Crossed(start, ref s, Standing(5.3f, 0f, 0f), null, null, null);
            Assert.False(TriggerEvaluator.Crossed(start, ref s, Standing(8f, 0f, 0f), null, null, null));
            Assert.False(TriggerEvaluator.Crossed(start, ref s, Standing(8f, 0f, 0f), null, null, null));
            Assert.True(TriggerEvaluator.Crossed(start, ref s, Standing(5.5f, 0f, 0f), null, null, null));
        }

        [Fact]
        public void AStartZoneLowerThanHisMiddleStartsOnLeavingIt()
        {
            Trigger low = Zone("box 0 -2 0 5 1 5");       // its top 1 m under his middle
            Assert.True(TriggerEvaluator.StandsIn(low, Standing(0f, 0f, 0f)));
            Assert.False(TriggerEvaluator.StandsIn(low, Standing(5.3f, 0f, 0f)));
            TriggerState s = new TriggerState();
            Assert.False(TriggerEvaluator.Crossed(low, ref s, Standing(0f, 0f, 0f), null, null, null));
            Assert.False(TriggerEvaluator.Crossed(low, ref s, Standing(2f, 3f, 0f), null, null, null));   // a jump is not leaving
            Assert.True(TriggerEvaluator.Crossed(low, ref s, Standing(5.1f, 0f, 0f), null, null, null));

            // Beside it, then walking over it: starts.
            s = new TriggerState();
            Assert.False(TriggerEvaluator.Crossed(low, ref s, Standing(5.3f, 0f, 0f), null, null, null));
            Assert.True(TriggerEvaluator.Crossed(low, ref s, Standing(4.9f, 0f, 0f), null, null, null));
        }

        [Fact]
        public void ALowEndZoneBesideTheStartFinishesWhenHeIsOverIt()
        {
            SplitSequence q = new SplitSequence();
            q.Begin(new Trigger[0], Zone("box 11 -2 0 5 1 5"));
            Assert.Equal(SplitEvent.None, Step(q, 5.7f, 0f));
            Assert.Equal(SplitEvent.Finished, Step(q, 6.1f, 0f));
        }

        private static SplitEvent Step(SplitSequence q, float x, float y)
        {
            return q.Evaluate(Standing(x, y, 0f), null, null, null);
        }

        [Fact]
        public void AnEndZoneTouchedAtTheStartStillFinishes()
        {
            // The end 1 m past the start zone: leaving the one he touches the other.
            SplitSequence q = new SplitSequence();
            q.Begin(new Trigger[0], Zone("box 11 0 0 5 3 5"));
            Assert.Equal(SplitEvent.None, Step(q, 5.7f, 0f));
            Assert.Equal(SplitEvent.None, Step(q, 5.9f, 0f));
            Assert.Equal(SplitEvent.Finished, Step(q, 6.1f, 0f));

            // The end under his feet, a drop away.
            q.Begin(new Trigger[0], Zone("box 0 -4 0 5 2 5"));
            Assert.Equal(SplitEvent.None, Step(q, 0f, 0f));
            Assert.Equal(SplitEvent.Finished, Step(q, 0f, -2.1f));

            // Let go of and touched again: at the touch.
            q.Begin(new Trigger[0], Zone("box 11 0 0 5 3 5"));
            Step(q, 5.7f, 0f);
            Assert.Equal(SplitEvent.None, Step(q, 4f, 0f));
            Assert.Equal(SplitEvent.Finished, Step(q, 5.5f, 0f));
        }

        [Fact]
        public void ALoopsEndIsLeftFirstWhenTheStartWasWalkedInto()
        {
            Trigger zone = Zone("box 0 0 0 5 3 5");
            SplitSequence q = new SplitSequence();
            q.Begin(new Trigger[0], zone);
            q.PrimeZone(Standing(5.5f, 0f, 0f), zone, true);
            Assert.Equal(SplitEvent.None, Step(q, 5.5f, 0f));    // the clock has just started at the touch
            Assert.Equal(SplitEvent.None, Step(q, 4f, 0f));      // his middle goes in: no finish
            Assert.Equal(SplitEvent.None, Step(q, 9f, 0f));
            Assert.Equal(SplitEvent.Finished, Step(q, 5.5f, 0f));

            q.Begin(new[] { Zone("box 40 0 0 5 3 5") }, zone);
            q.PrimeZone(Standing(5.5f, 0f, 0f), zone, true);
            Step(q, 5.5f, 0f);
            Assert.Equal(SplitEvent.None, Step(q, 4f, 0f));      // nor an "end blocked"
        }

        [Fact]
        public void ALoopsEndSaysNothingRightAfterTheStart()
        {
            Trigger check = Zone("box 40 0 0 5 3 5");

            // Dropped into: the feet touch it, then his middle goes in.
            Trigger zone = Zone("box 0 0 0 5 3 5");
            SplitSequence q = new SplitSequence();
            q.Begin(new[] { check }, zone);
            q.PrimeZone(Standing(0f, 4.2f, 0f), zone, true);
            for (float y = 4.1f; y >= 0f; y -= 0.1f) Assert.Equal(SplitEvent.None, Step(q, 0f, y));
            // Left and come back to with the checkpoint missed: said.
            Assert.Equal(SplitEvent.None, Step(q, 9f, 0f));
            Assert.Equal(SplitEvent.EndBlocked, Step(q, 5.5f, 0f));

            // Walked into, its top under his middle: across it and out.
            Trigger low = Zone("box 0 -2 0 5 1 5");
            q.Begin(new[] { check }, low);
            q.PrimeZone(Standing(5.6f, 0f, 0f), low, true);
            for (float x = 5.5f; x >= -9f; x -= 0.1f) Assert.Equal(SplitEvent.None, Step(q, x, 0f));
            Assert.Equal(SplitEvent.EndBlocked, Step(q, -5.5f, 0f));
        }
    }
}
