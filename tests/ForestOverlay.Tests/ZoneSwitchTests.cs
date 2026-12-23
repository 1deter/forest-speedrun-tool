using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // The zone editor's zone switch (T-0778, T-0783 idea D): the neighbours, the
    // marks, the row's slide and the camera's pose facing a zone.
    public class ZoneSwitchTests
    {
        [Fact]
        public void RowsAreStartCheckpointsNewAndEnd()
        {
            Assert.Equal(3, ZoneSwitch.Count(0));
            Assert.Equal(7, ZoneSwitch.Count(4));
            Assert.Equal(0, ZoneSwitch.Row(-1));
            Assert.Equal(6, ZoneSwitch.Row(5));   // the end of four checkpoints
        }

        [Fact]
        public void TheNeighboursWrapAsTabDoes()
        {
            int count = ZoneSwitch.Count(10);   // 13 rows
            Assert.Equal(5, ZoneSwitch.Neighbour(6, count, -1));
            Assert.Equal(7, ZoneSwitch.Neighbour(6, count, 1));
            Assert.Equal(12, ZoneSwitch.Neighbour(0, count, -1));   // before the start: the end
            Assert.Equal(0, ZoneSwitch.Neighbour(12, count, 1));    // after the end: the start
            Assert.Equal(1, ZoneSwitch.Step(false));
            Assert.Equal(-1, ZoneSwitch.Step(true));
        }

        [Fact]
        public void OneMarkPerZoneThePickYellowTheStartGreenTheEndRed()
        {
            // the mock's zD: 12 marks, the seventh picked
            int count = 12;
            Assert.Equal(ZoneSwitch.Picked, ZoneSwitch.Mark(6, 6, count));
            Assert.Equal(ZoneSwitch.Start, ZoneSwitch.Mark(0, 6, count));
            Assert.Equal(ZoneSwitch.End, ZoneSwitch.Mark(11, 6, count));
            Assert.Equal(ZoneSwitch.Plain, ZoneSwitch.Mark(3, 6, count));
            Assert.Equal(ZoneSwitch.Picked, ZoneSwitch.Mark(0, 0, count));   // the pick wins
            Assert.Equal(ZoneSwitch.Picked, ZoneSwitch.Mark(11, 11, count));
            Assert.Equal(12 * 18f + 11 * 6f, ZoneSwitch.MarksWidth(12, 18f, 6f));
            Assert.Equal(0f, ZoneSwitch.MarksWidth(0, 18f, 6f));
        }

        [Fact]
        public void TheRowSlidesFromTheOldPickToTheNew()
        {
            Assert.Equal(1f, ZoneSwitch.SlideAt(1f, 2f, 0f));
            Assert.Equal(2f, ZoneSwitch.SlideAt(1f, 2f, ZoneSwitch.SlideSeconds));
            float mid = ZoneSwitch.SlideAt(1f, 2f, ZoneSwitch.SlideSeconds * 0.5f);
            Assert.True(mid > 1.5f && mid < 2f);   // eased out: past halfway at half time
            Assert.True(ZoneSwitch.SlideSeconds <= 0.35f);
        }

        private static Trigger Box(Vector3 c, Vector3 e)
        {
            return new Trigger { Kind = TriggerKind.Zone, Shape = ZoneShape.Box, Position = c, Extents = e };
        }

        private static bool Inside(Trigger t, Vector3 p)
        {
            return TriggerEvaluator.IsSatisfied(t, p, null, null, null);
        }

        [Fact]
        public void TheCameraFacesTheZoneFromOutsideKeepingItsHeading()
        {
            Trigger zone = Box(new Vector3(100f, 20f, -50f), new Vector3(3f, 2f, 4f));
            Vector3 pos; float pitch, yaw;
            // looking north-east from far away
            ZoneSwitch.FacePose(zone, new Vector3(0f, 30f, 0f), new Vector3(0.6f, -0.2f, 0.6f), out pos, out pitch, out yaw);

            Assert.False(Inside(zone, pos));
            float dist = Vector3.Distance(pos, zone.Position);
            Assert.True(dist > ZoneSwitch.Reach(zone));
            Assert.InRange(dist, ZoneSwitch.Distance(ZoneSwitch.Reach(zone)) - 0.01f, ZoneSwitch.Distance(ZoneSwitch.Reach(zone)) + 0.01f);
            Assert.True(pos.y > zone.Position.y + zone.Extents.y);   // above its top
            Assert.InRange(yaw, 44.9f, 45.1f);                     // the same heading
            Assert.Equal(ZoneSwitch.ElevationDeg, pitch);         // looks down at it
            // behind the zone along that heading: south-west of its centre
            Assert.True(pos.x < zone.Position.x && pos.z < zone.Position.z);

            // the pose looks at the centre: the view ray passes through it
            Vector3 to = zone.Position - pos;
            float flat = (float)System.Math.Sqrt(to.x * to.x + to.z * to.z);
            Assert.InRange((float)(System.Math.Atan2(-to.y, flat) * 180.0 / System.Math.PI), pitch - 0.01f, pitch + 0.01f);
            Assert.InRange((float)((System.Math.Atan2(to.x, to.z) * 180.0 / System.Math.PI + 360.0) % 360.0), yaw - 0.01f, yaw + 0.01f);
        }

        [Fact]
        public void LookingStraightDownItBacksOffFromTheCentreTowardsTheCamera()
        {
            Trigger zone = Box(new Vector3(0f, 0f, 0f), new Vector3(1f, 1f, 1f));
            Vector3 pos; float pitch, yaw;
            ZoneSwitch.FacePose(zone, new Vector3(-30f, 50f, 0f), new Vector3(0f, -1f, 0f), out pos, out pitch, out yaw);
            Assert.True(pos.x < 0f);              // on the camera's side
            Assert.InRange(pos.z, -0.01f, 0.01f);
            Assert.InRange(yaw, 89.9f, 90.1f);    // looking east, at the zone
            Assert.False(Inside(zone, pos));
        }

        [Fact]
        public void ACameraInsideTheZoneStillEndsOutsideIt()
        {
            Trigger zone = Box(new Vector3(5f, 5f, 5f), new Vector3(10f, 6f, 10f));
            Vector3 pos; float pitch, yaw;
            ZoneSwitch.FacePose(zone, zone.Position, new Vector3(0f, 0f, 1f), out pos, out pitch, out yaw);
            Assert.False(Inside(zone, pos));
            Assert.InRange(yaw, -0.01f, 0.01f);
            Assert.True(pos.z < zone.Position.z);
        }

        [Fact]
        public void ATurnedBoxIsStillLeft()
        {
            Trigger zone = Box(new Vector3(0f, 0f, 0f), new Vector3(20f, 1f, 1f));
            zone.Yaw = 45f;
            Vector3 pos; float pitch, yaw;
            ZoneSwitch.FacePose(zone, new Vector3(0f, 0f, -100f), new Vector3(1f, 0f, 1f), out pos, out pitch, out yaw);
            Assert.False(Inside(zone, pos));
            Assert.True(Vector3.Distance(pos, zone.Position) > 20f);
        }

        [Fact]
        public void ReachHoldsEveryShape()
        {
            Assert.Equal(4f, ZoneSwitch.Reach(new Trigger { Kind = TriggerKind.Zone, Shape = ZoneShape.Sphere, Radius = 4f }));
            Trigger poly = new Trigger
            {
                Kind = TriggerKind.Zone, Shape = ZoneShape.Polygon, Position = new Vector3(0f, 0f, 0f),
                Extents = new Vector3(0f, 4f, 0f),
                Points = new[] { new Vector2(3f, 0f), new Vector2(-1f, 1f), new Vector2(0f, -2f) },
            };
            Assert.InRange(ZoneSwitch.Reach(poly), 4.99f, 5.01f);   // 3 out, 4 up
            Assert.True(ZoneSwitch.Distance(0f) >= 5f);
            Assert.True(ZoneSwitch.Distance(40f) >= 100f);
        }

        [Fact]
        public void AZoneRowsEntryFacesItsZoneTheStartsToo()
        {
            Trigger zone = new Trigger { Kind = TriggerKind.Zone };
            Assert.True(ZoneSwitch.FaceOnEnter(true, true, zone));      // any row's zone: the start's has no special case (T-1421)
            Assert.False(ZoneSwitch.FaceOnEnter(false, true, zone));    // the plain entry leaves the view
            Assert.False(ZoneSwitch.FaceOnEnter(true, false, zone));    // a new checkpoint: no zone yet
            Assert.False(ZoneSwitch.FaceOnEnter(true, true, TriggerKinds.FirstInput()));   // a first-input start
        }

        [Fact]
        public void OnlyZonesAreFaced()
        {
            Assert.True(ZoneSwitch.Faceable(new Trigger { Kind = TriggerKind.Zone }));
            Assert.False(ZoneSwitch.Faceable(new Trigger { Kind = TriggerKind.Item }));
            Assert.False(ZoneSwitch.Faceable(new Trigger()));
        }
    }
}
