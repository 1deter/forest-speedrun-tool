using System;
using System.Linq;
using System.Text;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    /// Data/SceneLines: how the runner and the world looked, written while the recorder still fills it (T-1292).
    public class SceneLinesTests
    {
        /// Goes on with a run as the recorder does it, frame by frame, `each` after every one.
        private static Attempt Recorded(float seconds, Action<Attempt> each)
        {
            System.Random r = new System.Random(3);
            Func<float, float> n = f => (float)((r.NextDouble() - 0.5) * f);
            Attempt a = new Attempt { AnchorLabel = "seg-1", Duration = seconds };
            HeldFxSample held = new HeldFxSample();
            BodyLookSample look = new BodyLookSample();
            HeldUpgradeSample stuck = new HeldUpgradeSample();
            HeldViewSample shows = new HeldViewSample();
            UpgradePiece[] pieces = new UpgradePiece[0];
            PartTrack door = null, splinter = null, lift = null, lid = null, lamp = null;
            Vector3 p = new Vector3(100, 40, -200);
            int frame = 0;
            for (float t = 0; t < seconds; t = ++frame / 30f)
            {
                p += new Vector3(n(0.4f), n(0.1f), n(0.4f));
                a.Samples.Add(new RunSample { T = t, P = p, Speed = 3 });
                int f = frame % 240, round = frame / 240;
                if (frame == 50)   // the arms are there a while after the start: theirs waits for them
                {
                    a.Anim = new AnimTrack(1, new[] { "speed" }) { Fx = new HeldFxTrack(), Look = new BodyLookTrack(), Upgrades = new HeldUpgradeTrack(), View = new HeldViewTrack() };
                }
                if (frame >= 50)
                {
                    if (frame == 700) a.Anim.LayerKeys.Add(new AnimLayerKey { T = t, S = new AnimLayerState { Hash = 5 } });
                    held.Clear();
                    held.Add("-3/Flame | " + round, f > 40 && f < 90 ? HeldFxTrack.Active | HeldFxTrack.Lit : 0, f / 240f);
                    held.Add("80/Axe", HeldFxTrack.Shown, -1f);
                    a.Anim.Fx.Add(t, held);
                    look.Count = 0;
                    look.Add("-1/Tops/shirt" + round, f < 200, "shirt" + f / 60, "cloth,mud" + round, new[] { f / 240f, 0f, 0f, 0f, 1f, 1f, 1f });
                    a.Anim.Look.Add(t, look);
                    if (f == 60) pieces = round % 3 == 0 ? new UpgradePiece[0]
                                        : pieces.Concat(new[] { Piece("feather", n(1)), Piece("feather", n(1)), Piece("tooth", n(1)) }).ToArray();
                    stuck.Clear();
                    stuck.Add("80/Axe", pieces);
                    a.Anim.Upgrades.Add(t, stuck);
                    shows.Clear();
                    if (f > 20 && f < 120) shows.Clip("80/Axe", f < 60 ? "77" : "-78", f / 60f, 2f);
                    if (f > 90) shows.Clip("81/Bow | " + round, "5", n(3), 1f);
                    shows.Map = f > 120 && f < 200;
                    shows.Drawn = new[] { 1u << f / 30, (uint)round };
                    shows.MapPlace = new Vector3(0, f / 100, 0);
                    shows.Film = f > 200 ? "Films/" + round : "";
                    a.Anim.View.Add(t, shows);
                }
                if (a.BodyLag == null) a.BodyLag = new BodyLagTrack();
                if (f > 30) a.BodyLag.Add(t, f < 200 ? new Vector3(n(0.8f), n(0.1f), n(0.8f)) : Vector3.zero);
                if (a.Screen == null) a.Screen = new ScreenFxTrack();
                a.Screen.Add(t, new ScreenFxState { View = f > 160 && f < 190 ? 70f : 95f, Blood = f < 50 ? f / 50f : 0f, InWater = f > 100 && f < 150, WaterLevel = 41.5f, Shake = f > 200 && f < 220 ? new Vector3(n(1), n(1), 0) : Vector3.zero });
                if (frame > 200)
                {
                    if (a.Sky == null) a.Sky = new SkyTrack();
                    a.Sky.Read(t, SkyTrack.Clock, (350f + t) % 360f);
                    a.Sky.Read(t, SkyTrack.Sun, (347f + t * 0.9f) % 360f);
                    a.Sky.Read(t, SkyTrack.Wind, n(2));
                    if (frame > 900) a.Sky.Read(t, SkyTrack.Fog, 300 + n(100));
                    a.Sky.Weather(t, f < 120 ? "Raining" : "None", "Light");
                }
                if (a.World == null) a.World = new WorldSet();
                if (frame % 17 == 0) a.World.Add(t, WorldMark.Tree, p, "tree | " + frame, "1,0,0,0");
                if (a.Scene == null) a.Scene = new SceneSet();
                SceneSet s = a.Scene;
                if (f % 40 == 0)
                {
                    SceneThing thing = s.Begin("Ex_Wall " + round, t, f % 80 == 0, p, Turn.None);
                    int g = s.Group(thing.Id, p, new[] { 20f, 70.5f }), m = s.Mesh("log|" + f, 282, new Vector3(1, n1(f), 1)), l = s.Look(new[] { "MainLog", "Bark " + f }, 21, 1, f % 3 == 0);
                    if (f % 80 == 0) s.Level(g, t, f % 3);
                    int c = s.Piece(thing.Id, m, f % 80 == 0 ? g : -1, f % 2);
                    s.Key(new SceneKey { T = t, Piece = c, Look = l, P = p, R = Turn.None, S = f % 80 == 0 ? new Vector3(1, 1, 1) : new Vector3(1, 0.5f, 1), Bones = f % 120 == 0 ? new[] { new HungBone { P = p, Euler = new Vector3(0, 90, 0), Scale = new Vector3(1, 1, 1) } } : null });
                }
                else if (f % 7 == 0 && s.Pieces.Count > 0) s.Key(new SceneKey { T = t, Piece = f % s.Pieces.Count, Look = f % 21 == 0 ? -1 : 0, P = p, R = Turn.None, S = new Vector3(1, 1, 1) });
                if (s.Things.Count > 0 && f % 13 == 0) s.Things[s.Things.Count - 1].Way.Add(t, p + new Vector3(f, 0, 0), Turn.None);
                if (f % 40 == 39) s.Gone(s.Things[s.Things.Count - 1], t);
                if (a.Parts == null) a.Parts = new PartSet();
                if (f == 10 && door == null) { door = a.Parts.Begin(t, PartTrack.Share, "Door", "leaf", "Cave/Door", p, Turn.None); lamp = a.Parts.Begin(t, PartTrack.Switch, "Lamp", "l", "", p, Turn.None); lid = a.Parts.Begin(t, PartTrack.Clip, "Case", "lid", "a", p, Turn.None); }
                if (door != null && f < 60) { door.Line.Add(t, f / 60f); lamp.AddStep(t, f / 20); lid.AddClip(t, "open " + round, f / 50f + n(0.4f), 1f); }
                if (f == 60) { lid.HoldClip(t); door.End(); }
                if (f == 70) { splinter = a.Parts.Begin(t, PartTrack.Piece, "Wall", "bit" + round, "", p, Turn.None); lift = a.Parts.Begin(t, PartTrack.Move, "Lift", "car", "", p, Turn.None); }
                if (splinter != null && f > 70 && f < 130) { splinter.Way.Add(t, p + new Vector3(0, n(1), 0), new Turn(n(1), 0, 0, 1)); lift.Way.Add(t, p, Turn.None); }
                if (splinter != null && f == 130 && round % 2 == 0) { splinter.Until = t; splinter.End(); }
                each(a);
            }
            a.Sky.End();
            a.Parts.End();
            a.Scene.End();
            return a;
        }

        private static float n1(int f) { return f * 0.125f; }

        private static UpgradePiece Piece(string name, float x) { return new UpgradePiece(name, new[] { x, 0.12345f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 1f }); }

        private static string Sorted(string text) { return string.Join("\n", text.Split('\n').OrderBy(l => l, StringComparer.Ordinal)); }

        [Theory]
        [InlineData(5.0)]
        [InlineData(0.02)]
        public void ComeBackFromARunPackedWhileItWasPlayed(double ms)
        {
            LiveRunPack live = null;
            Attempt a = Recorded(60, run => { if (live == null) live = new LiveRunPack(run); live.Go(ms); });
            Assert.True(live.Begun);
            byte[] packed = live.Finish().Packed();
            string once = AttemptFormat.Write(a);
            Assert.Equal(once, AttemptFormat.Write(AttemptReader.Read(packed, int.MaxValue)));
            Assert.Equal(Sorted(once), Sorted(Encoding.UTF8.GetString(RunPack.Unpack(packed, int.MaxValue))));
            foreach (string kind in "hp hs la lp lk ls hc hu ha hm hv bl sx wc ww wm wp wk we nm nl nt ng nv np nk nw ne".Split(' ')) Assert.Contains("\n" + kind + "|", once);
        }

        /// Cut anywhere, the lines of a pass can be read: no name stands after what speaks of it.
        [Theory]
        [InlineData(1)]
        [InlineData(300)]
        public void SmallPiecesGiveTheSameRun(int bytes)
        {
            AttemptLines lines = null;
            RunText text = new RunText(1024);
            Attempt a = Recorded(40, run =>
            {
                if (lines == null) lines = new AttemptLines(run);
                for (int i = 0; i < 4; i++) lines.Some(text, bytes, false);
            });
            while (!lines.Some(text, bytes, true)) { }
            lines.All(text);
            Attempt back = AttemptFormat.Parse(("anchor|seg-1\nduration|40\n" + text).Split('\n'));
            Assert.Equal(AttemptFormat.Write(AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n'))), AttemptFormat.Write(back));
        }

        /// The finish has only the last pass left to write, however long the run was.
        [Fact]
        public void AlmostNothingIsLeftForTheFinish()
        {
            AttemptLines lines = null;
            RunText text = new RunText(1024);
            int before = 0;
            Recorded(60, run =>
            {
                if (lines == null) lines = new AttemptLines(run);
                before = text.Length;
                while (!lines.Some(text, 10000, false)) { }
            });
            int written = text.Length;
            lines.All(text);
            Assert.True(text.Length - written < 1500, (text.Length - written) + " bytes left after " + written + " (the frame before: " + (written - before) + ")");
        }
    }
}
