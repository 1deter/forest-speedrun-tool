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

        // The game's listener (IL, tasks/notes/T-2153-answers.md) behind the walk, 60 frames and 50 physics steps a second.
        private sealed class Game
        {
            public readonly BushWalk Walk = new BushWalk();
            public readonly List<RunSample> Samples = Run();
            public float Now, Fixed, T, Speed, Force = -1f;
            public float BushFrom = -1f;              // it comes only then
            private float _at = -5000f, _old = -5000f;
            private bool _listens, _body = true, _inside;

            public void Frame(float dt, float played)
            {
                // Unity's order: physics, Update, LateUpdate.
                Now += dt;
                while (Fixed + 0.02f <= Now)
                {
                    Fixed += 0.02f;
                    bool there = _body && Now >= BushFrom && System.Math.Abs(_at - 8f) < 1f;
                    if (there && !_inside) Force = Speed;
                    if (!there && _inside && _body) Force = -1f;
                    _inside = there;
                }
                T += played;
                Vector3 p = ReplayCamera.PositionAt(Samples, T);
                switch (Walk.Next(T, p, Now, Fixed))
                {
                    case BushWalk.Step.Leave: _listens = false; _at = -5000f; break;
                    case BushWalk.Step.Stand: _body = false; _listens = true; _at = p.x; break;
                    case BushWalk.Step.Enter: _body = true; _at = p.x; break;
                    default: _at = p.x; break;
                }
                if (Walk.Held) { Vector3 way; BushWalk.CameIn(Samples, T, out way, out Speed); }
                if (!_listens) return;
                if (dt <= 0f) { Speed = 0f; return; }
                float to = System.Math.Abs(_at - _old) / dt / 8f, k = 1f - (float)System.Math.Exp(-20f * dt);
                Speed += (to - Speed) * k * 0.75f * (to < Speed ? 0.125f : 0.25f);
                _old = _at;
            }

            public void Play(float seconds) { for (int i = 0; i < seconds * 60f; i++) Frame(1f / 60f, 1f / 60f); }
        }

        [Fact]
        public void InPlainPlayTheBushBendsAsInTheRun()
        {
            Game g = new Game();
            g.Play(5f);
            Assert.InRange(g.Force, 0.4f, 0.6f);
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
            for (int i = 0; i < phase; i++) g.Frame(1f / 60f, 1f / 60f);
            for (int i = 0; i < 90; i++) g.Frame(0f, 1f / 30f);
            Assert.Equal(-1f, g.Force);
            g.Play(1f);
            Assert.InRange(g.Force, 0.4f, 0.6f);
        }

        [Fact]
        public void ABushThatComesASecondAfterTheJumpBendsToo()
        {
            Game g = new Game();
            g.Play(1f);
            g.BushFrom = g.Now + 1.3f;
            g.Frame(1f / 60f, 6f);   // to where the run stands
            g.Play(2f);
            Assert.InRange(g.Force, 0.4f, 0.6f);
        }

        [Fact]
        public void AfterAPauseWithoutAStepItGoesOnAsItWas()
        {
            Game g = new Game();
            g.Play(1.6f);
            for (int i = 0; i < 30; i++) g.Frame(0f, 0f);
            g.Play(1f);
            Assert.InRange(g.Force, 0.4f, 0.6f);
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
