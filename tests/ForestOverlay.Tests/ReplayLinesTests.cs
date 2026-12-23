using System;
using System.Linq;
using System.Text;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    /// Data/ReplayLines: what a replay shows beside the runner, written while the recorder still fills it.
    public class ReplayLinesTests
    {
        /// Goes on with a run as the recorder does it, frame by frame, `each` after every one.
        private static Attempt Recorded(float seconds, Action<Attempt> each)
        {
            System.Random r = new System.Random(3);
            Func<float, float> n = f => (float)((r.NextDouble() - 0.5) * f);
            Attempt a = new Attempt { AnchorLabel = "seg-1", Duration = seconds };
            PropSet props = a.Props = new PropSet();
            SoundSet sounds = a.Sounds = new SoundSet();
            BodySet bodies = a.Bodies = new BodySet();
            PromptSet prompts = a.Prompts = new PromptSet();
            MenuTrack menus = a.Menus = new MenuTrack();
            BagTrack bag = a.Bag = new BagTrack();
            UiTrack ui = a.Ui = new UiTrack();
            SignSet signs = a.Signs = new SignSet();
            SignTrack house = null;
            int title = -1;
            BodyTrack body = null;
            PromptTrack prompt = null;
            BagPart stick = null;
            int running = -1;
            Vector3 p = new Vector3(100, 40, -200);
            int frame = 0;
            for (float t = 0; t < seconds; t = ++frame / 30f)
            {
                p += new Vector3(n(0.4f), n(0.1f), n(0.4f));
                a.Samples.Add(new RunSample { T = t, P = p, Speed = 3 });
                int f = frame % 240;
                int key = 1 + frame / 240;
                if (f < 100)
                {
                    props.Read(t, key, "Bomb_Timed", p + new Vector3(n(3), 1, 0), new Turn(n(1), n(1), 0, 1));
                    props.State(t, key, 5, (ulong)(frame / 20 % 32));
                }
                if (f == 100 && key % 3 != 0) props.Blast(t, "Bomb | Timed", p, key);
                if (f == 100 && key % 3 == 0) props.Leave(t, key, PropTrack.Gone);
                if (frame % 13 == 0) sounds.Add(t, "event:/player/step" + frame % 7, false, p);
                if (f == 5) running = sounds.Add(t, "event:/fire/fuse" + key % 2, true, p);
                if (f > 5) sounds.Move(running, t, p + new Vector3(f * 0.1f, 0, 0));
                if (f == 170) sounds.Stop(running, t);
                if (f == 30) { body = bodies.Add(t, "deer_RAGDOLL", new[] { "root", "neck", "leg#1" }); bodies.Look(body, t, "1;1;fur"); }
                if (body != null && f > 30 && f < 80)
                    bodies.Read(body, t, new[] { p, new Vector3(0, 1, 0), new Vector3(1, 0, 0) }, new[] { new Turn(n(1), 0, 0, 1), new Turn(0, f > 60 ? n(1) : 0, 0, 1), Turn.None });
                if (body != null && f == 90) { bodies.Look(body, t, "1;1;skinned"); bodies.Blood(body, t, new Turn(1, 0, 0.5f, 0)); }
                if (body != null && f == 200 && key % 2 == 0) bodies.Gone(body, t);
                if (f == 20) prompt = prompts.Add(t, "Take", "E", 1, p, 0.2f, 1.45f, 1000f, Vector3.zero, 0.00123f);
                if (prompt != null && f > 20 && f < 120) { prompt.Size = 0.002f * Math.Min(1f, (f - 20) / 80f); prompts.Move(prompt, t, p); }   // it grows in
                if (prompt != null && f > 40 && f < 90) prompts.Hold(prompt, t - (f - 40) / 30f, t, (f - 40) / 50f);   // a bar that goes on for longer than a pass
                if (prompt != null && f == 150 && key % 4 != 0) prompts.Gone(prompt, t);
                menus.Set(t, MenuTrack.View, f > 100 && f < 200 ? "Inventory" : "");
                if (f > 100 && f < 200) menus.Point(t, n(1), n(1)); else menus.PointOff(t);
                if (f == 110) { stick = bag.Add(key % 2 == 0 ? 0u : 0xdeadbeefu, "stick:" + key); bag.Look(t, stick, bag.Name("stick" + key).ToString()); }
                if (f > 110 && f < 130) bag.Place(t, t - 0.03f, stick, new Vector3(n(1), 0, 0), Turn.None, new Vector3(1, 1, 1));
                if (f == 199) bag.Look(t, stick, "");
                if (f == 113) { if (title < 0 || key % 2 == 0) title = ui.Add(UiTrack.Item, (uint)key); ui.Place(t, UiTrack.Item, new Vector3(n(1), n(1), 2)); }
                if (f >= 113 && f < 160 && f % 9 == 0) ui.Draw(t, title, new UiState { Text = "Stick | " + frame / 9 % 4 + "\nof", Pic = "a", W = f, H = 20, Sx = 1, Sy = 1, Color = 0xff00ff80 });
                if (f == 160) ui.Hide(t, title);
                if (f == 60) house = signs.Add(t, signs.Look(new[] { new SignPiece { Texture = "Home" + key % 3, W = 0.05f, H = 0.05f, Color = 0xffffff32u } }), p);
                if (house != null && f > 60 && f < 180) signs.Move(house, t, f < 120 ? p : p + new Vector3(0, f * 0.5f, 0), 10f);
                if (house != null && f == 180 && key % 5 != 0) { signs.Gone(house, t); house = null; }
                each(a);
            }
            props.End();
            each(a);
            return a;
        }

        /// Without what only a run written in pieces has: a prompt's later size.
        private static string NoSize(string text)
        {
            return string.Join("\n", text.Split('\n').Where(l => !l.StartsWith("qz|")).Select(l => { string[] p = l.Split('|'); if (p[0] == "q") p[12] = ""; return string.Join("|", p); }));
        }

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
            Assert.Equal(Sorted(NoSize(once)), Sorted(NoSize(Encoding.UTF8.GetString(RunPack.Unpack(packed, int.MaxValue)))));
            foreach (string kind in "o op os oe ob y yn yp ye c cn cb cl cd ce q qp qf qe m g gn gm gp u uw us up".Split(' ')) Assert.Contains("\n" + kind + "|", once);
        }

        /// Cut anywhere, the lines of a pass can be read: nothing stands before what it needs.
        [Theory]
        [InlineData(1)]
        [InlineData(300)]
        public void SmallPiecesGiveTheSameRun(int bytes)
        {
            AttemptLines lines = null;
            RunText text = new RunText(1024);
            Attempt a = Recorded(30, run =>
            {
                if (lines == null) lines = new AttemptLines(run);
                for (int i = 0; i < 3; i++) lines.Some(text, bytes, false);
            });
            while (!lines.Some(text, bytes, true)) { }
            lines.All(text);
            Attempt back = AttemptFormat.Parse(("anchor|seg-1\nduration|30\n" + text).Split('\n'));
            Assert.Equal(AttemptFormat.Write(AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n'))), AttemptFormat.Write(back));
        }

        /// The bar of a held prompt waits; a thing that is over is not looked at again.
        [Fact]
        public void AHeldBarWaitsAndWhatIsOverCostsNothing()
        {
            Attempt a = new Attempt { Prompts = new PromptSet() };
            PromptTrack q = a.Prompts.Add(1f, "Take", "E", 1, Vector3.zero, 0f, 1f, 2f, Vector3.zero, 1f);
            AttemptLines lines = new AttemptLines(a);
            RunText text = new RunText(64);
            a.Prompts.Hold(q, 2f, 3f, 0.5f);
            Assert.True(lines.Some(text, 10000, false));
            Assert.DoesNotContain("qf|", text.ToString());
            a.Prompts.Hold(q, 2f, 4f, 1f);
            q.Size = 2f;
            a.Prompts.Gone(q, 4.1f);
            Assert.True(lines.Some(text, 10000, false));
            Assert.EndsWith("qf|0|2.000|4.000|1.000\nqz|0|2\nqe|0|4.100\n", text.ToString());
            int length = text.Length;
            Assert.True(lines.Some(text, 1, true));   // one byte's worth of work is enough for a pass
            Assert.Equal(length, text.Length);
        }
    }
}
