using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class HudGateTests
    {
        // loading is Game/GameLoading.Now: true on a loading screen AND on
        // the whole title screen (Scene.FinishGameLoad is false there), so
        // the title scene is told apart by atTitle.
        [Theory]
        [InlineData(false, false, false, HudScreen.Play)]
        [InlineData(true, false, false, HudScreen.Load)]
        [InlineData(true, true, false, HudScreen.Title)]
        [InlineData(false, true, false, HudScreen.Title)]
        [InlineData(false, false, true, HudScreen.Cover)]
        [InlineData(true, false, true, HudScreen.Cover)]
        [InlineData(true, true, true, HudScreen.Cover)]
        public void TheScreenUnderTheOverlay(bool loading, bool atTitle, bool cover, HudScreen screen)
        {
            Assert.Equal(screen, HudGate.ScreenOf(loading, atTitle, cover));
        }

        // Every screen x run active or not x element kind (T-0779, the closing
        // review of the UI pass, rounds 7-9).
        [Theory]
        // In play everything shows, in a run or not.
        [InlineData(HudScreen.Play, false, HudPiece.Title, true)]
        [InlineData(HudScreen.Play, false, HudPiece.RunCode, true)]
        [InlineData(HudScreen.Play, false, HudPiece.Timer, true)]
        [InlineData(HudScreen.Play, false, HudPiece.Other, true)]
        [InlineData(HudScreen.Play, true, HudPiece.Title, true)]
        [InlineData(HudScreen.Play, true, HudPiece.RunCode, true)]
        [InlineData(HudScreen.Play, true, HudPiece.Timer, true)]
        [InlineData(HudScreen.Play, true, HudPiece.Other, true)]
        // A loading screen in a run: the title, the code and the timer; outside a run nothing (as before).
        [InlineData(HudScreen.Load, false, HudPiece.Title, false)]
        [InlineData(HudScreen.Load, false, HudPiece.RunCode, false)]
        [InlineData(HudScreen.Load, false, HudPiece.Timer, false)]
        [InlineData(HudScreen.Load, false, HudPiece.Other, false)]
        [InlineData(HudScreen.Load, true, HudPiece.Title, true)]
        [InlineData(HudScreen.Load, true, HudPiece.RunCode, true)]
        [InlineData(HudScreen.Load, true, HudPiece.Timer, true)]
        [InlineData(HudScreen.Load, true, HudPiece.Other, false)]
        // The title screen: nothing, unless a run is still active - then the code and the timer.
        [InlineData(HudScreen.Title, false, HudPiece.Title, false)]
        [InlineData(HudScreen.Title, false, HudPiece.RunCode, false)]
        [InlineData(HudScreen.Title, false, HudPiece.Timer, false)]
        [InlineData(HudScreen.Title, false, HudPiece.Other, false)]
        [InlineData(HudScreen.Title, true, HudPiece.Title, false)]
        [InlineData(HudScreen.Title, true, HudPiece.RunCode, true)]
        [InlineData(HudScreen.Title, true, HudPiece.Timer, true)]
        [InlineData(HudScreen.Title, true, HudPiece.Other, false)]
        // The new-game start's black cover hides every piece, as before.
        [InlineData(HudScreen.Cover, false, HudPiece.Title, false)]
        [InlineData(HudScreen.Cover, false, HudPiece.RunCode, false)]
        [InlineData(HudScreen.Cover, false, HudPiece.Timer, false)]
        [InlineData(HudScreen.Cover, false, HudPiece.Other, false)]
        [InlineData(HudScreen.Cover, true, HudPiece.Title, false)]
        [InlineData(HudScreen.Cover, true, HudPiece.RunCode, false)]
        [InlineData(HudScreen.Cover, true, HudPiece.Timer, false)]
        [InlineData(HudScreen.Cover, true, HudPiece.Other, false)]
        public void WhatEachScreenShows(HudScreen screen, bool runActive, HudPiece piece, bool shows)
        {
            Assert.Equal(shows, HudGate.Shows(screen, runActive, false, piece));
        }

        [Theory]
        [InlineData(HudScreen.Play)]
        [InlineData(HudScreen.Load)]
        [InlineData(HudScreen.Title)]
        [InlineData(HudScreen.Cover)]
        public void TheHudEditorShowsTheHudItEdits(HudScreen screen)
        {
            Assert.False(HudGate.WorldHidden(screen, true));
            foreach (HudPiece p in new[] { HudPiece.Title, HudPiece.RunCode, HudPiece.Timer, HudPiece.Other })
            {
                Assert.True(HudGate.Shows(screen, false, true, p));
                Assert.True(HudGate.Shows(screen, true, true, p));
            }
        }

        [Theory]
        [InlineData(HudScreen.Play, false)]
        [InlineData(HudScreen.Load, true)]
        [InlineData(HudScreen.Title, true)]
        [InlineData(HudScreen.Cover, true)]
        public void TheWorldIsHiddenAwayFromPlay(HudScreen screen, bool hidden)
        {
            Assert.Equal(hidden, HudGate.WorldHidden(screen, false));
            // WorldHidden is the Other pieces' gate, outside a run and in one.
            Assert.Equal(!hidden, HudGate.Shows(screen, false, false, HudPiece.Other));
            Assert.Equal(!hidden, HudGate.Shows(screen, true, false, HudPiece.Other));
        }

        [Fact]
        public void TheTitleLineOnlyStandsInForAHiddenHud()
        {
            Assert.True(HudGate.TitleLine(true, true));
            Assert.False(HudGate.TitleLine(false, true));    // the world, or the HUD editor: the HUD's own title line
            Assert.False(HudGate.TitleLine(true, false));    // the overlay is switched off
        }
    }
}
