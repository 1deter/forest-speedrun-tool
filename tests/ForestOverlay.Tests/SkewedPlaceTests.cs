using System;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class SkewedPlaceTests
    {
        private static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        // Turned by `deg` about x under a parent stretched along its z.
        private static void Under(float deg, float stretch, float mirror, out Vector3 x, out Vector3 y, out Vector3 z)
        {
            float c = (float)Math.Cos(deg * Math.PI / 180), s = (float)Math.Sin(deg * Math.PI / 180);
            x = V(mirror, 0, 0);
            y = V(0, c, s * stretch);
            z = V(0, -s, c * stretch);
        }

        private static void Close(Vector3 a, Vector3 b) { Assert.True((a - b).magnitude < 0.001f, a + " is not " + b); }

        // What the copy draws its axis i as.
        private static Vector3 Axis(int i, Vector3 forward, Vector3 up, Vector3 size)
        {
            return i == 0 ? Vector3.Cross(up, forward) * size.x : i == 1 ? up * size.y : forward * size.z;
        }

        [Fact]
        public void OneThatStandsSquareIsNone()
        {
            Vector3 x, y, z;
            Under(30, 1f, 1f, out x, out y, out z);
            Assert.False(SkewedPlace.Is(x, y, z, V(1, 1, 1)));
            Under(90, 3f, 1f, out x, out y, out z);
            Assert.False(SkewedPlace.Is(x, y, z, V(x.magnitude, y.magnitude, z.magnitude)));
            Under(45, 1.4f, 1f, out x, out y, out z);
            Assert.True(SkewedPlace.Is(x, y, z, V(x.magnitude, y.magnitude, z.magnitude)));
        }

        [Theory]
        [InlineData(0.1f, 3f, 0.2f, 1, 1f)]
        [InlineData(0.1f, 0.2f, 3f, 2, 1f)]
        [InlineData(3f, 0.1f, 0.2f, 0, 1f)]
        [InlineData(0.2f, 3f, 0.1f, 1, 1f)]
        [InlineData(0.2f, 0.1f, 3f, 2, -1f)]
        [InlineData(3f, 0.2f, 0.1f, 0, -1f)]
        public void TheLongestSideKeepsItsPlace(float mx, float my, float mz, int longest, float mirror)
        {
            Vector3 x, y, z, forward, up, size, shift, middle = V(0.3f, -0.5f, 2f);
            Under(45, 1.4f, mirror, out x, out y, out z);
            int order = SkewedPlace.Order(V(x.magnitude, y.magnitude, z.magnitude), V(mx, my, mz));
            Assert.True(SkewedPlace.Of(order, x, y, z, middle, out forward, out up, out size, out shift));
            Assert.Equal(1f, forward.magnitude, 3);
            Assert.Equal(1f, up.magnitude, 3);
            Assert.Equal(0f, Vector3.Dot(forward, up), 3);
            Close(longest == 0 ? x : longest == 1 ? y : z, Axis(longest, forward, up, size));
            // Its middle and both ends, though it hangs far off its pivot.
            Vector3 long1 = longest == 0 ? V(mx, 0, 0) : longest == 1 ? V(0, my, 0) : V(0, 0, mz);
            foreach (float half in new[] { -0.5f, 0f, 0.5f })
            {
                Vector3 at = middle + long1 * half;
                Close(x * at.x + y * at.y + z * at.z,
                      shift + Axis(0, forward, up, size) * at.x + Axis(1, forward, up, size) * at.y + Axis(2, forward, up, size) * at.z);
            }
            // No side points the other way, mirrored or not.
            Assert.True(Vector3.Dot(x, Axis(0, forward, up, size)) > 0f);
            Assert.True(Vector3.Dot(y, Axis(1, forward, up, size)) > 0f);
            Assert.True(Vector3.Dot(z, Axis(2, forward, up, size)) > 0f);
        }

        [Fact]
        public void ASquareOneComesOutAsItIs()
        {
            Vector3 x, y, z, forward, up, size, shift;
            Under(30, 1f, 1f, out x, out y, out z);
            Assert.True(SkewedPlace.Of(SkewedPlace.Order(V(2, 3, 4), V(1, 1, 1)), x * 2f, y * 3f, z * 4f, V(5, 5, 5), out forward, out up, out size, out shift));
            Close(V(0, 0, 0), shift);
            Close(z, forward);
            Close(y, up);
            Close(V(2, 3, 4), size);
        }

        [Fact]
        public void AFlatOneHasNoPlace()
        {
            Vector3 forward, up, size, shift;
            Assert.False(SkewedPlace.Of(1 + 1, V(1, 0, 0), V(0, 1, 0), V(1, 1, 0), V(0, 0, 0), out forward, out up, out size, out shift));
        }

        [Theory]
        [InlineData(3f, 2f, 1f, 0, 1)]
        [InlineData(3f, 1f, 2f, 0, 2)]
        [InlineData(2f, 3f, 1f, 1, 0)]
        [InlineData(1f, 3f, 2f, 1, 2)]
        [InlineData(2f, 1f, 3f, 2, 0)]
        [InlineData(1f, 2f, 3f, 2, 1)]
        [InlineData(1f, 1f, 1f, 2, 1)]
        public void TheOrderOfItsSides(float x, float y, float z, int first, int next)
        {
            Assert.Equal(first * 3 + next + 1, SkewedPlace.Order(V(1, 1, 1), V(x, y, z)));
        }

        /// A raft that rocks: with its order kept, two sides as good as equal never change places.
        [Fact]
        public void WithItsOrderKeptItDoesNotTwitch()
        {
            Vector3 x, y, z, forward, up, size, shift, was = V(0, 0, 0);
            Under(45, 1.4f, 1f, out x, out y, out z);
            int order = SkewedPlace.Order(V(x.magnitude, y.magnitude, z.magnitude), V(1, 1, 1));
            for (int i = 0; i < 200; i++)
            {
                float off = (i % 2 == 0 ? 1 : -1) * 0.000001f * i;
                Assert.True(SkewedPlace.Of(order, x, y * (1f + off), z * (1f - off), V(0, 1, 0), out forward, out up, out size, out shift));
                if (i > 0) Close(was, up);
                was = up;
            }
        }
    }
}
