using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // What hangs on a rack, as a run holds it (T-1583).
    public class HungStateTests
    {
        private static HungPiece Gun()
        {
            HungPiece p = new HungPiece();
            p.Mesh = "flare gun, big Instance";
            p.Vertices = 1234;
            p.Materials = new[] { "Gun (Instance)", "Metal|2" };
            p.P = new Vector3(0.123f, -1.5f, 2f);
            p.Euler = new Vector3(10.5f, 350f, 0f);
            p.Scale = new Vector3(-1f, 1f, 0.05f);
            return p;
        }

        [Fact]
        public void A_picture_is_read_as_it_was_written()
        {
            List<HungPiece> two = new List<HungPiece> { Gun(), Gun() }, back = new List<HungPiece>();
            HungState.Read(HungState.Write(two), back);
            Assert.Equal(2, back.Count);
            Assert.Equal(HungState.Name("flare gun, big"), back[1].Mesh);
            Assert.Equal(1234, back[1].Vertices);
            Assert.Equal(new[] { "Gun", "Metal 2" }, back[1].Materials);
            Assert.Equal(0.123f, back[1].P.x, 3);
            Assert.Equal(350f, back[1].Euler.y, 1);
            Assert.Equal(-1f, back[1].Scale.x, 3);
            Assert.Equal(0.05f, back[1].Scale.z, 3);
        }

        [Fact]
        public void Nothing_and_broken_text_give_no_piece()
        {
            List<HungPiece> back = new List<HungPiece> { Gun() };
            Assert.Equal("", HungState.Write(new List<HungPiece>()));
            HungState.Read("", back);
            Assert.Empty(back);
            HungState.Read("a,1,m,0,0;b,x,m,0,0,0,0,0,0,1,1,1;c,3,m,0,0,NaN,0,0,0,1,1,1", back);
            Assert.Empty(back);
        }

        [Fact]
        public void A_bow_keeps_its_bones_its_layer_and_its_shadow()
        {
            HungPiece bow = Gun();
            bow.Layer = 23;
            bow.Shadow = true;
            bow.Bones = new HungBone[2];
            bow.Bones[0].P = new Vector3(1f, -2.5f, 3f);
            bow.Bones[0].Scale = new Vector3(1f, 1f, 1f);
            bow.Bones[1].Euler = new Vector3(0f, 90.5f, 0f);
            List<HungPiece> back = new List<HungPiece>();
            HungState.Read(HungState.Write(new List<HungPiece> { bow, Gun() }), back);
            Assert.Equal(2, back.Count);
            Assert.Equal(23, back[0].Layer);
            Assert.True(back[0].Shadow);
            Assert.Equal(2, back[0].Bones.Length);
            Assert.Equal(-2.5f, back[0].Bones[0].P.y, 3);
            Assert.Equal(90.5f, back[0].Bones[1].Euler.y, 1);
            Assert.Equal(0f, back[0].Bones[1].Scale.x);
            Assert.Null(back[1].Bones);
            Assert.False(back[1].Shadow);
        }

        [Fact]
        public void A_picture_of_v0_24_495_is_read_and_one_with_a_broken_bone_is_left_out()
        {
            List<HungPiece> back = new List<HungPiece>();
            HungState.Read("Gun,12,Metal,1,2,3,0,0,0,1,1,1;Bow,2905,BowMat,1,2,3,0,0,0,1,1,1,0,0,1 2 3 0 0 0 1 1", back);
            Assert.Single(back);
            Assert.Null(back[0].Bones);
            Assert.Equal(0, back[0].Layer);
        }

        [Fact]
        public void A_rack_goes_through_the_file_with_what_hung_there_when()
        {
            PartSet s = new PartSet();
            PartTrack rack = s.Begin(4f, PartTrack.Hung, "WeaponRackSlot", "_storedItemGO", "Rack/Slot", new Vector3(1f, 2f, 3f), Turn.None);
            string gun = HungState.Write(new List<HungPiece> { Gun() });
            rack.AddHung(4f, "");
            rack.AddHung(4.1f, gun);
            rack.AddHung(6f, gun);
            rack.AddHung(9f, "");
            Attempt a = new Attempt();
            a.Samples.Add(new RunSample());
            a.Parts = s;
            PartTrack back = AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n')).Parts.Parts[0];
            Assert.Equal(3, back.Clips.Count);
            string state;
            float at;
            Assert.True(back.ClipAt(4f, out state, out at));
            Assert.Equal("", state);
            Assert.True(back.ClipAt(8f, out state, out at));
            Assert.Equal(gun, state);
            Assert.True(back.ClipAt(9.5f, out state, out at));
            Assert.Equal("", state);
        }

        [Fact]
        public void A_rack_that_never_stands_still_stops_at_its_cap()
        {
            PartTrack rack = new PartTrack(PartTrack.Hung);
            for (int i = 0; i < PartTrack.MaxHung + 50; i++) rack.AddHung(i, "a" + i);
            Assert.Equal(PartTrack.MaxHung, rack.Clips.Count);
        }
    }
}
