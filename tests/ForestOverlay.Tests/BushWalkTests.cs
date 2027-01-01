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
            Assert.Equal(BushWalk.Step.Follow, w.Next(t + 0.001f, p, 0.52f, 0.52f));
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

        // The game's listener and bush (IL, tasks/notes/T-2153-answers.md) behind the walk: 60 frames and 60 physics steps a second, a bush of 1.5 m round x = 8.
        private sealed class Game
        {
            public readonly BushWalk Walk = new BushWalk();
            public readonly List<RunSample> Samples = Run();
            public float Now, Fixed, T, Speed, BushFrom = -1f;
            public int Entries;
            public float Reach = 1.5f;        // of the bush and the visitor
            public float Fps = 60f;
            public bool Smooth;               // as the visitor went before T-2859
            public float Said { get { return Speed; } }
            public bool Uneven;               // every frame up to a tenth longer or shorter
            public int Phase;
            public float Pace = 1f;           // the replay's: the game's time goes by it too (WorldPace)
            public bool Player;               // the run itself: the player with their own listener, no visitor
            private const float Lasts = 5f;
            private float _acc, _at = -5000f, _old = -5000f, _scale = 1f;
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
            public void Frame(bool plays, float stepped, bool runs = false)
            {
                float real = (Uneven ? 1f + 0.1f * (float)System.Math.Sin(Phase++ * 2.4f) : 1f) / Fps, dt = _scale * real;
                Now += dt;
                _acc += dt;
                while (_acc >= 1f / 60f)
                {
                    _acc -= 1f / 60f;
                    Fixed += 1f / 60f;
                    Vector3 way;
                    float came, swayed = -1f, over;
                    if (!Player && Walk.Lend(Speed) && BushWalk.CameIn(Samples, BushWalk.Stepped(T, Pace), X(8f), Reach, out way, out came, out over, 0f, Fps)) { Speed = came; swayed = over; }
                    bool there = _body && Now >= BushFrom && System.Math.Abs(_at - 8f) < Reach, meets = there && !_inside && _listens;
                    if (meets)
                    {
                        Entries++;
                        if (_touched && _left) _next = Speed;     // drawn only once the first is over (in game, I-1203)
                        else Bend(Speed);
                    }
                    if (!there && _inside && _touched) { _left = true; _timer = 0f; }   // it stands up, swaying
                    _inside = there;
                    float own;
                    if (!Player && Walk.Return(out own)) Speed = own;
                    if (meets && swayed >= 0f && !_left) _timer = swayed;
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

                T += plays ? real * Pace : stepped;
                _scale = plays ? Pace : runs ? 1f : 0f;
                // Both by steps: the player's body has nothing between two steps of the physics, and the visitor goes as it did.
                Vector3 p = ReplayCamera.PositionAt(Samples, Smooth ? T : BushWalk.Stepped(T, Pace));
                // Their own listener was at work long before the run: no leap from far away in it.
                if (Player) { if (!_listens) _old = p.x; _listens = true; _at = p.x; }
                else switch (Walk.Next(T, ReplayCamera.PositionAt(Samples, T), Now, Fixed))
                {
                    case BushWalk.Step.Keep: break;
                    case BushWalk.Step.Leave: _listens = false; _at = -5000f; break;
                    case BushWalk.Step.Stand: _body = false; _listens = true; _at = p.x; if (Told && _left) _timer = Lasts; break;
                    case BushWalk.Step.Halt: _at = p.x; Speed = 0f; break;
                    case BushWalk.Step.GoOn: _at = p.x; Speed = BushWalk.Listened(Samples, BushWalk.Stepped(T, Pace), Fps); break;
                    case BushWalk.Step.Enter: _body = true; _at = p.x; Speed = BushWalk.Listened(Samples, BushWalk.Stepped(T, Pace), Fps); break;
                    default: _at = p.x; break;
                }

                if (!_listens) return;
                if (dt <= 0f) { Speed = 0f; return; }
                float to = System.Math.Abs(_at - _old) / dt / 8f, k = 1f - (float)System.Math.Exp(-20f * dt);
                Speed += (to - Speed) * k * 0.75f * (to < Speed ? 0.125f : 0.25f);
                _old = _at;
            }

            public void Play(float seconds) { for (int i = 0; i < seconds * Fps / Pace; i++) Frame(true, 0f); }

            /// Paused, and the game's time runs on: after a jump of over 30 m.
            public void Settle(float seconds) { for (int i = 0; i < seconds * Fps; i++) Frame(false, 0f, true); }

            public void Pause(float seconds, float step) { for (int i = 0; i < seconds * Fps; i++) Frame(false, step); }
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

        // I-1709: a jump of a few metres in a paused replay gave the game no time, and the bush stood upright until it played.
        [Theory]
        [InlineData(60f, 0.3f)]
        [InlineData(15f, 0.3f)]
        public void AShortPausedJumpAsksForAMomentAndThenItLies(float fps, float from)
        {
            Game g = new Game { Fps = fps };
            g.Play(from);
            g.Pause(0.5f, 0f);
            Assert.False(g.Walk.Waits);
            g.T = 9f;
            g.Pause(1f, 0f);
            Assert.True(g.Walk.Waits);
            g.Settle(BushWalk.MoveIn);
            g.Pause(1f, 0f);
            Assert.False(g.Walk.Waits);
            LiesAsInPlainPlay(g);
        }

        [Fact]
        public void AnotherTimeInOnePlaceAsksForNothing()
        {
            Game g = new Game();
            g.Play(5f);
            g.Pause(0.5f, 0f);
            g.T = 9f;
            g.Pause(1f, 0f);
            Assert.False(g.Walk.Waits);
            LiesAsInPlainPlay(g);
        }

        [Fact]
        public void AStepOrAPauseAsksForNothing()
        {
            Game g = new Game();
            g.Play(1.5f);
            g.Pause(1f, 0f);
            Assert.False(g.Walk.Waits);
            g.T += 0.1f;
            g.Pause(1f, 0f);
            Assert.False(g.Walk.Waits);
        }

        // Where the run was, second by second: stands at `x`, or goes on from the last at that speed.
        private sealed class Path
        {
            public readonly List<RunSample> S = new List<RunSample>();
            private float _t, _x;

            public Path(float x) { _x = x; }

            private void Add() { S.Add(new RunSample { T = _t, P = X(_x) }); _t += 0.05f; }

            public Path Wait(float seconds) { for (int i = 0; i < seconds * 20f; i++) Add(); return this; }

            public Path Walk(float metres, float speed)
            {
                for (float to = _x + metres; _x < to - 0.001f;) { _x = Mathf.Min(to, _x + speed * 0.05f); Add(); }
                return this;
            }

            public Path Leap(float x) { _x = x; return this; }
        }

        // How the bush lies in the run at `at`: the least and the most, with 12 % for our steps against the game's frames. Uneven
        // frames have no step of the physics, one or two by chance, so the same walk is run in several phases of them; what is worked
        // out takes them for even, and may say up to a fifth less than the least at 60 and below.
        private static void Runs(List<RunSample> s, float reach, float fps, bool uneven, float at, out float least, out float most)
        {
            least = float.MaxValue;
            most = 0f;
            for (int i = 0; i < (uneven ? 12 : 1); i++)
            {
                Game run = new Game { Reach = reach, Player = true, Fps = fps, Uneven = uneven, Phase = i * 7 };
                run.Samples.Clear();
                run.Samples.AddRange(s);
                run.Play(at);
                least = System.Math.Min(least, run.Angle);
                most = System.Math.Max(most, run.Angle);
            }
            least -= System.Math.Max(0.6f, least * (uneven && fps <= 60f ? 0.2f : 0.12f));
            most += System.Math.Max(0.6f, most * 0.12f);
        }

        // The replay jumped while paused to 1.5 s before the end and played, against the run played through.
        private static void LiesAsInTheRun(List<RunSample> s, float reach, float fps = 60f, bool uneven = false, float pace = 1f)
        {
            Game jumped = new Game { Reach = reach, Fps = fps, Uneven = uneven, Pace = pace };
            jumped.Samples.Clear();
            jumped.Samples.AddRange(s);
            float at = s[s.Count - 1].T - 0.5f;
            float least, most;
            Runs(s, reach, fps, uneven, at, out least, out most);
            jumped.Play(0.3f);
            jumped.T = at - 1.5f;
            jumped.Pause(0.5f, 0f);
            jumped.Play(1.5f);
            Assert.Equal(1, jumped.Entries);
            Assert.InRange(jumped.Angle, least, most);
        }

        // Every way in the reviews of T-2600 asked for, into bushes of three sizes: the bush's middle is at 8.
        [Theory]
        [InlineData(1.2f, 60f, false)]
        [InlineData(1.5f, 60f, false)]
        [InlineData(2.1f, 60f, false)]
        [InlineData(1.5f, 40f, true)]
        [InlineData(1.5f, 100f, true)]
        [InlineData(1.5f, 144f, false)]
        public void AfterAPausedJumpItLiesAsInTheRun(float reach, float fps, bool uneven)
        {
            foreach (float walk in new[] { 2.5f, 4f, 8f })
            {
                foreach (float into in new[] { 0.3f, 0.7f, 0.9f, 1.1f, 1.8f })
                {
                    float edge = 8f - reach;
                    LiesAsInTheRun(new Path(edge - 5f).Wait(5f).Walk(5f + into, walk).Wait(5f).S, reach, fps, uneven);                                // straight in
                    foreach (float wait in new[] { 0.4f, 5f, 30f })
                    {
                        LiesAsInTheRun(new Path(edge - 5f).Wait(5f).Walk(4.9f, walk).Wait(wait).Walk(0.1f + into, 2.5f).Wait(5f).S, reach, fps, uneven);    // stops short, steps in
                        LiesAsInTheRun(new Path(edge - 5f).Wait(5f).Walk(5.6f, walk).Wait(wait).Walk(into, 2.5f).Wait(5f).S, reach, fps, uneven);           // stops inside, walks on
                    }
                }
            }
        }

        [Theory]
        [InlineData(3f)]
        [InlineData(10f)]
        public void PutThereSomeTimeBeforeItLiesAsInTheRunToo(float before)
        {
            foreach (float into in new[] { 0.7f, 1.1f })
                LiesAsInTheRun(new Path(-30f).Wait(5f).Leap(6f).Wait(before).Walk(0.5f + into, 2.5f).Wait(5f).S, 1.5f);
        }

        // The listener is followed in steps of its own, the game's frames are others.
        [Theory]
        [InlineData(30f, false)]
        [InlineData(60f, false)]
        [InlineData(60f, true)]
        [InlineData(75f, false)]
        [InlineData(100f, true)]
        [InlineData(144f, false)]
        [InlineData(240f, true)]
        public void PausedAnywhereShortlyBeforeTheBushItBendsAsInTheRun(float fps, bool uneven)
        {
            foreach (float speed in new[] { 2.5f, 6f, 8f })
            {
                foreach (float into in new[] { 0.3f, 0.6f, 1.5f })
                {
                    List<RunSample> s = new Path(-4f).Wait(5f).Walk(10.5f + into, speed).Wait(8f).S;
                    float edge = 5f + 10.5f / speed;
                    float least, most;
                    Runs(s, 1.5f, fps, uneven, edge + 4f, out least, out most);
                    // From well before it comes in to well after.
                    for (float before = -1f; before < 0.6f; before += 0.043f)
                    {
                        Game g = new Game { Fps = fps, Uneven = uneven };
                        g.Samples.Clear();
                        g.Samples.AddRange(s);
                        g.Play(edge - before);
                        g.Pause(1f, 0f);
                        g.Play(4f + before);
                        Assert.Equal(1, g.Entries);
                        Assert.True(g.Angle >= least && g.Angle <= most, speed + " m/s, " + into + " m in, paused " + before + " s before: " + g.Angle + ", the run " + least + " to " + most);
                    }
                }
            }
        }

        [Fact]
        public void ARunThatBeginsJustOutsideTheBushCameInToo()
        {
            List<RunSample> s = new Path(6.3f).Wait(0.05f).Walk(1f, 5f).Wait(3f).S;    // the edge is at 6.5
            Vector3 way;
            float force, swayed;
            Assert.True(BushWalk.CameIn(s, 2f, X(8f), 1.5f, out way, out force, out swayed));
            Assert.Equal(1f, way.x, 2);
            Assert.False(BushWalk.CameIn(new Path(6.7f).Wait(0.05f).Walk(1f, 5f).Wait(3f).S, 2f, X(8f), 1.5f, out way, out force, out swayed));
        }

        [Theory]
        [InlineData(40f, true)]
        [InlineData(60f, false)]
        [InlineData(144f, true)]
        public void AfterAFarPausedJumpTheSwayingWaitsForPlay(float fps, bool uneven)
        {
            foreach (float speed in new[] { 2.5f, 6f, 8f })
            {
                foreach (float into in new[] { 0.3f, 1f, 1.5f })
                {
                    List<RunSample> s = new Path(-4f).Wait(5f).Walk(10.5f + into, speed).Wait(8f).S;
                    float edge = 5f + 10.5f / speed;
                    float least, most;
                    Runs(s, 1.5f, fps, uneven, edge + 4f, out least, out most);
                    for (float after = -1f; after < 2f; after += 0.131f)
                    {
                        Game g = new Game { Fps = fps, Uneven = uneven };
                        g.Samples.Clear();
                        g.Samples.AddRange(s);
                        g.Play(0.3f);
                        g.Pause(0.3f, 0f);
                        g.T = edge + after;
                        g.Settle(1.5f);
                        g.Pause(0.5f, 0f);
                        g.Play(4f - after);
                        Assert.Equal(1, g.Entries);
                        Assert.True(g.Angle >= least && g.Angle <= most, speed + " m/s, " + into + " m in, put there " + after + " s after: " + g.Angle + ", the run " + least + " to " + most);
                    }
                }
            }
        }

        // Session AO (2026-12-31), 255 frames: walking at 6.2 m/s the game's listener went from 0.41 to 0.99 in 0.52 s; the run's sapling
        // had 0.946 and the replay's 0.665.
        [Fact]
        public void TheListenerSaysMoreThanTheWalkAboveSixtyFrames()
        {
            List<RunSample> s = new Path(0f).Walk(40f, 6.2f).S;
            Game g = new Game { Fps = 255f, Player = true, Smooth = false };
            g.Samples.Clear();
            g.Samples.AddRange(s);
            while (g.Said < 0.41f) g.Frame(true, 0f);
            g.Play(0.52f);
            Assert.InRange(g.Said, 0.94f, 1.06f);
            g.Play(3f);
            Assert.InRange(g.Said, 1.2f, 1.35f);
            Assert.InRange(BushWalk.Listened(s, g.T, 255f), g.Said * 0.95f, g.Said * 1.05f);

            Game before = new Game { Fps = 255f, Player = true, Smooth = true };
            before.Samples.Clear();
            before.Samples.AddRange(s);
            before.Play(4f);
            Assert.InRange(before.Said, 0.7f, 0.8f);
        }

        [Theory]
        [InlineData(30f)]
        [InlineData(60f)]
        [InlineData(75f)]
        [InlineData(100f)]
        [InlineData(144f)]
        [InlineData(255f)]
        [InlineData(400f)]
        public void ItIsWorkedOutAsTheGameSaysItAtAnyFrameRate(float fps)
        {
            foreach (float speed in new[] { 2.5f, 6.5f })
            {
                List<RunSample> s = new Path(0f).Wait(1f).Walk(speed * 4f, speed).S;
                Game g = new Game { Fps = fps, Player = true };
                g.Samples.Clear();
                g.Samples.AddRange(s);
                g.Play(1f);
                for (int i = 0; i < 8; i++)
                {
                    g.Play(0.35f);
                    float off = System.Math.Max(0.04f, g.Said * 0.12f);
                    Assert.InRange(BushWalk.Listened(s, g.T, fps), g.Said - off, g.Said + off);
                }
            }
        }

        // Watched from the start to the bush, and jumped to, at every pace: as in the run.
        [Theory]
        [InlineData(60f, 0.25f)]
        [InlineData(60f, 0.5f)]
        [InlineData(60f, 2f)]
        [InlineData(144f, 0.25f)]
        [InlineData(144f, 1f)]
        [InlineData(144f, 2f)]
        [InlineData(255f, 0.5f)]
        [InlineData(255f, 1f)]
        [InlineData(255f, 2f)]
        public void AtAnyFrameRateAndPaceItLiesAsInTheRun(float fps, float pace)
        {
            foreach (float speed in new[] { 2.5f, 6.5f })
                foreach (float into in new[] { 0.6f, 1.3f })
                {
                    List<RunSample> s = new Path(1.5f).Wait(5f).Walk(5f + into, speed).Wait(5f).S;
                    LiesAsInTheRun(s, 1.5f, fps, false, pace);
                    float at = s[s.Count - 1].T - 0.5f, least, most;
                    Runs(s, 1.5f, fps, false, at, out least, out most);
                    Game played = new Game { Fps = fps, Pace = pace };
                    played.Samples.Clear();
                    played.Samples.AddRange(s);
                    played.Play(at);
                    Assert.InRange(played.Angle, least, most);
                }
        }

        // The fault itself: a visitor that goes smoothly bends it less.
        [Fact]
        public void GoingSmoothlyItLiesLessThanInTheRun()
        {
            List<RunSample> s = new Path(1.5f).Wait(5f).Walk(6.3f, 6.5f).Wait(5f).S;
            float at = s[s.Count - 1].T - 0.5f, least, most;
            Runs(s, 1.5f, 255f, false, at, out least, out most);
            Game smooth = new Game { Fps = 255f, Smooth = true };
            smooth.Samples.Clear();
            smooth.Samples.AddRange(s);
            smooth.Play(at);
            Assert.True(smooth.Angle < least, smooth.Angle + ", the run " + least + " to " + most);
        }

        [Fact]
        public void AHitchHardlyMovesTheUsualFrame()
        {
            float usual = 1f / 60f;
            for (int i = 0; i < 30; i++) usual = BushWalk.Usual(usual, 1f / 255f);
            Assert.InRange(1f / usual, 250f, 256f);
            Assert.InRange(1f / BushWalk.Usual(usual, 0.4f), 240f, 256f);
            Assert.Equal(usual, BushWalk.Usual(usual, 0f));
            for (int i = 0; i < 60; i++) usual = BushWalk.Usual(usual, 1f / 18f);
            Assert.InRange(1f / usual, 17.9f, 18.1f);
        }

        // The head's ball: over a low bush it comes in later than the body, and on a tall trunk at nearly the same place.
        [Theory]
        [InlineData(0f, 0f, 1.5f, 0.05f)]      // the bush's middle as high as the body's
        [InlineData(-1.5f, 0f, 3f, 0.2f)]       // low on the ground
        [InlineData(0f, 3f, 0.6f, 0.005f)]     // a sapling's trunk
        public void TheHeadComesInAfterTheBody(float up, float tall, float radius, float later)
        {
            List<RunSample> s = new Path(0f).Wait(5f).Walk(8f, 4f).Wait(5f).S;
            Vector3 way, middle = new Vector3(8f, up, 0f);
            float force, swayed, head, headSwayed, body = 0f, ball = 0f;
            for (float t = 5f; t < 8f; t += 0.005f)
            {
                if (body == 0f && BushWalk.CameIn(s, t, middle, radius + BushWalk.Radius, out way, out force, out swayed, tall)) body = t;
                if (ball == 0f && BushWalk.HeadCameIn(s, t, middle, radius + BushWalk.Radius, out way, out force, out swayed, tall)) ball = t;
            }
            Assert.True(body > 5f && ball >= body + later && ball < body + 1f, body + " and " + ball);
            Assert.True(BushWalk.CameIn(s, 8f, middle, radius + BushWalk.Radius, out way, out force, out swayed, tall));
            Assert.True(BushWalk.HeadCameIn(s, 8f, middle, radius + BushWalk.Radius, out way, out head, out headSwayed, tall));
            Assert.True(head >= force && headSwayed <= swayed, "it still gains speed, and sways later");
        }

        [Fact]
        public void TheHeadStaysOutOfWhatIsFarBelowIt()
        {
            List<RunSample> s = new Path(0f).Wait(5f).Walk(8f, 4f).Wait(5f).S;
            Vector3 way, middle = new Vector3(8f, -2.5f, 0f);
            float force, swayed;
            Assert.True(BushWalk.CameIn(s, 10f, middle, 1f + BushWalk.Radius, out way, out force, out swayed));
            Assert.False(BushWalk.HeadCameIn(s, 10f, middle, 1f + BushWalk.Radius, out way, out force, out swayed));
        }

        // The game's bush with its two places (IL, 2026-12-24): who comes in second, who leaves, when it forgets them.
        private sealed class TwoPlaces
        {
            public bool Touched, Twice;
            private bool _left, _left1, _finished, _finished1;
            private int _first, _second;
            public float Timer, Timer1, Force, Force1;
            private float _ease, _ease1, _bend, _bend1, _to, _to1;

            public float Angle { get { return !Touched ? 0f : 10f * (Force * _ease + (Twice ? Force1 * _ease1 : 0f)); } }

            public int Place(int of) { return BushWalk.Place(of, Touched, _first, _left, Twice, _second, _left1); }

            public void Enter(int of, float speed)
            {
                if (!Touched)
                {
                    _first = of; Force = speed; Timer = 0f; Touched = true; _left = _finished = false; _to = _bend = 1f;
                    return;
                }
                if (Twice) Swap();
                _second = of; Force1 = speed; Timer1 = 0f; _left1 = _finished1 = false; _to1 = _bend1 = 1f; Twice = true;
            }

            public void Exit(int of)
            {
                bool one = _first == _second;
                if (one || of == _first) { _left = true; _to = 0f; }
                if (one || of != _first) { _left1 = true; _to1 = 0f; }
            }

            // Game/BushVisitor.Settle.
            public void Settle()
            {
                if (_left) Timer = 5f;
                if (Twice && _left1) Timer1 = 5f;
            }

            private static float Lerp(float a, float b, float f) { return a + (b - a) * System.Math.Max(0f, System.Math.Min(1f, f)); }

            private void Swap()
            {
                _first = _second; Force = Force1; Timer = Timer1; _left = _left1; _finished = _finished1; _ease = _ease1; _bend = _bend1; _to = _to1;
            }

            private static float Bounce(float timer, float ease, float bend, float to, bool left, ref bool finished)
            {
                if (timer < 5f) return Lerp((float)System.Math.Sin(timer * 2f) / (timer + 1.25f) * 8f, bend, (float)System.Math.Sqrt(timer / 5f));
                if (ease == 0f && left) finished = true;
                return to;
            }

            public void Update(float dt, float speed)
            {
                if (!Touched) return;
                First();
                if (Twice && _finished && _to == 0f) { Swap(); Twice = false; First(); }
                if (!Twice)
                {
                    if (_finished && _to == 0f) { Touched = false; return; }
                }
                else
                {
                    _bend1 = Lerp(_bend1, _to1, Timer1 / 5f);
                    _ease1 = Bounce(Timer1, _ease1, _bend1, _to1, _left1, ref _finished1);
                    if (_finished1 && _to1 == 0f) { Twice = false; return; }
                    Timer1 += dt * (_left1 ? 1f : speed);
                }
                Timer += dt * (_left ? 1f : speed);
            }

            private void First()
            {
                _bend = Lerp(_bend, _to, Timer / 5f);
                _ease = Bounce(Timer, _ease, _bend, _to, _left, ref _finished);
            }
        }

        // A jump within one bush: both leave, both are told, both come in again in either order, and each gets its own numbers.
        [Theory]
        [InlineData(1, 2)]
        [InlineData(2, 1)]
        public void AfterAJumpBodyAndHeadBendItAsBefore(int one, int other)
        {
            TwoPlaces b = new TwoPlaces();
            b.Enter(1, 0.479f);
            for (int i = 0; i < 12; i++) b.Update(1f / 240f, 0.5f);
            b.Enter(2, 0.507f);
            for (int i = 0; i < 480; i++) b.Update(1f / 240f, 0.5f);
            float was = b.Angle, timer = b.Timer, timer1 = b.Timer1;
            Assert.Equal(1, b.Place(1));
            Assert.Equal(2, b.Place(2));
            b.Exit(other);
            b.Exit(one);
            Assert.Equal(0, b.Place(1) + b.Place(2));
            for (int i = 0; i < 5; i++) { b.Settle(); b.Update(1f / 240f, 0f); }
            Assert.False(b.Touched);
            b.Enter(one, 9f);
            b.Enter(other, 9f);
            for (int of = 1; of <= 2; of++)
            {
                float force = of == 1 ? 0.479f : 0.507f, swayed = of == 1 ? timer : timer1;
                if (b.Place(of) == 1) { b.Force = force; b.Timer = swayed; }
                else { Assert.Equal(2, b.Place(of)); b.Force1 = force; b.Timer1 = swayed; }
            }
            b.Update(1f / 240f, 0f);
            Assert.InRange(b.Angle, was * 0.95f, was * 1.05f);
            Assert.True(was > 7f, "two bends, not one: " + was);
        }

        // The watcher stands in it, both places theirs: the runner's two come in and the watcher's are pushed out.
        [Fact]
        public void InTheWatchersOwnBushTheRunnerHasBothPlaces()
        {
            TwoPlaces b = new TwoPlaces();
            b.Enter(7, 0.4f);
            b.Enter(8, 0.4f);
            b.Enter(1, 0.5f);
            Assert.Equal(2, b.Place(1));
            Assert.Equal(1, b.Place(8));
            b.Enter(2, 0.5f);
            Assert.Equal(1, b.Place(1));
            Assert.Equal(2, b.Place(2));
            Assert.Equal(0, b.Place(7) + b.Place(8));
        }

        [Fact]
        public void PastTheRunsEndTheListenerStands()
        {
            Assert.Equal(0f, BushWalk.Listened(new Path(0f).Walk(8f, 4f).S, 30f), 3);
        }

        // Out of it and back within seconds: the last time counts, and its side.
        [Theory]
        [InlineData(2f, 4f)]
        [InlineData(3f, 4f)]
        [InlineData(2f, 8f)]
        [InlineData(5f, 2.5f)]
        public void OutAndBackInTheLastWayInCounts(float past, float speed)
        {
            Path through = new Path(0f).Wait(5f).Walk(9.5f + past, speed), stood = new Path(0f).Wait(5f).Walk(8f, speed).Wait(5f).Walk(1.5f + past, speed);
            foreach (Path path in new[] { through, stood })
            {
                float turned = path.S[path.S.Count - 1].T, x = path.S[path.S.Count - 1].P.x;
                for (int i = 1; i <= 200; i++) path.S.Add(new RunSample { T = turned + i * 0.05f, P = X(Mathf.Max(8f, x - i * 0.05f * speed)) });
                float end = path.S[path.S.Count - 1].T - 0.5f, came = turned + past / speed;
                Vector3 way;
                float force, swayed;
                Assert.True(BushWalk.CameIn(path.S, end, X(8f), 1.5f, out way, out force, out swayed));
                Assert.Equal(-1f, way.x, 2);
                Assert.InRange(force, BushWalk.Listened(path.S, came) - 0.05f, BushWalk.Listened(path.S, came) + 0.05f);
                Assert.True(force > 0.15f, "it came in at " + force);
            }
        }

        // Ran into one, stopped, stepped into another beside it: each has its own way in.
        [Fact]
        public void OfTwoBushesEachIsComeIntoAsTheRunDid()
        {
            List<RunSample> s = new Path(0f).Wait(5f).Walk(8f, 4f).Wait(5f).Walk(0.2f, 2.5f).Wait(5f).S;
            Vector3 way;
            float first, second, swayed;
            float end = s[s.Count - 1].T - 0.5f;
            Assert.True(BushWalk.CameIn(s, end, X(7.4f), 1.5f, out way, out first, out swayed));
            Assert.True(BushWalk.CameIn(s, end, X(9.6f), 1.5f, out way, out second, out swayed));
            Assert.True(first > 0.35f && second < 0.1f, first + " and " + second);
        }

        [Fact]
        public void OneWhoStandsCameInAsTheyRan()
        {
            Vector3 way;
            float speed, swayed;
            Assert.True(BushWalk.CameIn(Run(), 9f, X(8f), 1.5f, out way, out speed, out swayed));
            Assert.Equal(1f, way.x, 3);
            Assert.InRange(speed, 0.4f, 0.5f);   // 4 of 8 m/s, the listener trails
            Assert.InRange(swayed, 0.2f, 1.2f);
            Assert.False(BushWalk.CameIn(Run(), 1f, X(8f), 1.5f, out way, out speed, out swayed));   // not there yet
        }

        [Fact]
        public void OneWhoWasAlwaysThereCameFromNowhere()
        {
            Vector3 way;
            float speed, swayed;
            Assert.False(BushWalk.CameIn(new Path(8f).Wait(9f).S, 8f, X(8f), 1.5f, out way, out speed, out swayed));
            Assert.Equal(0f, speed);
        }

        [Fact]
        public void PutIntoTheBushTheLeapIsTheWay()
        {
            Vector3 way;
            float speed, swayed;
            Assert.True(BushWalk.CameIn(new Path(40f).Wait(5f).Leap(8f).Wait(5f).S, 9f, X(8f), 1.5f, out way, out speed, out swayed));
            Assert.Equal(-1f, way.x, 3);
            Assert.True(speed > 1f && speed <= BushWalk.MostSpeed, "speed " + speed);
        }

        [Fact]
        public void TheHeightCountsOnlyBeyondTheVisitorsOwn()
        {
            Vector3 way;
            float speed, swayed;
            List<RunSample> s = Run();
            Assert.True(BushWalk.CameIn(s, 9f, new Vector3(8f, 1.5f, 0f), 1.5f, out way, out speed, out swayed));
            Assert.False(BushWalk.CameIn(s, 9f, new Vector3(8f, 4f, 0f), 1.5f, out way, out speed, out swayed));
            // A sapling's, 8 m high: its middle is over their head all the way.
            Assert.True(BushWalk.CameIn(s, 9f, new Vector3(8f, 4f, 0f), 1.5f, out way, out speed, out swayed, 3.2f));
            float wide = swayed, force = speed;
            Assert.True(BushWalk.CameIn(s, 9f, X(8f), 1.5f, out way, out speed, out swayed));
            Assert.Equal(speed, force, 3);
            Assert.Equal(swayed, wide, 3);
        }
    }
}
