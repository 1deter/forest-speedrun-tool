using System.Globalization;
using System.Threading;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // The number parsers the release build keeps without the bridge
    // (T-0472): saved enemy / family lines (EnemyRecord) read them, so a
    // runner's savestate parses the same with or without the dev tooling.
    // ------------------------------------------------------------------
    public class VectorTextTests
    {
        [Fact]
        public void Vector3AllowsSpacesParenthesesAndExponents()
        {
            Vector3 v;
            Assert.True(VectorText.TryParseVector3("(1.5, -2,3e1)", out v));
            Assert.Equal(1.5f, v.x);
            Assert.Equal(-2f, v.y);
            Assert.Equal(30f, v.z);
        }

        [Fact]
        public void WrongCountsAndWordsAreRefused()
        {
            Vector3 v;
            Vector2 w;
            Assert.False(VectorText.TryParseVector3("1,2", out v));
            Assert.False(VectorText.TryParseVector3("1,2,x", out v));
            Assert.False(VectorText.TryParseVector3(null, out v));
            Assert.False(VectorText.TryParseVector2("1,2,3", out w));
            Assert.True(VectorText.TryParseVector2("3,4", out w));
            Assert.Equal(new Vector2(3f, 4f), w);
        }

        [Fact]
        public void ACommaCultureStillReadsAPoint()
        {
            CultureInfo before = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
                float f;
                Assert.True(VectorText.TryParseFloat("2.25", out f));
                Assert.Equal(2.25f, f);
            }
            finally { Thread.CurrentThread.CurrentCulture = before; }
        }

        [Fact]
        public void TheBridgeParsesThroughIt()
        {
            Vector3 a, b;
            Assert.Equal(VectorText.TryParseVector3("4, 5 ,6", out a), BridgeCommand.TryParseVector3("4, 5 ,6", out b));
            Assert.Equal(a, b);
        }
    }
}
