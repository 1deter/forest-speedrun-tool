using System;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // The box of a building in a run (T-2328).
    public class BuildingBoxTests
    {
        [Fact]
        public void ReachesWhatTheCornersReach()
        {
            Vector3 c = new Vector3(3f, 1f, -2f), x = new Vector3(1.5f, 0f, -0.8f), y = new Vector3(0.1f, 2f, 0f), z = new Vector3(0.4f, -0.2f, 0.9f);
            BuildingBox b = default(BuildingBox);
            b.Add(c, x, y, z);
            Vector3 min = new Vector3(99f, 99f, 99f), max = new Vector3(-99f, -99f, -99f);
            for (int k = 0; k < 8; k++)
            {
                Vector3 p = c + x * ((k & 1) == 0 ? -1f : 1f) + y * ((k & 2) == 0 ? -1f : 1f) + z * ((k & 4) == 0 ? -1f : 1f);
                min = new Vector3(Math.Min(min.x, p.x), Math.Min(min.y, p.y), Math.Min(min.z, p.z));
                max = new Vector3(Math.Max(max.x, p.x), Math.Max(max.y, p.y), Math.Max(max.z, p.z));
            }
            Assert.True((b.Min - min).sqrMagnitude < 1e-8f && (b.Max - max).sqrMagnitude < 1e-8f);
        }

        private static RunBuilding Floor(params Vector3[] logs)
        {
            RunBuilding b = default(RunBuilding);
            b.State = RunBuilding.Built; b.Kind = "Floor";
            b.Size = new Vector3(6f, 0.4f, 6f);   // the one mesh its blueprint had
            if (logs.Length > 0) b.Pieces = new BuildingPieces();
            for (int i = 0; i < logs.Length; i++) b.Pieces.Add("Log", logs[i], new Vector3(0f, 0f, 0f), new Vector3(1f, 1f, 1f));
            return b;
        }

        private static readonly Vector3 Half = new Vector3(0.5f, 0f, 0f), Up = new Vector3(0f, 0.5f, 0f), Along = new Vector3(0f, 0f, 9f);

        [Fact]
        public void ABoxMeasuredFromTheLogsLaterIsTheOneInTheFile()   // T-2327
        {
            Attempt a = new Attempt { AnchorLabel = "x", Completed = true, Duration = 2f };
            for (int i = 0; i < 3; i++) a.Samples.Add(new RunSample { T = i });
            a.Buildings.Add(Floor(new Vector3(0f, 0f, 0f)));
            a.Buildings[0].Pieces.Box.Add(new Vector3(2f, 0f, 9f), Half, Up, Along);   // read after it was recorded
            RunBuilding read = AttemptFormat.Parse(AttemptFormat.Write(a).Split((char)10)).Buildings[0];
            Assert.Equal(new Vector3(2f, 0f, 9f), read.Center);
            Assert.Equal(new Vector3(1f, 1f, 18f), read.Size);
            Assert.Single(read.Pieces.Items);

            // Its logs left out (a blueprint that was finished): the box stays.
            a.Buildings[0].Pieces.Clear();
            Assert.Equal(new Vector3(1f, 1f, 18f), AttemptFormat.Parse(AttemptFormat.Write(a).Split((char)10)).Buildings[0].Size);

            // Never read: as it was recorded.
            RunBuilding none = Floor();
            none.Fit();
            Assert.Equal(new Vector3(6f, 0.4f, 6f), none.Size);
        }

        [Fact]
        public void AFinishedRunHasTheBoxOfItsLogsBeforeItsFileIsRead()   // T-2327
        {
            RunRecorder r = new RunRecorder();
            r.Arm(new Vector3(0f, 0f, 0f), "s-test");
            r.ForceStart(new Vector3(0f, 0f, 0f));
            r.Tick(new Vector3(1f, 0f, 0f), 2f, 0.5f);
            RunBuilding b = Floor(new Vector3(0f, 0f, 0f));
            Assert.True(r.RecordBuilding(b));
            b.Pieces.Box.Add(new Vector3(2f, 0f, 9f), Half, Up, Along);
            Assert.Equal(new Vector3(1f, 1f, 18f), r.Finish().Buildings[0].Size);
        }

        [Fact]
        public void AnOldBoxGrowsToWhereItsLogsStart()   // T-2327
        {
            RunBuilding b = Floor(new Vector3(-8f, 0f, 1f), new Vector3(14f, 0f, 19f));
            BuildingBox.Cover(ref b);
            Assert.Equal(new Vector3(22f, 0.4f, 22f), b.Size);   // x -8 to 14, z -3 to 19
            Assert.Equal(new Vector3(3f, 0f, 8f), b.Center);

            RunBuilding fits = Floor(new Vector3(-3.4f, 0.1f, 0f), new Vector3(3f, 0f, 3.9f));   // within Loose
            BuildingBox.Cover(ref fits);
            Assert.Equal(new Vector3(6f, 0.4f, 6f), fits.Size);
            RunBuilding bare = Floor();
            BuildingBox.Cover(ref bare);
            Assert.Equal(new Vector3(6f, 0.4f, 6f), bare.Size);
        }

        [Fact]
        public void HoldsEveryMesh()
        {
            BuildingBox b = default(BuildingBox);
            Assert.False(b.Any);
            Vector3 h = new Vector3(0.5f, 0f, 0f), u = new Vector3(0f, 0.5f, 0f), f = new Vector3(0f, 0f, 0.5f);
            b.Add(new Vector3(5f, 5f, 5f), h, u, f);
            Assert.Equal(new Vector3(4.5f, 4.5f, 4.5f), b.Min);   // nothing at the structure's own place is taken in
            b.Add(new Vector3(-2f, 5f, 5f), h, u, f);
            Assert.True(b.Any);
            Assert.Equal(new Vector3(-2.5f, 4.5f, 4.5f), b.Min);
            Assert.Equal(new Vector3(5.5f, 5.5f, 5.5f), b.Max);
        }

        [Fact]
        public void DefaultSizeByKind()
        {
            Assert.Equal(new Vector3(7f, 5f, 7f), BuildingBox.DefaultSize("LogCabin"));
            Assert.Equal(new Vector3(4f, 3f, 0.6f), BuildingBox.DefaultSize("WallDefensive"));
            Assert.Equal(new Vector3(2f, 2f, 2f), BuildingBox.DefaultSize("SomethingNew"));
            Assert.Equal(new Vector3(2f, 2f, 2f), BuildingBox.DefaultSize(null));
        }
    }
}
