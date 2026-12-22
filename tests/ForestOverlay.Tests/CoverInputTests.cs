using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class CoverInputTests
    {
        [Theory]
        [InlineData("Mouse X")]
        [InlineData("Mouse Y")]
        public void A_look_axis_reads_zero_under_the_cover(string axis)
        {
            Assert.Equal(0f, CoverInput.Read(axis, 6.5f, true));
            Assert.Equal(0f, CoverInput.Read(axis, -3f, true));
        }

        [Theory]
        [InlineData("Mouse X")]
        [InlineData("Mouse Y")]
        public void A_look_axis_reads_as_is_without_the_cover(string axis)
        {
            Assert.Equal(6.5f, CoverInput.Read(axis, 6.5f, false));
        }

        [Theory]
        [InlineData("Horizontal")]
        [InlineData("Vertical")]
        [InlineData("Mouse ScrollWheel")]
        [InlineData("mouse x")]
        [InlineData("")]
        [InlineData(null)]
        public void Other_axes_read_as_is_under_the_cover(string axis)
        {
            Assert.Equal(1f, CoverInput.Read(axis, 1f, true));
            Assert.False(CoverInput.IsLook(axis));
        }
    
        [Fact]
        public void Only_Esc_has_its_button_down_blocked()
        {
            Assert.True(CoverInput.BlocksDown("Esc"));
            Assert.False(CoverInput.BlocksDown("Skip"));
            Assert.False(CoverInput.BlocksDown("Jump"));
            Assert.False(CoverInput.BlocksDown("Inventory"));
            Assert.False(CoverInput.BlocksDown("esc"));
            Assert.False(CoverInput.BlocksDown(null));
        }
    }
}
