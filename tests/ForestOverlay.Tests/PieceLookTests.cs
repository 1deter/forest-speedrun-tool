using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class PieceLookTests
    {
        private static PieceLook Of(int mesh, int look, bool boned)
        {
            PieceLook l = PieceLook.None;
            l.Mesh = mesh;
            l.Look = look;
            l.Boned = boned;
            l.Size = new Vector3(0.5f, -1f, 2.7211f);
            return l;
        }

        [Fact]
        public void A_piece_says_which_mesh_it_is_and_how_large()
        {
            string s = Of(12, 3, false).Write();
            Assert.Equal("=12,3,0.5,-1,2.7211", s);
            PieceLook back = PieceLook.Parse(s);
            Assert.Equal(12, back.Mesh);
            Assert.Equal(3, back.Look);
            Assert.False(back.Boned);
            Assert.Equal(-1f, back.Size.y);
            Assert.Equal(2.7211f, back.Size.z, 4);
        }

        [Fact]
        public void One_drawn_from_bones_has_no_size_and_a_flame_no_mesh()
        {
            Assert.True(PieceLook.Parse(Of(12, 3, true).Write()).Boned);
            Assert.Equal("=", PieceLook.None.Write());
            Assert.Equal(-1, PieceLook.Parse("=").Mesh);
        }

        [Theory]
        [InlineData("=1")]
        [InlineData("=1,x")]
        [InlineData("=-1,2")]
        [InlineData("=1,2,1,1")]
        [InlineData("=1,2,1,NaN,1")]
        public void A_broken_one_is_none(string s) { Assert.Equal(-1, PieceLook.Parse(s).Mesh); }

        [Fact]
        public void A_prefab_s_name_is_not_one()
        {
            Assert.False(PieceLook.Is("Rock_Broken"));
            Assert.False(PieceLook.Is(null));
            Assert.True(PieceLook.Is("="));
        }

        // The line it travels in: neither the key's own signs nor the file's are in it.
        [Fact]
        public void It_fits_a_key()
        {
            string s = Of(12, 3, false).Write();
            Assert.Equal(-1, s.IndexOfAny(new[] { ':', '*', '#', '|' }));
            Assert.Equal(s, AttemptFormat.Clean(s));
        }
    }
}
