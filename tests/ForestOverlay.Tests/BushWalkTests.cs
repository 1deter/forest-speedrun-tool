using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // The replay's runner in the bushes (Data/BushWalk, T-2153).
    public class BushWalkTests
    {
        private static Vector3 X(float x) { return new Vector3(x, 0f, 0f); }

        // Runs to x = 8 at 4 m/s, then stands.
        private static List<RunSample> Run()
        {
            List<RunSample> s = new List<RunSample>();
            for (int i = 0; i <= 200; i++) s.Add(new RunSample { T = i * 0.05f, P = X(Mathf.Min(8f, i * 0.2f)) });
            return s;
        }

        private static BushWalk In(float t, Vector3 p)
        {
            BushWalk w = new BushWalk();
            w.Reset(0f);
            Assert.Equal(BushWalk.Step.Leave, w.Next(t, p, 0f, 0f));
            Assert.Equal(BushWalk.Step.Stand, w.Next(t, p, 0.02f, 0.02f));
            Assert.Equal(BushWalk.Step.Stand, w.Next(t, p, 0.3f, 0.3f));
            Assert.False(w.Held);
            Assert.Equal(BushWalk.Step.Enter, w.Next(t, p, 0.5f, 0.5f));
            Assert.True(w.Held);
            Assert.Equal(BushWalk.Step.Follow, w.Next(t, p, 0.52f, 0.52f));
            return w;
        }

        [Fact]
        public void AWalkIsFollowed()
        {
            BushWalk w = In(1f, X(4f));
            for (int i = 1; i < 50; i++) Assert.Equal(BushWalk.Step.Follow, w.Next(1f + i * 0.02f, X(4f + i * 0.1f), 0.52f + i * 0.02f, 0.52f + i * 0.02f));
        }

        [Theory]
        [InlineData(0.5f, 4f)]    // back
        [InlineData(5f, 4f)]      // far on in time
        [InlineData(1.02f, 9f)]   // far off
        public void AJumpLeavesFirstForAStepOfThePhysics(float t, float x)
        {
            BushWalk w = In(1f, X(4f));
            Assert.Equal(BushWalk.Step.Leave, w.Next(t, X(x), 0.54f, 0.54f));
            Assert.Equal(BushWalk.Step.Leave, w.Next(t, X(x), 0.55f, 0.54f));   // between two steps: it waits
            Assert.Equal(BushWalk.Step.Stand, w.Next(t, X(x), 0.57f, 0.56f));
            Assert.Equal(BushWalk.Step.Stand, w.Next(t, X(x), 0.9f, 0.9f));
            Assert.Equal(BushWalk.Step.Enter, w.Next(t, X(x), 1f, 1f));
        }

        [Fact]
        public void AJumpWhileItWaitsBeginsTheWaitAnew()
        {
            BushWalk w = In(1f, X(4f));
            w.Next(0.5f, X(2f), 1f, 1f);
            Assert.Equal(BushWalk.Step.Stand, w.Next(0.5f, X(2f), 1.02f, 1.02f));
            w.Next(3f, X(8f), 1.4f, 1.4f);
            Assert.Equal(BushWalk.Step.Stand, w.Next(3f, X(8f), 1.45f, 1.45f));
            Assert.Equal(BushWalk.Step.Stand, w.Next(3f, X(8f), 1.5f, 1.5f));
            Assert.Equal(BushWalk.Step.Enter, w.Next(3f, X(8f), 1.9f, 1.9f));
        }

        // The game's listener and bush (IL, tasks/notes/T-2153-answers.md) behind the walk: 60 frames and 50 physics steps a second, a bush of 1.5 m round x = 8.
        private sealed class Game
        {
            public readonly BushWalk Walk = new BushWalk();
            public readonly List<RunSample> Samples = Run();
            public float Now, Fixed, T, Speed, BushFrom = -1f;
            public int Entries;
            private const float Lasts = 5f;
            private float _acc, _at = -5000f, _old = -5000f, _came, _scale = 1f;
            private float _timer, _force, _ease, _bend;
            private bool _listens, _body = true, _inside, _touched, _left;
            private float _next = -1f;       // the strength of one who came while it still swayed
            public bool Told = true;          // the visitor ends the swaying (Game/BushVisitor.Settle)

            public float Angle { get { return _touched ? 10f * _force * _ease : 0f; } }

            private static float Lerp(float a, float b, float f) { return a + (b - a) * System.Math.Max(0f, System.Math.Min(1f, f)); }

            private void Bend(float speed)
            {
                _touched = true;
                _left = false;
                _force = speed;
                _timer = _ease = 0f;
                _bend = 1f;
            }

            // As the plugin: the replay's clock moves first, the game's time follows a frame later.
            public void Frame(bool plays, float stepped)
            {
                float dt = _scale / 60f;
                Now += dt;
                _acc += dt;
                while (_acc >= 0.02f)
                {
                    _acc -= 0.02f;
                    Fixed += 0.02f;
                    if (Walk.Lend(Speed)) Speed = _came;
                    bool there = _body && Now >= BushFrom && System.Math.Abs(_at - 8f) < 1.5f;
                    if (there && !_inside && _listens)
                    {
                        Entries++;
                        if (_touched && _left) _next = Speed;     // drawn only once the first is over (in game, I-1203)
                        else Bend(Speed);
                        Walk.Meet();
                    }
                    if (!there && _inside && _touched) { _left = true; _timer = 0f; }   // it stands up, swaying
                    _inside = there;
                    float own;
                    if (Walk.Return(out own)) Speed = own;
                }
                if (_touched)
                {
                    _bend = Lerp(_bend, 1f, _timer / Lasts);
                    _ease = _timer >= Lasts ? 1f : Lerp((float)System.Math.Sin(_timer * 10f / Lasts) / (_timer + 1.25f) * 8f, _bend, (float)System.Math.Sqrt(_timer / Lasts));
                    _timer += dt * (_left ? 1f : Speed);
                    if (_left) _ease = 0f;
                    if (_left && _timer >= Lasts)
                    {
                        _touched = _left = false;
                        if (_next >= 0f && _inside) { Bend(_next); _bend = _ease = 1f; _timer = Lasts; }
                        _next = -1f;
                    }
                }

                T += plays ? 1f / 60f : stepped;
                _scale = plays ? 1f : 0f;
                Vector3 p = ReplayCamera.PositionAt(Samples, T);
                Vector3 way;
                switch (Walk.Next(T, p, Now, Fixed))
                {
                    case BushWalk.Step.Keep: break;
                    case BushWalk.Step.Leave: _listens = false; _at = -5000f; break;
                    case BushWalk.Step.Stand: _body = false; _listens = true; _at = p.x; if (Told && _left) _timer = Lasts; break;
                    case BushWalk.Step.Enter: _body = true; _at = p.x; BushWalk.CameIn(Samples, T, out way, out Speed); break;
                    default: _at = p.x; break;
                }
                if (Walk.Held) BushWalk.CameIn(Samples, T, out way, out _came);

                if (!_listens) return;
                if (dt <= 0f) { Speed = 0f; return; }
                float to = System.Math.Abs(_at - _old) / dt / 8f, k = 1f - (float)System.Math.Exp(-20f * dt);
                Speed += (to - Speed) * k * 0.75f * (to < Speed ? 0.125f : 0.25f);
                _old = _at;
            }

            public void Play(float seconds) { for (int i = 0; i < seconds * 60f; i++) Frame(true, 0f); }

            public void Pause(float seconds, float step) { for (int i = 0; i < seconds * 60f; i++) Frame(false, step); }
        }

        private static float InPlainPlay()
        {
            Game g = new Game();
            g.Play(9f);
            Assert.Equal(1, g.Entries);
            Assert.True(g.Angle > 5f, "it lies: " + g.Angle);
            return g.Angle;
        }

        private static void LiesAsInPlainPlay(Game g)
        {
            float plain = InPlainPlay();
            Assert.InRange(g.Angle, plain * 0.75f, plain * 1.25f);
        }

        [Fact]
        public void APauseLeavesTheBushAsItLies()
        {
            Game g = new Game();
            g.Play(6f);
            float was = g.Angle;
            g.Pause(1f, 0f);
            Assert.InRange(g.Angle, was - 0.2f, was + 0.2f);
            g.Play(2.5f);
            Assert.InRange(g.Angle, was - 0.2f, was + 0.2f);
            Assert.Equal(1, g.Entries);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public void SteppedIntoTheBushWhilePausedItBendsOnceThatPlays(int phase)
        {
            Game g = new Game();
            g.Play(1f);
            for (int i = 0; i < phase; i++) g.Frame(true, 0f);
            g.Pause(1.5f, 1f / 30f);
            Assert.Equal(0, g.Entries);
            g.Play(5f);
            Assert.Equal(1, g.Entries);
            LiesAsInPlainPlay(g);
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(0.6f)]
        [InlineData(1.3f)]
        [InlineData(1.9f)]
        public void ABushThatComesAfterTheJumpBendsToo(float later)
        {
            Game g = new Game();
            g.Play(1f);
            g.BushFrom = g.Now + later;
            g.T = 5f;   // where the run stands
            g.Play(4.9f);
            Assert.Equal(1, g.Entries);
            LiesAsInPlainPlay(g);
        }

        // From where the runner stands in the bush to another moment there, or out of it and back in: I-1203.
        [Theory]
        [InlineData(5f, 5f)]
        [InlineData(0.2f, 5f)]
        public void AfterAJumpBackIntoTheBushItLiesWithinASecond(float first, float then)
        {
            Game g = new Game();
            g.Play(9f);
            g.T = first;
            g.Play(0.4f);
            g.T = then;
            g.Play(1f);
            Assert.True(g.Angle > 4f, "it lies: " + g.Angle);
            g.Play(3.8f);
            LiesAsInPlainPlay(g);
        }

        [Fact]
        public void UntoldItStandsUprightAndSnaps()
        {
            Game g = new Game { Told = false };
            g.Play(9f);
            g.T = 5f;
            g.Play(1f);
            Assert.Equal(0f, g.Angle);
            g.Play(4.5f);
            Assert.True(g.Angle > 4f, "it lies: " + g.Angle);
        }

        [Fact]
        public void PausedJustBeforeTheBushItBendsAsInPlainPlay()
        {
            Game g = new Game();
            g.Play(1.5f);
            g.Pause(1f, 0f);
            g.Play(7f);
            Assert.Equal(1, g.Entries);
            LiesAsInPlainPlay(g);
        }

        // Stands 2.5 m from the bush's middle, walks 0.6 s towards it, stands: the round script's walk (I-1565).
        // `leapt`: put there from far off 1.5 s before the walk, which the listener still feels.
        private static List<RunSample> ShortWalk(bool leapt, float acceleration, float top)
        {
            List<RunSample> s = new List<RunSample>();
            float x = 5.5f, v = 0f;
            for (int i = 0; i <= 1700; i++)
            {
                float t = i * 0.01f;
                v = t > 12f && t <= 12.6f ? System.Math.Min(top, v + acceleration * 0.01f) : System.Math.Max(0f, v - 0.3f);
                x += v * 0.01f;
                if (i % 5 == 0) s.Add(new RunSample { T = t, P = X(leapt && t < 10.5f ? -40f : x) });
            }
            return s;
        }

        [Theory]
        [InlineData(false, 12f, 2.5f)]
        [InlineData(false, 12f, 4f)]
        [InlineData(false, 40f, 2.5f)]
        [InlineData(true, 6f, 4f)]
        [InlineData(true, 12f, 2.5f)]
        [InlineData(true, 12f, 4f)]
        public void AfterAPausedJumpToOneWhoWalkedInShortlyItLiesAsInTheRun(bool leapt, float acceleration, float top)
        {
            LiesAsInTheRun(ShortWalk(leapt, acceleration, top));
        }

        // Only a metre, put there long before: the leap is not to be felt any more.
        [Theory]
        [InlineData(0.9f)]
        [InlineData(1.1f)]
        public void AMetreLongAfterALeapItLiesAsInTheRun(float far)
        {
            LiesAsInTheRun(PutAndWalked(far, 10f, X(-40f)), 1f);
        }

        private static void LiesAsInTheRun(List<RunSample> s, float least = 3f)
        {
            Game run = new Game(), jumped = new Game();
            run.Samples.Clear();
            run.Samples.AddRange(s);
            jumped.Samples.Clear();
            jumped.Samples.AddRange(s);
            float at = s[s.Count - 1].T - 0.9f;
            run.Play(at);
            jumped.Play(0.3f);
            jumped.T = at - 1.5f;
            jumped.Pause(0.5f, 0f);
            jumped.Play(1.5f);
            Assert.True(run.Angle > least, "it lies in the run: " + run.Angle);
            Assert.InRange(jumped.Angle, run.Angle * 0.75f, run.Angle * 1.3f);
        }

        // Walks `far` metres along x after it was put there from `side` `before` seconds earlier (0 = never), stands. It begins 2.2 m from the bush's middle, outside the bush.
        private static List<RunSample> PutAndWalked(float far, float before, Vector3 side)
        {
            List<RunSample> s = new List<RunSample>();
            for (int i = 0; i <= 400; i++)
            {
                float t = i * 0.05f;
                Vector3 p = X(8f - 2.2f + Mathf.Min(far, System.Math.Max(0f, t - 15f) * 2.5f));
                s.Add(new RunSample { T = t, P = before > 0f && t < 15f - before ? p + side : p });
            }
            return s;
        }

        [Theory]
        [InlineData(0.7f, 1.5f)]
        [InlineData(0.7f, 10f)]
        [InlineData(0.9f, 1.5f)]
        [InlineData(0.9f, 10f)]
        [InlineData(1.1f, 1.5f)]
        [InlineData(1.1f, 3f)]
        [InlineData(1.1f, 10f)]
        [InlineData(1.1f, 0f)]
        [InlineData(1.5f, 10f)]
        [InlineData(1.5f, 0f)]
        public void AWalkAfterALeapIsTheWayItCame(float far, float before)
        {
            foreach (Vector3 side in new[] { new Vector3(0f, 0f, 30f), new Vector3(-40f, 0f, 0f), new Vector3(0f, 0f, 1000f) })
            {
                Vector3 way;
                float speed;
                Assert.True(BushWalk.CameIn(PutAndWalked(far, before, side), 19f, out way, out speed));
                Assert.True(way.x > 0.99f, "way " + way.x + ", " + way.z);
                if (before == 0f || before == 10f) Assert.InRange(speed, 0.1f, 0.32f);   // at most as they walked: 2.5 of 8 m/s
                else if (before == 1.5f) Assert.True(speed > 0.4f, "the leap is still felt: " + speed);
                else if (side.magnitude < 100f) Assert.InRange(speed, 0.1f, 0.6f);
            }
        }

        // Runs up, stops 2.2 m from the bush's middle, waits, walks `far` in at 2.5 m/s, stands: no leap (round 2 of the review).
        private static List<RunSample> RanUpAndWalkedIn(float far, float upSpeed, float wait)
        {
            List<RunSample> s = new List<RunSample>();
            float stop = 5f + 10f / upSpeed;
            for (float t = 0f; t <= stop + wait + 5f; t += 0.05f)
            {
                float up = Mathf.Min(10f, System.Math.Max(0f, t - 5f) * upSpeed), into = Mathf.Min(far, System.Math.Max(0f, t - stop - wait) * 2.5f);
                s.Add(new RunSample { T = t, P = X(8f - 2.2f - 10f + up + into) });
            }
            return s;
        }

        [Theory]
        [InlineData(0.9f, 8f, 2f)]
        [InlineData(0.9f, 4f, 20f)]
        [InlineData(1.1f, 8f, 5f)]
        [InlineData(1.1f, 8f, 50f)]
        [InlineData(1.1f, 4f, 2f)]
        [InlineData(1.1f, 2.5f, 5f)]
        [InlineData(1.3f, 8f, 5f)]
        public void StoppedShortOfTheBushTheRunUpIsNotTheWay(float far, float upSpeed, float wait)
        {
            LiesAsInTheRun(RanUpAndWalkedIn(far, upSpeed, wait), 1f);
        }

        [Fact]
        public void AShuffleInsideTheBushIsNotTheWay()
        {
            List<RunSample> s = new List<RunSample>();
            for (int i = 0; i <= 300; i++)
            {
                float t = i * 0.05f;
                s.Add(new RunSample { T = t, P = X(Mathf.Min(8f, t * 4f)) + new Vector3(0f, 0f, Mathf.Min(0.4f, System.Math.Max(0f, t - 8f))) });
            }
            Vector3 way;
            float speed;
            Assert.True(BushWalk.CameIn(s, 14f, out way, out speed));
            Assert.True(way.x > 0.9f, "way " + way.x);
            Assert.True(speed > 0.35f, "as they ran in: " + speed);
        }

        [Fact]
        public void ALeapOverAGapInTheRecordingIsOne()
        {
            List<RunSample> s = PutAndWalked(0.9f, 10f, X(-40f));
            s.RemoveAll(one => one.T > 4.51f && one.T < 5.49f);
            LiesAsInTheRun(s, 1f);
        }

        [Fact]
        public void PutIntoTheBushTheLeapIsTheWay()
        {
            Vector3 way;
            float speed;
            Assert.True(BushWalk.CameIn(PutAndWalked(0f, 3f, new Vector3(0f, 0f, 30f)), 19f, out way, out speed));
            Assert.Equal(-1f, way.z, 3);
            Assert.Equal(BushWalk.MostSpeed, speed);
        }

        [Fact]
        public void AStepOfLessThanThatIsNoWalk()
        {
            List<RunSample> s = new List<RunSample> { new RunSample { T = 0f, P = X(1f) }, new RunSample { T = 1f, P = X(1.2f) }, new RunSample { T = 9f, P = X(1.2f) } };
            Vector3 way;
            float speed;
            Assert.False(BushWalk.CameIn(s, 9f, out way, out speed));
        }

        [Fact]
        public void OneWhoStandsCameInAsTheyRan()
        {
            Vector3 way;
            float speed;
            Assert.True(BushWalk.CameIn(Run(), 9f, out way, out speed));
            Assert.Equal(1f, way.x, 3);
            Assert.Equal(0.5f, speed, 2);   // 4 of 8 m/s
        }

        [Fact]
        public void OneWhoNeverMovedCameFromNowhere()
        {
            List<RunSample> s = new List<RunSample> { new RunSample { T = 0f, P = X(1f) }, new RunSample { T = 9f, P = X(1f) } };
            Vector3 way;
            float speed;
            Assert.False(BushWalk.CameIn(s, 9f, out way, out speed));
            Assert.Equal(0f, speed);
        }
    }
}
