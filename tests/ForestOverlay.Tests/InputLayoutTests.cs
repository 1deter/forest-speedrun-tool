using System;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The old layout line, still readable (T-0746): the new overlay takes its keys.
    public class InputLayoutTests
    {
        [Fact]
        public void EachTileKeepsItsPlaceSizeAndSwitch()
        {
            InputLayout l = new InputLayout();
            l.Add("E", "", 500f, 20f).Scale = 2.5f;
            l.Add("Q", "", 12f, 700f).Shown = false;
            InputLayout b = InputLayout.Parse(l.Format());
            Assert.Equal(500f, b.Find("E").X);
            Assert.Equal(20f, b.Find("E").Y);
            Assert.Equal(2.5f, b.Find("E").Scale);
            Assert.False(b.Find("Q").Shown);
            Assert.True(b.Find("E").Shown);
        }

        [Fact]
        public void BadInputIsSkippedAndNumbersClamped()
        {
            InputLayout b = InputLayout.Parse("W,10,20,99,1;;bad key,1,2;X,nan,3;E,5,6;E,7,8;Q,-5,6,0.01,1;,1,2");
            Assert.Equal(3, b.Tiles.Count);
            Assert.Equal(InputLayout.MaxScale, b.Find("W").Scale);
            Assert.Equal(5f, b.Find("E").X);   // the second E is dropped
            Assert.Equal(0f, b.Find("Q").X);
            Assert.Equal(InputLayout.MinScale, b.Find("Q").Scale);
            Assert.Empty(InputLayout.Parse(null).Tiles);
            Assert.Empty(InputLayout.Parse("garbage").Tiles);
        }

        [Fact]
        public void PositionsConvertToAnotherReferenceScreen()
        {
            string s = InputLayout.ConvertPositions("W,100,200,1,1;E,5,5,2,1;Q,0,50,1,0", 1920, 1080, 3840, 2160);
            InputLayout l = InputLayout.Parse(s);
            Assert.Equal(200f, l.Find("W").X);
            Assert.Equal(400f, l.Find("W").Y);
            Assert.Equal(2f, l.Find("W").Scale);
            Assert.Equal(InputLayout.MaxScale, l.Find("E").Scale);
            Assert.False(l.Find("Q").Shown);
            Assert.Equal(100f, l.Find("Q").Y);
        }

        [Fact]
        public void ActionTiles_RoundTripAndOldStringsParse()
        {
            InputLayout l = InputLayout.Parse("W,88,780,1,1;C,300,800,1.5,1;C,360,800,1,0,Batch");
            Assert.Equal(3, l.Tiles.Count);
            Assert.Equal("", l.Find("C").Act);
            Assert.False(l.Split);
            Assert.Equal("W,88,780,1,1;C,300,800,1.5,1;C,360,800,1,0,Batch", l.Format());
            l.Split = true;
            Assert.True(InputLayout.Parse(l.Format()).Split);
        }
    }
}
