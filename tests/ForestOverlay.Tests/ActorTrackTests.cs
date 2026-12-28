using System;
using System.Collections.Generic;
using System.Text;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // Everyone but the player in a run (Data/ActorTrack, T-1074): actors
    // as tracks of changes, the breaks, the x / w lines, and that a reader
    // from before them loses nothing.
    // ------------------------------------------------------------------
    public class ActorTrackTests
    {
        private static readonly string[] Names = { "Speed", "Turn" };

        private static ActorSample Sample(int key, string kind, Vector3 p, float yaw, int hash, float time, int health)
        {
            ActorSample s = new ActorSample();
            s.Key = key;
            s.Kind = kind;
            s.Look = "1.00;3f";
            s.P = p;
            s.Health = health;
            s.Anim.Size(1, Names);
            s.Anim.Hash[0] = hash; s.Anim.Time[0] = time; s.Anim.Rate[0] = 1f; s.Anim.Weight[0] = 1f;
            s.Anim.Floats[0] = 0.5f; s.Anim.Floats[1] = 0f;
            s.Anim.Yaw = yaw;
            s.Anim.Held = new int[0];
            return s;
        }

        /// A cannibal walking a quarter circle of 10 m for 3 s at 30 Hz.
        private static ActorSet Walk(out List<Vector3> truth, out List<float> times)
        {
            ActorSet set = new ActorSet();
            truth = new List<Vector3>();
            times = new List<float>();
            for (int i = 0; i <= 90; i++)
            {
                float t = i / 30f;
                float a = t / 3f * (float)Math.PI / 2f;
                Vector3 p = new Vector3(10f * (float)Math.Cos(a), 50f, 10f * (float)Math.Sin(a));
                truth.Add(p);
                times.Add(t);
                set.Add(t, new[] { Sample(7, "mutant_male", p, a * 57.3f, 111, t, 100) }, 1, true);
            }
            return set;
        }

        /// T-1230: the movement mix is the one thing rounded in the text; a float that has been an angle more coarsely.
        [Fact]
        public void OnlyTheMovementMixIsRounded()
        {
            ActorSet set = new ActorSet();
            float[] speed = { 0.123f, 0.456f, -0.003f, 1.999f }, turn = { 10.128f, 150.26f, -3.14f, 0.04f };
            for (int i = 0; i < speed.Length; i++)
            {
                ActorSample s = Sample(1, "mutant_male", new Vector3(1.234f + i, 2f, 3f), 90.1f, 111, 0.123f, 100);
                s.Anim.Floats[0] = speed[i];
                s.Anim.Floats[1] = turn[i];
                set.Add(i, new[] { s }, 1, true);
            }
            RunText sb = new RunText(256);
            new AttemptLines(new Attempt { Actors = set }).All(sb);
            string text = sb.ToString();
            Assert.Contains("|0=0.12:", text);
            Assert.Contains("|1=10.13:", text);
            Assert.Contains("|1=150.3:", text);
            Assert.Contains("|1=-3.1:", text);                    // coarse from there on
            Assert.Contains("|0=0.00:", text);                    // never "-0.00"
            Assert.DoesNotContain("-0.00:", text);
            Assert.Contains("|1.234|2.000|3.000|", text);
            Assert.Contains("|111|0.123|1.0000|", text);
        }

        // T-2640: an enemy's animator runs at 1.2, which its state's length holds already. Multiplied in once more
        // the copy ran ahead of the enemy, by up to LayerTol of the move, and a key was written each time it did.
        [Fact]
        public void An_animator_at_another_speed_is_not_ahead_of_its_recording()
        {
            const float speed = 1.2f, clip = 2f;   // seconds at speed 1
            AnimSnapshot s = new AnimSnapshot();
            s.Size(1, new string[0]);
            s.Hash[0] = 7;
            AnimTrack track = new AnimTrack(1, new string[0]);
            track.LayerTol = ActorSet.LayerTol;
            for (int i = 0; i < 120; i++)
            {
                s.Time[0] = i / 60f * speed / clip;
                s.Rate[0] = AnimSnapshot.RateOf(clip / speed, 1f);
                track.AddLayers(i / 60f, s);
            }
            Assert.Equal(1, track.LayerKeys.Count);
            AnimLayerState[] pose = new AnimLayerState[1];
            float yaw;
            Assert.True(track.PoseAt(1.5f, pose, new float[0], out yaw));
            Assert.Equal(1.5f * speed / clip, pose[0].Time, 3);
            Assert.Equal(0f, AnimSnapshot.RateOf(float.PositiveInfinity, 1f));   // speed 0
            Assert.Equal(0f, AnimSnapshot.RateOf(0f, 1f));
        }

        [Fact]
        public void AStraightWalkIsKeyedOnceAndACurveStaysWithinTheThreshold()
        {
            ActorSet line = new ActorSet();
            for (int i = 0; i <= 27; i++)
            {
                float t = i / 30f;
                line.Add(t, new[] { Sample(1, "mutant_male", new Vector3(3f * t, 0f, 0f), 90f, 111, t, 100) }, 1, true);
            }
            // The first reading has no velocity yet: one key there, one with it.
            Assert.Equal(2, line.Actors[0].Pos.Count);
            // A key is never run on for more than AnimTrack.MaxExtrapolate: a new one just before it runs out.
            for (int i = 28; i <= 60; i++)
            {
                float t = i / 30f;
                line.Add(t, new[] { Sample(1, "mutant_male", new Vector3(3f * t, 0f, 0f), 90f, 111, t, 100) }, 1, true);
            }
            Assert.Equal(4, line.Actors[0].Pos.Count);

            List<Vector3> truth;
            List<float> times;
            ActorSet set = Walk(out truth, out times);
            ActorTrack a = set.Actors[0];
            Assert.True(a.Pos.Count < truth.Count / 2, "a curve is keyed as changes, not per sample: " + a.Pos.Count);
            for (int i = 0; i < truth.Count; i++)
            {
                Vector3 p;
                Assert.True(a.PositionAt(times[i], out p));
                // The threshold, plus the file's rounding of the time (1 ms at 5.2 m/s).
                Assert.True((p - truth[i]).magnitude <= ActorSet.PosThreshold + 0.012f, "off by " + (p - truth[i]).magnitude + " at " + times[i]);
            }
        }

        [Fact]
        public void ThePlayedBackPlaceDoesNotJumpAtAKey()
        {
            List<Vector3> truth;
            List<float> times;
            ActorTrack a = Walk(out truth, out times).Actors[0];
            Assert.True(a.Pos.Count > 3);
            // 5.2 m/s read every 1 / 300 s is 1.7 cm a step; a jump at a key would be up to the threshold.
            Vector3 last;
            Assert.True(a.PositionAt(0.2f, out last));
            for (int i = 1; i <= 780; i++)
            {
                Vector3 p;
                Assert.True(a.PositionAt(0.2f + i / 300f, out p));
                Assert.True((p - last).magnitude <= 0.05f, "a step of " + (p - last).magnitude + " at " + (0.2f + i / 300f));
                last = p;
            }
        }

        [Fact]
        public void AStraightWalkDoesNotStopAndJumpEachSecond()
        {
            // Its extrapolation runs out after AnimTrack.MaxExtrapolate: keys more than a second apart.
            foreach (float speed in new[] { 1.5f, 3f, 6f })
            {
                ActorSet set = new ActorSet();
                for (int i = 0; i <= 180; i++)
                {
                    float t = i / 30f;
                    set.Add(t, new[] { Sample(1, "mutant_male", new Vector3(speed * t, 0f, 0f), 90f, 111, t, 100) }, 1, true);
                }
                ActorTrack a = set.Actors[0];
                Vector3 last;
                Assert.True(a.PositionAt(0.5f, out last));
                for (int i = 1; i <= 1500; i++)
                {
                    Vector3 p;
                    float t = 0.5f + i / 300f;
                    Assert.True(a.PositionAt(t, out p));
                    Assert.True((p - last).magnitude <= speed / 300f + 0.02f, "at " + speed + " m/s a step of " + (p - last).magnitude + " at " + t);
                    Assert.True(Math.Abs(p.x - speed * t) <= 2f * ActorSet.PosThreshold + 0.02f, "at " + speed + " m/s off by " + Math.Abs(p.x - speed * t) + " at " + t);
                    last = p;
                }
            }
        }

        [Fact]
        public void AThrowStaysAJump()
        {
            ActorSet set = new ActorSet();
            for (int i = 0; i <= 30; i++)
            {
                float t = i / 30f;
                Vector3 p = i < 15 ? new Vector3(0f, 0f, 0f) : new Vector3(4f, 0f, 0f);
                set.Add(t, new[] { Sample(1, "mutant_male", p, 0f, 111, t, 100) }, 1, true);
            }
            Vector3 before;
            Assert.True(set.Actors[0].PositionAt(14f / 30f, out before));
            Assert.True(before.magnitude < 0.01f, "still where it stood just before the throw: " + before.x);
        }

        [Fact]
        public void AnAngleFloatIsKeyedByItsOwnSize()
        {
            // A cannibal's TargetDir: degrees, swinging, with a little noise on every tick.
            ActorSet set = new ActorSet();
            List<float> truth = new List<float>();
            for (int i = 0; i <= 300; i++)
            {
                float t = i / 30f;
                ActorSample s = Sample(1, "mutant_male", Vector3.zero, 0f, 111, t, 100);
                float v = 120f * (float)Math.Sin(t * 0.8f) + ((i * 37) % 7 - 3) * 0.3f;
                s.Anim.Floats[1] = v;
                truth.Add(v);
                set.Add(t, new[] { s }, 1, true);
            }
            ActorTrack a = set.Actors[0];
            Assert.True(a.Anim.FloatKeys.Count < 150, "not a key on every tick (301 ticks): " + a.Anim.FloatKeys.Count);
            AnimLayerState[] layers = new AnimLayerState[1];
            float[] floats = new float[2];
            float yaw;
            for (int i = 0; i <= 300; i++)
            {
                a.Anim.PoseAt(i / 30f, layers, floats, out yaw);
                Assert.True(Math.Abs(floats[1] - truth[i]) <= ActorSet.FloatTol * 121f + 0.01f, "off by " + Math.Abs(floats[1] - truth[i]) + " at tick " + i);
            }
            // The player's arms keep their own, tighter tolerances.
            AnimTrack arms = new AnimTrack(1, Names);
            Assert.Equal(AnimTrack.FloatThreshold, arms.FloatTol);
            Assert.False(arms.FloatTolScales);
            Assert.Equal(AnimTrack.LayerThreshold, arms.LayerTol);
            Assert.Equal(AnimTrack.YawThreshold, arms.YawTol);
        }

        private static bool Burns(ActorTrack a, float t)
        {
            float from, until;
            return a.BurnAt(t, out from, out until);
        }

        [Fact]
        public void FlamesOnABodyAreMarkedWhenTheyStartAndEndAndReadBack()
        {
            ActorSet set = new ActorSet();
            Vector3 p = new Vector3(1f, 2f, 3f);
            ActorSample s = Sample(5, "mutant_male", p, 0f, 111, 0f, 100);
            set.Add(0f, new[] { s }, 1, true);
            set.Add(0.1f, new[] { s }, 1, true);
            s.Burning = true;
            set.Add(0.2f, new[] { s }, 1, true);
            set.Add(0.3f, new[] { s }, 1, true);       // still burning: nothing new
            s.Burning = false;
            set.Add(1.2f, new[] { s }, 1, true);
            ActorTrack a = set.Actors[0];
            int fire = 0;
            for (int i = 0; i < a.Marks.Count; i++) if (a.Marks[i].What == ActorMark.Fire) fire++;
            Assert.Equal(2, fire);
            Assert.False(Burns(a, 0.1f));
            Assert.True(Burns(a, 0.25f));
            Assert.True(Burns(a, 1.1f));
            Assert.False(Burns(a, 1.3f));

            Attempt run = RunWithActors();
            run.Actors = set;
            Attempt back = AttemptFormat.Parse(AttemptFormat.Write(run).Split('\n'));
            ActorTrack b = back.Actors.Actors[0];
            Assert.True(Burns(b, 0.25f));
            Assert.False(Burns(b, 1.3f));
            Assert.False(Burns(b, 0.1f));

            // One first seen already burning is marked at its first reading.
            ActorSet late = new ActorSet();
            ActorSample t = Sample(6, "mutant_male", p, 0f, 111, 0f, 100);
            t.Burning = true;
            late.Add(0.5f, new[] { t }, 1, true);
            Assert.True(Burns(late.Actors[0], 0.5f));

            // The copy asks for the burn's span: since when, and when its flames are out
            // (it makes no new particles in the last moments before that, I-1200).
            float from, until;
            Assert.False(a.BurnAt(0.1f, out from, out until));
            Assert.True(a.BurnAt(0.25f, out from, out until));
            Assert.Equal(0.2f, from, 2);
            Assert.Equal(1.2f, until, 2);
            Assert.False(a.BurnAt(1.3f, out from, out until));
            // Burnt to the end of its track (it died burning): no end.
            Assert.True(late.Actors[0].BurnAt(0.7f, out from, out until));
            Assert.Equal(0.5f, from, 2);
            Assert.Equal(float.MaxValue, until);
            // Twice: the second burn's own span.
            s.Burning = true;
            set.Add(2f, new[] { s }, 1, true);
            s.Burning = false;
            set.Add(3f, new[] { s }, 1, true);
            Assert.True(a.BurnAt(0.5f, out from, out until));
            Assert.Equal(1.2f, until, 2);
            Assert.True(a.BurnAt(2.5f, out from, out until));
            Assert.Equal(2f, from, 2);
            Assert.Equal(3f, until, 2);
        }

        [Fact]
        public void HealthDeathAndLeavingAreMarked()
        {
            ActorSet set = new ActorSet();
            Vector3 p = new Vector3(1f, 2f, 3f);
            set.Add(0f, new[] { Sample(5, "mutant_male", p, 0f, 111, 0f, 100) }, 1, true);
            set.Add(0.1f, new[] { Sample(5, "mutant_male", p, 0f, 111, 0.1f, 100) }, 1, true);   // unchanged: nothing
            set.Add(0.2f, new[] { Sample(5, "mutant_male", p, 0f, 111, 0.2f, 40) }, 1, true);
            set.Add(0.3f, new[] { Sample(5, "mutant_male", p, 0f, 222, 0f, 0) }, 1, true);
            set.Add(0.35f, new ActorSample[0], 0, false);                                           // a layers-only frame closes nobody
            Assert.Equal(float.MaxValue, set.Actors[0].GoneAt);
            set.Add(0.4f, new ActorSample[0], 0, true);

            ActorTrack a = set.Actors[0];
            Assert.Equal(0.3f, a.DeadAt, 3);
            Assert.Equal(0.4f, a.GoneAt, 3);
            Assert.True(a.ShownAt(0.39f));
            Assert.False(a.ShownAt(0.4f));
            int hp;
            Assert.True(a.HealthAt(0.25f, out hp));
            Assert.Equal(40, hp);
            // hp 100, hp 40, hp 0, dead, gone.
            Assert.Equal(5, a.Marks.Count);

            // The same live key again is a new actor.
            set.Add(0.5f, new[] { Sample(5, "mutant_male", p, 0f, 111, 0f, 100) }, 1, true);
            Assert.Equal(2, set.Actors.Count);
            Assert.Equal(1, set.Actors[1].Id);
        }

        [Fact]
        public void ANewActorStartsOnlyOnThePositionTick()
        {
            ActorSet set = new ActorSet();
            set.Add(0f, new[] { Sample(5, "mutant_male", Vector3.zero, 0f, 111, 0f, 100) }, 1, false);
            Assert.Empty(set.Actors);
            Assert.True(set.Empty);
        }

        [Fact]
        public void ActorsWithTheSameAnimatorShareOneShape()
        {
            ActorSet set = new ActorSet();
            ActorSample a = Sample(1, "mutant_male", Vector3.zero, 0f, 111, 0f, 100);
            ActorSample b = Sample(2, "mutant_female", new Vector3(1f, 1f, 1f), 0f, 111, 0f, 100);
            b.Anim.Size(1, new[] { "Speed", "Turn" });   // another array, the same names
            ActorSample c = Sample(3, "boss:girl", new Vector3(1f, 1f, 1f), 0f, 111, 0f, 100);
            c.Anim.Size(2, Names);
            set.Add(0f, new[] { a, b, c }, 3, true);
            Assert.Equal(2, set.Shapes.Count);
            Assert.Equal(0, set.Actors[0].Shape);
            Assert.Equal(0, set.Actors[1].Shape);
            Assert.Equal(1, set.Actors[2].Shape);
            Assert.True(set.Actors[2].Boss);
            Assert.False(set.Actors[0].Boss);
        }

        [Fact]
        public void ABreakIsByTheNearestActorElseThePlayerElseUnknown()
        {
            ActorSet set = new ActorSet();
            set.Add(0f, new[] { Sample(1, "mutant_male", new Vector3(10f, 0f, 0f), 0f, 111, 0f, 100),
                                Sample(2, "mutant_male", new Vector3(12f, 0f, 0f), 0f, 111, 0f, 100) }, 2, true);
            Vector3 player = new Vector3(0f, 0f, 0f);
            Assert.True(set.AddBreak(1f, WorldBreak.Panel, new Vector3(12.5f, 0f, 0f), 41, player));
            Assert.True(set.AddBreak(2f, WorldBreak.Panel, new Vector3(1f, 0f, 0f), 42, player));
            Assert.True(set.AddBreak(3f, null, new Vector3(100f, 0f, 0f), -1, player));
            Assert.Equal(1, set.Breaks[0].By);
            Assert.Equal(WorldBreak.ByPlayer, set.Breaks[1].By);
            Assert.Equal(WorldBreak.ByUnknown, set.Breaks[2].By);
            Assert.Equal(WorldBreak.Panel, set.Breaks[2].Kind);
        }

        [Fact]
        public void TheCapStopsTheForestAndKeepsRoomForTheBoss()
        {
            ActorSet set = new ActorSet { KeyLimit = 20000, BossShare = 5000 };
            System.Random rng = new System.Random(3);
            float t = 0f;
            // A cannibal that jumps about every tick: a key (or more) each time.
            while (set.FullAt < 0f && t < 2000f)
            {
                Vector3 p = new Vector3((float)rng.NextDouble() * 50f, 0f, (float)rng.NextDouble() * 50f);
                set.Add(t, new[] { Sample(1, "mutant_male", p, (float)rng.NextDouble() * 360f, rng.Next(1, 1000), 0f, 100) }, 1, true);
                t += 1f / 30f;
            }
            Assert.True(set.FullAt >= 0f, "the cap is reached");
            Assert.True(set.Keys <= 15000 + 8, "the forest stops at its part: " + set.Keys);
            // It left at the cap, and does not come back.
            Assert.True(set.Actors[0].GoneAt < float.MaxValue);
            int actors = set.Actors.Count;
            set.Add(t, new[] { Sample(1, "mutant_male", Vector3.zero, 0f, 111, 0f, 100) }, 1, true);
            Assert.Equal(actors, set.Actors.Count);

            // The boss still records.
            int before = set.Keys;
            set.Add(t + 1f, new[] { Sample(9, ActorTrack.BossPrefix + "girl", new Vector3(1f, 1f, 1f), 0f, 111, 0f, 370) }, 1, true);
            Assert.Equal(actors + 1, set.Actors.Count);
            Assert.True(set.Keys > before);
        }

        /// Two hours of a fight fit: enemies are never clipped (author, 2026-12-22, T-1233).
        [Fact]
        public void TwoHoursOfSixFightingCannibalsAreFarFromTheCap()
        {
            Assert.True(170 * 7200 * 2 < ActorSet.MaxKeys - ActorSet.BossReserve);   // 170 keys a second measured (T-1171)
            ActorSet set = new ActorSet();
            ActorSample[] one = { null };
            for (int i = 0; i < 1500; i++)                                        // met and left behind, one after the other
            {
                one[0] = Sample(i, "mutant_male", new Vector3(i, 0f, 0f), 0f, 111, 0f, 100);
                set.Add(i * 4.8f, one, 1, true);
            }
            Assert.Equal(1500, set.Actors.Count);
            Assert.True(set.FullAt < 0f);
        }

        [Fact]
        public void ABreakIsNeverAnAnimals()
        {
            ActorSet set = new ActorSet();
            ActorSample deer = Sample(1, ActorTrack.AnimalPrefix + "deerGo", new Vector3(1f, 0f, 0f), 0f, 111, 0f, ActorSample.NoHealth);
            ActorSample man = Sample(2, "mutant_male", new Vector3(3f, 0f, 0f), 0f, 222, 0f, 100);
            set.Add(0f, new[] { deer, man }, 2, true);
            // The deer stands nearer the panel; the cannibal within reach gets it.
            Assert.True(set.AddBreak(0.5f, WorldBreak.Panel, Vector3.zero, 3, new Vector3(50f, 0f, 0f)));
            Assert.Equal(set.Actors[1].Id, set.Breaks[0].By);

            ActorSet alone = new ActorSet();
            alone.Add(0f, new[] { deer }, 1, true);
            alone.AddBreak(0.5f, WorldBreak.Panel, Vector3.zero, 3, new Vector3(50f, 0f, 0f));
            Assert.Equal(WorldBreak.ByUnknown, alone.Breaks[0].By);
        }

        [Fact]
        public void AnimalsHaveTheirOwnShare_AndTheEnemiesGoOnPastIt()
        {
            ActorSet set = new ActorSet { AnimalKeyLimit = 4000 };
            ActorSample deer = Sample(1, ActorTrack.AnimalPrefix + "deerGo", Vector3.zero, 0f, 111, 0f, ActorSample.NoHealth);
            ActorSample man = Sample(2, "mutant_male", new Vector3(5f, 0f, 0f), 0f, 222, 0f, 100);
            ActorSample[] both = { deer, man };
            float t = 0f;
            // The deer jumps about (a key or more a tick); the cannibal stands.
            for (int i = 0; i < 4000 + 200 && set.Actors.Count < 2 || set.Actors.Count == 2 && set.Actors[0].GoneAt == float.MaxValue && i < 3 * 4000; i++)
            {
                deer.P = new Vector3(i % 2 == 0 ? 0f : 3f, 0f, i % 3);
                deer.Anim.Yaw = (i * 37) % 360;
                set.Add(t, both, 2, true);
                t += 1f / 30f;
            }
            ActorTrack d = set.Actors[0], m = set.Actors[1];
            Assert.True(d.KeyCount >= 4000);
            Assert.True(d.GoneAt < float.MaxValue);          // it left when its share ran out
            Assert.True(set.FullAt < 0f);                    // the recording itself is not full

            int before = m.KeyCount;
            man.P = new Vector3(9f, 0f, 9f);
            set.Add(t, both, 2, true);
            Assert.True(m.KeyCount > before);                // the cannibal is still recorded

            // And no new animal starts.
            ActorSample boar = Sample(3, ActorTrack.AnimalPrefix + "boarGo", Vector3.zero, 0f, 333, 0f, ActorSample.NoHealth);
            set.Add(t + 0.1f, new[] { deer, man, boar }, 3, true);
            Assert.Equal(2, set.Actors.Count);
        }

        [Fact]
        public void LookChangesPastTheCap_ReplaceTheLast_SoTheEndIsNeverStale()
        {
            const int limit = 32;
            ActorSet set = new ActorSet { LookLimit = limit };
            ActorSample c = Sample(1, "mutant_male", Vector3.zero, 0f, 111, 0f, 100);
            c.Look = "2;1.00;far=m;";
            set.Add(0f, new[] { c }, 1, true);
            for (int i = 1; i <= limit + 10; i++)
            {
                c.Look = "2;1.00;" + (i % 2 == 0 ? "far" : "full") + "=m" + i + ";";
                set.Add(i * 0.1f, new[] { c }, 1, true);
            }
            ActorTrack t = set.Actors[0];
            Assert.Equal(limit, t.Looks.Count);
            Assert.Equal(c.Look, t.LookAt(1000f));
            Assert.Equal("2;1.00;far=m;", t.LookAt(0f));
        }

        [Fact]
        public void TheAnimatorsSpeedAndALateLookAreKept()
        {
            ActorSet set = new ActorSet();
            ActorSample c = Sample(1, "mutant_male", Vector3.zero, 0f, 111, 0f, 100);
            c.Look = "";
            set.Add(0f, new[] { c }, 1, true);                 // speed 1: nothing written
            Assert.Equal(1f, set.Actors[0].SpeedAt(0f));
            c.Speed = 1.2f;
            c.Look = "1.03;f;EnemySkin_MaleSkinny;0,40";       // a renderer came on
            set.Add(0.1f, new[] { c }, 1, true);
            set.Add(0.2f, new[] { c }, 1, true);
            Assert.Equal(1f, set.Actors[0].SpeedAt(0.05f));
            Assert.Equal(1.2f, set.Actors[0].SpeedAt(0.15f), 3);
            Assert.Equal("1.03;f;EnemySkin_MaleSkinny;0,40", set.Actors[0].Look);

            // A later change (the boss grows) is kept beside the first, with its time.
            c.Look = "1.25;e;EnemySkin_MaleSkinny;0,80";
            set.Add(0.3f, new[] { c }, 1, true);
            set.Add(0.4f, new[] { c }, 1, true);
            Assert.Single(set.Actors[0].Looks);
            Assert.Equal("1.03;f;EnemySkin_MaleSkinny;0,40", set.Actors[0].LookAt(0.25f));
            Assert.Equal("1.25;e;EnemySkin_MaleSkinny;0,80", set.Actors[0].LookAt(0.3f));

            Attempt a = RunWithActors();
            a.Actors = set;
            string text = AttemptFormat.Write(a);
            Attempt b = AttemptFormat.Parse(text.Split('\n'));
            Assert.Equal(text, AttemptFormat.Write(b));
            Assert.Equal(1.2f, b.Actors.Actors[0].SpeedAt(1f), 3);
            Assert.Equal("1.03;f;EnemySkin_MaleSkinny;0,40", b.Actors.Actors[0].Look);
            Assert.Equal("1.25;e;EnemySkin_MaleSkinny;0,80", b.Actors.Actors[0].LookAt(1f));
        }

        [Fact]
        public void TheActorCapStillLetsTheBossIn()
        {
            const int limit = 60;
            ActorSet set = new ActorSet { ActorLimit = limit };
            float t = 0f;
            for (int i = 0; i < limit + 5; i++, t += 0.1f)
                set.Add(t, new[] { Sample(100 + i, "mutant_male", Vector3.zero, 0f, 111, 0f, 100) }, 1, true);
            Assert.Equal(limit, set.Actors.Count);
            Assert.True(set.FullAt >= 0f, "a refused actor is said in the file");
            set.Add(t, new[] { Sample(9, ActorTrack.BossPrefix + "girl", Vector3.zero, 0f, 111, 0f, 370) }, 1, true);
            Assert.Equal(limit + 1, set.Actors.Count);
            Assert.True(set.Actors[limit].Boss);

            // And the file with her past the cap reads back.
            Attempt a = RunWithActors();
            a.Actors = set;
            Attempt b = AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n'));
            Assert.Equal(limit + 1, b.Actors.Actors.Count);
        }

        [Fact]
        public void AnAnimatorTooBigForTheFileIsFollowedByPlaceAndYawOnly()
        {
            ActorSet set = new ActorSet();
            ActorSample big = Sample(1, "odd", Vector3.zero, 10f, 111, 0f, 100);
            string[] names = new string[ActorSet.MaxFloats + 1];
            for (int i = 0; i < names.Length; i++) names[i] = "f" + i;
            big.Anim.Size(1, names);
            set.Add(0f, new[] { big }, 1, true);
            big.P = new Vector3(5f, 0f, 0f);
            big.Anim.Yaw = 90f;
            set.Add(0.1f, new[] { big }, 1, true);
            Assert.Empty(set.Shapes);
            Assert.Equal(-1, set.Actors[0].Shape);
            Assert.Equal(2, set.Actors[0].Pos.Count);
            Assert.Equal(2, set.Actors[0].Anim.YawKeys.Count);
            Assert.Empty(set.Actors[0].Anim.FloatKeys);
        }

        [Fact]
        public void AFileCannotClaimAHugeAnimator()
        {
            StringBuilder sb = new StringBuilder(AttemptFormat.Write(RunWithActors()));
            sb.Append("xs|0|1");
            for (int i = 0; i < 5000; i++) sb.Append("|f").Append(i);
            sb.Append('\n');
            sb.Append("xs|0|99999|a\n");
            for (int i = 0; i < 50; i++) sb.Append("x|").Append(i).Append("|0.000|mutant_male|0|\n");
            Attempt a = AttemptFormat.Parse(sb.ToString().Split('\n'));
            Assert.Empty(a.Actors.Shapes);
            Assert.Equal(50, a.Actors.Actors.Count);
            foreach (ActorTrack t in a.Actors.Actors) Assert.Empty(t.Anim.Floats);
        }

        // --- the lines -----------------------------------------------------------

        private static Attempt RunWithActors()
        {
            Attempt a = new Attempt();
            a.AnchorLabel = "test";
            a.RecordedUtc = new DateTime(2026, 12, 22, 3, 0, 0, DateTimeKind.Utc);
            a.Duration = 3f;
            for (int i = 0; i <= 90; i++)
            {
                RunSample s;
                s.T = i / 30f; s.P = new Vector3(i * 0.1f, 50f, 0f); s.Speed = 3f;
                a.Samples.Add(s);
            }
            RunEvent e;
            e.T = 1f; e.P = Vector3.zero; e.Kind = "hit"; e.Detail = "";
            a.Events.Add(e);
            return a;
        }

        [Fact]
        public void TheLinesRoundTrip()
        {
            List<Vector3> truth;
            List<float> times;
            Attempt a = RunWithActors();
            a.Actors = Walk(out truth, out times);
            a.Actors.AddBreak(3f, WorldBreak.Panel, new Vector3(0.5f, 50f, 10f), 17, Vector3.zero);
            a.Actors.AddBreak(3.05f, WorldBreak.Panel, new Vector3(0.5f, 0f, 0f), -1, Vector3.zero);
            // The walker is not read on this tick: it is gone from here on.
            a.Actors.Add(3.1f, new[] { Sample(8, ActorTrack.BossPrefix + "girl", new Vector3(1f, 2f, 3f), 10f, 222, 0f, 370) }, 1, true);
            a.Actors.FullAt = 3.2f;

            string text = AttemptFormat.Write(a);
            Attempt b = AttemptFormat.Parse(text.Split('\n'));
            Assert.NotNull(b.Actors);
            Assert.Equal(text, AttemptFormat.Write(b));

            Assert.Equal(2, b.Actors.Actors.Count);
            ActorTrack w = b.Actors.Actors[0];
            Assert.Equal("mutant_male", w.Kind);
            Assert.Equal("1.00;3f", w.Look);
            Assert.Equal(a.Actors.Actors[0].Pos.Count, w.Pos.Count);
            Assert.Equal(a.Actors.Actors[0].Anim.LayerKeys.Count, w.Anim.LayerKeys.Count);
            Assert.Equal(a.Actors.Actors[0].Anim.YawKeys.Count, w.Anim.YawKeys.Count);
            Assert.Equal(3.1f, w.GoneAt, 3);
            for (int i = 0; i < truth.Count; i++)
            {
                Vector3 p, q;
                a.Actors.Actors[0].PositionAt(times[i], out p);
                w.PositionAt(times[i], out q);
                Assert.Equal(p, q);   // file precision: read back, it plays exactly as recorded
            }
            float yaw;
            Assert.True(w.Anim.YawAtTime(1.5f, out yaw));
            Assert.True(b.Actors.Actors[1].Boss);
            Assert.Equal(2, b.Actors.Breaks.Count);
            Assert.Equal(17, b.Actors.Breaks[0].Index);
            Assert.Equal(0, b.Actors.Breaks[0].By);
            Assert.Equal(WorldBreak.ByPlayer, b.Actors.Breaks[1].By);
            Assert.Equal(3.2f, b.Actors.FullAt, 3);
        }

        [Fact]
        public void AReaderFromBeforeTheLinesLosesNothingElse()
        {
            List<Vector3> truth;
            List<float> times;
            Attempt with = RunWithActors();
            with.Actors = Walk(out truth, out times);
            with.Actors.AddBreak(2f, WorldBreak.Panel, new Vector3(10f, 50f, 1f), 17, Vector3.zero);
            with.Actors.FullAt = 2.9f;
            string text = AttemptFormat.Write(with);
            string old = AttemptFormat.Write(RunWithActors());
            Assert.DoesNotContain("\nx|", old);
            Assert.Contains("\nx|", text);

            // An older reader skips a line whose first field it does not
            // know. Without the new lines, the text is the old writer's,
            // byte for byte: nothing else moved or changed.
            StringBuilder kept = new StringBuilder();
            int skipped = 0;
            foreach (string line in text.Split('\n'))
            {
                if (line.Length == 0) continue;
                string first = line.Split('|')[0];
                if (ActorSet.IsLine(first)) { skipped++; continue; }
                kept.Append(line).Append('\n');
            }
            Assert.True(skipped > 10);
            Assert.Equal(old, kept.ToString());

            // And none of the new first fields is one a reader before them
            // acted on (the list is the format's, as of v0.24.487).
            string[] known = { "anchor", "recorded", "duration", "splits", "route", "loads", "runner", "plane", "flags", "channels",
                               "s", "v", "i", "marks", "e", "b", "l", "anim", "ak", "af", "ay", "ah", "keys", "kc", "qs" };
            foreach (string k in known) Assert.False(ActorSet.IsLine(k), k);
            foreach (string n in new[] { "xs", "x", "xp", "xk", "xf", "xy", "xe", "xl", "xfull", "w" })
            {
                Assert.True(ActorSet.IsLine(n));
                Assert.False(PerfSummary.IsPerfLine(n + "|1|2"));
            }
        }

        [Fact]
        public void AFileWithoutTheLinesHasNoActorsAndBrokenLinesAreSkipped()
        {
            Attempt plain = AttemptFormat.Parse(AttemptFormat.Write(RunWithActors()).Split('\n'));
            Assert.Null(plain.Actors);

            string text = AttemptFormat.Write(RunWithActors()) +
                          "xp|4|1.000|1|2|3|0|0|0\n" +        // no such actor
                          "x|0|0.500|mutant_male|9|\n" +      // a shape that is not there: no animator
                          "xk|0|0.500|0|111|0|1|1|0\n" +      // so no layer to key
                          "xp|0|0.500|1|2|3\n" +              // too short
                          "xe|0\n" +
                          "w|1.000|panel\n" +
                          "x|5|0.500|mutant_male|-1|\n";      // ids count up from 0: skipped
            Attempt a = AttemptFormat.Parse(text.Split('\n'));
            Assert.NotNull(a.Actors);
            Assert.Single(a.Actors.Actors);
            Assert.Equal(-1, a.Actors.Actors[0].Shape);
            Assert.Empty(a.Actors.Actors[0].Pos);
            Assert.Empty(a.Actors.Actors[0].Anim.LayerKeys);
            Assert.Empty(a.Actors.Breaks);
            Assert.Equal(91, a.Samples.Count);
        }

        [Fact]
        public void ASlowFrameDoesNotBendARunningCopy()
        {
            // A cannibal running 13 m/s, read at the end of each frame (in Update it was a
            // frame behind its time, and the copy hopped): three 8 ms frames and a 26 ms
            // one, then a 48 ms one, over and over (PC 2026-12-22).
            RunRecorder rec = new RunRecorder();
            rec.ActorsAtFrameEnd = true;
            ActorSample cannibal = Sample(3, "mutant_male", Vector3.zero, 0f, 111, 0f, 100);
            ActorSample[] buf = { cannibal };
            rec.ActorSource = delegate(bool f, out ActorSample[] samples) { samples = buf; return 1; };
            rec.Arm(Vector3.zero, "spot");
            rec.ForceStart(Vector3.zero);
            float shown = 0f, now = 0f;   // the time of the frame last drawn, and of this one
            for (int i = 0; i < 400; i++)
            {
                float dt = i % 8 == 7 ? 0.048f : i % 4 == 3 ? 0.026f : 0.008f;
                rec.Tick(Vector3.zero, 0f, dt);   // Update
                now += dt;
                shown = now;
                cannibal.P = new Vector3(13f * shown, 0f, 0f);   // the game moves it
                cannibal.Anim.Time[0] = shown;
                rec.ActorsNow();                  // the end of the frame
            }
            ActorTrack a = rec.Finish().Actors.Actors[0];
            for (int k = 1; k < a.Pos.Count; k++)
                Assert.True(Math.Abs(a.Pos[k].V.x - 13f) <= 0.3f, "key " + k + " at " + a.Pos[k].T + " says " + a.Pos[k].V.x + " m/s");
            for (float t = 0.2f; t < now - 0.1f; t += 0.004f)
            {
                Vector3 p;
                Assert.True(a.PositionAt(t, out p));
                Assert.True(Math.Abs(p.x - 13f * t) <= 0.05f, "off by " + (p.x - 13f * t) + " m at " + t);
            }
        }

        [Fact]
        public void RandomSlowFramesDoNotMoveASteadyRunnersCopy()
        {
            // 18 m/s for 200 s, one frame in 30 a slow one (40 to 90 ms) at a random place.
            RunRecorder rec = new RunRecorder();
            rec.ActorsAtFrameEnd = true;
            ActorSample deer = Sample(4, "deer", Vector3.zero, 0f, 111, 0f, 100);
            ActorSample[] buf = { deer };
            rec.ActorSource = delegate(bool f, out ActorSample[] samples) { samples = buf; return 1; };
            rec.Arm(Vector3.zero, "spot");
            rec.ForceStart(Vector3.zero);
            Random rng = new Random(1171);
            double now = 0;
            while (now < 200)
            {
                float dt = rng.Next(30) == 0 ? 0.04f + 0.05f * (float)rng.NextDouble() : 0.008f;
                rec.Tick(Vector3.zero, 0f, dt);
                now = rec.Elapsed;
                deer.P = new Vector3(18f * (float)now, 0f, 0f);
                rec.ActorsNow();
            }
            ActorTrack a = rec.Finish().Actors.Actors[0];
            float worst = 0f;
            for (float t = 0.2f; t < now - 0.2f; t += 0.004f)
            {
                Vector3 p;
                Assert.True(a.PositionAt(t, out p));
                worst = Math.Max(worst, Math.Abs(p.x - 18f * t));
            }
            Assert.True(worst <= 0.06f, "off by " + worst + " m");
        }

        [Fact]
        public void StrippingARunsActorsKeepsEverythingElse()
        {
            string text = "v|3\nxs|1|2|speed\nx|1|mutant_male|0\ns|0.5|1|2|3\nxp|1|0.5|1|2|3\nxfull|71.9\nw|1.5|panel|1|2|3\nxk|1|0.5|9\nend|1\n";
            string bare = ActorSet.StripActors(text);
            Assert.Equal("v|3\ns|0.5|1|2|3\nw|1.5|panel|1|2|3\nend|1\n", bare);
            string more = "v|3\nc|1|2|deer_RAGDOLL\ncn|1|root\nchan|speed\no|1|2|bomb\nyn|0|hit\ny|1|2|0\nce|1|9\nqe|1|9\nm|1|v|Book\nmarks\nquick|1\nend|1\n";
            Assert.Equal("v|3\nchan|speed\nmarks\nquick|1\nend|1\n", ActorSet.StripActors(more));
            Assert.Same(bare, ActorSet.StripActors(bare));                 // nothing to strip: the same text
            Assert.Equal("xray|1\r\nv|3", ActorSet.StripActors("xray|1\r\nx|1|a\r\nv|3"));   // not every x word, and CRLF
        }

        [Fact]
        public void AtTheFramesEndNothingIsReadInTick()
        {
            // A deer at 18 m/s: read once a frame, at its end, at that frame's time.
            RunRecorder rec = new RunRecorder();
            rec.ActorsAtFrameEnd = true;
            int reads = 0;
            ActorSample deer = Sample(4, "deer", Vector3.zero, 0f, 111, 0f, 100);
            ActorSample[] buf = { deer };
            rec.ActorSource = delegate(bool f, out ActorSample[] samples) { reads++; samples = buf; return 1; };
            rec.Arm(Vector3.zero, "spot");
            rec.ForceStart(Vector3.zero);
            float now = 0f;
            for (int i = 0; i < 400; i++)
            {
                float dt = i % 8 == 7 ? 0.048f : i % 4 == 3 ? 0.026f : 0.008f;
                rec.Tick(Vector3.zero, 0f, dt);
                Assert.Equal(i, reads);
                now += dt;
                deer.P = new Vector3(18f * now, 0f, 0f);
                rec.ActorsNow();
                rec.ActorsNow();   // twice in a frame reads once
                Assert.Equal(i + 1, reads);
            }
            ActorTrack a = rec.Finish().Actors.Actors[0];
            for (float t = 0.2f; t < now - 0.1f; t += 0.004f)
            {
                Vector3 p;
                Assert.True(a.PositionAt(t, out p));
                Assert.True(Math.Abs(p.x - 18f * t) <= 0.05f, "off by " + (p.x - 18f * t) + " m at " + t);
            }
        }

        [Fact]
        public void ASuddenStopOrStartIsNotMadeUpInOneFrame()
        {
            // Runs 13 m/s, stops dead for half a second, runs again, with a 45 ms frame at the stop.
            RunRecorder rec = new RunRecorder();
            rec.ActorsAtFrameEnd = true;
            ActorSample c = Sample(3, "mutant_male", Vector3.zero, 0f, 111, 0f, 100);
            ActorSample[] buf = { c };
            rec.ActorSource = delegate(bool f, out ActorSample[] samples) { samples = buf; return 1; };
            rec.Arm(Vector3.zero, "spot");
            rec.ForceStart(Vector3.zero);
            float now = 0f, x = 0f;
            for (int i = 0; i < 300; i++)
            {
                float dt = i == 125 ? 0.045f : 0.008f;
                rec.Tick(Vector3.zero, 0f, dt);
                if (now < 1f || now >= 1.5f) x += 13f * dt;
                now += dt;
                c.P = new Vector3(x, 0f, 0f);
                rec.ActorsNow();
            }
            ActorTrack a = rec.Finish().Actors.Actors[0];
            Vector3 was;
            Assert.True(a.PositionAt(0.2f, out was));
            float worst = 0f;
            for (float t = 0.204f; t < now - 0.1f; t += 0.004f)
            {
                Vector3 p;
                Assert.True(a.PositionAt(t, out p));
                worst = Math.Max(worst, Math.Abs(p.x - was.x));
                was = p;
            }
            // 4 ms at 13 m/s is 5 cm; nothing like the 0.3 to 0.95 m of one made-up frame.
            Assert.True(worst <= 0.15f, "a step of " + worst + " m in 4 ms");
        }

        [Fact]
        public void OverAFreezeTheCopyGoesBetweenTheKeysNotAhead()
        {
            // The boss at 21.9 m/s, then the game froze 168 ms while she turned back (PC
            // 2026-12-22: the copy ran 3 m past and snapped back).
            ActorTrack a = new ActorTrack();
            ActorPosKey k;
            k.T = 1.794f; k.P = new Vector3(-396.6f, 0f, 0f); k.V = new Vector3(21.9f, 0f, 0f); a.Pos.Add(k);
            k.T = 1.962f; k.P = new Vector3(-396.45f, 0f, 0f); k.V = new Vector3(0.9f, 0f, 0f); a.Pos.Add(k);
            for (float t = 1.794f; t <= 1.962f; t += 0.004f)
            {
                Vector3 p;
                Assert.True(a.PositionAt(t, out p));
                Assert.True(p.x >= -396.61f && p.x <= -396.44f, "at " + t + " the copy is at " + p.x);
            }
        }

        // The biggest move of the copy in one 4 ms step between two keys.
        private static float BiggestStep(ActorTrack a, float from, float to)
        {
            Vector3 was;
            a.PositionAt(from, out was);
            float worst = 0f;
            for (float t = from + 0.004f; t <= to + 0.01f; t += 0.004f)   // past the second key
            {
                Vector3 p;
                a.PositionAt(t, out p);
                worst = Math.Max(worst, (p - was).magnitude);
                was = p;
            }
            return worst;
        }

        private static ActorTrack Two(float t0, Vector3 p0, Vector3 v0, float t1, Vector3 p1, Vector3 v1)
        {
            ActorTrack a = new ActorTrack();
            ActorPosKey k;
            k.T = t0; k.P = p0; k.V = v0; a.Pos.Add(k);
            k.T = t1; k.P = p1; k.V = v1; a.Pos.Add(k);
            return a;
        }

        [Fact]
        public void ATurnDuringAFreezeDoesNotSnap()
        {
            // 21.9 m/s, a 168 ms freeze, and she comes out of it having turned 90 degrees,
            // or right back: wherever she could have got to, the copy goes there evenly.
            Vector3 v = new Vector3(21.9f, 0f, 0f);
            ActorTrack side = Two(1f, Vector3.zero, v, 1.168f, new Vector3(1.8f, 0f, 1.8f), new Vector3(0f, 0f, 21.9f));
            ActorTrack back = Two(1f, Vector3.zero, v, 1.168f, new Vector3(-0.2f, 0f, 0f), new Vector3(-21.9f, 0f, 0f));
            Assert.True(BiggestStep(side, 1f, 1.168f) < 0.2f, "a step of " + BiggestStep(side, 1f, 1.168f));
            Assert.True(BiggestStep(back, 1f, 1.168f) < 0.2f, "a step of " + BiggestStep(back, 1f, 1.168f));
        }

        [Fact]
        public void ARunnerPlacedSomewhereElseStillJumps()
        {
            // 13 m/s and then 5 m to the side of where it would be: not somewhere it ran to,
            // 0.3 s after the last key or 0.8 s.
            Vector3 v = new Vector3(13f, 0f, 0f);
            ActorTrack soon = Two(1f, Vector3.zero, v, 1.3f, new Vector3(3.9f, 0f, 5f), v);
            ActorTrack late = Two(1f, Vector3.zero, v, 1.8f, new Vector3(10.4f, 0f, 5f), v);
            Assert.True(BiggestStep(soon, 1f, 1.3f) > 4.5f, "slid: " + BiggestStep(soon, 1f, 1.3f));
            Assert.True(BiggestStep(late, 1f, 1.8f) > 4.5f, "slid: " + BiggestStep(late, 1f, 1.8f));
        }

        [Fact]
        public void AStopInALongerGapIsTakenUpInTheLastQuarterSecond()
        {
            // Keys 0.4 s apart and he stopped somewhere in between (a freeze, or a stop
            // the next reading caught). Where is not recorded, so the copy keeps its
            // recorded place until a quarter second before the second key and then goes
            // there evenly: no step in one frame, whichever of the two it was.
            Vector3 v = new Vector3(13f, 0f, 0f);
            ActorTrack a = Two(1f, Vector3.zero, v, 1.4f, new Vector3(2.6f, 0f, 0f), Vector3.zero);
            Vector3 p;
            Assert.True(a.PositionAt(1.14f, out p));
            Assert.True(Math.Abs(p.x - 13f * 0.14f) < 0.01f, "off by " + (p.x - 13f * 0.14f));
            Assert.True(BiggestStep(a, 1f, 1.4f) < 0.1f, "a step of " + BiggestStep(a, 1f, 1.4f));
        }

        [Fact]
        public void AfterAFreezeTheKeyDoesNotRunOnTheOldWay()
        {
            // Running +x at 4 m/s, a 0.3 s freeze in which he turned back, then -x.
            ActorTrack a = new ActorTrack();
            float t = 0f; float x = 0f;
            for (int i = 0; i < 10; i++) { a.AddPosition(t, new Vector3(x, 0f, 0f)); t += 1f / 30f; x += 4f / 30f; }
            t += 0.3f; x += 0.6f;                                    // the freeze: 0.6 m further when read again
            int before = a.Pos.Count;
            a.AddPosition(t, new Vector3(x, 0f, 0f));
            Assert.Equal(before + 1, a.Pos.Count);
            Assert.Equal(Vector3.zero, a.Pos[a.Pos.Count - 1].V);     // where he is, not which way
            float tFreeze = t;
            for (int i = 0; i < 6; i++) { t += 1f / 30f; x -= 4f / 30f; a.AddPosition(t, new Vector3(x, 0f, 0f)); }
            // The next key has the new way, from readings after the freeze alone.
            ActorPosKey next = a.Pos[before + 1];
            Assert.True(next.V.x < -3f && next.V.x > -5f, "speed " + next.V.x);
            // And the copy is never further than a tick's travel from where he was.
            Vector3 p;
            float worst = 0f, xx = x + 6 * 4f / 30f;
            for (int i = 1; i <= 6; i++)
            {
                float tt = tFreeze + i / 30f; xx -= 4f / 30f;
                Assert.True(a.PositionAt(tt, out p));
                worst = Math.Max(worst, Math.Abs(p.x - xx));
            }
            Assert.True(worst < 0.2f, "off by " + worst);
        }

        [Theory]
        [InlineData(4f, 0.16f)]
        [InlineData(8f, 0.16f)]
        [InlineData(8f, 0.3f)]
        public void TwoLongFramesInARowDoNotLeaveTheCopyBehind(float speed, float second)
        {
            // A straight run, a 0.3 s freeze, then another long frame right after it.
            ActorTrack a = new ActorTrack();
            float t = 0f;
            for (int i = 0; i < 19; i++) { a.AddPosition(t, new Vector3(speed * t, 0f, 0f)); t += 1f / 30f; }
            t += 0.3f;
            int keys = a.Pos.Count;
            a.AddPosition(t, new Vector3(speed * t, 0f, 0f));
            Assert.Equal(keys + 1, a.Pos.Count);   // the freeze's reading is keyed: the case that snapped
            t += second; a.AddPosition(t, new Vector3(speed * t, 0f, 0f));
            float from = t;
            for (int i = 0; i < 10; i++) { t += 1f / 30f; a.AddPosition(t, new Vector3(speed * t, 0f, 0f)); }
            Assert.True(BiggestStep(a, from - second, t) < 0.3f, "a step of " + BiggestStep(a, from - second, t));
        }

        [Fact]
        public void AtFiveFramesASecondOnlyTheFirstKeyStandsStill()
        {
            ActorTrack a = new ActorTrack();
            for (int i = 0; i < 20; i++) a.AddPosition(i * 0.2f, new Vector3(i * 0.2f * 4f, 0f, 0f));
            int still = 0;
            for (int i = 1; i < a.Pos.Count; i++) if (a.Pos[i].V.sqrMagnitude == 0f) still++;
            Assert.True(still <= 1, still + " standing keys");
            Assert.True(a.Pos.Count < 20, a.Pos.Count + " keys");
        }

        [Fact]
        public void ASlowFrameIsNotAFreeze()
        {
            // 20 fps readings (50 ms apart) keep their two-reading speed.
            ActorTrack a = new ActorTrack();
            for (int i = 0; i < 10; i++) a.AddPosition(i * 0.05f, new Vector3(i * 0.05f * 4f, 0f, 0f));
            a.AddPosition(0.5f, new Vector3(2f, 0f, 3f));   // a turn: a key
            Assert.True(a.Pos[a.Pos.Count - 1].V.sqrMagnitude > 1f);
        }

        [Fact]
        public void AnActorPlacedSomewhereElseStillJumps()
        {
            ActorTrack a = new ActorTrack();
            ActorPosKey k;
            k.T = 0f; k.P = Vector3.zero; k.V = Vector3.zero; a.Pos.Add(k);
            k.T = 1f; k.P = new Vector3(30f, 0f, 0f); k.V = new Vector3(450f, 0f, 0f); a.Pos.Add(k);
            Vector3 p;
            Assert.True(a.PositionAt(0.99f, out p));
            Assert.True(p.x < 0.01f, "slid to " + p.x);
        }

        [Fact]
        public void TheRecorderAsksEveryFrameAndRecordsBreaksOnlyWhileRunning()
        {
            RunRecorder rec = new RunRecorder();
            ActorSample cannibal = Sample(3, "mutant_male", new Vector3(2f, 0f, 0f), 0f, 111, 0f, 100);
            ActorSample[] buf = { cannibal };
            int asked = 0, full = 0;
            rec.ActorSource = delegate(bool f, out ActorSample[] samples)
            {
                asked++;
                if (f) full++;
                samples = buf;
                return 1;
            };
            Assert.False(rec.RecordBreak(WorldBreak.Panel, Vector3.zero, 1));
            rec.Arm(Vector3.zero, "spot");
            rec.ForceStart(Vector3.zero);
            for (int i = 0; i < 120; i++)
            {
                cannibal.P = new Vector3(2f + i * 0.01f, 0f, 0f);
                rec.Tick(Vector3.zero, 0f, 1f / 120f);
            }
            Assert.Equal(120, asked);
            Assert.InRange(full, 24, 32);   // 30 Hz of 120 frames, give or take the float sum
            Assert.True(rec.RecordBreak(WorldBreak.Panel, new Vector3(3f, 0f, 0f), 12));
            Attempt done = rec.Finish();
            Assert.Single(done.Actors.Actors);
            Assert.Single(done.Actors.Breaks);
            Assert.Equal(0, done.Actors.Breaks[0].By);
            Assert.Equal(float.MaxValue, done.Actors.Actors[0].GoneAt);

            // With no source and no break, a run has no actor set at all.
            RunRecorder plain = new RunRecorder();
            plain.Arm(Vector3.zero, "spot");
            plain.ForceStart(Vector3.zero);
            plain.Tick(Vector3.zero, 0f, 0.1f);
            Assert.Null(plain.Finish().Actors);
        }
    }
}
