using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-0763 stage 3: the pure parts of the live PREVIEW rig - the texture's size, when a render
    // is needed, the settings signature and the sample scene's layout and views.
    public class PreviewRigTests
    {
        [Fact]
        public void TextureSize_IsTheFramesPixels_Clamped()
        {
            int w, h;
            PreviewRigMath.TextureSize(472f, 520f, 1.35f, out w, out h);
            Assert.Equal(637, w);
            Assert.Equal(702, h);
            PreviewRigMath.TextureSize(10f, 10f, 1f, out w, out h);
            Assert.Equal(PreviewRigMath.MinPx, w);
            Assert.Equal(PreviewRigMath.MinPx, h);
            PreviewRigMath.TextureSize(5000f, 5000f, 2f, out w, out h);
            Assert.Equal(PreviewRigMath.MaxPx, w);
            Assert.Equal(PreviewRigMath.MaxPx, h);
            PreviewRigMath.TextureSize(472f, 520f, 0f, out w, out h);   // a scale of 0 reads as 1
            Assert.Equal(472, w);
        }

        [Fact]
        public void RenderNeeded_WhenNoImage_ASettingChanged_OrTheIdleRateIsUp()
        {
            Assert.True(PreviewRigMath.RenderNeeded(false, 5, 5, 10f, 10f, 1f));
            Assert.True(PreviewRigMath.RenderNeeded(true, 6, 5, 10f, 10f, 1f));
            Assert.False(PreviewRigMath.RenderNeeded(true, 5, 5, 10.5f, 10f, 1f));
            Assert.True(PreviewRigMath.RenderNeeded(true, 5, 5, 11f, 10f, 1f));
        }

        [Fact]
        public void Closed_AfterTheGracePeriod()
        {
            Assert.False(PreviewRigMath.Closed(10f, 9f));
            Assert.True(PreviewRigMath.Closed(10f, 10f - PreviewRigMath.CloseAfter - 0.1f));
        }

        [Fact]
        public void Signature_EqualValuesEqual_AChangeDiffers_PagesDiffer()
        {
            PreviewRigMath.Signature a = PreviewRigMath.Signature.Start(1);
            a.Add(true); a.Add(0.9f); a.Add(3);
            PreviewRigMath.Signature b = PreviewRigMath.Signature.Start(1);
            b.Add(true); b.Add(0.9f); b.Add(3);
            Assert.Equal(a.Value, b.Value);
            PreviewRigMath.Signature c = PreviewRigMath.Signature.Start(1);
            c.Add(true); c.Add(0.8f); c.Add(3);
            Assert.NotEqual(a.Value, c.Value);
            PreviewRigMath.Signature d = PreviewRigMath.Signature.Start(2);
            d.Add(true); d.Add(0.9f); d.Add(3);
            Assert.NotEqual(a.Value, d.Value);
        }

        [Fact]
        public void Signature_FlippedBool_Differs()
        {
            PreviewRigMath.Signature a = PreviewRigMath.Signature.Start(0);
            a.Add(true); a.Add(false);
            PreviewRigMath.Signature b = PreviewRigMath.Signature.Start(0);
            b.Add(false); b.Add(true);
            Assert.NotEqual(a.Value, b.Value);
        }

        [Fact]
        public void Path_LiesOnTheGround_RunsAwayFromTheViewer()
        {
            float x0, y0, z0, x1, y1, z1;
            PreviewRigMath.PathPoint(0, out x0, out y0, out z0);
            PreviewRigMath.PathPoint(ViewsPreviewMath.PathPoints - 1, out x1, out y1, out z1);
            Assert.True(z1 > z0);
            Assert.Equal(y0, y1);
            Assert.InRange(z0, 0f, PreviewRigMath.GroundDepth);
            Assert.InRange(x0, -PreviewRigMath.GroundHalfW, PreviewRigMath.GroundHalfW);
            Assert.InRange(PreviewRigMath.GhostYaw(), -90f, 90f);
        }

        [Fact]
        public void WorldShapes_StandOnTheGround_AllInFrontOfTheViewer()
        {
            float px, py, pz, tx, ty, tz;
            PreviewRigMath.WorldView(out px, out py, out pz, out tx, out ty, out tz);
            for (int i = 0; i < ViewsPreviewMath.WorldShapes; i++)
            {
                float cx, cy, cz, sx, sy, sz;
                PreviewRigMath.WorldShape(i, out cx, out cy, out cz, out sx, out sy, out sz);
                Assert.True(sx > 0f && sy > 0f && sz > 0f);
                Assert.True(cz > pz);
                Assert.Equal(sy * 0.5f, i == PreviewRigMath.WorldSphere ? cy - sy * 0.5f : cy, 3);
            }
        }

        [Fact]
        public void WorldTrigger_SitsInsideThePreview_LeftOfThreeQuarters()
        {
            // T-0833: the trigger sample ran out of the preview's right edge. Project its corners
            // through the WORLD view (FOV 50, the frame's aspect) and keep them left of 0.75.
            float px, py, pz, tx, ty, tz, cx, cy, cz, sx, sy, sz;
            PreviewRigMath.WorldView(out px, out py, out pz, out tx, out ty, out tz);
            PreviewRigMath.WorldShape(1, out cx, out cy, out cz, out sx, out sy, out sz);
            Assert.True(ViewsPreviewMath.ShapeTrigger[1]);
            double fx = tx - px, fy = ty - py, fz = tz - pz, n = System.Math.Sqrt(fx * fx + fy * fy + fz * fz);
            fx /= n; fy /= n; fz /= n;
            double rx = fz, rz = -fx, rn = System.Math.Sqrt(rx * rx + rz * rz);
            rx /= rn; rz /= rn;
            double half = System.Math.Tan(PreviewRigMath.Fov * 0.5 * System.Math.PI / 180.0) * (ViewsLayout.PreviewW / ViewsLayout.PreviewH);
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                {
                    double dx = cx + sx * 0.5 - px, dy = cy + a * sy * 0.5 - py, dz = cz + b * sz * 0.5 - pz;
                    double depth = dx * fx + dy * fy + dz * fz, side = dx * rx + dz * rz;
                    Assert.True(depth > 0);
                    Assert.True(side / depth / half < 0.75, "trigger corner at " + (side / depth / half).ToString("0.00") + " of the half-width");
                }
        }

        [Fact]
        public void WorldBlock_StandsBeforeMostOfTheTrigger_ClearOfTheSphere()
        {
            float[] b = PreviewRigMath.WorldBlock;
            float bl = b[0] - b[3] * 0.5f, br = b[0] + b[3] * 0.5f;
            float cx, cy, cz, sx, sy, sz;
            PreviewRigMath.WorldShape(1, out cx, out cy, out cz, out sx, out sy, out sz);
            float tl = cx - sx * 0.5f, tr = cx + sx * 0.5f;
            Assert.True(b[2] + b[5] * 0.5f < cz - sz * 0.5f);                                   // between the viewer and the trigger
            Assert.True(System.Math.Min(br, tr) - System.Math.Max(bl, tl) > (tr - tl) * 0.5f);  // hides over half of it
            PreviewRigMath.WorldShape(PreviewRigMath.WorldSphere, out cx, out cy, out cz, out sx, out sy, out sz);
            Assert.True(bl > cx + sx || b[2] + b[5] * 0.5f < cz - sx || b[2] - b[5] * 0.5f > cz + sx);  // not through the sphere
        }

        [Fact]
        public void ReplayView_ThirdPersonSitsBehindTheGhost_FirstPersonAtItsEye()
        {
            float gx, gy, gz;
            PreviewRigMath.PathPoint(ViewsPreviewMath.GhostAt, out gx, out gy, out gz);
            float px, py, pz, pitch, yaw;
            PreviewRigMath.ReplayView(ReplayLook.ThirdPerson, out px, out py, out pz, out pitch, out yaw);
            Assert.True(py > 1.6f);
            Assert.True(System.Math.Abs(px - gx) + System.Math.Abs(pz - gz) > 2f);   // the real 7 m at the sample's scale
            PreviewRigMath.ReplayView(ReplayLook.FirstPerson, out px, out py, out pz, out pitch, out yaw);
            PreviewRigMath.PathPoint(PreviewRigMath.FirstPersonAt, out gx, out gy, out gz);
            Assert.Equal(gx, px, 3);
            Assert.Equal(gz, pz, 3);
            Assert.Equal(ReplayCamera.DefaultEye, py, 3);
            for (int v = 0; v < ReplayBar.ViewWords.Length; v++)
            {
                PreviewRigMath.ReplayView(v, out px, out py, out pz, out pitch, out yaw);
                Assert.InRange(pitch, -90f, 90f);
            }
        }

        // T-0982: the line runs on ahead in the middle of the view, no marker close to the eye.
        [Fact]
        public void FirstPerson_SeesTheLineAheadAndNoMarkerUpClose()
        {
            float px, py, pz, pitch, yaw, x, y, z;
            PreviewRigMath.ReplayView(ReplayLook.FirstPerson, out px, out py, out pz, out pitch, out yaw);
            Assert.InRange(pitch, 1f, 25f);
            float half = PreviewRigMath.FirstPersonFov * 0.5f;
            for (int i = PreviewRigMath.FirstPersonAt + 4; i < ViewsPreviewMath.PathPoints; i++)
            {
                PreviewRigMath.PathPoint(i, out x, out y, out z);
                Assert.InRange(System.Math.Atan2(x - px, z - pz) * 180.0 / System.Math.PI - yaw, -half + 5f, half - 5f);
            }
            foreach (int i in PreviewRigMath.ReplayEventAt)
            {
                PreviewRigMath.PathPoint(i, out x, out y, out z);
                double off = System.Math.Atan2(x - px, z - pz) * 180.0 / System.Math.PI - yaw;
                if (System.Math.Abs(off) < half) Assert.True(System.Math.Sqrt((x - px) * (x - px) + (z - pz) * (z - pz)) > 5.0, "marker at " + i);
            }
        }

        [Fact]
        public void RunBlock_StandsBetweenTheViewerAndThePath()
        {
            float cx, cy, cz, sx, sy, sz, x, y, z;
            PreviewRigMath.RunBlock(out cx, out cy, out cz, out sx, out sy, out sz);
            PreviewRigMath.PathPoint(PreviewRigMath.BlockPathAt, out x, out y, out z);
            Assert.True(cz < z);
            Assert.True(cy + sy * 0.5f > 2f);
        }

        [Fact]
        public void SampleSpeeds_FeedTheBuckets()
        {
            float lo, hi;
            SpeedRamp.Range(ViewsPreviewMath.PathSpeed, ViewsPreviewMath.PathPoints, out lo, out hi);
            for (int i = 0; i < ViewsPreviewMath.PathPoints; i++)
                Assert.Equal(SpeedRamp.Bucket(ViewsPreviewMath.PathSpeed[i], lo, hi), ViewsPreviewMath.PathBucket[i]);
        }

        [Fact]
        public void LineScale_EachWidthStepShowsAndGrows()
        {
            // the Width slider runs 1..8 px in steps of 0.5; at the smallest preview (a 349 x 385 unit
            // frame at 1 px per unit) each step must draw a visibly different core
            float scale = PreviewRigMath.LineScale(385f, 385f);
            float prev = 0f;
            for (float w = 1f; w <= 8f; w += 0.5f)
            {
                float core = System.Math.Max(0.5f, w * scale);
                Assert.True(core - prev >= 0.3f, "step " + w);
                prev = core;
            }
        }

        [Fact]
        public void LineScale_FollowsTheTextureAndMatchesTheFlatSample()
        {
            Assert.True(PreviewRigMath.LineScale(770f, 385f) > PreviewRigMath.LineScale(385f, 385f));
            // 3 px: the flat sample's width in menu units, times the texture pixels per unit
            Assert.Equal(ViewsPreviewMath.WidthUnits(3f) * 2f, 3f * PreviewRigMath.LineScale(770f, 385f), 3);
            Assert.True(PreviewRigMath.LineScale(100f, 0f) > 0f);
        }
    }
}
