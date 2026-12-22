using System;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // Noclip, fullbright and SCROLL SPEED (T-0451).
    public class FlyAndLandTests
    {
        [Theory]
        [InlineData(12f, 1f, 16f)]
        [InlineData(12f, -1f, 8f)]
        [InlineData(12f, 0.1f, 16f)]      // a fine wheel still moves one step
        [InlineData(12f, 3f, 32f)]
        [InlineData(12f, 0f, 12f)]
        [InlineData(96f, 1f, 96f)]
        [InlineData(1f, -5f, 1f)]
        [InlineData(13f, 1f, 16f)]        // a speed off the list steps from its nearest
        [InlineData(12f, float.PositiveInfinity, 96f)]
        [InlineData(12f, float.NaN, 12f)]
        public void Scrolled(float speed, float scroll, float expected)
        {
            Assert.Equal(expected, FlySpeed.Scrolled(speed, scroll));
        }

        [Fact]
        public void ScrollingBackGivesTheSameSpeed()
        {
            float s = FlySpeed.Default;
            for (int i = 0; i < 4; i++) s = FlySpeed.Scrolled(s, 1f);
            for (int i = 0; i < 4; i++) s = FlySpeed.Scrolled(s, -1f);
            Assert.Equal(FlySpeed.Default, s);
            Assert.Equal("12", FlySpeed.Text(s));
        }

        [Fact]
        public void BrightnessGrowsFromEndToEnd()
        {
            Assert.Equal(BrightLevel.Weakest, BrightLevel.Strength(0f), 5);
            Assert.Equal(BrightLevel.Strongest, BrightLevel.Strength(100f), 5);
            Assert.Equal(BrightLevel.Weakest, BrightLevel.Strength(-5f), 5);
            Assert.Equal(BrightLevel.Strongest, BrightLevel.Strength(500f), 5);
            Assert.Equal(BrightLevel.Weakest, BrightLevel.Strength(float.NaN), 5);
            for (int i = 1; i <= 100; i++) Assert.True(BrightLevel.Strength(i) > BrightLevel.Strength(i - 1));
            Assert.InRange(BrightLevel.Strength(BrightLevel.Default), 0.02f, 0.05f);   // what a cave wants
            Assert.InRange(BrightLevel.Strength(100f), 0.05f, 0.075f);   // 0.08 is glaring
        }

        [Fact]
        public void LandingLooksNearFirstAndUpFirst()
        {
            float last = 0f;
            for (int i = 0; i < LandingSearch.Count; i++)
            {
                Vector3 o = LandingSearch.Offset(i);
                float r = (float)Math.Sqrt(o.x * o.x + o.y * o.y + o.z * o.z);
                Assert.True(r > last - 0.001f);
                last = r;
                if (i % 14 == 0) { Assert.Equal(0f, o.x); Assert.True(o.y > 0f); }
            }
            Assert.Equal(8f, last, 3);
        }

        [Fact]
        public void InsideNeedsMostWaysSeenFromBehind()
        {
            const float none = float.PositiveInfinity;
            Assert.Equal(6, LandingSearch.Ways.Length);
            Assert.False(LandingSearch.Behind(none, none));   // open air
            Assert.False(LandingSearch.Behind(3f, none));     // a cave's wall
            Assert.False(LandingSearch.Behind(3f, 5f));       // a rock beside the place: its near side first
            Assert.True(LandingSearch.Behind(none, 3f));      // the inside of a rock's skin
            Assert.False(LandingSearch.Inside(1));            // under a one-sided roof
            Assert.True(LandingSearch.Inside(5));             // in a rock open underneath
            Assert.True(LandingSearch.Inside(6));
        }
    }
}
