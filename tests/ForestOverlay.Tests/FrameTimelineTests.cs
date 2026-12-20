using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class FrameTimelineTests
    {
        // 1000 ticks a second: one tick = 1 ms.
        private const long Freq = 1000;

        // One frame ending at `t0 + 20`: waiting 2, to Update 1, Update 5,
        // to render 1, main camera 6 (+2 after), HUD 1 (+2 after, OnGUI).
        private static void Frame(FrameTimeline t, long t0, int main, int hud, bool physics)
        {
            t.FrameStart(t0 + 2, t0 + 3);
            if (physics) t.FixedStep(t0 + 3);
            t.Update(t0 + 3);
            t.LateUpdate(t0 + 8);
            t.PreCull(main, t0 + 9);
            t.PostRender(main, t0 + 15);
            t.PreCull(hud, t0 + 17);
            t.PostRender(hud, t0 + 18);
            t.EndOfFrame(t0 + 20);
        }

        [Fact]
        public void SplitsAFrameIntoPhasesAndCameras()
        {
            FrameTimeline t = new FrameTimeline();
            int main = t.AddCamera(10, "MainCamNew");
            int hud = t.AddCamera(20, "Camera_HUD");
            t.EndOfFrame(0);
            Frame(t, 0, main, hud, false);
            Frame(t, 20, main, hud, true);

            Assert.Equal(2, t.Frames);
            var lines = t.Report(1f, Freq, 5);
            Assert.Equal(2, lines.Count);
            Assert.Equal("Frame (1 s, 2 frames): 20.00 ms/frame = waiting 2.00 (GPU / render thread / present)" +
                         " + start to Update 1.00 (1.00 without a physics step, 1.00 with, 50% of frames)" +
                         " + Update to LateUpdate 5.00 + to rendering 1.00 + cameras and OnGUI 11.00", lines[0]);
            Assert.Equal("cameras: MainCamNew 6.00 +2.00 after, Camera_HUD 1.00 +2.00 after", lines[1]);
        }

        [Fact]
        public void KeepsTheLastFinishedFramesWorkAndTheWaitAfterIt()
        {
            FrameTimeline t = new FrameTimeline();
            int main = t.AddCamera(10, "Main");
            int hud = t.AddCamera(20, "HUD");
            float w, p, s, r; bool step;
            Assert.False(t.LastPhases(Freq, out w, out p, out s, out r, out step));
            t.EndOfFrame(0);
            Assert.False(t.HasLastFrame);   // an end of frame alone finished no frame
            Frame(t, 0, main, hud, true);    // frame 0 (a physics step): start 2, end 20
            Assert.True(t.HasLastFrame);
            // before the next frame's start is seen there is no wait to pair with it
            Assert.False(t.LastPhases(Freq, out w, out p, out s, out r, out step));
            t.FrameStart(25, 26);            // the next frame starts 5 after the end: the wait after frame 0
            Assert.True(t.LastPhases(Freq, out w, out p, out s, out r, out step));
            Assert.Equal(5f, w); Assert.Equal(1f, p); Assert.Equal(5f, s); Assert.Equal(12f, r); Assert.True(step);
            Assert.Equal(23f, w + p + s + r);   // start 2 to start 25 = the engine's delta for frame 0
            // the next frame, then the wait after it
            t.Update(26); t.LateUpdate(31); t.PreCull(main, 32); t.PostRender(main, 38); t.EndOfFrame(40);
            t.FrameStart(43, 44);
            Assert.True(t.LastPhases(Freq, out w, out p, out s, out r, out step));
            Assert.Equal(3f, w); Assert.False(step);
            Assert.Equal(0f, p); Assert.Equal(6f, s);   // no step: start to Update (1) joins the scripts (5)
            // a window reset keeps the last frame
            t.Reset();
            Assert.True(t.HasLastFrame);
        }

        [Fact]
        public void PhaseTotalsAreTheSameWithOrWithoutCameraMarks()
        {
            FrameTimeline withCams = new FrameTimeline();
            FrameTimeline without = new FrameTimeline();
            int main = withCams.AddCamera(10, "Main");
            int hud = withCams.AddCamera(20, "HUD");
            withCams.EndOfFrame(0); without.EndOfFrame(0);
            for (int f = 0; f < 3; f++)
            {
                long t0 = f * 20;
                bool fixedStep = f == 1;
                Frame(withCams, t0, main, hud, fixedStep);
                // the run file: no PreCull / PostRender
                without.FrameStart(t0 + 2, t0 + 3);
                if (fixedStep) without.FixedStep(t0 + 3);
                without.Update(t0 + 3);
                without.LateUpdate(t0 + 8);
                without.EndOfFrame(t0 + 20);
            }
            Assert.Equal(withCams.Frames, without.Frames);
            Assert.Equal(withCams.WaitMs(Freq), without.WaitMs(Freq), 3);
            Assert.Equal(withCams.FrameMs(Freq), without.FrameMs(Freq), 3);
            string a = withCams.Report(1f, Freq, 5)[0], b = without.Report(1f, Freq, 5)[0];
            // same waiting / start to Update / Update; render split differs (to rendering + cameras)
            Assert.Equal(a.Substring(0, a.IndexOf(" + to rendering")), b.Substring(0, b.IndexOf(" + to rendering")));
            // LastPhases: the same four numbers
            withCams.FrameStart(65, 66); without.FrameStart(65, 66);
            float w1, p1, s1, r1, w2, p2, s2, r2; bool st1, st2;
            Assert.True(withCams.LastPhases(Freq, out w1, out p1, out s1, out r1, out st1));
            Assert.True(without.LastPhases(Freq, out w2, out p2, out s2, out r2, out st2));
            Assert.Equal(w1, w2); Assert.Equal(p1, p2); Assert.Equal(s1, s2); Assert.Equal(r1, r2); Assert.Equal(st1, st2);
            Assert.Equal(12f, r2);
        }

        [Fact]
        public void ACameraRenderedInsideAnotherIsChargedToItself()
        {
            FrameTimeline t = new FrameTimeline();
            int main = t.AddCamera(1, "Main");
            int refl = t.AddCamera(2, "Reflection");
            t.EndOfFrame(0);
            t.FrameStart(0, 0);
            t.Update(0);
            t.LateUpdate(0);
            t.PreCull(main, 0);
            t.PreCull(refl, 3);       // Camera.Render from inside the main camera
            t.PostRender(refl, 7);
            t.PostRender(main, 10);
            t.EndOfFrame(10);

            var lines = t.Report(1f, Freq, 5);
            Assert.Equal("cameras: Main 6.00, Reflection 4.00", lines[1]);
        }

        [Fact]
        public void AMissingPostRenderDoesNotWedgeTheStack()
        {
            FrameTimeline t = new FrameTimeline();
            int a = t.AddCamera(1, "A");
            int b = t.AddCamera(2, "B");
            t.EndOfFrame(0);
            t.FrameStart(0, 0);
            t.Update(0);
            t.PreCull(a, 0);
            t.PreCull(b, 2);          // A's post-render never came
            t.PostRender(b, 5);
            t.EndOfFrame(6);
            // Next frame starts clean.
            t.FrameStart(6, 6);
            t.Update(6);
            t.PreCull(b, 6);
            t.PostRender(b, 8);
            t.EndOfFrame(8);
            Assert.Equal(2, t.Frames);
            Assert.Equal(8.0 / 2, t.FrameMs(Freq), 3);
        }

        [Fact]
        public void FrameStartIsClampedToTheLastEndAndNow()
        {
            FrameTimeline t = new FrameTimeline();
            t.EndOfFrame(100);
            t.FrameStart(90, 104);    // before the last end of frame (float rounding)
            t.Update(104);
            t.EndOfFrame(110);
            Assert.Equal(0.0, t.WaitMs(Freq), 3);

            t.FrameStart(120, 115);   // after "now"
            t.Update(115);
            t.EndOfFrame(116);
            Assert.Equal(5.0 / 2, t.WaitMs(Freq), 3);
        }

        [Fact]
        public void ResetClearsCountersAndCameras()
        {
            FrameTimeline t = new FrameTimeline();
            int main = t.AddCamera(10, "MainCamNew");
            t.EndOfFrame(0);
            Frame(t, 0, main, -1, false);
            t.Reset();
            Assert.Equal(0, t.Frames);
            Assert.Equal(-1, t.CameraSlot(10));
            Assert.Empty(t.Report(1f, Freq, 5));
        }

        [Fact]
        public void AFullCameraTableGoesToOther()
        {
            FrameTimeline t = new FrameTimeline();
            for (int i = 0; i < FrameTimeline.MaxCameras; i++) Assert.Equal(i, t.AddCamera(i + 1, "c" + i));
            Assert.Equal(-1, t.AddCamera(999, "extra"));
            t.EndOfFrame(0);
            t.FrameStart(0, 0);
            t.Update(0);
            t.PreCull(-1, 0);
            t.PostRender(-1, 3);
            t.EndOfFrame(3);
            Assert.Equal("cameras: other cameras 3.00", t.Report(1f, Freq, 5)[1]);
        }
    }
}
