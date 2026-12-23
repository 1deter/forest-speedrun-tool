using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class LogMatchTests
    {
        private static readonly Turn Flat = Turn.None, Up = new Turn(0f, 0f, 0.70710678f, 0.70710678f);
        private static readonly Vector3[] Places = { new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(1f, 0f, 0f) };
        private static readonly Turn[] Turns = { Flat, Flat, Up };

        [Fact]
        public void The_nearest_one_in_reach_is_it()
        {
            Assert.Equal(0, LogMatch.Nearest(Places, Turns, null, new Vector3(0.03f, 0f, 0f), Up, 0.05f));
            Assert.Equal(-1, LogMatch.Nearest(Places, Turns, null, new Vector3(0.5f, 0f, 0f), Flat, 0.05f));
        }

        [Fact]
        public void Of_two_at_one_place_the_one_that_lies_the_same_way()
        {
            Assert.Equal(1, LogMatch.Nearest(Places, Turns, null, new Vector3(1f, 0f, 0f), Flat, 0.05f));
            Assert.Equal(2, LogMatch.Nearest(Places, Turns, null, new Vector3(1f, 0f, 0f), Up, 0.05f));
            // The same turn, written with the other sign.
            Assert.Equal(2, LogMatch.Nearest(Places, Turns, null, new Vector3(1f, 0f, 0f), new Turn(0f, 0f, -0.70710678f, -0.70710678f), 0.05f));
        }

        [Fact]
        public void A_taken_one_is_left_to_the_other()
        {
            Assert.Equal(1, LogMatch.Nearest(Places, Turns, new[] { false, false, true }, new Vector3(1f, 0f, 0f), Up, 0.05f));
            Assert.Equal(-1, LogMatch.Nearest(Places, Turns, new[] { true, true, true }, new Vector3(1f, 0f, 0f), Up, 0.05f));
        }
    }
}
